using ITWorkboard.Core;
using Xunit;

namespace ITWorkboard.Core.Tests;

public sealed class BoardQueryTests
{
    private static readonly DateOnly Today = new(2026, 11, 28);
    private static readonly DateTimeOffset Timestamp = new(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("  cafe\u0301  ")]
    [InlineData("CAFÉ")]
    [InlineData("it-03")]
    [InlineData("δοκιμή")]
    [InlineData("pengadaan")]
    public void MatchesBoardTextWithUnicodeAndCaseNormalization(string search)
    {
        var target = Card("IT-03", title: "Café", category: "Pengadaan", requester: "ΔΟΚΙΜΉ");
        var result = BoardQuery.Evaluate([target, Card("IT-99")], new BoardCriteria(Search: search), Today,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(target.Id, Assert.Single(result.Positions).Key);
    }

    [Fact]
    public void AllFacetsAndSearchIntersectWhileGlobalCountsIgnoreFilters()
    {
        var target = Card("IT-01", TicketStatuses.Defer, TicketPriority.High, "2026-11-27", "Jaringan", "Operasional");
        var source = new[]
        {
            target,
            target with { Id = "IT-02", Priority = TicketPriority.Low },
            target with { Id = "IT-03", Department = "HRD" },
            target with { Id = "IT-04", Category = "Perangkat" },
            target with { Id = "IT-05", Status = TicketStatuses.InProgress },
            target with { Id = "IT-06", DueDate = "2026-11-28" },
            target with { Id = "IT-07", DeletedAt = Timestamp, Category = "Arsip" },
            target with { Id = "IT-08", Status = TicketStatuses.Done }
        };
        var criteria = new BoardCriteria("ticket", "defer", "JARINGAN", "operasional", TicketPriority.High, true);
        var textHits = source.Select(ticket => ticket.Id).ToHashSet(StringComparer.Ordinal);
        var result = BoardQuery.Evaluate(source, criteria, Today, textHits, TestContext.Current.CancellationToken);

        Assert.Equal(target.Id, Assert.Single(result.Positions).Key);
        Assert.Equal((7, 6, 5, 5), (result.Total, result.Active, result.Overdue, result.Deferred));
        Assert.Equal(new[] { "Jaringan", "Perangkat" }, result.Categories);
        Assert.Equal(new[] { "HRD", "Operasional" }, result.Departments);
    }

    [Theory]
    [InlineData(BoardScope.All, "IT-01,IT-02,IT-03,IT-04,IT-05")]
    [InlineData(BoardScope.Active, "IT-01,IT-02,IT-03,IT-04")]
    [InlineData(BoardScope.Overdue, "IT-01")]
    [InlineData(BoardScope.Deferred, "IT-02")]
    public void QuickScopesUseTheLocalDateAndNeverTreatDoneAsOverdue(BoardScope scope, string expected)
    {
        var tickets = new[]
        {
            Card("IT-01", dueDate: "2026-11-27"),
            Card("IT-02", TicketStatuses.Defer, dueDate: "2026-11-28"),
            Card("IT-03", dueDate: "2026-11-29"),
            Card("IT-04"),
            Card("IT-05", TicketStatuses.Done, dueDate: "2026-11-27")
        };

        var result = BoardQuery.Evaluate(tickets, new BoardCriteria(Scope: scope), Today,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(expected.Split(','), result.Positions.OrderBy(pair => pair.Value).Select(pair => pair.Key));
        Assert.Equal(1, result.Overdue);
    }

    [Theory]
    [InlineData(BoardSort.Recent, "IT-04,IT-02,IT-01,IT-03")]
    [InlineData(BoardSort.Priority, "IT-04,IT-01,IT-03,IT-02")]
    [InlineData(BoardSort.DueDate, "IT-01,IT-03,IT-02,IT-04")]
    public void SortOrderIsStableAcrossDatesPrioritiesAndTies(BoardSort sort, string expected)
    {
        var tickets = new[]
        {
            Card("IT-03", priority: TicketPriority.High, dueDate: "2026-11-27"),
            Card("IT-04", priority: TicketPriority.Urgent, updatedAt: Timestamp.AddHours(2)),
            Card("IT-02", priority: TicketPriority.Low, dueDate: "2026-11-29", updatedAt: Timestamp.AddHours(1)),
            Card("IT-01", priority: TicketPriority.High, dueDate: "2026-11-27")
        };

        var result = BoardQuery.Evaluate(tickets, new BoardCriteria(Sort: sort), Today,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(expected.Split(','), result.Positions.OrderBy(pair => pair.Value).Select(pair => pair.Key));
    }

    [Fact]
    public void InsightIdsRestrictRowsCountsAndFacetsBeforeApplyingBoardFilters()
    {
        var overdue = Card("IT-01", dueDate: "2026-11-27", category: "Jaringan");
        var done = Card("IT-02", TicketStatuses.Done, category: "Perangkat");
        var deleted = Card("IT-03", category: "Arsip") with { DeletedAt = Timestamp };
        var unrelated = Card("IT-04", category: "Akun");
        var criteria = new BoardCriteria(OnlyOverdue: true,
            TicketIds: new HashSet<string>([overdue.Id, done.Id, deleted.Id, "IT-MISSING"], StringComparer.Ordinal));

        var token = TestContext.Current.CancellationToken;
        var result = BoardQuery.Evaluate([unrelated, deleted, done, overdue], criteria, Today, cancellationToken: token);
        Assert.True(criteria.IsFiltered);
        Assert.False(BoardQuery.Matches(unrelated, criteria with { OnlyOverdue = false }, Today));
        Assert.Equal((2, 1, 1), (result.Total, result.Active, result.Overdue));
        Assert.Equal(new[] { "Jaringan", "Perangkat" }, result.Categories);
        Assert.Equal(overdue.Id, Assert.Single(result.Tickets).Id);
        Assert.Equal(overdue.Id, Assert.Single(result.Positions).Key);
        Assert.Empty(BoardQuery.Evaluate([overdue], criteria with { TicketIds = new HashSet<string>() }, Today,
            cancellationToken: token).Tickets);
    }

    [Fact]
    public void FacetsCollapseCaseAndCanonicalVariantsAndOmitBlanks()
    {
        var result = BoardQuery.Evaluate(
            [Card("IT-01", category: "Café"), Card("IT-02", category: "cafe\u0301"), Card("IT-03", category: " ")],
            new BoardCriteria(), Today, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("Café", Assert.Single(result.Categories));
        Assert.Empty(result.Departments);
    }

    private static TicketSummary Card(string id, string status = TicketStatuses.Todo, TicketPriority priority = TicketPriority.Normal,
        string dueDate = "", string category = "", string department = "", string title = "Printer", string requester = "",
        DateTimeOffset? updatedAt = null) =>
        new(id, title, status, priority, Timestamp, updatedAt ?? Timestamp, Requester: requester, Department: department,
            Category: category, DueDate: dueDate);
}
