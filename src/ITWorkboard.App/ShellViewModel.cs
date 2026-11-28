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
    Settings
}

public sealed record NavigationOption(WorkboardPage Page, string Label, string Icon);
public sealed record AppearanceOption(AppearanceMode Mode, string Label);

internal sealed partial class ShellViewModel(
    string[] args,
    string localAppData,
    Action<AppearanceMode> applyAppearance) : ObservableObject, IDisposable
{
    private WorkboardDatabase? database;
    private WorkspaceLease? lease;
    private AppearanceMode savedAppearance;

    public IReadOnlyList<NavigationOption> Navigation { get; } =
    [
        new(WorkboardPage.Board, "Board", "\uECAA"),
        new(WorkboardPage.Reports, "Laporan", "\uE8A5"),
        new(WorkboardPage.Handoff, "AI Handoff", "\uE724"),
        new(WorkboardPage.Settings, "Pengaturan", "\uE713")
    ];

    public IReadOnlyList<AppearanceOption> AppearanceOptions { get; } =
    [
        new(AppearanceMode.System, "Sistem"),
        new(AppearanceMode.Light, "Terang"),
        new(AppearanceMode.Dark, "Gelap")
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageTitle))]
    public partial WorkboardPage SelectedPage { get; set; }

    public string PageTitle => Navigation[(int)SelectedPage].Label;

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
        AlreadyOpen = false;
        IsStarting = true;
        StartupHeading = "Menyiapkan workspace";
        StartupMessage = "Membuka database lokal…";

        try
        {
            var paths = WorkspacePaths.Resolve(args, localAppData);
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

            (lease, database, savedAppearance) = opened.Value;
            Appearance = savedAppearance;
            applyAppearance(savedAppearance);
            IsReady = true;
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
        }
        finally
        {
            IsStarting = false;
        }
    }

    private static (WorkspaceLease Lease, WorkboardDatabase Database, AppearanceMode Appearance)?
        OpenWorkspace(WorkspacePaths paths)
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
            return (acquired, opened, opened.ReadAppearance());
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

    public void Dispose() => lease?.Dispose();
}
