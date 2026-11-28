using ITWorkboard.Core;
using Xunit;

namespace ITWorkboard.Storage.Tests;

public sealed partial class TicketStoreTests
{
    [Fact]
    public void SearchesDescriptionsAndNotesWithoutIncludingArchivedRecordsOrAddingEvents()
    {
        var store = Open();
        var tickets = new TicketService(store, clock);
        var description = tickets.Create("Printer");
        tickets.Save(description.Id, new TicketFields("Printer", Description: "Pemeriksaan cafe\u0301"));
        var note = tickets.Create("Jaringan");
        tickets.AddNote(note.Id, "Titik CAFÉ");
        var archived = tickets.Create("Disimpan");
        tickets.AddNote(archived.Id, "CAfÉ");
        tickets.MoveToTrash(archived.Id);
        var previousEvents = EventKinds();

        var ids = store.FindBoardTextMatches(BoardQuery.SearchTerm("café"), CancellationToken.None);
        var result = tickets.QueryBoard(tickets.List(false), new BoardCriteria(Search: "  CAFÉ "), CancellationToken.None);

        Assert.Equal(2, ids.Count);
        Assert.Contains(description.Id, ids);
        Assert.Contains(note.Id, ids);
        Assert.DoesNotContain(archived.Id, ids);
        Assert.Equal(2, result.Positions.Count);
        Assert.Equal(previousEvents, EventKinds());
        Assert.All(tickets.List(false), ticket => Assert.Equal(TicketStatuses.Todo, ticket.Status));
    }

    [Fact]
    public void ServiceUsesTheLocalCalendarDayWhenUtcIsOnThePreviousDate()
    {
        var tickets = new TicketService(Open(), new BangkokClock());
        var ticket = tickets.Create("Printer");
        tickets.Save(ticket.Id, new TicketFields(ticket.Title, DueDate: "2026-11-28"));

        var result = tickets.QueryBoard(tickets.List(false), new BoardCriteria(Scope: BoardScope.Overdue), CancellationToken.None);

        Assert.Equal(ticket.Id, Assert.Single(result.Positions).Key);
    }

    [Fact]
    public void CanceledTextSearchDoesNotOpenTheDatabase()
    {
        var store = Open();
        using var request = new CancellationTokenSource();
        request.Cancel();

        Assert.Throws<OperationCanceledException>(() => store.FindBoardTextMatches("Printer", request.Token));
    }

    private sealed class BangkokClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("UTC+07", TimeSpan.FromHours(7), "UTC+07", "UTC+07");
        public override DateTimeOffset GetUtcNow() => new(2026, 11, 28, 18, 0, 0, TimeSpan.Zero);
    }
}
