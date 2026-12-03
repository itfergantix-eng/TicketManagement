using System.Globalization;
using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed record BackupInfo(DateTimeOffset SavedAt, long Tickets, long Notes);

public sealed partial class WorkboardDatabase
{
    private readonly object maintenance = new();
    private DateOnly? verifiedDaily;

    public DateTimeOffset? LastBackup()
    {
        lock (maintenance)
        {
            return Directory.Exists(paths.Backups)
                ? Directory.EnumerateFiles(paths.Backups, "*.db").Select(path =>
                    (DateTimeOffset?)File.GetLastWriteTimeUtc(path)).Max()
                : null;
        }
    }

    public void BackupIfDue(DateTimeOffset localNow, bool afterMutation)
    {
        lock (maintenance)
        {
            var date = DateOnly.FromDateTime(localNow.DateTime);
            if (verifiedDaily == date) return;
            Directory.CreateDirectory(paths.Backups);
            var target = Path.Combine(paths.Backups, $"daily-{localNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.db");
            var daily = Directory.GetFiles(paths.Backups, "daily-????-??-??.db");
            if (File.Exists(target))
            {
                try
                {
                    using var existing = Open(target, SqliteOpenMode.ReadOnly);
                    ValidateBackup(existing, expectedVersion: null);
                    verifiedDaily = date;
                    return;
                }
                catch (Exception error) when (error is SqliteException { SqliteErrorCode: 11 or 26 } or InvalidDataException)
                {
                    File.Move(target, target + $".invalid-{Guid.NewGuid():N}");
                }
            }
            var latest = daily.Where(File.Exists).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max();
            if (!afterMutation && LatestDatabaseWrite() <= latest) return;

            using var source = Open(paths.Database, SqliteOpenMode.ReadOnly);
            PublishBackup(source, target, migrations.Count);
            foreach (var older in daily.Where(path => path != target)
                         .OrderByDescending(Path.GetFileName, StringComparer.Ordinal).Skip(6))
            {
                File.Delete(older);
            }
            verifiedDaily = date;
        }
    }

    public void CreateBackup(string destination)
    {
        lock (maintenance)
        {
            var target = Path.GetFullPath(destination);
            EnsureExternalDestination(target);
            using var source = Open(paths.Database, SqliteOpenMode.ReadOnly);
            PublishBackup(source, target, migrations.Count, overwrite: true);
        }
    }

    private string GuardBackup(SqliteConnection source, string reason)
    {
        Directory.CreateDirectory(paths.Backups);
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var target = Path.Combine(paths.Backups, $"{reason}-{timestamp}-{Guid.NewGuid():N}.db");
        PublishBackup(source, target, migrations.Count);
        return target;
    }

    private DateTime LatestDatabaseWrite() => new[] { paths.Database, paths.Database + "-wal" }
        .Where(File.Exists).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max();

    private void EnsureExternalDestination(string destination)
    {
        var relative = Path.GetRelativePath(paths.DataDirectory, destination);
        if (!Path.IsPathRooted(relative) && relative != ".." &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("Pilih lokasi di luar folder database aktif.");
        }
        if (string.Equals(Path.GetDirectoryName(destination), paths.Backups, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(destination).StartsWith("daily-", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Nama daily- dicadangkan untuk backup otomatis.");
        }
    }

    private static void PublishBackup(SqliteConnection source, string target, int version, bool overwrite = false)
    {
        var temporary = target + $".{Guid.NewGuid():N}.tmp";
        try
        {
            using (var backup = Open(temporary, SqliteOpenMode.ReadWriteCreate))
            {
                source.BackupDatabase(backup);
                RequireJournalMode(backup, "DELETE");
                ValidateBackup(backup, version);
            }
            File.Move(temporary, target, overwrite);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static int ValidateBackup(SqliteConnection connection, int? expectedVersion)
    {
        var version = ReadVersion(connection);
        if (expectedVersion.HasValue ? version != expectedVersion : version < 1 || version > DefaultMigrations.Length)
        {
            throw new InvalidDataException($"Skema data versi {version} tidak didukung. Gunakan versi IT Workboard yang sesuai.");
        }
        VerifyIntegrity(connection, full: true);
        if (version > 0) VerifyBusinessData(connection, version);
        return version;
    }

    private static void VerifyBusinessData(SqliteConnection connection, int version, SqliteTransaction? transaction = null)
    {
        VerifySchema(connection, version, transaction);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            WITH history AS (
                SELECT e.*, lag(to_status) OVER w AS previous_status, row_number() OVER w AS step,
                       coalesce(sum(CASE kind WHEN 'TRASH' THEN 1 WHEN 'RESTORE' THEN -1 ELSE 0 END)
                           OVER (PARTITION BY ticket_id ORDER BY event_id ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING), 0) AS was_deleted,
                       row_number() OVER (PARTITION BY ticket_id ORDER BY event_id DESC) AS newest
                FROM TicketEvents e
                WINDOW w AS (PARTITION BY ticket_id ORDER BY event_id)
            )
            SELECT EXISTS (
                SELECT 1 FROM history e JOIN Tickets t ON t.id = e.ticket_id
                LEFT JOIN CompletionSnapshots s ON s.event_id = e.event_id
                WHERE (e.kind = 'CREATE') <> (e.step = 1)
                   OR e.from_status IS NOT e.previous_status
                   OR e.was_deleted <> (e.kind = 'RESTORE')
                   OR (s.event_id IS NOT NULL) <> (e.kind = 'STATUS' AND e.to_status = 'DONE')
                   OR (e.kind = 'CREATE' AND e.occurred_at <> t.created_at)
                   OR (e.newest = 1 AND (e.to_status <> t.status OR (t.deleted_at IS NOT NULL) <> (e.kind = 'TRASH')
                       OR (e.kind = 'TRASH' AND t.deleted_at <> e.occurred_at)))
                   OR e.occurred_at NOT BETWEEN -62135596800000 AND 253402300799999
                UNION ALL
                SELECT 1 FROM Tickets t WHERE NOT EXISTS (SELECT 1 FROM TicketEvents e WHERE e.ticket_id = t.id)
                   OR t.created_at NOT BETWEEN -62135596800000 AND 253402300799999
                   OR t.updated_at NOT BETWEEN -62135596800000 AND 253402300799999
                UNION ALL
                SELECT 1 FROM ProgressNotes WHERE created_at NOT BETWEEN -62135596800000 AND 253402300799999
            );
            """;
        if (Convert.ToInt64(command.ExecuteScalar()) != 0)
            throw new InvalidDataException("Histori tiket, Sampah, atau snapshot penyelesaian tidak konsisten.");
        if (version < 2) return;

        command.CommandText = """
            SELECT EXISTS (
                SELECT 1 FROM NotepadImports i JOIN Tickets t ON t.id = i.ticket_id
                LEFT JOIN TicketEvents e ON e.event_id = i.completion_event
                WHERE i.imported_at <> t.created_at OR (i.completion_event IS NOT NULL
                    AND (e.ticket_id <> i.ticket_id OR e.occurred_at <> i.imported_at))
            );
            """;
        if (Convert.ToInt64(command.ExecuteScalar()) != 0)
            throw new InvalidDataException("Referensi impor Notepad tidak konsisten.");
        if (version < 3) return;

        command.CommandText = """
            SELECT EXISTS (
                SELECT ticket_id FROM TicketAttachments GROUP BY ticket_id
                HAVING count(*) > $maximumFiles OR sum(length(content)) > $maximumBytes
            );
            """;
        command.Parameters.AddWithValue("$maximumFiles", TicketAttachmentLimits.FileCount);
        command.Parameters.AddWithValue("$maximumBytes", TicketAttachmentLimits.TotalBytes);
        if (Convert.ToInt64(command.ExecuteScalar()) != 0)
            throw new InvalidDataException("Lampiran melebihi batas per tiket.");
    }
}
