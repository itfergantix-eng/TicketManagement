using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using ITWorkboard.Core;
using Microsoft.Win32;

namespace ITWorkboard.App;

public partial class QuickAddWindow : Window
{
    private readonly TicketService tickets;
    private readonly ObservableCollection<PendingFile> attachments = [];
    private bool saving;

    internal QuickAddWindow(TicketService tickets)
    {
        InitializeComponent();
        this.tickets = tickets;
        PendingAttachments.ItemsSource = attachments;
        Loaded += (_, _) => TitleInput.Focus();
    }

    public TicketSummary? Created { get; private set; }

    private async void SaveTicket(object sender, RoutedEventArgs e) => await SaveAsync();

    private void ChooseAttachments(object sender, RoutedEventArgs e)
    {
        const string supported = "*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif;*.pdf;*.log;*.txt";
        var dialog = new OpenFileDialog { Filter = $"Lampiran yang didukung|{supported}", Multiselect = true, CheckFileExists = true };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            var paths = attachments.Select(file => file.Path).Concat(dialog.FileNames)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var files = ValidateAttachments(paths);
            attachments.Clear();
            foreach (var file in files) attachments.Add(file);
            Feedback.Text = "";
        }
        catch (Exception error) when (error is TicketInputException || TicketUiErrors.IsStorageFailure(error))
        {
            Feedback.Text = error is TicketInputException ? error.Message : "Lampiran tidak dapat dibaca. Pilih file yang bisa diakses.";
            MainWindow.RaiseLiveRegion(Feedback);
        }
    }

    private void RemoveAttachment(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: PendingFile file })
        {
            attachments.Remove(file);
            AddAttachmentButton.Focus();
            Feedback.Text = "";
        }
    }

    private static PendingFile[] ValidateAttachments(string[] paths)
    {
        if (paths.Length > TicketAttachmentLimits.FileCount)
            throw new TicketInputException(nameof(TicketDetail.Attachments), "Pilih maksimal 5 lampiran.");
        var files = paths.Select(path =>
        {
            var file = new FileInfo(path);
            if (!TicketAttachmentLimits.SupportsExtension(file.Extension.ToLowerInvariant()) ||
                file.Length is 0 or > TicketAttachmentLimits.FileBytes)
                throw new TicketInputException(nameof(TicketDetail.Attachments), $"Gunakan tipe yang didukung dan ukuran 1 byte–10 MiB untuk {file.Name}.");
            return new PendingFile(file.FullName, file.Name, file.Length);
        }).ToArray();
        if (files.Sum(file => file.Size) > TicketAttachmentLimits.TotalBytes)
            throw new TicketInputException(nameof(TicketDetail.Attachments), "Ukuran total lampiran melebihi 25 MiB.");
        return files;
    }

    private static NewTicketAttachment[] ReadAttachments(string[] paths)
    {
        var files = ValidateAttachments(paths);
        return files.Select(file =>
        {
            using var input = new FileStream(file.Path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (input.Length != file.Size)
                throw new TicketInputException(nameof(TicketDetail.Attachments), $"Ukuran {file.FileName} berubah. Coba simpan lagi.");
            var content = new byte[(int)file.Size];
            input.ReadExactly(content);
            return new NewTicketAttachment(file.FileName, content);
        }).ToArray();
    }

    private async Task SaveAsync()
    {
        if (saving) return;

        var title = TitleInput.Text;
        var description = DescriptionInput.Text;
        var context = ContextInput.Text;
        var paths = attachments.Select(file => file.Path).ToArray();
        Control focus = TitleInput;
        saving = true;
        TitleInput.IsReadOnly = DescriptionInput.IsReadOnly = ContextInput.IsReadOnly = true;
        SaveButton.IsEnabled = CancelButton.IsEnabled = false;
        AddAttachmentButton.IsEnabled = PendingAttachments.IsEnabled = false;
        Feedback.Text = "";
        AutomationProperties.SetHelpText(TitleInput, "");
        AutomationProperties.SetHelpText(DescriptionInput, "");
        AutomationProperties.SetHelpText(ContextInput, "");
        AutomationProperties.SetHelpText(AddAttachmentButton, "");
        try
        {
            Created = await Task.Run(() => tickets.Create(title, description, context, ReadAttachments(paths)));
        }
        catch (TicketInputException error)
        {
            Feedback.Text = error.Message;
            focus = error.Field switch
            {
                nameof(TicketFields.Description) => DescriptionInput,
                nameof(TicketFields.KnownFacts) => ContextInput,
                nameof(TicketDetail.Attachments) => AddAttachmentButton,
                _ => TitleInput
            };
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            Feedback.Text = TicketUiErrors.Message(error, "Tiket gagal disimpan.");
        }
        finally
        {
            saving = false;
            TitleInput.IsReadOnly = DescriptionInput.IsReadOnly = ContextInput.IsReadOnly = false;
            SaveButton.IsEnabled = CancelButton.IsEnabled = true;
            AddAttachmentButton.IsEnabled = PendingAttachments.IsEnabled = true;
        }

        if (Created is not null)
        {
            DialogResult = true;
        }
        else
        {
            AutomationProperties.SetHelpText(focus, Feedback.Text);
            focus.Focus();
            MainWindow.RaiseLiveRegion(Feedback);
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (saving)
        {
            e.Cancel = true;
            return;
        }

        if (Created is not null || (string.IsNullOrWhiteSpace(TitleInput.Text) &&
            string.IsNullOrWhiteSpace(DescriptionInput.Text) && string.IsNullOrWhiteSpace(ContextInput.Text) && attachments.Count == 0)) return;

        var answer = MessageBox.Show(this, "Simpan draf tiket sebelum menutup? Pilih Tidak untuk membuang draf.",
            "Draf tiket", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
        e.Cancel = answer != MessageBoxResult.No;
        if (answer == MessageBoxResult.Yes) Dispatcher.BeginInvoke(async () => await SaveAsync());
    }

    private sealed record PendingFile(string Path, string FileName, long Size);
}
