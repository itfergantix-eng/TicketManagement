using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ITWorkboard.Core;
using ITWorkboard.Storage;

namespace ITWorkboard.App;

public partial class HandoffView : UserControl
{
    public HandoffView() => InitializeComponent();

    private void OpenHandoff(object sender, RoutedEventArgs e)
    {
        if (DataContext is HandoffViewModel model) model.Open();
    }

    private void CopyMarkdown(object sender, RoutedEventArgs e)
    {
        if (DataContext is not HandoffViewModel { Payload: { } payload } model) return;

        model.Feedback = OutputTransfer.TryCopy(payload.Content)
            ? "Markdown handoff disalin."
            : "Clipboard sedang tidak tersedia. Coba salin lagi.";
    }

    private async void ExportMarkdown(object sender, RoutedEventArgs e)
    {
        if (DataContext is not HandoffViewModel { CanExport: true, Payload: { } payload } model) return;

        var destination = OutputTransfer.ChooseDestination(Window.GetWindow(this), payload.FileName, ".md", "Markdown (*.md)|*.md");
        if (destination is null) return;
        if (!ReferenceEquals(payload, model.Payload))
        {
            model.Feedback = "Pratinjau berubah. Periksa kembali sebelum ekspor.";
            return;
        }
        if (!string.Equals(Path.GetExtension(destination), ".md", StringComparison.OrdinalIgnoreCase))
        {
            model.Feedback = "Gunakan ekstensi .md untuk ekspor Markdown.";
            return;
        }

        await SavePayload(model, payload, destination);
    }

    private static async Task SavePayload(HandoffViewModel model, HandoffPayload payload, string destination)
    {
        model.IsExporting = true;
        try
        {
            await Task.Run(() => AtomicExport.WriteText(destination, payload.Content, utf8Bom: false));
            model.Feedback = "File handoff disimpan.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            model.Feedback = "File handoff gagal disimpan. Periksa tujuan ekspor, lalu coba lagi.";
        }
        finally
        {
            model.IsExporting = false;
        }
    }

    private void LiveFeedback(object sender, DataTransferEventArgs e) => MainWindow.RaiseLiveRegion((UIElement)sender);
}
