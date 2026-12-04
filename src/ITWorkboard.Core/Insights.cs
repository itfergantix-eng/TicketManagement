namespace ITWorkboard.Core;

public static class InsightsCalendar
{
    public const int WeekCount = 8;

    public static DateOnly WeekStart(DateOnly day) =>
        day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    public static ReportPeriod Range(DateOnly today, TimeZoneInfo zone) =>
        new(WeekStart(today).AddDays(-7 * (WeekCount - 1)), today, ReportPreset.Custom, zone);
}

public sealed record InsightWeek(DateOnly Start, DateOnly End, IReadOnlyList<TicketSummary> Opened,
    IReadOnlyList<TicketSummary> Completed);

public sealed record InsightsSnapshot(IReadOnlyList<InsightWeek> Weeks,
    IReadOnlyList<IReadOnlyList<TicketSummary>> Backlog, IReadOnlyList<TicketSummary> Overdue)
{
    public static InsightsSnapshot Build(ReportPeriod period, IReadOnlyList<TicketSummary> tickets,
        IReadOnlyList<CompletionCandidate> completions)
    {
        var current = tickets.Where(ticket => ticket.DeletedAt is null).ToDictionary(ticket => ticket.Id);
        var opened = current.Values
            .Where(ticket => period.LocalDate(ticket.CreatedAt) <= period.End)
            .OrderByDescending(ticket => ticket.CreatedAt).ThenBy(ticket => ticket.Id, StringComparer.Ordinal)
            .ToLookup(ticket => InsightsCalendar.WeekStart(period.LocalDate(ticket.CreatedAt)));
        var completed = completions
            .Where(item => current.ContainsKey(item.TicketId) && item.CompletionDate(period) <= period.End)
            .ToLookup(item => InsightsCalendar.WeekStart(item.CompletionDate(period)));

        var weeks = Enumerable.Range(0, InsightsCalendar.WeekCount).Select(index =>
        {
            var start = period.Start.AddDays(index * 7);
            var sunday = start.AddDays(6);
            return new InsightWeek(start, sunday < period.End ? sunday : period.End, opened[start].ToArray(),
                completed[start].DistinctBy(item => item.TicketId).Select(item => current[item.TicketId]).ToArray());
        }).ToArray();

        var active = current.Values.Where(ticket => ticket.Status != TicketStatuses.Done).ToArray();
        var byAge = active.OrderBy(ticket => ticket.CreatedAt).ThenBy(ticket => ticket.Id, StringComparer.Ordinal)
            .ToLookup(ticket => (period.End.DayNumber - period.LocalDate(ticket.CreatedAt).DayNumber) switch
            {
                <= 2 => 0,
                <= 7 => 1,
                <= 14 => 2,
                _ => 3
            });
        var backlog = Enumerable.Range(0, 4).Select(index => (IReadOnlyList<TicketSummary>)byAge[index].ToArray()).ToArray();
        var overdue = active.Where(ticket => BoardQuery.IsOverdue(ticket, period.End))
            .OrderBy(ticket => ticket.DueDate, StringComparer.Ordinal).ThenBy(ticket => ticket.Priority)
            .ThenBy(ticket => ticket.Id, StringComparer.Ordinal).ToArray();
        return new InsightsSnapshot(weeks, backlog, overdue);
    }
}
