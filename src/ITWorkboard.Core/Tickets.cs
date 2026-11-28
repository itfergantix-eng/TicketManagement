namespace ITWorkboard.Core;

public enum TicketPriority { Urgent, High, Normal, Low }

public sealed record TicketFields(
    string Title,
    TicketPriority Priority = TicketPriority.Normal,
    string Requester = "",
    string Department = "",
    string Category = "",
    string DueDate = "",
    string Description = "",
    string KnownFacts = "",
    string Blockers = "",
    string ExpectedOutcome = "",
    string HrdIssue = "",
    string HrdAction = "",
    string Resolution = "");

public sealed record TicketSummary(
    string Id, string Title, string Status, TicketPriority Priority, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt, DateTimeOffset? DeletedAt = null);

public sealed record ProgressNote(string Id, string Body, DateTimeOffset CreatedAt);

public sealed record TicketDetail(TicketSummary Summary, TicketFields Fields, IReadOnlyList<ProgressNote> Notes);

public interface ITicketStore
{
    IReadOnlyList<TicketSummary> ListTickets(bool trashed);
    TicketDetail? ReadTicket(string id);
    bool TryInsertTicket(TicketSummary summary);
    TicketSummary? UpdateTicket(string id, TicketFields fields, DateTimeOffset timestamp);
    bool AppendNote(string id, ProgressNote note);
    TicketSummary? SetTrashed(string id, bool trashed, DateTimeOffset timestamp);
}
