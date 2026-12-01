using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed record ReportOption<T>(T Value, string Label);

internal sealed partial class ReportRow(CompletionCandidate candidate, ReportPeriod period, Action selectionChanged)
    : ObservableObject
{
    public CompletionCandidate Candidate { get; } = candidate;
    public string CompletedDate { get; } = period.LocalDate(candidate.CompletedAt)
        .ToString("d MMM yyyy", CultureInfo.GetCultureInfo("id-ID"));
    [ObservableProperty] public partial bool IsSelected { get; set; }
    partial void OnIsSelectedChanged(bool value) => selectionChanged();
}

internal sealed partial class ReportsViewModel(TimeProvider clock,
    Func<ReportPeriod, CancellationToken, IReadOnlyList<CompletionCandidate>> query) : ObservableObject, IDisposable
{
    private CancellationTokenSource? pending;
    private IReadOnlyList<CompletionCandidate> candidates = [];
    private ReportPeriod? loadedPeriod;
    private bool started;
    private bool disposed;
    private bool batching;

    public IReadOnlyList<ReportOption<ReportPreset>> Presets { get; } =
    [
        new(ReportPreset.ThisWeek, "Minggu ini"), new(ReportPreset.LastWeek, "Minggu lalu"),
        new(ReportPreset.ThisMonth, "Bulan ini"), new(ReportPreset.LastMonth, "Bulan lalu"),
        new(ReportPreset.Custom, "Rentang kustom")
    ];
    public IReadOnlyList<ReportOption<ReportTemplate>> Templates { get; } =
        [new(ReportTemplate.Weekly, "Mingguan"), new(ReportTemplate.Monthly, "Bulanan")];
    public IReadOnlyList<ReportOption<ReportFormat>> Formats { get; } =
        [new(ReportFormat.Text, "Teks"), new(ReportFormat.Markdown, "Markdown"), new(ReportFormat.Csv, "CSV")];
    public IReadOnlyList<FacetChoice> PriorityOptions => TicketFacetOptions.Priorities;
    public ObservableCollection<FacetChoice> CategoryOptions { get; } = [new("", "Semua kategori")];
    public ObservableCollection<FacetChoice> DepartmentOptions { get; } = [new("", "Semua departemen")];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCustom))]
    public partial ReportPreset Preset { get; set; }
    [ObservableProperty] public partial ReportTemplate Template { get; set; }
    [ObservableProperty] public partial ReportFormat Format { get; set; }
    [ObservableProperty] public partial string CustomStart { get; set; } = "";
    [ObservableProperty] public partial string CustomEnd { get; set; } = "";
    [ObservableProperty] public partial string? Category { get; set; } = "";
    [ObservableProperty] public partial string? Department { get; set; } = "";
    [ObservableProperty] public partial string? Priority { get; set; } = "";
    [ObservableProperty] public partial bool IncludeIdentity { get; set; }
    [ObservableProperty] public partial string RangeText { get; set; } = "";
    [ObservableProperty] public partial string QueryMessage { get; set; } = "";
    [ObservableProperty] public partial string Feedback { get; set; } = "";
    [ObservableProperty] public partial bool CanRefresh { get; set; }
    [ObservableProperty] public partial bool CanSelect { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanExport))]
    public partial bool IsExporting { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary), nameof(AllSelected))]
    public partial IReadOnlyList<ReportRow> Rows { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary), nameof(AllSelected))]
    public partial int SelectedCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewText), nameof(CanCopy), nameof(CanExport))]
    public partial ReportPayload? Payload { get; set; }

    public bool IsCustom => Preset == ReportPreset.Custom;
    public string Summary => $"{SelectedCount} dipilih dari {Rows.Count} hasil · {candidates.Count} penyelesaian dalam periode";
    public bool? AllSelected => SelectedCount == 0 ? false : SelectedCount == Rows.Count ? true : null;
    public string PreviewText => Payload?.Content ?? "";
    public bool CanCopy => Payload?.Format == ReportFormat.Text;
    public bool CanExport => !IsExporting && Payload?.Format is ReportFormat.Markdown or ReportFormat.Csv;

    public void Open()
    {
        if (!started && !disposed)
        {
            started = true;
            _ = Refresh();
        }
        else
        {
            CheckCalendar();
        }
    }

    public void CheckCalendar()
    {
        if (started && loadedPeriod is not null && pending is null && TryResolve(out var now)
            && now != loadedPeriod)
        {
            _ = Refresh();
        }
    }

    public void InvalidateData()
    {
        if (!started) return;

        CancelPending();
        DisableSelection();
        CanRefresh = true;
        QueryMessage = "Data penyelesaian berubah. Muat ulang kandidat dan periksa pratinjau.";
    }

    partial void OnPresetChanged(ReportPreset value)
    {
        if (value is ReportPreset.ThisMonth or ReportPreset.LastMonth) Template = ReportTemplate.Monthly;
        if (value is ReportPreset.ThisWeek or ReportPreset.LastWeek) Template = ReportTemplate.Weekly;
        if (started) _ = Refresh();
    }

    partial void OnCustomStartChanged(string value) { if (started && IsCustom) _ = Refresh(); }
    partial void OnCustomEndChanged(string value) { if (started && IsCustom) _ = Refresh(); }
    partial void OnCategoryChanged(string? value) => ApplyFilters();
    partial void OnDepartmentChanged(string? value) => ApplyFilters();
    partial void OnPriorityChanged(string? value) => ApplyFilters();
    partial void OnIncludeIdentityChanged(bool value) => UpdatePreview();
    partial void OnFormatChanged(ReportFormat value) => UpdatePreview();
    partial void OnTemplateChanged(ReportTemplate value) => UpdatePreview();

    [RelayCommand]
    private void ToggleAll()
    {
        if (!CanSelect || Rows.Count == 0) return;

        var select = SelectedCount != Rows.Count;
        batching = true;
        foreach (var row in Rows) row.IsSelected = select;
        batching = false;
        UpdatePreview();
    }

    [RelayCommand]
    private async Task Refresh()
    {
        if (disposed) return;

        CancelPending();
        DisableSelection();
        CanRefresh = false;
        if (!TryResolve(out var period))
        {
            RangeText = "";
            QueryMessage = "Isi tanggal awal dan akhir yang valid (YYYY-MM-DD). Tanggal akhir harus sama atau sesudah tanggal awal.";
            return;
        }

        RangeText = period.DisplayRange();
        QueryMessage = "Memuat penyelesaian…";
        using var request = new CancellationTokenSource();
        pending = request;
        try
        {
            var result = await Task.Run(() => query(period, request.Token), request.Token);
            if (!ReferenceEquals(pending, request)) return;

            candidates = result;
            loadedPeriod = period;
            batching = true;
            TicketFacetOptions.Update(CategoryOptions, Labels(result.Select(row => row.Category)), Category);
            TicketFacetOptions.Update(DepartmentOptions, Labels(result.Select(row => row.Department)), Department);
            batching = false;
            CanSelect = true;
            ApplyFilters();
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error) || error is ArgumentException)
        {
            if (!ReferenceEquals(pending, request)) return;

            QueryMessage = TicketUiErrors.Message(error, "Kandidat laporan gagal dimuat.");
            CanRefresh = true;
        }
        finally
        {
            if (ReferenceEquals(pending, request)) pending = null;
        }
    }

    private void ApplyFilters()
    {
        if (batching || !CanSelect || loadedPeriod is not { } period) return;

        var previous = Rows.Where(row => row.IsSelected).Select(row => row.Candidate.EventId).ToHashSet();
        var filter = new ReportFilter(Category ?? "", Department ?? "",
            Enum.TryParse<TicketPriority>(Priority, out var priority) ? priority : null);
        batching = true;
        Rows = candidates.Where(filter.Matches).Select(candidate => new ReportRow(candidate, period, UpdatePreview)
        {
            IsSelected = previous.Contains(candidate.EventId)
        }).ToArray();
        batching = false;
        QueryMessage = Rows.Count > 0 ? "" : candidates.Count == 0
            ? $"Tidak ada penyelesaian pada {period.DisplayRange()}."
            : "Tidak ada penyelesaian yang cocok dengan filter.";
        UpdatePreview();
        OnPropertyChanged(nameof(Summary));
    }

    private void UpdatePreview()
    {
        if (batching) return;

        var selected = Rows.Where(row => row.IsSelected).Select(row => row.Candidate).ToArray();
        SelectedCount = selected.Length;
        Feedback = "";
        Payload = CanSelect && selected.Length > 0 && loadedPeriod is { } period
            ? ReportFormatter.Build(period, selected, Template, Format, IncludeIdentity)
            : null;
    }

    private void DisableSelection()
    {
        CanSelect = false;
        Payload = null;
        Feedback = "";
    }

    private bool TryResolve(out ReportPeriod period)
    {
        try
        {
            var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
            period = ReportPeriod.Resolve(Preset, today, clock.LocalTimeZone, Parse(CustomStart), Parse(CustomEnd));
            _ = period.UtcRange();
            return true;
        }
        catch (ArgumentException)
        {
            period = null!;
            return false;
        }
    }

    private static DateOnly? Parse(string text) => DateOnly.TryParseExact(text.Trim(), "yyyy-MM-dd",
        CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) ? result : null;

    private static string[] Labels(IEnumerable<string> source) => source.Where(label => !string.IsNullOrWhiteSpace(label))
        .Order(StringComparer.Ordinal).DistinctBy(BoardQuery.FacetKey).Order(StringComparer.OrdinalIgnoreCase).ToArray();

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
