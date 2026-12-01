using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Win32;

namespace ITWorkboard.App;

public partial class ReportsView : UserControl
{
    public ReportsView() => InitializeComponent();

    private void OpenReport(object sender, RoutedEventArgs e)
    {
        if (DataContext is ReportsViewModel model) model.Open();
    }

    private void CopyText(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ReportsViewModel { Payload: { Format: ReportFormat.Text } payload } model) return;

        try
        {
            Clipboard.SetText(payload.Content, TextDataFormat.UnicodeText);
            model.Feedback = "Teks laporan disalin.";
        }
        catch (ExternalException)
        {
            model.Feedback = "Clipboard sedang tidak tersedia. Coba salin lagi.";
        }
    }

    private async void ExportFile(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ReportsViewModel { CanExport: true, Payload: { } payload } model) return;

        var csv = payload.Format == ReportFormat.Csv;
        var extension = csv ? ".csv" : ".md";
        var dialog = new SaveFileDialog
        {
            FileName = payload.FileName,
            DefaultExt = extension,
            Filter = csv ? "CSV (*.csv)|*.csv" : "Markdown (*.md)|*.md",
            AddExtension = true,
            OverwritePrompt = true,
            CheckPathExists = true
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        if (!ReferenceEquals(payload, model.Payload))
        {
            model.Feedback = "Pratinjau berubah. Periksa kembali sebelum ekspor.";
            return;
        }
        if (!string.Equals(Path.GetExtension(dialog.FileName), extension, StringComparison.OrdinalIgnoreCase))
        {
            model.Feedback = $"Gunakan ekstensi {extension} untuk format ini.";
            return;
        }

        await SavePayload(model, payload, dialog.FileName);
    }

    private static async Task SavePayload(ReportsViewModel model, ReportPayload payload, string destination)
    {
        model.IsExporting = true;
        try
        {
            await Task.Run(() => AtomicExport.WriteText(destination, payload.Content, payload.Format == ReportFormat.Csv));
            model.Feedback = "File laporan disimpan.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            model.Feedback = "File laporan gagal disimpan. Periksa tujuan ekspor, lalu coba lagi.";
        }
        finally
        {
            model.IsExporting = false;
        }
    }

    private void LiveFeedback(object sender, DataTransferEventArgs e) => MainWindow.RaiseLiveRegion((UIElement)sender);
}
