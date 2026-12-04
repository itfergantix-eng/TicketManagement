using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed record BoardSortChoice(BoardSort Value, string Label);

internal sealed partial class BoardSearchViewModel(
    ObservableCollection<TicketSummary> source,
    Func<IReadOnlyList<TicketSummary>, BoardCriteria, CancellationToken, BoardResult> query,
    Action<BoardCriteria, BoardResult> apply,
    TimeProvider clock) : ObservableObject, IDisposable
{
    private CancellationTokenSource? pending;
    private const int SearchDebounceMilliseconds = 80;
    private DateOnly lastDate;
    private bool batching;
    private bool disposed;
    private BoardCriteria? previousFilters;
    private IReadOnlySet<string>? insightTicketIds;

    public IReadOnlyList<FacetChoice> StatusOptions { get; } =
        [new("", "Semua status"), .. TicketStatuses.All.Select(status => new FacetChoice(status, status))];
    public IReadOnlyList<FacetChoice> PriorityOptions => TicketFacetOptions.Priorities;
    public ObservableCollection<FacetChoice> CategoryOptions { get; } = [new("", "Semua kategori")];
    public ObservableCollection<FacetChoice> DepartmentOptions { get; } = [new("", "Semua departemen")];
    public IReadOnlyList<BoardSortChoice> SortOptions { get; } =
        [new(BoardSort.Recent, "Terbaru diperbarui"), new(BoardSort.Priority, "Prioritas"), new(BoardSort.DueDate, "Jatuh tempo")];

    [ObservableProperty] public partial string SearchText { get; set; } = "";
    [ObservableProperty] public partial string? Status { get; set; } = "";
    [ObservableProperty] public partial string? Category { get; set; } = "";
    [ObservableProperty] public partial string? Department { get; set; } = "";
    [ObservableProperty] public partial string? Priority { get; set; } = "";
    [ObservableProperty] public partial bool OnlyOverdue { get; set; }
    [ObservableProperty] public partial BoardSort Sort { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInsightScope), nameof(HasResultCount), nameof(NoResults))]
    public partial string? InsightHeading { get; private set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveSelected), nameof(OverdueSelected), nameof(DeferredSelected))]
    public partial BoardScope Scope { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoResults), nameof(HasResultCount))]
    public partial bool IsSearching { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoResults), nameof(HasResultCount))]
    public partial bool QueryFailed { get; set; }

    [ObservableProperty] public partial int ActiveCount { get; set; }
    [ObservableProperty] public partial int OverdueCount { get; set; }
    [ObservableProperty] public partial int DeferredCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoResults), nameof(HasResultCount), nameof(ResultCountText))]
    public partial int TotalCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoResults), nameof(ResultCountText))]
    public partial int VisibleCount { get; set; }

    public bool IsFiltered => OrdinaryCriteria().IsFiltered;
    public bool HasInsightScope => InsightHeading is not null;
    public bool ActiveSelected => Scope == BoardScope.Active;
    public bool OverdueSelected => Scope == BoardScope.Overdue;
    public bool DeferredSelected => Scope == BoardScope.Deferred;
    public bool HasResultCount => (TotalCount > 0 || HasInsightScope) && !IsSearching && !QueryFailed;
    public bool NoResults => HasResultCount && VisibleCount == 0;
    public string ResultCountText => $"{VisibleCount} dari {TotalCount} tiket";

    partial void OnSearchTextChanged(string value) => CriteriaChanged(debounce: true);
    partial void OnStatusChanged(string? value) => CriteriaChanged();
    partial void OnCategoryChanged(string? value) => CriteriaChanged();
    partial void OnDepartmentChanged(string? value) => CriteriaChanged();
    partial void OnPriorityChanged(string? value) => CriteriaChanged();
    partial void OnOnlyOverdueChanged(bool value) => CriteriaChanged();
    partial void OnSortChanged(BoardSort value) => CriteriaChanged();
    partial void OnScopeChanged(BoardScope value) => CriteriaChanged();

    private BoardCriteria OrdinaryCriteria() => new(
        SearchText.Trim(), Status ?? "", Category ?? "", Department ?? "",
        Enum.TryParse<TicketPriority>(Priority, out var priority) ? priority : null,
        OnlyOverdue, Scope, Sort);

    private BoardCriteria Criteria() => OrdinaryCriteria() with { TicketIds = insightTicketIds };

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    public bool IncludesNewTicket(TicketSummary ticket) => BoardQuery.Matches(ticket, Criteria(), Today);

    private void CriteriaChanged(bool debounce = false)
    {
        if (!batching)
        {
            OnPropertyChanged(nameof(IsFiltered));
            _ = Refresh(debounce);
        }
    }

    [RelayCommand]
    private void SelectScope(BoardScope scope)
    {
        var next = Scope == scope ? BoardScope.All : scope;
        batching = true;
        Status = "";
        OnlyOverdue = false;
        Scope = next;
        batching = false;
        CriteriaChanged();
    }

    [RelayCommand]
    private Task ClearFilters() => ApplyFilters(new BoardCriteria());

    public Task OpenInsightScope(InsightSegment segment)
    {
        previousFilters ??= OrdinaryCriteria();
        insightTicketIds = segment.Tickets.Select(ticket => ticket.Id).ToHashSet(StringComparer.Ordinal);
        InsightHeading = segment.Heading;
        return ApplyFilters(new BoardCriteria());
    }

    [RelayCommand]
    private Task ClearInsightScope()
    {
        var restored = previousFilters ?? new BoardCriteria();
        previousFilters = null;
        insightTicketIds = null;
        InsightHeading = null;
        return ApplyFilters(restored);
    }

    private Task ApplyFilters(BoardCriteria criteria)
    {
        batching = true;
        SearchText = criteria.Search;
        Status = criteria.Status;
        Category = criteria.Category;
        Department = criteria.Department;
        Priority = criteria.Priority?.ToString() ?? "";
        OnlyOverdue = criteria.OnlyOverdue;
        Scope = criteria.Scope;
        batching = false;
        OnPropertyChanged(nameof(IsFiltered));
        return Refresh();
    }

    [RelayCommand]
    private Task Retry() => Refresh();

    public async Task Refresh(bool debounce = false)
    {
        if (disposed) return;

        using var request = new CancellationTokenSource();
        var previous = pending;
        pending = request;
        previous?.Cancel();
        IsSearching = true;
        QueryFailed = false;

        try
        {
            if (debounce)
            {
                await Task.Delay(SearchDebounceMilliseconds, request.Token);
            }

            var criteria = Criteria();
            var tickets = source.ToArray();
            var queryDate = Today;
            var result = await Task.Run(() => query(tickets, criteria, request.Token), request.Token);
            if (!ReferenceEquals(pending, request)) return;

            lastDate = queryDate;
            apply(criteria, result);
            TotalCount = result.Total;
            VisibleCount = result.Positions.Count;
            ActiveCount = result.Active;
            OverdueCount = result.Overdue;
            DeferredCount = result.Deferred;
            TicketFacetOptions.Update(CategoryOptions, result.Categories, Category);
            TicketFacetOptions.Update(DepartmentOptions, result.Departments, Department);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error) || error is ArgumentException)
        {
            if (ReferenceEquals(pending, request)) QueryFailed = true;
        }
        finally
        {
            if (ReferenceEquals(pending, request))
            {
                pending = null;
                IsSearching = false;
            }
        }
    }

    public void CheckCalendar()
    {
        if (!IsSearching && lastDate != Today)
        {
            _ = Refresh();
        }
    }

    public void Dispose()
    {
        disposed = true;
        var request = pending;
        pending = null;
        request?.Cancel();
    }
}
