using ITWorkboard.Core;
using Xunit;

namespace ITWorkboard.Core.Tests;

public sealed class TimelineWeekTests
{
    [Fact]
    public void GroupsFilteredTicketsIntoMondayThroughSundayAndKeepsTheOtherTicketsReachable()
    {
        var now = new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);
        TicketSummary Ticket(string id, string dueDate) =>
            new(id, id, TicketStatuses.Todo, TicketPriority.Normal, now, now, DueDate: dueDate);

        var monday = Ticket("IT-1", "2026-11-30");
        var secondMonday = Ticket("IT-2", "2026-11-30");
        var sunday = Ticket("IT-3", "2026-12-06");
        var nextMonday = Ticket("IT-4", "2026-12-07");
        var previousSunday = Ticket("IT-5", "2026-11-29");
        var undated = Ticket("IT-6", "");
        var malformed = Ticket("IT-7", "not a date");

        var result = TimelineWeek.Build(new DateOnly(2026, 12, 2),
            [secondMonday, nextMonday, sunday, undated, previousSunday, monday, malformed]);

        Assert.Equal(7, result.Days.Count);
        Assert.Equal(new DateOnly(2026, 11, 30), result.Days[0].Date);
        Assert.Equal(new[] { secondMonday, monday }, result.Days[0].Tickets);
        Assert.Equal(sunday, Assert.Single(result.Days[^1].Tickets));
        Assert.Equal(new[] { nextMonday, previousSunday }, result.OutsideWeek);
        Assert.Equal(new[] { undated, malformed }, result.Unscheduled);
    }

    [Fact]
    public void LastSupportedWeekIsTruncatedAtTheMaximumCalendarDate()
    {
        Assert.Equal(DateOnly.MaxValue, TimelineWeek.Build(DateOnly.MaxValue, []).Days[^1].Date);
    }
}
