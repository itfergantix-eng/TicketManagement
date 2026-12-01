using System.Globalization;
using System.Security.Cryptography;
using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed record PendingNotepadCompletion(string TicketId, string Title)
{
    public string Label => $"{Title} · {TicketId}";
}
public sealed record NotepadImportResult(int Count, string BackupPath);

public sealed partial class WorkboardDatabase
{
    public IReadOnlySet<string> ImportedNotepadEntries()
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        return ImportedNotepadEntries(connection);
    }

    private static HashSet<string> ImportedNotepadEntries(SqliteConnection connection, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT entry_hash FROM NotepadImports;";
        using var reader = command.ExecuteReader();
        var hashes = new HashSet<string>(StringComparer.Ordinal);
        while (reader.Read()) hashes.Add(reader.GetString(0));
        return hashes;
    }

    public NotepadImportResult ImportNotepad(NotepadDocument document, IReadOnlyList<NotepadSelection> selections,
        DateTimeOffset timestamp)
    {
        if (selections.Count == 0) throw new ArgumentException("Pilih minimal satu tiket untuk diimpor.");
        var entries = selections.OrderBy(row => row.FirstLine).Select(selection =>
        {
            var block = document.Slice(selection.FirstLine, selection.LastLine);
            return (Selection: selection, Block: block, Fields: document.ValidateSelection(block, selection));
        }).ToArray();
        for (var index = 1; index < entries.Length; index++)
        {
            if (entries[index - 1].Block.LastLine >= entries[index].Block.FirstLine)
                throw new ArgumentException("Rentang baris tiket yang dipilih saling tumpang tindih.");
        }
        if (entries.Select(entry => entry.Block.Fingerprint).Distinct(StringComparer.Ordinal).Count() != entries.Length)
            throw new ArgumentException("Ada blok sumber yang sama dalam pilihan impor.");

        lock (maintenance)
        {
            using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
            var existing = ImportedNotepadEntries(connection);
            if (entries.Any(item => existing.Contains(item.Block.Fingerprint)))
                throw new InvalidDataException("Pilihan berisi catatan yang sudah pernah diimpor.");
            var backup = GuardBackup(connection, "pre-import");
            using var transaction = connection.BeginTransaction();
            var batch = Guid.NewGuid().ToString("N");
            foreach (var (selection, block, fields) in entries)
            {
                InsertNotepadTicket(connection, transaction, document.SourceHash, block, selection, fields, batch, timestamp);
            }
            VerifyBusinessData(connection, DefaultMigrations.Length, transaction);
            transaction.Commit();
            return new NotepadImportResult(entries.Length, backup);
        }
    }

    private static void InsertNotepadTicket(SqliteConnection connection, SqliteTransaction transaction,
        string sourceHash, NotepadBlock block, NotepadSelection selection, TicketFields fields, string batch, DateTimeOffset timestamp)
    {
        var id = "IT-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(6));
        using var command = WriteCommand(connection, transaction, id, timestamp);
        command.CommandText = """
            INSERT INTO Tickets (id, title, status, category, description, hrd_issue, due_date, created_at, updated_at)
            VALUES ($id, $title, $status, $category, $description, $issue, $due, $at, $at);
            """;
        command.Parameters.AddWithValue("$title", fields.Title);
        command.Parameters.AddWithValue("$status", selection.Status);
        command.Parameters.AddWithValue("$category", fields.Category);
        command.Parameters.AddWithValue("$description", fields.Description);
        command.Parameters.AddWithValue("$issue", fields.HrdIssue);
        command.Parameters.AddWithValue("$due", fields.DueDate.Length == 0 ? DBNull.Value : fields.DueDate);
        command.ExecuteNonQuery();
        using var history = WriteCommand(connection, transaction, id, timestamp);
        AddEvent(history, "CREATE", null, TicketStatuses.Todo);

        long? completionEvent = null;
        if (selection.Status != TicketStatuses.Todo)
        {
            using var transition = WriteCommand(connection, transaction, id, timestamp);
            var statusEvent = AddEvent(transition, "STATUS", TicketStatuses.Todo, selection.Status);
            if (selection.Status == TicketStatuses.Done)
            {
                completionEvent = statusEvent;
                AddCompletionSnapshot(transition, statusEvent);
            }
        }
        command.CommandText = """
            INSERT INTO NotepadImports (ticket_id, batch_id, source_hash, entry_hash, first_line, last_line, imported_at,
                                        completion_event, completed_on)
            VALUES ($id, $batch, $source, $hash, $first, $last, $at, $event, $completed);
            """;
        command.Parameters.AddWithValue("$batch", batch);
        command.Parameters.AddWithValue("$source", sourceHash);
        command.Parameters.AddWithValue("$hash", block.Fingerprint);
        command.Parameters.AddWithValue("$first", block.FirstLine);
        command.Parameters.AddWithValue("$last", block.LastLine);
        command.Parameters.AddWithValue("$event", (object?)completionEvent ?? DBNull.Value);
        command.Parameters.AddWithValue("$completed", (object?)FormatDate(selection.CompletedOn) ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<PendingNotepadCompletion> PendingNotepadCompletions()
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.id, t.title FROM NotepadImports i JOIN Tickets t ON t.id = i.ticket_id
            WHERE i.completion_event IS NOT NULL AND i.completed_on IS NULL AND t.deleted_at IS NULL
            ORDER BY t.title, t.id;
            """;
        using var reader = command.ExecuteReader();
        var pending = new List<PendingNotepadCompletion>();
        while (reader.Read()) pending.Add(new PendingNotepadCompletion(reader.GetString(0), reader.GetString(1)));
        return pending;
    }

    public void ConfirmNotepadCompletion(string ticketId, DateOnly date)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE NotepadImports SET completed_on = $date
            WHERE ticket_id = $id AND completion_event IS NOT NULL AND completed_on IS NULL;
            """;
        command.Parameters.AddWithValue("$id", ticketId);
        command.Parameters.AddWithValue("$date", FormatDate(date)!);
        if (command.ExecuteNonQuery() == 0) throw new InvalidOperationException("Tanggal selesai sudah tercatat atau tiket tidak tersedia.");
    }

    private static string? FormatDate(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
