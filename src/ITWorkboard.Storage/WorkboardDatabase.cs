using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed partial class WorkboardDatabase : ITicketStore
{
    private static readonly string[] DefaultMigrations = [LoadMigration("0001.sql")];
    private readonly WorkspacePaths paths;
    private readonly IReadOnlyList<string> migrations;

    public WorkboardDatabase(WorkspacePaths paths) : this(paths, [])
    {
    }

    internal WorkboardDatabase(WorkspacePaths paths, params string[] subsequentMigrations)
    {
        this.paths = paths;
        migrations = subsequentMigrations.Length == 0 ? DefaultMigrations : [.. DefaultMigrations, .. subsequentMigrations];
    }

    public void Initialize()
    {
        Directory.CreateDirectory(paths.DataDirectory);
        var existing = new FileInfo(paths.Database);
        var hasDatabase = existing.Exists && existing.Length > 0;

        using var connection = Open(paths.Database, SqliteOpenMode.ReadWriteCreate);
        var version = ReadVersion(connection);
        if (version < 0 || version > migrations.Count)
        {
            throw new InvalidDataException(
                $"Skema data versi {version} tidak didukung. Gunakan versi IT Workboard yang sesuai.");
        }

        VerifyIntegrity(connection);
        if (version >= 1)
        {
            VerifyInitialSchema(connection);
        }

        if (version < migrations.Count)
        {
            if (hasDatabase)
            {
                BackUpBeforeMigration(connection, version);
            }

            using var transaction = connection.BeginTransaction();
            for (var index = version; index < migrations.Count; index++)
            {
                Execute(connection, migrations[index], transaction);
                Execute(connection, FormattableString.Invariant($"PRAGMA user_version = {index + 1};"), transaction);
            }

            VerifyIntegrity(connection, transaction: transaction);
            VerifyInitialSchema(connection, transaction);
            transaction.Commit();
        }

        RequireJournalMode(connection, "WAL");
    }

    public AppearanceMode ReadAppearance()
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM Settings WHERE key = 'theme';";
        return command.ExecuteScalar() switch
        {
            null or "System" => AppearanceMode.System,
            "Light" => AppearanceMode.Light,
            "Dark" => AppearanceMode.Dark,
            _ => throw new InvalidDataException("Pengaturan tema tidak dapat dibaca.")
        };
    }

    public void SaveAppearance(AppearanceMode mode)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Settings (key, value) VALUES ('theme', $value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        command.Parameters.AddWithValue("$value", mode.ToString());
        command.ExecuteNonQuery();
    }

    private void BackUpBeforeMigration(SqliteConnection source, int version)
    {
        Directory.CreateDirectory(paths.Backups);
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var target = Path.Combine(paths.Backups, $"pre-migration-v{version}-{timestamp}-{Guid.NewGuid():N}.db");
        var temporary = target + ".tmp";
        try
        {
            using (var backup = Open(temporary, SqliteOpenMode.ReadWriteCreate))
            {
                source.BackupDatabase(backup);
                // Keep the published backup self-contained even if the source uses WAL.
                RequireJournalMode(backup, "DELETE");
                VerifyIntegrity(backup, full: true);
                if (ReadVersion(backup) != version)
                {
                    throw new InvalidDataException("Versi salinan pra-migrasi tidak sesuai.");
                }

                if (version >= 1)
                {
                    VerifyInitialSchema(backup);
                }
            }

            File.Move(temporary, target);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    internal static SqliteConnection Open(string file, SqliteOpenMode mode)
    {
        var options = new SqliteConnectionStringBuilder
        {
            DataSource = file,
            Mode = mode,
            ForeignKeys = true,
            Pooling = false,
            DefaultTimeout = 5
        };
        var connection = new SqliteConnection(options.ToString());
        try
        {
            connection.Open();
            if (mode != SqliteOpenMode.ReadOnly)
            {
                Execute(connection, "PRAGMA synchronous = FULL;");
            }

            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static void VerifyIntegrity(SqliteConnection connection, bool full = false,
        SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = full ? "PRAGMA integrity_check;" : "PRAGMA quick_check;";
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read() || reader.GetString(0) != "ok" || reader.Read())
            {
                throw new InvalidDataException("Pemeriksaan integritas database gagal.");
            }
        }

        command.CommandText = "PRAGMA foreign_key_check;";
        using var violations = command.ExecuteReader();
        if (violations.Read())
        {
            throw new InvalidDataException("Database berisi relasi yang tidak valid.");
        }
    }

    private static int ReadVersion(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void RequireJournalMode(SqliteConnection connection, string mode)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA journal_mode = {mode};";
        if (!string.Equals(command.ExecuteScalar() as string, mode, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException($"Mode penyimpanan {mode} tidak dapat diaktifkan di lokasi data ini.");
        }
    }

    private static void VerifyInitialSchema(SqliteConnection connection, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT count(*) FROM pragma_table_list
            WHERE schema = 'main' AND type = 'table' AND strict = 1
                AND name IN ('Tickets', 'ProgressNotes', 'TicketEvents', 'CompletionSnapshots', 'Settings');
            """;
        if (Convert.ToInt32(command.ExecuteScalar()) != 5)
        {
            throw new InvalidDataException("Tabel utama IT Workboard tidak lengkap. Simpan salinan folder data sebelum pemulihan.");
        }
    }

    private static void Execute(SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static string LoadMigration(string name)
    {
        using var stream = typeof(WorkboardDatabase).Assembly
            .GetManifestResourceStream($"ITWorkboard.Storage.Migrations.{name}")
            ?? throw new InvalidOperationException($"Migrasi {name} tidak tersedia.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
