using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed partial class WorkboardDatabase
{
    private const string SummaryColumns = "id, title, status, priority, created_at, updated_at, deleted_at, requester, department, category, due_date";

    public IReadOnlyList<TicketSummary> ListTickets(bool trashed)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = trashed
            ? $"SELECT {SummaryColumns} FROM Tickets WHERE deleted_at IS NOT NULL ORDER BY deleted_at DESC, id;"
            : $"SELECT {SummaryColumns} FROM Tickets WHERE deleted_at IS NULL ORDER BY updated_at DESC, id;";
        using var reader = command.ExecuteReader();
        var tickets = new List<TicketSummary>();
        while (reader.Read())
        {
            tickets.Add(ReadSummary(reader));
        }

        return tickets;
    }

    public IReadOnlySet<string> FindBoardTextMatches(string normalizedTerm, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, description FROM Tickets WHERE deleted_at IS NULL AND description <> ''
            UNION ALL
            SELECT notes.ticket_id, notes.body FROM ProgressNotes AS notes
            JOIN Tickets AS ticket ON ticket.id = notes.ticket_id WHERE ticket.deleted_at IS NULL;
            """;
        using var reader = command.ExecuteReader();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var id = reader.GetString(0);
            if (!ids.Contains(id) && BoardQuery.ContainsText(reader.GetString(1), normalizedTerm))
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    public TicketDetail? ReadTicket(string id, bool includeAttachments = false)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        using var transaction = connection.BeginTransaction(deferred: true);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"""
            SELECT {SummaryColumns}, description, known_facts,
                   blockers, expected_outcome, hrd_issue, hrd_action, resolution
            FROM Tickets WHERE id = $id AND deleted_at IS NULL;
            """;
        command.Parameters.AddWithValue("$id", id);
        TicketSummary summary;
        TicketFields fields;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read())
            {
                return null;
            }

            summary = ReadSummary(reader);
            fields = new TicketFields(summary.Title, summary.Priority, summary.Requester, summary.Department,
                summary.Category, summary.DueDate, reader.GetString(11),
                reader.GetString(12), reader.GetString(13), reader.GetString(14), reader.GetString(15),
                reader.GetString(16), reader.GetString(17));
        }

        command.CommandText = """
            SELECT id, body, created_at FROM ProgressNotes WHERE ticket_id = $id ORDER BY created_at, id;
            """;
        var notes = new List<ProgressNote>();
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                notes.Add(new ProgressNote(reader.GetString(0), reader.GetString(1), ReadTime(reader, 2)));
            }
        }

        command.CommandText = """
            SELECT event_id, kind, from_status, to_status, occurred_at
            FROM TicketEvents WHERE ticket_id = $id ORDER BY event_id DESC;
            """;
        var history = new List<TicketEvent>();
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                history.Add(new TicketEvent(reader.GetInt64(0), reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetString(3), ReadTime(reader, 4)));
            }
        }

        return new TicketDetail(summary, fields, notes, history)
        {
            Attachments = includeAttachments ? ReadAttachmentMetadata(command) : []
        };
    }

    public bool TryInsertTicket(TicketSummary summary, string description, string knownFacts,
        IReadOnlyList<NewTicketAttachment> attachments)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
        using var transaction = connection.BeginTransaction();
        using var command = WriteCommand(connection, transaction, summary.Id, summary.CreatedAt);
        command.CommandText = """
            INSERT INTO Tickets (id, title, description, known_facts, created_at, updated_at)
            VALUES ($id, $title, $description, $knownFacts, $at, $at)
            ON CONFLICT(id) DO NOTHING;
            """;
        command.Parameters.AddWithValue("$title", summary.Title);
        command.Parameters.AddWithValue("$description", description);
        command.Parameters.AddWithValue("$knownFacts", knownFacts);
        if (command.ExecuteNonQuery() == 0)
        {
            return false;
        }

        AddEvent(command, "CREATE", null, TicketStatuses.Todo);
        if (attachments.Count > 0)
            InsertAttachments(connection, transaction, summary.Id, attachments);
        transaction.Commit();
        return true;
    }

    public TicketSummary? UpdateTicket(string id, TicketFields fields, DateTimeOffset timestamp)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
        using var command = WriteCommand(connection, null, id, timestamp);
        return UpdateFields(command, fields);
    }

    public TicketSummary? UpdateDueDate(string id, DateOnly? dueDate, DateTimeOffset timestamp)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
        using var command = WriteCommand(connection, null, id, timestamp);
        command.CommandText = $"""
            UPDATE Tickets SET due_date = $dueDate,
                updated_at = CASE WHEN due_date IS $dueDate THEN updated_at ELSE $at END
            WHERE id = $id AND deleted_at IS NULL RETURNING {SummaryColumns};
            """;
        command.Parameters.AddWithValue("$dueDate", (object?)FormatDate(dueDate) ?? DBNull.Value);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadSummary(reader) : null;
    }

    private static TicketSummary? UpdateFields(SqliteCommand command, TicketFields fields)
    {
        command.CommandText = $"""
            UPDATE Tickets SET title = $title, priority = $priority, requester = $requester,
                department = $department, category = $category, due_date = $dueDate, description = $description,
                known_facts = $knownFacts, blockers = $blockers, expected_outcome = $expectedOutcome,
                hrd_issue = $hrdIssue, hrd_action = $hrdAction, resolution = $resolution, updated_at = $at
            WHERE id = $id AND deleted_at IS NULL RETURNING {SummaryColumns};
            """;
        command.Parameters.AddWithValue("$title", fields.Title);
        command.Parameters.AddWithValue("$priority", fields.Priority.ToString());
        command.Parameters.AddWithValue("$requester", fields.Requester);
        command.Parameters.AddWithValue("$department", fields.Department);
        command.Parameters.AddWithValue("$category", fields.Category);
        command.Parameters.AddWithValue("$dueDate", fields.DueDate.Length == 0 ? DBNull.Value : fields.DueDate);
        command.Parameters.AddWithValue("$description", fields.Description);
        command.Parameters.AddWithValue("$knownFacts", fields.KnownFacts);
        command.Parameters.AddWithValue("$blockers", fields.Blockers);
        command.Parameters.AddWithValue("$expectedOutcome", fields.ExpectedOutcome);
        command.Parameters.AddWithValue("$hrdIssue", fields.HrdIssue);
        command.Parameters.AddWithValue("$hrdAction", fields.HrdAction);
        command.Parameters.AddWithValue("$resolution", fields.Resolution);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadSummary(reader) : null;
    }

    public TicketTransition? ChangeStatus(string id, string targetStatus, TicketFields? draft, DateTimeOffset timestamp)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
        using var transaction = connection.BeginTransaction();
        using var command = WriteCommand(connection, transaction, id, timestamp);
        command.CommandText = $"SELECT {SummaryColumns} FROM Tickets WHERE id = $id AND deleted_at IS NULL;";
        TicketSummary previous;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read())
            {
                return null;
            }

            previous = ReadSummary(reader);
        }

        if (previous.Status == targetStatus)
        {
            return new TicketTransition(previous, null);
        }

        if (draft is not null)
        {
            UpdateFields(command, draft);
        }

        command.CommandText = $"""
            UPDATE Tickets SET status = $target, updated_at = $at
            WHERE id = $id AND deleted_at IS NULL RETURNING {SummaryColumns};
            """;
        command.Parameters.AddWithValue("$target", targetStatus);
        TicketSummary updated;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read())
            {
                return null;
            }

            updated = ReadSummary(reader);
        }

        var eventId = AddEvent(command, "STATUS", previous.Status, targetStatus);
        if (targetStatus == TicketStatuses.Done)
        {
            AddCompletionSnapshot(command, eventId);
        }

        transaction.Commit();
        return new TicketTransition(updated, new TicketEvent(eventId, "STATUS", previous.Status, targetStatus, timestamp));
    }

    public bool AppendNote(string id, ProgressNote note)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
        using var transaction = connection.BeginTransaction();
        using var command = WriteCommand(connection, transaction, id, note.CreatedAt);
        command.CommandText = "UPDATE Tickets SET updated_at = $at WHERE id = $id AND deleted_at IS NULL;";
        if (command.ExecuteNonQuery() == 0)
        {
            return false;
        }

        command.CommandText = "INSERT INTO ProgressNotes (id, ticket_id, body, created_at) VALUES ($noteId, $id, $body, $at);";
        command.Parameters.AddWithValue("$noteId", note.Id);
        command.Parameters.AddWithValue("$body", note.Body);
        command.ExecuteNonQuery();
        transaction.Commit();
        return true;
    }

    public TicketSummary? SetTrashed(string id, bool trashed, DateTimeOffset timestamp)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
        using var transaction = connection.BeginTransaction();
        using var command = WriteCommand(connection, transaction, id, timestamp);
        command.CommandText = trashed
            ? $"UPDATE Tickets SET deleted_at = $at WHERE id = $id AND deleted_at IS NULL RETURNING {SummaryColumns};"
            : $"UPDATE Tickets SET deleted_at = NULL, updated_at = $at WHERE id = $id AND deleted_at IS NOT NULL RETURNING {SummaryColumns};";
        TicketSummary summary;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read())
            {
                return null;
            }

            summary = ReadSummary(reader);
        }

        AddEvent(command, trashed ? "TRASH" : "RESTORE", summary.Status, summary.Status);
        transaction.Commit();
        return summary;
    }

    private static TicketSummary ReadSummary(SqliteDataReader reader) =>
        new(reader.GetString(0), reader.GetString(1), reader.GetString(2), Enum.Parse<TicketPriority>(reader.GetString(3)),
            ReadTime(reader, 4), ReadTime(reader, 5), reader.IsDBNull(6) ? null : ReadTime(reader, 6),
            reader.GetString(7), reader.GetString(8), reader.GetString(9), reader.IsDBNull(10) ? "" : reader.GetString(10));

    private static DateTimeOffset ReadTime(SqliteDataReader reader, int index) =>
        DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(index));

    private static SqliteCommand WriteCommand(SqliteConnection connection, SqliteTransaction? transaction, string id,
        DateTimeOffset timestamp)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$at", timestamp.ToUnixTimeMilliseconds());
        return command;
    }

    private static long AddEvent(SqliteCommand command, string kind, string? from, string to)
    {
        command.CommandText = """
            INSERT INTO TicketEvents (ticket_id, kind, from_status, to_status, occurred_at)
            VALUES ($id, $kind, $from, $to, $at) RETURNING event_id;
            """;
        command.Parameters.AddWithValue("$kind", kind);
        command.Parameters.AddWithValue("$from", from is null ? DBNull.Value : from);
        command.Parameters.AddWithValue("$to", to);
        return (long)command.ExecuteScalar()!;
    }

    private static void AddCompletionSnapshot(SqliteCommand command, long eventId)
    {
        command.CommandText = """
            INSERT INTO CompletionSnapshots (event_id, title, requester, department, category, priority,
                                             hrd_issue, hrd_action, resolution)
            SELECT $eventId, title, requester, department, category, priority, hrd_issue, hrd_action, resolution
            FROM Tickets WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$eventId", eventId);
        command.ExecuteNonQuery();
    }
}
