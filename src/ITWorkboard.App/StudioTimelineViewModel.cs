using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed record TimelineDayView(TimelineDay Day, string WeekdayLabel, string DateLabel, string AccessibleDate, bool IsToday)
{
    public IReadOnlyList<TicketSummary> Tickets => Day.Tickets;
    public string CompactDateLabel => Day.Date.Day.ToString(CultureInfo.InvariantCulture);
}

internal sealed partial class StudioTimelineViewModel(TimeProvider clock) : ObservableObject
{
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");
    private DateOnly start = InsightsCalendar.WeekStart(DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
    private IReadOnlyList<TicketSummary> tickets = [];

    [ObservableProperty] public partial IReadOnlyList<TimelineDayView> Days { get; private set; } = [];
    [ObservableProperty] public partial IReadOnlyList<TicketSummary> WeekTickets { get; private set; } = [];
    [ObservableProperty] public partial IReadOnlyList<TicketSummary> Unscheduled { get; private set; } = [];
    [ObservableProperty] public partial IReadOnlyList<TicketSummary> OutsideWeek { get; private set; } = [];
    [ObservableProperty] public partial string WeekLabel { get; private set; } = "";

    public bool CanGoBack => start.DayNumber >= 7;
    public bool CanGoForward => start.DayNumber <= DateOnly.MaxValue.DayNumber - 7;

    public void Apply(IReadOnlyList<TicketSummary> filteredTickets, DateOnly? revealDate = null)
    {
        if (revealDate is { } date) start = InsightsCalendar.WeekStart(date);
        tickets = filteredTickets;
        Refresh();
    }

    public void ShowDate(DateOnly date)
    {
        var week = InsightsCalendar.WeekStart(date);
        if (week == start) return;
        start = week;
        Refresh();
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void PreviousWeek() => ShowDate(start.AddDays(-7));

    [RelayCommand(CanExecute = nameof(CanGoForward))]
    private void NextWeek() => ShowDate(start.AddDays(7));

    [RelayCommand]
    private void CurrentWeek() => ShowDate(Today);

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private void Refresh()
    {
        var week = TimelineWeek.Build(start, tickets);
        var today = Today;
        Days = week.Days.Select(day => new TimelineDayView(day, day.Date == today ? "Hari ini" : day.Date.ToString("ddd", Indonesian),
            day.Date.ToString("d MMM", Indonesian), day.Date.ToString("dddd, d MMMM yyyy", Indonesian), day.Date == today)).ToArray();
        WeekTickets = week.Days.SelectMany(day => day.Tickets).ToArray();
        Unscheduled = week.Unscheduled;
        OutsideWeek = week.OutsideWeek;
        WeekLabel = new ReportPeriod(start, week.Days[^1].Date, ReportPreset.Custom, clock.LocalTimeZone).DisplayRange();
        PreviousWeekCommand.NotifyCanExecuteChanged();
        NextWeekCommand.NotifyCanExecuteChanged();
    }
}
