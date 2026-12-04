using System.Text;
using ITWorkboard.Core;
using ITWorkboard.Storage;
using Xunit;

namespace ITWorkboard.Storage.Tests;

public sealed partial class TicketStoreTests
{
    [Fact]
    public void SelectsLatestDoneWithinEachPeriodBeforeApplyingSnapshotFacets()
    {
        var store = Open();
        var clock = new ReportClock(new DateTimeOffset(2026, 11, 23, 3, 0, 0, TimeSpan.Zero));
        var tickets = new TicketService(store, clock);
        var ticket = tickets.Create("Printer");
        tickets.ChangeStatus(ticket.Id, TicketStatuses.Done, new TicketFields("Selesai pertama", Category: "Kategori lama"));
        clock.Now = clock.Now.AddDays(1);
        tickets.ChangeStatus(ticket.Id, TicketStatuses.InProgress);
        var second = tickets.ChangeStatus(ticket.Id, TicketStatuses.Done,
            new TicketFields("Selesai kedua", TicketPriority.Urgent, "Rué", "Operasional",
                "Café", Description: "Catatan internal", HrdIssue: "Masalah kedua")).Event!;
        tickets.ChangeStatus(ticket.Id, TicketStatuses.Todo);
        tickets.Save(ticket.Id, new TicketFields("judul sekarang", Category: "Kategori sekarang"));

        var week = ReportPeriod.Resolve(ReportPreset.ThisWeek, new DateOnly(2026, 11, 26), clock.LocalTimeZone);
        var candidate = Assert.Single(store.ListReportCandidates(week, TestContext.Current.CancellationToken));
        Assert.Equal(second.Id, candidate.EventId);
        Assert.True(candidate.Reopened);
        Assert.Equal("Selesai kedua", candidate.Title);
        Assert.Equal("Masalah kedua", candidate.Issue);
        Assert.True(new ReportFilter("cafe\u0301", "operasional", TicketPriority.Urgent).Matches(candidate));
        Assert.False(new ReportFilter("Kategori lama").Matches(candidate));
        Assert.False(new ReportFilter("Kategori sekarang").Matches(candidate));

        clock.Now = new DateTimeOffset(2026, 12, 2, 15, 0, 0, TimeSpan.Zero);
        var third = tickets.ChangeStatus(ticket.Id, TicketStatuses.Done).Event!;
        var december = ReportPeriod.Resolve(ReportPreset.ThisMonth, new DateOnly(2026, 12, 2), clock.LocalTimeZone);
        Assert.Equal(third.Id, Assert.Single(store.ListReportCandidates(december, TestContext.Current.CancellationToken)).EventId);
        Assert.Equal(second.Id, Assert.Single(store.ListReportCandidates(week, TestContext.Current.CancellationToken)).EventId);
        tickets.MoveToTrash(ticket.Id);
        Assert.Empty(store.ListReportCandidates(week, TestContext.Current.CancellationToken));
        tickets.Restore(ticket.Id);
        Assert.Equal(second.Id, Assert.Single(store.ListReportCandidates(week, TestContext.Current.CancellationToken)).EventId);
    }

    [Fact]
    public void FiltersLocalMidnightBoundariesAndUsesEventIdToBreakTies()
    {
        var store = Open();
        var day = new DateOnly(2026, 11, 29);
        var clock = new ReportClock(new DateTimeOffset(2026, 11, 28, 17, 0, 0, TimeSpan.Zero));
        var tickets = new TicketService(store, clock);
        var exactStart = tickets.Create("Batas awal");
        tickets.ChangeStatus(exactStart.Id, TicketStatuses.Done);
        tickets.ChangeStatus(exactStart.Id, TicketStatuses.Defer);
        var latest = tickets.ChangeStatus(exactStart.Id, TicketStatuses.Done, new TicketFields("Seri ID terbaru")).Event!;
        var last = tickets.Create("Batas akhir");
        clock.Now = new DateTimeOffset(2026, 11, 29, 17, 0, 0, TimeSpan.Zero).AddMilliseconds(-1);
        tickets.ChangeStatus(last.Id, TicketStatuses.Done);
        var nextDay = tickets.Create("Hari sesudah akhir");
        clock.Now = clock.Now.AddMilliseconds(1);
        tickets.ChangeStatus(nextDay.Id, TicketStatuses.Done);

        var period = ReportPeriod.Resolve(ReportPreset.Custom, day, clock.LocalTimeZone, day, day);
        Assert.Collection(store.ListReportCandidates(period, TestContext.Current.CancellationToken),
            row => Assert.Equal(last.Id, row.TicketId),
            row => Assert.Equal(latest.Id, row.EventId));
    }

    [Fact]
    public void InsightsKeepsWeeklyCompletionMembershipAndUsesCurrentTicketsForDrillDown()
    {
        var store = Open();
        var clock = new ReportClock(new DateTimeOffset(2026, 11, 29, 15, 0, 0, TimeSpan.Zero));
        var tickets = new TicketService(store, clock);
        var repeated = tickets.Create("Printer");
        var dueToday = tickets.Create("Switch");
        tickets.Save(dueToday.Id, new TicketFields("Switch", DueDate: "2026-12-03"));
        var removed = tickets.Create("Monitor");
        tickets.ChangeStatus(removed.Id, TicketStatuses.Done);
        tickets.MoveToTrash(removed.Id);
        tickets.ChangeStatus(repeated.Id, TicketStatuses.Done);
        tickets.ChangeStatus(repeated.Id, TicketStatuses.Todo);
        var sunday = tickets.ChangeStatus(repeated.Id, TicketStatuses.Done).Event!;

        clock.Now = new DateTimeOffset(2026, 11, 29, 17, 0, 0, TimeSpan.Zero);
        tickets.ChangeStatus(repeated.Id, TicketStatuses.Todo);
        var monday = tickets.ChangeStatus(repeated.Id, TicketStatuses.Done).Event!;
        var finished = tickets.Create("Router");
        tickets.ChangeStatus(finished.Id, TicketStatuses.Done, new TicketFields("Router", DueDate: "2026-12-01"));
        tickets.ChangeStatus(repeated.Id, TicketStatuses.Defer);
        tickets.Save(repeated.Id, new TicketFields("Printer lantai dua", DueDate: "2026-12-02"));

        var today = new DateOnly(2026, 12, 3);
        var period = InsightsCalendar.Range(today, clock.LocalTimeZone);
        var token = TestContext.Current.CancellationToken;
        var completions = store.ListWeeklyCompletionCandidates(period, token);
        Assert.Equal(new[] { monday.Id, sunday.Id }, completions.Where(item => item.TicketId == repeated.Id).Select(item => item.EventId));
        Assert.Equal(monday.Id, Assert.Single(store.ListReportCandidates(period, token), item => item.TicketId == repeated.Id).EventId);

        var insights = InsightsSnapshot.Build(period, tickets.List(false), completions);
        Assert.Equal(8, insights.Weeks.Count);
        Assert.Equal(today, insights.Weeks[^1].End);
        Assert.Equal(new[] { repeated.Id, dueToday.Id }.Order(), insights.Weeks[^2].Opened.Select(item => item.Id).Order());
        Assert.Equal(repeated.Id, Assert.Single(insights.Weeks[^2].Completed).Id);
        Assert.Equal(2, insights.Weeks[^1].Completed.Count);
        Assert.Equal(new[] { repeated.Id, dueToday.Id }.Order(), insights.Backlog[1].Select(item => item.Id).Order());
        var overdue = Assert.Single(insights.Overdue);
        Assert.Equal(repeated.Id, overdue.Id);
        Assert.Equal("Printer lantai dua", overdue.Title);
        Assert.Equal(TicketStatuses.Defer, overdue.Status);
    }

    [Fact]
    public void AtomicExportPreservesPreviewBytesAndUsesBomOnlyForCsv()
    {
        const string preview = "Café\r\nBersihkan antrean\r\n";
        var csv = Path.Combine(temp.FullName, "laporan.csv");
        var markdown = Path.Combine(temp.FullName, "laporan.md");
        File.WriteAllText(csv, "Versi lama");
        AtomicExport.WriteText(csv, preview, true);
        AtomicExport.WriteText(markdown, preview, false);

        var bytes = File.ReadAllBytes(csv);
        Assert.Equal(new UTF8Encoding(true).GetPreamble(), bytes[..3]);
        Assert.Equal(preview, Encoding.UTF8.GetString(bytes[3..]));
        Assert.Equal(Encoding.UTF8.GetBytes(preview), File.ReadAllBytes(markdown));
        Assert.Empty(Directory.EnumerateFiles(temp.FullName, "*.tmp"));
    }

    [Fact]
    public void FailedAtomicReplacementPreservesOriginalAndRemovesTemporaryFile()
    {
        var destination = Path.Combine(temp.FullName, "laporan.csv");
        File.WriteAllText(destination, "Versi lama");
        using (File.Open(destination, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var error = Record.Exception(() => AtomicExport.WriteText(destination, "Versi baru", true));
            Assert.True(error is IOException or UnauthorizedAccessException);
        }

        Assert.Equal("Versi lama", File.ReadAllText(destination));
        Assert.Empty(Directory.EnumerateFiles(temp.FullName, "*.tmp"));
    }

    private sealed class ReportClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("UTC+7", TimeSpan.FromHours(7), "UTC+7", "UTC+7");
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
