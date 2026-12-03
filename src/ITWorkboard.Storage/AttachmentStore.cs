using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed partial class WorkboardDatabase
{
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
    {
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT a.content FROM TicketAttachments a JOIN Tickets t ON t.id = a.ticket_id
            WHERE a.id = $id AND a.ticket_id = $ticket AND t.deleted_at IS NULL;
            """;
        command.Parameters.AddWithValue("$id", attachmentId);
        command.Parameters.AddWithValue("$ticket", ticketId);
        return command.ExecuteScalar() as byte[];
    }
}
