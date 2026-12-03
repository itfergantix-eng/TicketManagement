using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed partial class WorkboardDatabase
{
    public TicketAttachmentUpdate? AddAttachments(string ticketId, IReadOnlyList<NewTicketAttachment> attachments,
        DateTimeOffset timestamp)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadWrite);
        using var transaction = connection.BeginTransaction();
        using var command = WriteCommand(connection, transaction, ticketId, timestamp);
        command.CommandText = $"""
            UPDATE Tickets SET updated_at = $at WHERE id = $id AND deleted_at IS NULL
            RETURNING {SummaryColumns};
            """;
        TicketSummary summary;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read()) return null;
            summary = ReadSummary(reader);
        }

        var existing = ReadAttachmentMetadata(command);
        if (existing.Count + attachments.Count > TicketAttachmentLimits.FileCount ||
            existing.Sum(file => file.SizeInBytes) + attachments.Sum(file => (long)file.Content.Length) > TicketAttachmentLimits.TotalBytes)
            throw new TicketInputException(nameof(TicketDetail.Attachments), "Maksimal 5 lampiran dengan ukuran total 25 MiB per tiket.");
        InsertAttachments(connection, transaction, ticketId, attachments);
        var updated = ReadAttachmentMetadata(command);
        transaction.Commit();
        return new TicketAttachmentUpdate(summary, updated);
    }

    private static IReadOnlyList<TicketAttachment> ReadAttachmentMetadata(SqliteCommand command)
    {
        command.CommandText = """
            SELECT id, file_name, extension, length(content) FROM TicketAttachments
            WHERE ticket_id = $id ORDER BY file_name COLLATE NOCASE, id;
            """;
        using var reader = command.ExecuteReader();
        var attachments = new List<TicketAttachment>();
        while (reader.Read())
            attachments.Add(new TicketAttachment(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt64(3)));
        return attachments;
    }

    private static void InsertAttachments(SqliteConnection connection, SqliteTransaction transaction, string ticketId,
        IReadOnlyList<NewTicketAttachment> attachments)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO TicketAttachments (id, ticket_id, file_name, extension, content)
            VALUES ($id, $ticket, $name, $extension, $content);
            """;
        command.Parameters.AddWithValue("$ticket", ticketId);
        var id = command.Parameters.Add("$id", SqliteType.Text);
        var name = command.Parameters.Add("$name", SqliteType.Text);
        var extension = command.Parameters.Add("$extension", SqliteType.Text);
        var content = command.Parameters.Add("$content", SqliteType.Blob);
        foreach (var attachment in attachments)
        {
            id.Value = Guid.NewGuid().ToString("N");
            name.Value = attachment.FileName;
            extension.Value = Path.GetExtension(attachment.FileName).ToLowerInvariant();
            content.Value = attachment.Content;
            command.ExecuteNonQuery();
        }
    }

    public byte[]? ReadAttachment(string ticketId, string attachmentId)
        => ReadTicketAttachment(ticketId, attachmentId)?.Content;

    public IReadOnlyList<TicketAttachment>? ListTicketAttachments(string ticketId)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        var version = ReadVersion(connection);
        using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("$id", ticketId);
        if (version < 3)
        {
            command.CommandText = "SELECT 1 FROM Tickets WHERE id = $id AND deleted_at IS NULL;";
            return command.ExecuteScalar() is null ? null : [];
        }

        command.CommandText = """
            SELECT a.id, a.file_name, a.extension, length(a.content)
            FROM Tickets t LEFT JOIN TicketAttachments a ON a.ticket_id = t.id
            WHERE t.id = $id AND t.deleted_at IS NULL ORDER BY a.file_name COLLATE NOCASE, a.id;
            """;
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        var attachments = new List<TicketAttachment>();
        do
        {
            if (!reader.IsDBNull(0))
                attachments.Add(new TicketAttachment(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt64(3)));
        } while (reader.Read());
        return attachments;
    }

    public TicketAttachmentFile? ReadTicketAttachment(string ticketId, string attachmentId)
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        if (ReadVersion(connection) < 3) return null;
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT a.id, a.file_name, a.extension, length(a.content), a.content
            FROM TicketAttachments a JOIN Tickets t ON t.id = a.ticket_id
            WHERE a.id = $id AND a.ticket_id = $ticket AND t.deleted_at IS NULL;
            """;
        command.Parameters.AddWithValue("$id", attachmentId);
        command.Parameters.AddWithValue("$ticket", ticketId);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        var metadata = new TicketAttachment(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt64(3));
        return new TicketAttachmentFile(metadata, reader.GetFieldValue<byte[]>(4));
    }
}

public sealed record TicketAttachmentFile(TicketAttachment Metadata, byte[] Content);
