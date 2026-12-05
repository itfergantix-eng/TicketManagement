using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.App;

public enum WorkboardPage
{
    Board,
    Reports,
    Handoff,
    Insights,
    Settings
}

public sealed record NavigationOption(WorkboardPage Page, string Label, string Icon);
public sealed record AppearanceOption(AppearanceMode Mode, string Label);
public enum StudioView { Board, Table, Timeline, Canvas }

internal sealed partial class ShellViewModel(
    string[] args,
    string localAppData,
    Action<AppearanceMode> applyAppearance) : ObservableObject, IDisposable
{
    private WorkboardDatabase? database;
    private WorkspaceLease? lease;
    private AppearanceMode savedAppearance;
    private int backupTasks;
    public bool IsBackingUp => backupTasks > 0;
    public WorkboardDatabase? Database => database;
    public WorkspacePaths ResolvePaths() => WorkspacePaths.Resolve(args, localAppData);

    public TicketService? TicketService { get; private set; }
    public TicketCollection ActiveTickets { get; } = [];
    public TicketCollection TrashedTickets { get; } = [];
    private IReadOnlyList<BoardColumn>? boardColumns;
    public IReadOnlyList<BoardColumn> BoardColumns =>
        boardColumns ??= TicketStatuses.All.Select(status => new BoardColumn(status, ActiveTickets)).ToArray();
    private BoardSearchViewModel? board;
    public BoardSearchViewModel Board => board ??= new BoardSearchViewModel(ActiveTickets, QueryBoard,
        ApplyBoardResult, TimeProvider.System);
    private ReportsViewModel? reports;
    public ReportsViewModel Reports => reports ??= new ReportsViewModel(TimeProvider.System,
        (period, token) => database?.ListReportCandidates(period, token) ?? []);
    private HandoffViewModel? handoff;
    public HandoffViewModel Handoff => handoff ??= new HandoffViewModel(
        token => database?.ListHandoffCandidates(token) ?? []);
    private InsightsViewModel? insights;
    public InsightsViewModel Insights => insights ??= new InsightsViewModel(TimeProvider.System,
        () => ActiveTickets.ToArray(), (period, token) => database?.ListWeeklyCompletionCandidates(period, token) ?? []);
    public bool IsExporting => reports?.IsExporting == true || handoff?.IsExporting == true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBoardView), nameof(IsTableView), nameof(IsTimelineView))]
    [NotifyPropertyChangedFor(nameof(IsCanvasView), nameof(IsTableVisible), nameof(IsTimelineVisible))]
    public partial StudioView StudioMode { get; set; }
    public bool IsBoardView => StudioMode == StudioView.Board;
    public bool IsTableView => StudioMode == StudioView.Table;
    public bool IsTimelineView => StudioMode == StudioView.Timeline;
    public bool IsCanvasView => StudioMode == StudioView.Canvas;
    public bool IsTableVisible => IsTableView || IsCanvasView;
    public bool IsTimelineVisible => IsTimelineView || IsCanvasView;
    public StudioTimelineViewModel Timeline { get; } = new(TimeProvider.System);

    [ObservableProperty]
    public partial IReadOnlyList<TicketSummary> StudioTickets { get; private set; } = [];

    partial void OnStudioModeChanged(StudioView value)
    {
        if (value is not (StudioView.Timeline or StudioView.Canvas)) return;
        Timeline.Apply(StudioTickets, SelectedTicket is { } ticket ? TimelineWeek.DueDateOf(ticket) : null);
    }

    partial void OnStudioTicketsChanged(IReadOnlyList<TicketSummary> value)
    {
        if (IsTimelineVisible) Timeline.Apply(value);
    }

    [ObservableProperty]
    public partial TicketSummary? SelectedTicket { get; set; }

    [ObservableProperty]
    public partial TicketSummary? SelectedTrash { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTicketFeedback))]
    public partial string TicketFeedback { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTicketFeedback))]
    public partial string InsightsTicketFeedback { get; set; } = "";

    public string PageTicketFeedback => SelectedPage == WorkboardPage.Insights ? InsightsTicketFeedback : TicketFeedback;

    [ObservableProperty]
    public partial string TrashFeedback { get; set; } = "";

    [ObservableProperty]
    public partial bool IsTicketBusy { get; set; }

    public IReadOnlyList<NavigationOption> Navigation { get; } =
    [
        new(WorkboardPage.Board, "Studio", "\uECAA"),
        new(WorkboardPage.Reports, "Laporan", "\uE8A5"),
        new(WorkboardPage.Handoff, "AI Handoff", "\uE724"),
        new(WorkboardPage.Insights, "Insights", "\uE9D9"),
        new(WorkboardPage.Settings, "Pengaturan", "\uE713")
    ];

    public IReadOnlyList<AppearanceOption> AppearanceOptions { get; } =
    [
        new(AppearanceMode.Dark, "Gelap"),
        new(AppearanceMode.Light, "Terang"),
        new(AppearanceMode.System, "Sistem")
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    [NotifyPropertyChangedFor(nameof(PageTicketFeedback))]
    public partial WorkboardPage SelectedPage { get; set; }

    public string PageTitle => SelectedPage == WorkboardPage.Board ? "Workboard Studio" : Navigation[(int)SelectedPage].Label;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditAppearance))]
    [NotifyCanExecuteChangedFor(nameof(NavigateCommand))]
    public partial bool IsReady { get; set; }

    [ObservableProperty]
    public partial bool IsStarting { get; set; } = true;

    [ObservableProperty]
    public partial bool CanRetry { get; set; }

    [ObservableProperty]
    public partial bool AlreadyOpen { get; set; }

    [ObservableProperty]
    public partial string StartupHeading { get; set; } = "Menyiapkan workspace";

    [ObservableProperty]
    public partial string StartupMessage { get; set; } = "Membuka database lokal…";

    [ObservableProperty]
    public partial string DatabasePath { get; set; } = "";

    [ObservableProperty]
    public partial string BackupPath { get; set; } = "";

    [ObservableProperty]
    public partial string BackupStatus { get; set; } = "Belum ada backup terverifikasi.";

    [ObservableProperty]
    public partial string DataFeedback { get; set; } = "";

    [ObservableProperty]
    public partial AppearanceMode Appearance { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditAppearance))]
    public partial bool IsSavingAppearance { get; set; }

    [ObservableProperty]
    public partial string AppearanceFeedback { get; set; } = "";

    [ObservableProperty]
    public partial bool AppearanceSaveFailed { get; set; }

    public bool CanEditAppearance => IsReady && !IsSavingAppearance;

    [RelayCommand(CanExecute = nameof(IsReady))]
    private void Navigate(WorkboardPage destination) => SelectedPage = destination;

    [RelayCommand]
    private async Task Initialize()
    {
        if (IsReady)
        {
            return;
        }

        CanRetry = false;
        CanRecover = false;
        AlreadyOpen = false;
        IsStarting = true;
        StartupHeading = "Menyiapkan workspace";
        StartupMessage = "Membuka database lokal…";

        try
        {
            var paths = ResolvePaths();
            DatabasePath = paths.Database;
            BackupPath = paths.Backups;
            var opened = await Task.Run(() => OpenWorkspace(paths));
            if (opened is null)
            {
                AlreadyOpen = true;
                StartupHeading = "Workspace sudah terbuka";
                StartupMessage = "Gunakan jendela IT Workboard yang sudah membuka lokasi data ini.";
                return;
            }

            var workspace = opened;
            (lease, database, savedAppearance) = (workspace.Lease, workspace.Database, workspace.Appearance);
            TicketService = workspace.Tickets;
            ActiveTickets.ReplaceWith(workspace.Active);
            TrashedTickets.ReplaceWith(workspace.Trashed);
            Appearance = savedAppearance;
            applyAppearance(savedAppearance);
            IsReady = true;
            await Board.Refresh();
            await RefreshBackup(afterMutation: false);
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException
            or SqliteException or InvalidDataException)
        {
            StartupHeading = "Workspace tidak dapat dibuka";
            StartupMessage = error switch
            {
                InvalidDataException => error.Message,
                ArgumentException => "Periksa path lokal yang diberikan melalui --data-root.",
                SqliteException { SqliteErrorCode: 11 or 26 } =>
                    "Database rusak atau formatnya tidak dikenali. Simpan salinan folder data sebelum melakukan pemulihan.",
                SqliteException sqlite =>
                    $"SQLite gagal membuka database (kode {sqlite.SqliteErrorCode}). Periksa lokasi data, lalu coba lagi.",
                _ => "Lokasi data tidak dapat diakses. Periksa izin dan ruang tersedia, lalu coba lagi."
            };
            CanRetry = error is not ArgumentException;
            CanRecover = CanRetry && (error is InvalidDataException || error is SqliteException { SqliteErrorCode: 11 or 26 or 1 });
        }
        finally
        {
            IsStarting = false;
        }
    }

    [ObservableProperty]
    public partial bool CanRecover { get; set; }

    public async Task RefreshBackup(bool afterMutation)
    {
        if (database is not { } opened) return;
        backupTasks++;
        try
        {
            var savedAt = await Task.Run(() =>
            {
                opened.BackupIfDue(DateTimeOffset.Now, afterMutation);
                return opened.LastBackup();
            });
            BackupStatus = savedAt is { } timestamp
                ? $"Backup terakhir {timestamp.LocalDateTime:g}." : "Belum ada backup terverifikasi.";
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error) || error is InvalidDataException)
        {
            BackupStatus = "Backup otomatis gagal. Periksa ruang dan akses folder backup.";
        }
        finally
        {
            backupTasks--;
        }
    }

    public async Task ReloadData(bool afterMutation)
    {
        if (database is not { } opened || TicketService is not { } tickets) return;
        var current = await Task.Run(() => (Active: tickets.List(false), Trash: tickets.List(true), Theme: opened.ReadAppearance()));
        SelectedTicket = null;
        SelectedTrash = null;
        ActiveTickets.ReplaceWith(current.Active);
        TrashedTickets.ReplaceWith(current.Trash);
        savedAppearance = current.Theme;
        Appearance = savedAppearance;
        applyAppearance(savedAppearance);
        reports?.InvalidateData();
        handoff?.InvalidateData();
        RefreshVisibleInsights();
        await Board.Refresh();
        await RefreshBackup(afterMutation);
    }

    public Task RefreshCompletionDates()
    {
        reports?.InvalidateData();
        RefreshVisibleInsights();
        return RefreshBackup(afterMutation: true);
    }

    private sealed record OpenedWorkspace(WorkspaceLease Lease, WorkboardDatabase Database, AppearanceMode Appearance,
        TicketService Tickets, IReadOnlyList<TicketSummary> Active, IReadOnlyList<TicketSummary> Trashed);

    private static OpenedWorkspace? OpenWorkspace(WorkspacePaths paths)
    {
        var acquired = WorkspaceLease.TryAcquire(paths);
        if (acquired is null)
        {
            return null;
        }

        try
        {
            var opened = new WorkboardDatabase(paths);
            opened.Initialize();
            var tickets = new TicketService(opened, TimeProvider.System);
            return new OpenedWorkspace(acquired, opened, opened.ReadAppearance(), tickets, tickets.List(false), tickets.List(true));
        }
        catch
        {
            acquired.Dispose();
            throw;
        }
    }

    partial void OnAppearanceChanged(AppearanceMode value)
    {
        if (database is { } opened && CanEditAppearance && value != savedAppearance)
        {
            _ = PersistAppearance(opened, value);
        }
    }

    private async Task PersistAppearance(WorkboardDatabase opened, AppearanceMode value)
    {
        IsSavingAppearance = true;
        AppearanceSaveFailed = false;
        AppearanceFeedback = "Menyimpan tema…";
        try
        {
            await Task.Run(() => opened.SaveAppearance(value));
            savedAppearance = value;
            applyAppearance(value);
            AppearanceFeedback = "Tema disimpan.";
            await RefreshBackup(afterMutation: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SqliteException)
        {
            Appearance = savedAppearance;
            AppearanceSaveFailed = true;
            AppearanceFeedback = "Tema gagal disimpan. Periksa lokasi data, lalu pilih tema lagi.";
        }
        finally
        {
            IsSavingAppearance = false;
        }
    }

    private BoardResult QueryBoard(IReadOnlyList<TicketSummary> tickets, BoardCriteria criteria, CancellationToken token)
    {
        return TicketService is { } service
            ? service.QueryBoard(tickets, criteria, token)
            : BoardQuery.Evaluate(tickets, criteria, DateOnly.FromDateTime(DateTime.Today), cancellationToken: token);
    }

    private void ApplyBoardResult(BoardCriteria criteria, BoardResult result)
    {
        foreach (var column in BoardColumns)
        {
            column.Apply(criteria, result);
        }

        if (SelectedTicket is { } selected && !result.Positions.ContainsKey(selected.Id))
        {
            SelectedTicket = null;
        }
        StudioTickets = result.Tickets;
    }

    public void Dispose()
    {
        board?.Dispose();
        reports?.Dispose();
        handoff?.Dispose();
        insights?.Dispose();
        lease?.Dispose();
    }

    public async Task UpdateTicketLists(TicketSummary summary, bool select = true)
    {
        var active = ActiveTickets.FirstOrDefault(ticket => ticket.Id == summary.Id);
        var trash = TrashedTickets.FirstOrDefault(ticket => ticket.Id == summary.Id);
        if ((active is not null && active.Status != TicketStatuses.Done)
            || (!summary.DeletedAt.HasValue && summary.Status != TicketStatuses.Done))
        {
            handoff?.InvalidateData();
        }
        if ((active is not null && (active.Status != summary.Status || summary.DeletedAt.HasValue))
            || (trash is not null && !summary.DeletedAt.HasValue))
        {
            reports?.InvalidateData();
        }
        if (active is not null) ActiveTickets.Remove(active);
        if (trash is not null) TrashedTickets.Remove(trash);

        var isTrashed = summary.DeletedAt.HasValue;
        var list = isTrashed ? TrashedTickets : ActiveTickets;
        var time = summary.DeletedAt ?? summary.UpdatedAt;
        var index = 0;
        while (index < list.Count)
        {
            var existing = list[index];
            var existingTime = existing.DeletedAt ?? existing.UpdatedAt;
            if (existingTime < time || (existingTime == time && string.CompareOrdinal(existing.Id, summary.Id) > 0))
            {
                break;
            }

            index++;
        }

        list.Insert(index, summary);
        RefreshVisibleInsights();
        if (!isTrashed && (select || SelectedTicket?.Id == summary.Id)) SelectedTicket = summary;
        await Task.WhenAll(Board.Refresh(), RefreshBackup(afterMutation: true));
    }

    private void RefreshVisibleInsights()
    {
        if (SelectedPage == WorkboardPage.Insights) _ = Insights.Refresh();
    }
}
