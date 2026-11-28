using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed record BoardChoice(string Value, string Label);
internal sealed record BoardSortChoice(BoardSort Value, string Label);

internal sealed partial class BoardSearchViewModel(
    ObservableCollection<TicketSummary> source,
    Func<IReadOnlyList<TicketSummary>, BoardCriteria, CancellationToken, BoardResult> query,
    Action<BoardCriteria, BoardResult> apply,
    TimeProvider clock) : ObservableObject, IDisposable
{
    private CancellationTokenSource? pending;
    private DateOnly lastDate;
    private bool batching;
    private bool disposed;

    public IReadOnlyList<BoardChoice> StatusOptions { get; } =
        [new("", "Semua status"), .. TicketStatuses.All.Select(status => new BoardChoice(status, status))];
    public IReadOnlyList<BoardChoice> PriorityOptions { get; } =
        [new("", "Semua prioritas"), .. Enum.GetNames<TicketPriority>().Select(priority => new BoardChoice(priority, priority))];
    public ObservableCollection<BoardChoice> CategoryOptions { get; } = [new("", "Semua kategori")];
    public ObservableCollection<BoardChoice> DepartmentOptions { get; } = [new("", "Semua departemen")];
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

    public bool IsFiltered => Criteria().IsFiltered;
    public bool ActiveSelected => Scope == BoardScope.Active;
    public bool OverdueSelected => Scope == BoardScope.Overdue;
    public bool DeferredSelected => Scope == BoardScope.Deferred;
    public bool HasResultCount => TotalCount > 0 && !IsSearching && !QueryFailed;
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

    private BoardCriteria Criteria() => new(
        SearchText.Trim(), Status ?? "", Category ?? "", Department ?? "",
        Enum.TryParse<TicketPriority>(Priority, out var priority) ? priority : null,
        OnlyOverdue, Scope, Sort);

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
    private void ClearFilters()
    {
        batching = true;
        SearchText = "";
        Status = Category = Department = Priority = "";
        OnlyOverdue = false;
        Scope = BoardScope.All;
        batching = false;
        CriteriaChanged();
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
                await Task.Delay(120, request.Token);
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
            UpdateOptions(CategoryOptions, result.Categories, Category);
            UpdateOptions(DepartmentOptions, result.Departments, Department);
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

    private static void UpdateOptions(ObservableCollection<BoardChoice> options, IReadOnlyList<string> labels, string? selected)
    {
        var desired = labels.ToDictionary(BoardQuery.FacetKey, label => label, StringComparer.Ordinal);
        for (var index = options.Count - 1; index >= 1; index--)
        {
            var option = options[index];
            if (option.Value != selected && !desired.ContainsKey(option.Value))
            {
                options.RemoveAt(index);
            }
        }

        var existing = options.Select(option => option.Value).ToHashSet(StringComparer.Ordinal);
        foreach (var (value, label) in desired)
        {
            if (!existing.Add(value)) continue;

            var index = 1;
            while (index < options.Count && StringComparer.OrdinalIgnoreCase.Compare(options[index].Label, label) < 0)
            {
                index++;
            }
            options.Insert(index, new BoardChoice(value, label));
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
