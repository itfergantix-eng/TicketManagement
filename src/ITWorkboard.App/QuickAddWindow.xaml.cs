using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using ITWorkboard.Core;

namespace ITWorkboard.App;

public partial class QuickAddWindow : Window
{
    private readonly TicketService tickets;
    private readonly ObservableCollection<AttachmentFiles.PendingFile> attachments = [];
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
        var selected = AttachmentFiles.Choose(this);
        if (selected.Length == 0) return;

        try
        {
            var paths = attachments.Select(file => file.Path).Concat(selected)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var files = AttachmentFiles.Validate(paths);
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
        if (sender is Button { DataContext: AttachmentFiles.PendingFile file })
        {
            attachments.Remove(file);
            AddAttachmentButton.Focus();
            Feedback.Text = "";
        }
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
            Created = await Task.Run(() => tickets.Create(title, description, context, AttachmentFiles.Read(paths)));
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

}
