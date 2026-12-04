using System.Globalization;
using System.Text;

namespace ITWorkboard.Core;

public enum BoardScope { All, Active, Overdue, Deferred }

public enum BoardSort { Recent, Priority, DueDate }

public sealed record BoardCriteria(
    string Search = "", string Status = "", string Category = "", string Department = "",
    TicketPriority? Priority = null, bool OnlyOverdue = false, BoardScope Scope = BoardScope.All,
    BoardSort Sort = BoardSort.Recent, IReadOnlySet<string>? TicketIds = null)
{
    public bool IsFiltered => Search.Length > 0 || Status.Length > 0 || Category.Length > 0
        || Department.Length > 0 || Priority.HasValue || OnlyOverdue || Scope != BoardScope.All || TicketIds is not null;
}

public sealed record BoardResult(
    IReadOnlyDictionary<string, int> Positions, int Total, int Active, int Overdue, int Deferred,
    IReadOnlyList<string> Categories, IReadOnlyList<string> Departments, IReadOnlyList<TicketSummary> Tickets);

public static class BoardQuery
{
    public static BoardResult Evaluate(IEnumerable<TicketSummary> source, BoardCriteria criteria, DateOnly today,
        IReadOnlySet<string>? extraMatches = null, CancellationToken cancellationToken = default)
    {
        var visible = new List<TicketSummary>();
        var categories = new Dictionary<string, string>(StringComparer.Ordinal);
        var departments = new Dictionary<string, string>(StringComparer.Ordinal);
        var total = 0;
        var active = 0;
        var overdue = 0;
        var deferred = 0;
        foreach (var ticket in source)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ticket.DeletedAt.HasValue || criteria.TicketIds?.Contains(ticket.Id) == false)
            {
                continue;
            }

            total++;
            if (ticket.Status != TicketStatuses.Done) active++;
            if (IsOverdue(ticket, today)) overdue++;
            if (ticket.Status == TicketStatuses.Defer) deferred++;
            AddFacet(categories, ticket.Category);
            AddFacet(departments, ticket.Department);
            if (Matches(ticket, criteria, today, extraMatches))
            {
                visible.Add(ticket);
            }
        }

        visible.Sort((first, second) => Compare(first, second, criteria.Sort));
        var positions = new Dictionary<string, int>(visible.Count, StringComparer.Ordinal);
        for (var index = 0; index < visible.Count; index++)
        {
            positions.Add(visible[index].Id, index);
        }

        return new BoardResult(positions, total, active, overdue, deferred, Sorted(categories), Sorted(departments), visible);
    }

    public static bool Matches(TicketSummary ticket, BoardCriteria criteria, DateOnly today,
        IReadOnlySet<string>? extraMatches = null)
    {
        if (ticket.DeletedAt.HasValue || criteria.TicketIds?.Contains(ticket.Id) == false
            || (criteria.Priority.HasValue && ticket.Priority != criteria.Priority)
            || !MatchesFacet(ticket.Status, criteria.Status) || !MatchesFacet(ticket.Category, criteria.Category)
            || !MatchesFacet(ticket.Department, criteria.Department))
        {
            return false;
        }

        var inScope = criteria.Scope switch
        {
            BoardScope.Active => ticket.Status != TicketStatuses.Done,
            BoardScope.Overdue => IsOverdue(ticket, today),
            BoardScope.Deferred => ticket.Status == TicketStatuses.Defer,
            _ => true
        };
        if (!inScope || (criteria.OnlyOverdue && !IsOverdue(ticket, today)))
        {
            return false;
        }

        var term = SearchTerm(criteria.Search);
        return term.Length == 0 || extraMatches?.Contains(ticket.Id) == true
            || ContainsText(ticket.Id, term) || ContainsText(ticket.Title, term)
            || ContainsText(ticket.Requester, term) || ContainsText(ticket.Category, term);
    }

    public static string SearchTerm(string value) => value.Trim().Normalize(NormalizationForm.FormC);

    public static bool ContainsText(string value, string normalizedTerm) =>
        value.Normalize(NormalizationForm.FormC).Contains(normalizedTerm, StringComparison.OrdinalIgnoreCase);

    public static string FacetKey(string value) => SearchTerm(value).ToUpperInvariant();

    public static int Compare(TicketSummary first, TicketSummary second, BoardSort sort)
    {
        var result = sort switch
        {
            BoardSort.Priority => first.Priority.CompareTo(second.Priority),
            BoardSort.DueDate => CompareDates(first.DueDate, second.DueDate),
            _ => 0
        };
        if (result != 0) return result;

        var recency = second.UpdatedAt.CompareTo(first.UpdatedAt);
        return recency != 0 ? recency : string.CompareOrdinal(first.Id, second.Id);
    }

    private static bool MatchesFacet(string value, string filter) => filter.Length == 0
        || string.Equals(SearchTerm(value), SearchTerm(filter), StringComparison.OrdinalIgnoreCase);

    internal static bool IsOverdue(TicketSummary ticket, DateOnly today) => ticket.Status != TicketStatuses.Done
        && DateOnly.TryParseExact(ticket.DueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var dueDate) && dueDate < today;

    private static int CompareDates(string first, string second)
    {
        if (first.Length == 0) return second.Length == 0 ? 0 : 1;
        return second.Length == 0 ? -1 : string.CompareOrdinal(first, second);
    }

    private static void AddFacet(Dictionary<string, string> facets, string value)
    {
        var label = SearchTerm(value);
        if (label.Length == 0) return;

        var key = FacetKey(label);
        if (!facets.TryGetValue(key, out var existing) || string.CompareOrdinal(label, existing) < 0)
        {
            facets[key] = label;
        }
    }

    private static string[] Sorted(Dictionary<string, string> facets) =>
        facets.Values.Order(StringComparer.OrdinalIgnoreCase).ToArray();
}
