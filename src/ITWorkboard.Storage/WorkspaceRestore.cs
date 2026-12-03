using System.Text.Json;
using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed partial class WorkboardDatabase
{
    private const int JsonLimit = 50 * 1024 * 1024;
    private const int JsonVersionWithAttachments = 2;
    private static readonly Table[] Tables =
    [
        new("Tickets", "id,title,status,priority,requester,department,category,description,known_facts,blockers,expected_outcome,hrd_issue,hrd_action,resolution,created_at,updated_at,due_date,deleted_at", [14, 15, 17], [16, 17]),
        new("ProgressNotes", "id,ticket_id,body,created_at", [3], []),
        new("TicketEvents", "event_id,ticket_id,kind,from_status,to_status,occurred_at", [0, 5], [3]),
        new("CompletionSnapshots", "event_id,title,requester,department,category,priority,hrd_issue,hrd_action,resolution", [0], []),
        new("Settings", "key,value", [], []),
        new("NotepadImports", "ticket_id,batch_id,source_hash,entry_hash,first_line,last_line,imported_at,completion_event,completed_on", [4, 5, 6, 7], [7, 8]),
        new("TicketAttachments", "id,ticket_id,file_name,extension,content", [], [], Blob: 4)
    ];

    private sealed record Table(string Name, string Columns, int[] Integers, int[] Nullable, int? Blob = null)
    {
        public string[] Fields { get; } = Columns.Split(',');
    }

    public sealed class RestorePreview : IDisposable
    {
        internal RestorePreview(WorkspacePaths staged, BackupInfo info)
        {
            Staged = staged;
            Info = info;
        }
        internal WorkspacePaths Staged { get; }
        public BackupInfo Info { get; }
        public void Dispose()
        {
            if (Directory.Exists(Staged.Root)) Directory.Delete(Staged.Root, recursive: true);
        }
    }

    public void ExportJson(string destination)
    {
        var target = Path.GetFullPath(destination);
        EnsureExternalDestination(target);
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        using var transaction = connection.BeginTransaction(deferred: true);
        VerifyBusinessData(connection, DefaultMigrations.Length, transaction);
        using var attachmentCheck = connection.CreateCommand();
        attachmentCheck.Transaction = transaction;
        attachmentCheck.CommandText = "SELECT EXISTS(SELECT 1 FROM TicketAttachments);";
        var hasAttachments = (long)attachmentCheck.ExecuteScalar()! != 0;
        using var content = new MemoryStream();
        using (var json = new Utf8JsonWriter(content))
        {
            json.WriteStartObject();
            json.WriteNumber("formatVersion", hasAttachments ? JsonVersionWithAttachments : 1);
            json.WriteString("savedAt", DateTimeOffset.UtcNow);
            foreach (var table in hasAttachments ? Tables : Tables[..^1])
            {
                json.WriteStartArray(table.Name);
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = $"SELECT {table.Columns} FROM {table.Name} ORDER BY {table.Fields[0]};";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    json.WriteStartArray();
                    for (var index = 0; index < reader.FieldCount; index++)
                    {
                        if (reader.IsDBNull(index)) json.WriteNullValue();
                        else if (table.Integers.Contains(index)) json.WriteNumberValue(reader.GetInt64(index));
                        else if (table.Blob == index) json.WriteBase64StringValue(reader.GetFieldValue<byte[]>(index));
                        else json.WriteStringValue(reader.GetString(index));
                    }
                    json.WriteEndArray();
                    if (json.BytesCommitted + json.BytesPending > JsonLimit)
                        throw new InvalidDataException("Ukuran ekspor JSON melebihi 50 MiB. Gunakan backup SQLite.");
                }
                json.WriteEndArray();
            }
            json.WriteEndObject();
        }
        if (content.Length > JsonLimit)
            throw new InvalidDataException("Ukuran ekspor JSON melebihi 50 MiB. Gunakan backup SQLite.");
        AtomicExport.WriteText(target, System.Text.Encoding.UTF8.GetString(content.GetBuffer(), 0, (int)content.Length), false);
    }

    public RestorePreview PreviewRestore(string source, bool json)
    {
        var input = Path.GetFullPath(source);
        var staged = WorkspacePaths.Resolve(["--data-root", Path.Combine(paths.Root, $".staging-{Guid.NewGuid():N}")], "");
        Directory.CreateDirectory(staged.DataDirectory);
        try
        {
            DateTimeOffset savedAt;
            var target = new WorkboardDatabase(staged);
            if (json)
            {
                target.Initialize();
                savedAt = LoadJson(input, staged.Database);
            }
            else
            {
                savedAt = File.GetLastWriteTimeUtc(input);
                var sourceCopy = Path.Combine(staged.Root, "source.db");
                int sourceVersion;
                using (var sourceConnection = Open(input, SqliteOpenMode.ReadOnly))
                {
                    sourceVersion = ReadVersion(sourceConnection);
                    if (sourceVersion < 1 || sourceVersion > DefaultMigrations.Length)
                        throw new InvalidDataException($"Skema data versi {sourceVersion} tidak didukung. Gunakan versi IT Workboard yang sesuai.");
                    PublishBackup(sourceConnection, sourceCopy, sourceVersion);
                }
                target.Initialize();
                using (var canonical = Open(staged.Database, SqliteOpenMode.ReadWrite))
                    ReplaceBusinessData(canonical, sourceCopy, sourceVersion);
                File.Delete(sourceCopy);
            }
            using var connection = Open(staged.Database, SqliteOpenMode.ReadWrite);
            RequireJournalMode(connection, "DELETE");
            ValidateBackup(connection, DefaultMigrations.Length);
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT (SELECT count(*) FROM Tickets), (SELECT count(*) FROM ProgressNotes);";
            using var reader = command.ExecuteReader();
            reader.Read();
            return new RestorePreview(staged, new BackupInfo(savedAt, reader.GetInt64(0), reader.GetInt64(1)));
        }
        catch
        {
            Directory.Delete(staged.Root, recursive: true);
            throw;
        }
    }

    public void Restore(RestorePreview preview)
    {
        lock (maintenance)
        {
            using var target = Open(paths.Database, SqliteOpenMode.ReadWrite);
            GuardBackup(target, "pre-restore");
            ReplaceBusinessData(target, preview.Staged.Database, DefaultMigrations.Length);
        }
    }

    private static void ReplaceBusinessData(SqliteConnection target, string source, int sourceVersion)
    {
        if (!File.Exists(source)) throw new InvalidDataException("Salinan staging untuk pemulihan tidak ditemukan.");
        using var attach = target.CreateCommand();
        attach.CommandText = "ATTACH DATABASE $backup AS restore_source;";
        attach.Parameters.AddWithValue("$backup", source);
        attach.ExecuteNonQuery();
        using var transaction = target.BeginTransaction();
        foreach (var table in Tables.Reverse()) Execute(target, $"DELETE FROM main.{table.Name};", transaction);
        var sourceTables = Tables[..(4 + sourceVersion)];
        foreach (var table in sourceTables)
        {
            Execute(target, $"INSERT INTO main.{table.Name} ({table.Columns}) SELECT {table.Columns} FROM restore_source.{table.Name};",
                transaction);
        }
        VerifyIntegrity(target, full: true, transaction: transaction);
        VerifyBusinessData(target, DefaultMigrations.Length, transaction);
        transaction.Commit();
    }

    private static DateTimeOffset LoadJson(string input, string target)
    {
        using var source = new FileStream(input, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (source.Length > JsonLimit) throw new InvalidDataException("File JSON melebihi 50 MiB.");
        using var json = JsonDocument.Parse(source, new JsonDocumentOptions { MaxDepth = 8 });
        var root = json.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Format ekspor JSON IT Workboard tidak valid.");
        if (!root.TryGetProperty("formatVersion", out var format) || format.ValueKind != JsonValueKind.Number ||
            !format.TryGetInt32(out var version) || version is not (1 or JsonVersionWithAttachments))
            throw new InvalidDataException("Format atau versi ekspor JSON IT Workboard tidak didukung.");

        var sourceTables = version == 1 ? Tables[..^1] : Tables;
        var properties = new HashSet<string>(sourceTables.Select(table => table.Name).Concat(["formatVersion", "savedAt"]), StringComparer.Ordinal);
        if (root.EnumerateObject().Any(property => !properties.Remove(property.Name)) || properties.Count != 0
            || root.GetProperty("savedAt").ValueKind != JsonValueKind.String
            || !root.GetProperty("savedAt").TryGetDateTimeOffset(out var savedAt))
        {
            throw new InvalidDataException("Format atau versi ekspor JSON IT Workboard tidak didukung.");
        }

        using var connection = Open(target, SqliteOpenMode.ReadWrite);
        using var transaction = connection.BeginTransaction();
        foreach (var table in sourceTables)
        {
            var rows = root.GetProperty(table.Name);
            if (rows.ValueKind != JsonValueKind.Array) throw new InvalidDataException("Daftar data JSON tidak valid.");
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            var parameters = table.Fields.Select((_, index) => "$p" + index).ToArray();
            command.CommandText = $"INSERT INTO {table.Name} ({table.Columns}) VALUES ({string.Join(',', parameters)});";
            foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter, DBNull.Value);
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() != parameters.Length)
                    throw new InvalidDataException("Kolom data JSON tidak lengkap.");
                var index = 0;
                foreach (var value in row.EnumerateArray())
                {
                    command.Parameters[index].Value = ReadJsonValue(value, table, index);
                    index++;
                }
                command.ExecuteNonQuery();
            }
        }
        VerifyBusinessData(connection, DefaultMigrations.Length, transaction);
        transaction.Commit();
        return savedAt;
    }

    private static object ReadJsonValue(JsonElement value, Table table, int index)
    {
        if (value.ValueKind == JsonValueKind.Null && table.Nullable.Contains(index)) return DBNull.Value;
        if (table.Blob == index)
        {
            if (value.ValueKind == JsonValueKind.String && value.TryGetBytesFromBase64(out var bytes) &&
                bytes.Length is > 0 and <= TicketAttachmentLimits.FileBytes) return bytes;
            throw new InvalidDataException("Isi lampiran JSON tidak valid atau melebihi batas ukuran.");
        }
        if (table.Integers.Contains(index))
        {
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var integer)) return integer;
        }
        else if (value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString()!;
            if (text.Length <= 16_000 && !text.Contains('\0')) return text;
        }
        throw new InvalidDataException("Tipe atau panjang nilai JSON tidak valid.");
    }
}
