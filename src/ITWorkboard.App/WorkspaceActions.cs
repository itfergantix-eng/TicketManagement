using System.IO;
using System.Text.Json;
using System.Windows;
using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Win32;

namespace ITWorkboard.App;

public partial class MainWindow
{
    private bool isMaintaining;
    private const string Databases = "Backup SQLite (*.db)|*.db";
    private const string JsonFiles = "Ekspor IT Workboard (*.json)|*.json";
    private const string TextFiles = "Catatan Notepad (*.txt)|*.txt";
    private bool CanMaintain => !isMaintaining && !model.IsStarting && !model.IsSavingAppearance &&
        !model.IsTicketBusy && !model.IsExporting && editor?.IsBusy != true;

    private async void SaveWorkspaceBackup(object sender, RoutedEventArgs e) =>
        await ExportWorkspace(json: false);

    private async void ExportWorkspaceJson(object sender, RoutedEventArgs e) =>
        await ExportWorkspace(json: true);

    private async Task ExportWorkspace(bool json)
    {
        if (!CanMaintain || model.Database is not { } database) return;
        var extension = json ? ".json" : ".db";
        var file = OutputTransfer.ChooseDestination(this, $"it-workboard-{DateTime.Today:yyyy-MM-dd}{extension}",
            extension, json ? JsonFiles : Databases);
        if (file is null) return;
        if (!string.Equals(Path.GetExtension(file), extension, StringComparison.OrdinalIgnoreCase))
        {
            model.DataFeedback = $"Gunakan ekstensi {extension}.";
            return;
        }
        await RunMaintenance(async () =>
        {
            await Task.Run(() =>
            {
                if (json) database.ExportJson(file);
                else database.CreateBackup(file);
            });
            if (!json) model.BackupStatus = $"Backup manual terverifikasi {DateTime.Now:g}.";
            model.DataFeedback = json ? "Ekspor JSON disimpan." : "Backup SQLite terverifikasi dan disimpan.";
        }, "File gagal disimpan. Periksa lokasi dan ruang tersedia.");
    }

    private async void RestoreWorkspaceBackup(object sender, RoutedEventArgs e) => await RestoreWorkspace(false, false);
    private async void RestoreWorkspaceJson(object sender, RoutedEventArgs e) => await RestoreWorkspace(true, false);
    private async void RecoverWorkspaceBackup(object sender, RoutedEventArgs e) => await RestoreWorkspace(false, true);

    private async Task RestoreWorkspace(bool json, bool recovery)
    {
        if (!CanMaintain || (!recovery && model.Database is null)) return;
        var file = PickSource(json ? JsonFiles : Databases, model.BackupPath);
        if (file is not null) await RestoreFromFile(file, json, recovery);
    }

    private async Task RestoreFromFile(string file, bool json, bool recovery)
    {
        if (!await TryCloseDetail()) return;
        var database = recovery ? new WorkboardDatabase(model.ResolvePaths()) : model.Database!;
        string? quarantine = null;
        await RunMaintenance(async () =>
        {
            using var preview = await Task.Run(() => database.PreviewRestore(file, json));
            var info = preview.Info;
            var message = $"{info.Tickets} tiket dan {info.Notes} catatan · {info.SavedAt.LocalDateTime:g}.\n\n" +
                (recovery ? "Pindahkan data rusak ke karantina dan pasang backup ini?" :
                    "Ganti seluruh data workspace setelah membuat backup pra-restore?");
            if (!ConfirmMaintenance(message, "Konfirmasi pemulihan")) return;
            if (recovery)
            {
                quarantine = await Task.Run(() =>
                {
                    using var workspace = WorkspaceLease.TryAcquire(model.ResolvePaths())
                        ?? throw new InvalidOperationException("Workspace sudah terbuka di jendela lain.");
                    return database.Recover(preview);
                });
            }
            else
            {
                await Task.Run(() => database.Restore(preview));
                await model.ReloadData(afterMutation: true);
                model.DataFeedback = "Workspace dipulihkan. Backup sebelumnya ada di folder backup.";
            }
        }, "Pemulihan gagal. Periksa format, integritas, dan akses file.", recovery);
        if (quarantine is not null)
        {
            await model.InitializeCommand.ExecuteAsync(null);
            model.DataFeedback = $"Workspace dipulihkan. Data lama disimpan di {quarantine}.";
        }
    }

    private async void ImportNotepadFile(object sender, RoutedEventArgs e)
    {
        if (!CanMaintain || model.Database is not { } database) return;
        var file = PickSource(TextFiles, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        if (file is null) return;
        await PreviewAndImportNotepad(database, file);
    }

    private async Task PreviewAndImportNotepad(WorkboardDatabase database, string file)
    {
        if (!await TryCloseDetail()) return;
        await RunMaintenance(async () =>
        {
            var (document, duplicates) = await Task.Run(() => (NotepadDocument.Open(file), database.ImportedNotepadEntries()));
            if (document.Blocks.Count == 0)
            {
                model.DataFeedback = "File catatan kosong.";
                return;
            }
            var dialog = new NotepadImportWindow(document, duplicates) { Owner = this };
            IsEnabled = true;
            bool? accepted;
            try { accepted = dialog.ShowDialog(); }
            finally { IsEnabled = false; }
            if (accepted != true) return;

            var entries = dialog.SelectedEntries;
            var result = await Task.Run(() => database.ImportNotepad(document, entries, DateTimeOffset.UtcNow));
            await model.ReloadData(afterMutation: true);
            model.DataFeedback = $"{result.Count} tiket ditambahkan. Backup pra-impor tersimpan.";
        }, "Impor catatan gagal. Periksa format UTF-8, pilihan, dan akses penyimpanan.");
    }

    private async void ReviewNotepadDates(object sender, RoutedEventArgs e)
    {
        if (!CanMaintain || model.Database is not { } database) return;
        await RunMaintenance(async () =>
        {
            var pending = await Task.Run(database.PendingNotepadCompletions);
            if (pending.Count == 0)
            {
                model.DataFeedback = "Tidak ada tanggal penyelesaian Notepad yang perlu ditinjau.";
                return;
            }
            var dialog = new CompletionDateWindow(pending) { Owner = this };
            IsEnabled = true;
            bool? accepted;
            try { accepted = dialog.ShowDialog(); }
            finally { IsEnabled = false; }
            if (accepted != true) return;
            await Task.Run(() => database.ConfirmNotepadCompletion(dialog.TicketId, dialog.Date));
            await model.RefreshCompletionDates();
            model.DataFeedback = "Tanggal selesai disimpan. Laporan periode dapat memuat penyelesaian ini.";
        }, "Tanggal penyelesaian gagal disimpan.");
    }

    private string? PickSource(string filter, string location)
    {
        var dialog = new OpenFileDialog
        {
            Filter = filter,
            CheckFileExists = true,
            InitialDirectory = Directory.Exists(location) ? location : ""
        };
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    private bool ConfirmMaintenance(string message, string title)
    {
        IsEnabled = true;
        try { return MessageBox.Show(this, message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
                     == MessageBoxResult.Yes; }
        finally { IsEnabled = false; }
    }

    private async Task RunMaintenance(Func<Task> action, string failure, bool recovery = false)
    {
        isMaintaining = true;
        IsEnabled = false;
        model.DataFeedback = "";
        try { await action(); }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error) ||
            error is JsonException or InvalidDataException or ArgumentException or TicketInputException)
        {
            var feedback = error is InvalidDataException or TicketInputException or InvalidOperationException
                ? error.Message : failure;
            if (recovery)
            {
                model.StartupMessage = feedback;
                model.CanRetry = true;
            }
            else model.DataFeedback = feedback;
        }
        finally
        {
            IsEnabled = true;
            isMaintaining = false;
        }
    }
}
