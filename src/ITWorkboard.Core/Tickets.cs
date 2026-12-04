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
    IReadOnlyList<TicketEvent> History)
{
    public IReadOnlyList<TicketAttachment> Attachments { get; init; } = [];
}

public sealed record NewTicketAttachment(string FileName, byte[] Content);
public sealed record TicketAttachment(string Id, string FileName, string Extension, long SizeInBytes);
public sealed record TicketAttachmentUpdate(TicketSummary Summary, IReadOnlyList<TicketAttachment> Attachments);

public static class TicketAttachmentLimits
{
    public const int FileCount = 5;
    public const int FileBytes = 10 * 1024 * 1024;
    public const int TotalBytes = 25 * 1024 * 1024;

    public static bool SupportsExtension(string extension) =>
        extension is ".png" or ".jpg" or ".jpeg" or ".webp" or ".bmp" or ".gif" or ".pdf" or ".log" or ".txt";
}

public interface ITicketStore
{
    IReadOnlyList<TicketSummary> ListTickets(bool trashed);
    TicketDetail? ReadTicket(string id, bool includeAttachments = false);
    bool TryInsertTicket(TicketSummary summary, string description, string knownFacts, IReadOnlyList<NewTicketAttachment> attachments);
    byte[]? ReadAttachment(string ticketId, string attachmentId);
    TicketAttachmentUpdate? AddAttachments(string ticketId, IReadOnlyList<NewTicketAttachment> attachments, DateTimeOffset timestamp);
    TicketSummary? UpdateTicket(string id, TicketFields fields, DateTimeOffset timestamp);
    TicketSummary? UpdateDueDate(string id, DateOnly? dueDate, DateTimeOffset timestamp);
    bool AppendNote(string id, ProgressNote note);
    TicketSummary? SetTrashed(string id, bool trashed, DateTimeOffset timestamp);
    TicketTransition? ChangeStatus(string id, string targetStatus, TicketFields? draft, DateTimeOffset timestamp);
    IReadOnlySet<string> FindBoardTextMatches(string normalizedTerm, CancellationToken cancellationToken);
}
