using System.Globalization;

namespace ITWorkboard.Core;

public sealed record TimelineDay(DateOnly Date, IReadOnlyList<TicketSummary> Tickets);

public sealed record TimelineWeek(IReadOnlyList<TimelineDay> Days, IReadOnlyList<TicketSummary> Unscheduled,
    IReadOnlyList<TicketSummary> OutsideWeek)
{
    public static DateOnly? DueDateOf(TicketSummary ticket) =>
        DateOnly.TryParseExact(ticket.DueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date : null;

    public static TimelineWeek Build(DateOnly day, IReadOnlyList<TicketSummary> tickets)
    {
        var start = InsightsCalendar.WeekStart(day);
        var length = Math.Min(7, DateOnly.MaxValue.DayNumber - start.DayNumber + 1);
        var buckets = Enumerable.Range(0, length).Select(_ => new List<TicketSummary>()).ToArray();
        var unscheduled = new List<TicketSummary>();
        var outsideWeek = new List<TicketSummary>();
        foreach (var ticket in tickets)
        {
            if (DueDateOf(ticket) is not { } dueDate)
            {
                unscheduled.Add(ticket);
                continue;
            }

            var offset = dueDate.DayNumber - start.DayNumber;
            if (offset >= 0 && offset < length) buckets[offset].Add(ticket);
            else outsideWeek.Add(ticket);
        }

        var days = buckets.Select((bucket, index) => new TimelineDay(start.AddDays(index), bucket)).ToArray();
        return new TimelineWeek(days, unscheduled, outsideWeek);
    }
}
