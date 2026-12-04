using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed record InsightSegment(string Key, string Label, string Heading, IReadOnlyList<TicketSummary> Tickets,
    double BarSize = 0)
{
    public int Count => Tickets.Count;
    public string AccessibleName => $"{Heading}, {Count} tiket";
    public string AutomationId => $"Insight-{Key}";
}

internal sealed record InsightWeekBars(string Label, InsightSegment Opened, InsightSegment Completed);

internal sealed partial class InsightsViewModel(TimeProvider clock, Func<TicketSummary[]> getTickets,
    Func<ReportPeriod, CancellationToken, IReadOnlyList<CompletionCandidate>> getCompletions) : ObservableObject, IDisposable
{
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");
    private static readonly string[] AgeLabels = ["0–2 hari", "3–7 hari", "8–14 hari", "15+ hari"];
    private CancellationTokenSource? activeQuery;
    private DateOnly? requestedDay;
    private string? selectedKey;

    [ObservableProperty] public partial IReadOnlyList<InsightWeekBars> Weeks { get; private set; } = [];
    [ObservableProperty] public partial IReadOnlyList<InsightSegment> Backlog { get; private set; } = [];
    [ObservableProperty] public partial InsightSegment? Overdue { get; private set; }
    [ObservableProperty] public partial InsightSegment? Selected { get; private set; }
    [ObservableProperty] public partial string Feedback { get; private set; } = "";
    [ObservableProperty] public partial bool HasData { get; private set; }
    [ObservableProperty] public partial bool CanRetry { get; private set; }

    public void CheckCalendar()
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        if (requestedDay != today) _ = Refresh();
    }

    public void Select(InsightSegment segment)
    {
        selectedKey = segment.Key;
        Selected = segment;
    }

    [RelayCommand]
    public async Task Refresh()
    {
        activeQuery?.Cancel();
        using var query = new CancellationTokenSource();
        activeQuery = query;
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        requestedDay = today;
        var period = InsightsCalendar.Range(today, clock.LocalTimeZone);
        var tickets = getTickets();
        HasData = false;
        Selected = null;
        CanRetry = false;
        Feedback = "Memuat data Insights…";

        try
        {
            var snapshot = await Task.Run(() => InsightsSnapshot.Build(period, tickets, getCompletions(period, query.Token)), query.Token);
            if (query.IsCancellationRequested) return;

            var weeklyMax = Math.Max(1, snapshot.Weeks.Max(week => Math.Max(week.Opened.Count, week.Completed.Count)));
            Weeks = snapshot.Weeks.Select(week =>
            {
                var range = (period with { Start = week.Start, End = week.End }).DisplayRange();
                var key = week.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                return new InsightWeekBars(week.Start.ToString("d MMM", Indonesian),
                    new($"Opened-{key}", "Dibuat", $"Tiket dibuat · {range}", week.Opened, 76d * week.Opened.Count / weeklyMax),
                    new($"Completed-{key}", "Selesai", $"Tiket selesai · {range}", week.Completed, 76d * week.Completed.Count / weeklyMax));
            }).ToArray();
            var ageMax = Math.Max(1, snapshot.Backlog.Max(bucket => bucket.Count));
            Backlog = snapshot.Backlog.Select((bucket, index) => new InsightSegment($"Age-{index}", AgeLabels[index],
                $"Usia tiket terbuka · {AgeLabels[index]}", bucket, 90d * bucket.Count / ageMax)).ToArray();
            var overdue = new InsightSegment("Overdue", "Terlambat", "Tiket terlambat", snapshot.Overdue);
            Overdue = overdue;
            Selected = Weeks.SelectMany(week => new[] { week.Opened, week.Completed }).Concat(Backlog).Append(overdue)
                .FirstOrDefault(segment => segment.Key == selectedKey);
            Feedback = "";
            HasData = true;
        }
        catch (OperationCanceledException) when (query.IsCancellationRequested)
        {
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            if (!query.IsCancellationRequested)
            {
                Feedback = "Insights gagal dimuat. Periksa akses workspace, lalu coba lagi.";
                CanRetry = true;
            }
        }
        finally
        {
            if (ReferenceEquals(activeQuery, query)) activeQuery = null;
        }
    }

    public void Dispose() => activeQuery?.Cancel();
}
