using System.ComponentModel;
using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Data.Sqlite;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ITWorkboard.Mcp;

[McpServerToolType]
internal sealed class WorkboardTools
{
    [McpServerTool(Name = "search_tickets", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List or search non-trashed IT Workboard tickets. Search matches ticket IDs, titles and categories. Results are newest updated first.")]
    public static TicketPage SearchTickets(
        WorkboardDatabase database,
        [Description("Text to find in the ticket ID, title or category. Omit to list tickets.")] string? query = null,
        [Description("Exact status. Choose TODO, IN PROGRESS, DEFER or DONE. Omit for all statuses.")] string? status = null,
        [Description("Maximum number of tickets, from 1 to 50.")] int limit = 20,
        [Description("Number of matching tickets to skip.")] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        if (limit is < 1 or > 50 || offset < 0)
            throw new McpException("Use a limit between 1 and 50 and a non-negative offset.");

        var statusFilter = (status ?? "").Trim().ToUpperInvariant();
        if (statusFilter.Length > 0 && !TicketStatuses.All.Contains(statusFilter))
            throw new McpException("Supported statuses: TODO, IN PROGRESS, DEFER, DONE.");

        var term = BoardQuery.SearchTerm(query ?? "");
        if (term.Length > 160)
            throw new McpException("Search text must contain at most 160 characters.");

        var matching = new List<TicketOverview>(limit);
        var total = 0;
        try
        {
            foreach (var ticket in database.ListTickets(trashed: false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (statusFilter.Length > 0 && ticket.Status != statusFilter)
                    continue;
                if (term.Length > 0 && !BoardQuery.ContainsText(ticket.Id, term) &&
                    !BoardQuery.ContainsText(ticket.Title, term) && !BoardQuery.ContainsText(ticket.Category, term))
                    continue;
                if (total >= offset && matching.Count < limit)
                    matching.Add(Overview(ticket));
                total++;
            }
        }
        catch (SqliteException)
        {
            throw new McpException("Unable to read the configured IT Workboard workspace.");
        }

        return new TicketPage(total, offset, limit,
            matching.Count > 0 && offset + matching.Count < total ? offset + matching.Count : null, matching);
    }

    [McpServerTool(Name = "get_ticket", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read one non-trashed ticket. Request text and recent progress notes only when relevant to the user's task.")]
    public static TicketResult GetTicket(
        WorkboardDatabase database,
        [Description("Exact ticket ID, for example IT-000000000001.")] string id,
        [Description("Include excerpts from the description, investigation and five most recent notes. Defaults to false.")] bool includeContent = false)
    {
        var normalizedId = NormalizeTicketId(id);

        TicketDetail? ticket;
        try
        {
            ticket = database.ReadTicket(normalizedId);
        }
        catch (SqliteException)
        {
            throw new McpException("Unable to read the configured IT Workboard workspace.");
        }

        if (ticket is null)
            throw new McpException("The ticket is unavailable in this workspace.");

        var fields = ticket.Fields;
        var content = includeContent
            ? new TicketContent(Excerpt(fields.Description), Excerpt(fields.KnownFacts), Excerpt(fields.Blockers),
                Excerpt(fields.ExpectedOutcome), Excerpt(fields.Resolution), ticket.Notes.Count,
                ticket.Notes.TakeLast(5).Reverse().Select(note => new NoteExcerpt(note.CreatedAt, Excerpt(note.Body))).ToArray())
            : null;
        return new TicketResult(Overview(ticket.Summary), content);
    }

    internal static string NormalizeTicketId(string? id)
    {
        var normalizedId = id?.Trim().ToUpperInvariant();
        if (normalizedId is not { Length: 15 } || !normalizedId.StartsWith("IT-", StringComparison.Ordinal) ||
            !normalizedId.Skip(3).All(Uri.IsHexDigit))
            throw new McpException("Use an ID in the form IT- followed by 12 hexadecimal digits.");
        return normalizedId;
    }

    private static TicketOverview Overview(TicketSummary ticket) => new(ticket.Id, ticket.Title, ticket.Status,
        ticket.Priority.ToString(), ticket.Category, ticket.DueDate.Length == 0 ? null : ticket.DueDate, ticket.UpdatedAt);

    private static TextExcerpt Excerpt(string value)
    {
        const int limit = 1200;
        if (value.Length <= limit) return new(value, false);
        var end = char.IsHighSurrogate(value[limit - 1]) ? limit - 1 : limit;
        return new(value[..end], true);
    }
}

internal sealed record TicketOverview(string Id, string Title, string Status, string Priority, string Category,
    string? DueDate, DateTimeOffset UpdatedAt);
internal sealed record TicketPage(int Total, int Offset, int Limit, int? NextOffset, IReadOnlyList<TicketOverview> Tickets);
internal sealed record TicketResult(TicketOverview Ticket, TicketContent? Content);
internal sealed record TicketContent(TextExcerpt Description, TextExcerpt KnownFacts, TextExcerpt Blockers,
    TextExcerpt ExpectedOutcome, TextExcerpt Resolution, int TotalNotes, IReadOnlyList<NoteExcerpt> RecentNotes);
internal sealed record NoteExcerpt(DateTimeOffset CreatedAt, TextExcerpt Body);
internal sealed record TextExcerpt(string Text, bool Truncated);
