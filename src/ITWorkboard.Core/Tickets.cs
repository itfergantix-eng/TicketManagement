namespace ITWorkboard.Core;

public enum TicketPriority { Urgent, High, Normal, Low }

public static class TicketStatuses
{
    public const string Todo = "TODO";
    public const string InProgress = "IN PROGRESS";
    public const string Defer = "DEFER";
    public const string Done = "DONE";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[] { Todo, InProgress, Defer, Done });
}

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
    DateTimeOffset UpdatedAt, DateTimeOffset? DeletedAt = null, string Requester = "", string Department = "",
    string Category = "", string DueDate = "");

public sealed record ProgressNote(string Id, string Body, DateTimeOffset CreatedAt);

public sealed record TicketEvent(long Id, string Kind, string? FromStatus, string ToStatus, DateTimeOffset OccurredAt);

public sealed record TicketTransition(TicketSummary Summary, TicketEvent? Event);

public sealed record TicketDetail(TicketSummary Summary, TicketFields Fields, IReadOnlyList<ProgressNote> Notes,
    IReadOnlyList<TicketEvent> History);

public interface ITicketStore
{
    IReadOnlyList<TicketSummary> ListTickets(bool trashed);
    TicketDetail? ReadTicket(string id);
    bool TryInsertTicket(TicketSummary summary);
    TicketSummary? UpdateTicket(string id, TicketFields fields, DateTimeOffset timestamp);
    bool AppendNote(string id, ProgressNote note);
    TicketSummary? SetTrashed(string id, bool trashed, DateTimeOffset timestamp);
    TicketTransition? ChangeStatus(string id, string targetStatus, TicketFields? draft, DateTimeOffset timestamp);
    IReadOnlySet<string> FindBoardTextMatches(string normalizedTerm, CancellationToken cancellationToken);
}
