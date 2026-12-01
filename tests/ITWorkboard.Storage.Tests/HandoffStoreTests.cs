using ITWorkboard.Core;
using Xunit;

namespace ITWorkboard.Storage.Tests;

public sealed partial class TicketStoreTests
{
    [Fact]
    public void HandoffReadsCurrentActiveTicketsWithNotesWithoutWritingHistory()
    {
        var database = Open();
        var service = new TicketService(database, clock);
        var todo = service.Create("Printer");
        var fields = new TicketFields("Printer Café", TicketPriority.High, "Rué", "Operasional", "Perangkat",
            Description: "Cek antrean", KnownFacts: "Lampu menyala", Blockers: "Antrean penuh", ExpectedOutcome: "Cetak normal");
        service.Save(todo.Id, fields);
        var first = service.AddNote(todo.Id, "Uji pertama");
        clock.Advance();
        var second = service.AddNote(todo.Id, "Uji kedua");
        var progress = service.ChangeStatus(service.Create("UPS").Id, TicketStatuses.InProgress).Summary;
        var defer = service.ChangeStatus(service.Create("Switch").Id, TicketStatuses.Defer).Summary;
        service.ChangeStatus(service.Create("Selesai").Id, TicketStatuses.Done);
        service.MoveToTrash(service.Create("Sampah").Id);
        var history = EventKinds();
        var token = TestContext.Current.CancellationToken;

        var items = database.ListHandoffCandidates(token);
        Assert.Equal(new[] { todo.Id, progress.Id, defer.Id }.Order(), items.Select(row => row.Summary.Id).Order());
        var context = items[0];
        Assert.Equal(TicketStatuses.Todo, context.Summary.Status);
        Assert.Equal(TicketStatuses.InProgress, Assert.Single(items, row => row.Summary.Id == progress.Id).Summary.Status);
        Assert.Equal(TicketStatuses.Defer, Assert.Single(items, row => row.Summary.Id == defer.Id).Summary.Status);
        Assert.Equal(fields.Requester, context.Summary.Requester);
        Assert.Equal(fields.Department, context.Summary.Department);
        Assert.Equal(fields.Category, context.Summary.Category);
        Assert.Equal(fields.Description, context.Description);
        Assert.Equal(fields.KnownFacts, context.KnownFacts);
        Assert.Equal(fields.Blockers, context.Blockers);
        Assert.Equal(fields.ExpectedOutcome, context.ExpectedOutcome);
        Assert.Equal([first, second], context.Notes);
        Assert.All(items.Skip(1), row => Assert.Empty(row.Notes));
        Assert.Equal(history, EventKinds());

        service.ChangeStatus(todo.Id, TicketStatuses.Done);
        Assert.DoesNotContain(database.ListHandoffCandidates(token), row => row.Summary.Id == todo.Id);
        Assert.Throws<OperationCanceledException>(() => database.ListHandoffCandidates(new CancellationToken(canceled: true)));
    }
}
