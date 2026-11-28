using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ITWorkboard.Storage.Tests;

public sealed partial class TicketStoreTests
{
    public static IEnumerable<object[]> StatusPairs =>
        from source in TicketStatuses.All
        from target in TicketStatuses.All
        select new object[] { source, target };

    [Theory]
    [MemberData(nameof(StatusPairs))]
    public void EachStatusPairPreservesTheTransitionContract(string source, string target)
    {
        var tickets = new TicketService(Open(), clock);
        var original = tickets.Create("Printer");
        if (source != TicketStatuses.Todo)
        {
            tickets.ChangeStatus(original.Id, source);
        }
        var before = tickets.Open(original.Id);
        var snapshots = ReadSnapshots().Count;
        clock.Advance();

        var outcome = tickets.ChangeStatus(original.Id, target);

        Assert.Equal(target, tickets.Open(original.Id).Summary.Status);
        if (source == target)
        {
            Assert.Null(outcome.Event);
            Assert.Equal(before.Summary, outcome.Summary);
            Assert.Equal(before.History, tickets.Open(original.Id).History);
            Assert.Equal(snapshots, ReadSnapshots().Count);
            return;
        }

        var change = Assert.IsType<TicketEvent>(outcome.Event);
        Assert.Equal(clock.GetUtcNow(), change.OccurredAt);
        Assert.Equal("STATUS", change.Kind);
        Assert.Equal(source, change.FromStatus);
        Assert.Equal(target, change.ToStatus);
        Assert.Equal(change, tickets.Open(original.Id).History[0]);
        Assert.Equal(snapshots + (target == TicketStatuses.Done ? 1 : 0), ReadSnapshots().Count);
    }

    [Fact]
    public void ReopenKeepsEveryCompletionAndNeverAmendsTheOldSnapshot()
    {
        var tickets = new TicketService(Open(), clock);
        var ticket = tickets.Create("Printer");
        var firstFields = new TicketFields("Printer A", TicketPriority.High, "Peminta A", "Operasional",
            "Perangkat", HrdIssue: "Macet", HrdAction: "Bersihkan", Resolution: "Normal");
        var first = tickets.ChangeStatus(ticket.Id, TicketStatuses.Done, firstFields).Event!;
        clock.Advance();
        tickets.Save(ticket.Id, firstFields with { Title = "Judul setelah DONE", Resolution = "Diedit" });
        tickets.ChangeStatus(ticket.Id, TicketStatuses.Todo);
        clock.Advance();
        var second = tickets.ChangeStatus(ticket.Id, TicketStatuses.Done,
            firstFields with { Title = "Printer B", Requester = "Peminta B", Resolution = "Diganti" }).Event!;
        tickets.ChangeStatus(ticket.Id, TicketStatuses.Defer);
        var reopened = new TicketService(Open(), clock).Open(ticket.Id);

        Assert.Equal(TicketStatuses.Defer, reopened.Summary.Status);
        Assert.Equal(new[] { second.Id, first.Id }, reopened.History
            .Where(entry => entry.ToStatus == TicketStatuses.Done).Select(entry => entry.Id));
        Assert.Collection(ReadSnapshots(),
            snapshot => Assert.Equal(new Snapshot(first.Id, "Printer A", "Peminta A", "Operasional",
                "Perangkat", "High", "Macet", "Bersihkan", "Normal"), snapshot),
            snapshot => Assert.Equal(new Snapshot(second.Id, "Printer B", "Peminta B", "Operasional",
                "Perangkat", "High", "Macet", "Bersihkan", "Diganti"), snapshot));
    }

    [Theory]
    [InlineData("TicketEvents")]
    [InlineData("CompletionSnapshots")]
    public void FaultRollsBackFieldsStatusAndHistoryTogether(string faultTable)
    {
        var tickets = new TicketService(Open(), clock);
        var ticket = tickets.Create("Printer");
        Execute($"CREATE TRIGGER Fault BEFORE INSERT ON {faultTable} BEGIN SELECT RAISE(ABORT,'test fault'); END;");
        clock.Advance();

        Assert.Throws<SqliteException>(() => tickets.ChangeStatus(ticket.Id, TicketStatuses.Done,
            new TicketFields("Judul baru", HrdIssue: "Masalah baru")));

        var after = tickets.Open(ticket.Id);
        Assert.Equal(ticket, after.Summary);
        Assert.Equal(new TicketFields("Printer"), after.Fields);
        Assert.Equal("CREATE", Assert.Single(after.History).Kind);
        Assert.Empty(ReadSnapshots());
    }

    [Fact]
    public void MissingArchivedAndInvalidTransitionsDoNotMutateData()
    {
        var tickets = new TicketService(Open(), clock);
        var ticket = tickets.Create("Printer");
        Assert.Equal(nameof(TicketSummary.Status),
            Assert.Throws<TicketInputException>(() => tickets.ChangeStatus(ticket.Id, "done")).Field);
        Assert.Throws<TicketInputException>(() => tickets.ChangeStatus(ticket.Id, TicketStatuses.Done, new TicketFields("")));
        Assert.Throws<InvalidOperationException>(() => tickets.ChangeStatus("IT-000000000000", TicketStatuses.Done));
        tickets.MoveToTrash(ticket.Id);
        Assert.Throws<InvalidOperationException>(() => tickets.ChangeStatus(ticket.Id, TicketStatuses.Done));
        Assert.Equal("CREATE,TRASH", EventKinds());
        Assert.Empty(ReadSnapshots());
    }

    private sealed record Snapshot(long Id, string Title, string Requester, string Department, string Category,
        string Priority, string Issue, string Action, string Resolution);

    private IReadOnlyList<Snapshot> ReadSnapshots()
    {
        using var connection = WorkboardDatabase.Open(Paths.Database, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT event_id, title, requester, department, category, priority, hrd_issue, hrd_action, resolution
            FROM CompletionSnapshots ORDER BY event_id;
            """;
        using var reader = command.ExecuteReader();
        var rows = new List<Snapshot>();
        while (reader.Read())
        {
            rows.Add(new Snapshot(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.GetString(8)));
        }
        return rows;
    }
}
