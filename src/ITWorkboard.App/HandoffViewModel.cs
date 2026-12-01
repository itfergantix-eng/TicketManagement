using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed partial class HandoffViewModel(Func<CancellationToken, IReadOnlyList<HandoffCandidate>> query)
    : ObservableObject, IDisposable
{
    private IReadOnlyList<HandoffCandidate> candidates = [];
    private CancellationTokenSource? pending;
    private bool started;
    private bool disposed;
    private bool batching;

    public IReadOnlyList<FacetChoice> StatusOptions { get; } =
        [new("", "Semua status aktif"), new(TicketStatuses.Todo, TicketStatuses.Todo),
         new(TicketStatuses.InProgress, TicketStatuses.InProgress), new(TicketStatuses.Defer, TicketStatuses.Defer)];
    public IReadOnlyList<HandoffTemplateOption> Templates => HandoffFormatter.Templates;

    [ObservableProperty] public partial string SearchText { get; set; } = "";
    [ObservableProperty] public partial string? Status { get; set; } = "";
    [ObservableProperty] public partial HandoffTemplate Template { get; set; }
    [ObservableProperty] public partial bool IncludeIdentity { get; set; }
    [ObservableProperty] public partial bool CanRefresh { get; set; }
    [ObservableProperty] public partial string QueryMessage { get; set; } = "";
    [ObservableProperty] public partial string Feedback { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggleAll))]
    public partial bool CanSelect { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanExport))]
    public partial bool IsExporting { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary), nameof(AllSelected), nameof(CanToggleAll))]
    public partial IReadOnlyList<BulkSelectionRow<HandoffCandidate>> Rows { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary), nameof(AllSelected))]
    public partial int SelectedCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewText), nameof(CanCopy), nameof(CanExport))]
    public partial HandoffPayload? Payload { get; set; }

    public bool CanToggleAll => CanSelect && Rows.Count > 0;
    public bool? AllSelected => BulkSelection.CheckState(SelectedCount, Rows.Count);
    public string Summary => $"{SelectedCount} dipilih dari {Rows.Count} hasil";
    public string PreviewText => Payload?.Content ?? "";
    public bool CanCopy => Payload is not null;
    public bool CanExport => Payload is not null && !IsExporting;

    public void Open()
    {
        if (started || disposed) return;

        started = true;
        _ = Refresh();
    }

    public void InvalidateData()
    {
        if (!started || disposed) return;

        CancelPending();
        ClearPayload();
        CanRefresh = true;
        QueryMessage = "Data tiket berubah. Muat ulang kandidat dan periksa pratinjau.";
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters();
    partial void OnStatusChanged(string? value) => ApplyFilters();
    partial void OnTemplateChanged(HandoffTemplate value) => UpdatePreview();
    partial void OnIncludeIdentityChanged(bool value) => UpdatePreview();

    [RelayCommand]
    private void ToggleAll()
    {
        if (!CanToggleAll) return;

        batching = true;
        BulkSelection.SetAll(Rows, SelectedCount != Rows.Count);
        batching = false;
        UpdatePreview();
    }

    [RelayCommand]
    private async Task Refresh()
    {
        if (disposed) return;

        CancelPending();
        ClearPayload();
        CanRefresh = false;
        QueryMessage = "Memuat tiket aktif…";
        using var request = new CancellationTokenSource();
        pending = request;
        try
        {
            var available = await Task.Run(() => query(request.Token), request.Token);
            if (!ReferenceEquals(pending, request)) return;

            candidates = available;
            CanSelect = true;
            ApplyFilters();
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            if (!ReferenceEquals(pending, request)) return;

            QueryMessage = TicketUiErrors.Message(error, "Kandidat handoff gagal dimuat.");
            CanRefresh = true;
        }
        finally
        {
            if (ReferenceEquals(pending, request)) pending = null;
        }
    }

    private void ApplyFilters()
    {
        if (!CanSelect || batching) return;

        var term = BoardQuery.SearchTerm(SearchText);
        var selected = Rows.Where(row => row.IsSelected).Select(row => row.Candidate.Summary.Id).ToHashSet(StringComparer.Ordinal);
        batching = true;
        Rows = candidates.Where(candidate => HandoffFormatter.Matches(candidate, Status ?? "", term))
            .Select(candidate => new BulkSelectionRow<HandoffCandidate>(candidate, UpdatePreview)
            {
                IsSelected = selected.Contains(candidate.Summary.Id)
            }).ToArray();
        batching = false;
        QueryMessage = Rows.Count > 0 ? "" : candidates.Count == 0
            ? "Belum ada tiket aktif untuk handoff."
            : "Tidak ada tiket aktif yang cocok dengan filter.";
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (batching) return;

        var selected = Rows.Where(row => row.IsSelected).Select(row => row.Candidate).ToArray();
        SelectedCount = selected.Length;
        Feedback = "";
        Payload = CanSelect && selected.Length > 0 ? HandoffFormatter.Build(Template, selected, IncludeIdentity) : null;
    }

    private void ClearPayload()
    {
        CanSelect = false;
        Payload = null;
        Feedback = "";
    }

    private void CancelPending()
    {
        var request = pending;
        pending = null;
        request?.Cancel();
    }

    public void Dispose()
    {
        disposed = true;
        CancelPending();
    }
}
