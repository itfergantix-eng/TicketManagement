using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ITWorkboard.Core;
using ITWorkboard.Storage;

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

        model.Feedback = OutputTransfer.TryCopy(payload.Content)
            ? "Teks laporan disalin."
            : "Clipboard sedang tidak tersedia. Coba salin lagi.";
    }

    private async void ExportFile(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ReportsViewModel { CanExport: true, Payload: { } payload } model) return;

        var csv = payload.Format == ReportFormat.Csv;
        var extension = csv ? ".csv" : ".md";
        var destination = OutputTransfer.ChooseDestination(Window.GetWindow(this), payload.FileName, extension,
            csv ? "CSV (*.csv)|*.csv" : "Markdown (*.md)|*.md");
        if (destination is null) return;
        if (!ReferenceEquals(payload, model.Payload))
        {
            model.Feedback = "Pratinjau berubah. Periksa kembali sebelum ekspor.";
            return;
        }
        if (!string.Equals(Path.GetExtension(destination), extension, StringComparison.OrdinalIgnoreCase))
        {
            model.Feedback = $"Gunakan ekstensi {extension} untuk format ini.";
            return;
        }

        await SavePayload(model, payload, destination);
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
