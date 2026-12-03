using System.ComponentModel;
using System.Text.Json;
using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Data.Sqlite;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace ITWorkboard.Mcp;

[McpServerToolType]
internal sealed class AttachmentTools
{
    private const int ExcerptLength = 8_000;

    [McpServerTool(Name = "list_ticket_attachments", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List attachment IDs, filenames, types and sizes for one non-trashed IT Workboard ticket. Does not read file contents.")]
    public static AttachmentList List(
        WorkboardDatabase database,
        [Description("Exact ticket ID, for example IT-000000000001.")] string ticketId)
    {
        var id = WorkboardTools.NormalizeTicketId(ticketId);
        try
        {
            var attachments = database.ListTicketAttachments(id)
                ?? throw new McpException("The ticket is unavailable in this workspace.");
            return new AttachmentList(id, attachments.Select(Describe).ToArray());
        }
        catch (SqliteException)
        {
            throw new McpException("Unable to read attachments from the configured IT Workboard workspace.");
        }
    }

    [McpServerTool(Name = "read_ticket_attachment", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Read exactly one attachment only when the user asks to open it. Use the attachment ID from list_ticket_attachments. Returns an image or a text excerpt.")]
    public static CallToolResult Read(
        WorkboardDatabase database,
        [Description("Exact ticket ID associated with the attachment.")] string ticketId,
        [Description("Attachment ID returned by list_ticket_attachments.")] string attachmentId,
        [Description("PDF page number, starting at 1. Defaults to the first page.")] int? page = null,
        [Description("UTF-16 character offset for a log, text file or the selected PDF page. Use nextOffset to continue.")] int offset = 0)
    {
        var id = WorkboardTools.NormalizeTicketId(ticketId);
        if (!Guid.TryParseExact(attachmentId, "N", out var parsedId))
            throw new McpException("Use the attachment ID returned by list_ticket_attachments.");
        if (offset < 0 || page is < 1)
            throw new McpException("Use a non-negative offset and a positive PDF page number.");

        TicketAttachmentFile file;
        try
        {
            file = database.ReadTicketAttachment(id, parsedId.ToString("N"))
                ?? throw new McpException("The attachment is unavailable on this ticket.");
        }
        catch (SqliteException)
        {
            throw new McpException("Unable to read attachments from the configured IT Workboard workspace.");
        }

        var metadata = Describe(file.Metadata);
        if (file.Metadata.Extension == ".pdf")
            return ReadPdf(metadata, file.Content, page ?? 1, offset);
        if (page.HasValue)
            throw new McpException("Use the page parameter only for PDF attachments.");
        if (metadata.MediaType == "text/plain")
            return ReadText(metadata, file.Content, offset);
        if (offset != 0)
            throw new McpException("Images do not support a text offset.");

        return new CallToolResult
        {
            StructuredContent = JsonSerializer.SerializeToElement(metadata, JsonSerializerOptions.Web),
            Content = [ImageContentBlock.FromBytes(file.Content, metadata.MediaType)]
        };
    }

    private static CallToolResult ReadText(AttachmentMetadata metadata, byte[] content, int offset)
    {
        using var reader = new StreamReader(new MemoryStream(content), detectEncodingFromByteOrderMarks: true);
        var text = reader.ReadToEnd();
        if (text.Contains('\0'))
            throw new McpException("This attachment is not readable text. Open it from the Workboard app.");
        return TextResult(metadata, text, offset);
    }

    private static CallToolResult ReadPdf(AttachmentMetadata metadata, byte[] content, int page, int offset)
    {
        try
        {
            using var document = PdfDocument.Open(content);
            if (page > document.NumberOfPages)
                throw new McpException($"This PDF contains {document.NumberOfPages} pages.");
            var text = ContentOrderTextExtractor.GetText(document.GetPage(page));
            return TextResult(metadata, text, offset, page, document.NumberOfPages);
        }
        catch (Exception error) when (error is not McpException and not OperationCanceledException and not OutOfMemoryException)
        {
            throw new McpException("Text could not be extracted from this PDF. Open the original in Workboard.");
        }
    }

    private static CallToolResult TextResult(AttachmentMetadata metadata, string text, int offset,
        int? page = null, int? totalPages = null)
    {
        if (offset > text.Length || (offset < text.Length && char.IsLowSurrogate(text[offset])))
            throw new McpException("Use an offset within the text, or use the returned nextOffset.");
        var end = offset + Math.Min(ExcerptLength, text.Length - offset);
        if (end > offset && char.IsHighSurrogate(text[end - 1])) end--;
        var excerpt = text[offset..end];
        var notice = excerpt;
        if (page.HasValue && string.IsNullOrWhiteSpace(text))
            notice = "This PDF page has no extractable text. Open the original in Workboard to view it.";
        else if (excerpt.Length == 0)
            notice = "No more text in this attachment.";
        return new CallToolResult
        {
            StructuredContent = JsonSerializer.SerializeToElement(new
            {
                attachment = metadata,
                page,
                totalPages,
                offset,
                nextOffset = end < text.Length ? (int?)end : null
            }, JsonSerializerOptions.Web),
            Content = [new TextContentBlock { Text = notice }]
        };
    }

    private static AttachmentMetadata Describe(TicketAttachment attachment) =>
        new(attachment.Id, attachment.FileName, attachment.Extension switch
        {
            ".png" => "image/png",
            ".jpeg" or ".jpg" => "image/jpeg",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".pdf" => "application/pdf",
            ".txt" or ".log" => "text/plain",
            _ => throw new McpException("This attachment type is unsupported.")
        }, attachment.SizeInBytes);
}

internal sealed record AttachmentMetadata(string Id, string FileName, string MediaType, long SizeInBytes);
internal sealed record AttachmentList(string TicketId, IReadOnlyList<AttachmentMetadata> Attachments);
