using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ITWorkboard.Core;

namespace ITWorkboard.App;

public partial class TicketEditorWindow : Window
{
    private readonly TicketService tickets;
    private readonly TicketDetail detail;
    private readonly TicketEditorForm form;
    private readonly ObservableCollection<ProgressNote> notes;
    private TicketFields saved;
    private bool saving;
    private bool closeApproved;

    internal TicketEditorWindow(TicketService tickets, TicketDetail detail)
    {
        InitializeComponent();
        this.tickets = tickets;
        this.detail = detail;
        saved = detail.Fields;
        form = new TicketEditorForm(saved);
        notes = new ObservableCollection<ProgressNote>(detail.Notes);
        DataContext = form;
        PriorityPicker.SelectedItem = saved.Priority;
        NotesList.ItemsSource = notes;
        TicketHeading.Text = saved.Title;
        TicketMetadata.Text = $"{detail.Summary.Id}   ·   {detail.Summary.Status}   ·   Dibuat {detail.Summary.CreatedAt.ToLocalTime():g}";
        Loaded += (_, _) => FocusField(nameof(TicketFields.Title));
        NoteInput.TextChanged += (_, _) => NoteError.Text = "";
    }

    public TicketSummary? Updated { get; private set; }

    private TicketFields Draft() => form.ToFields((TicketPriority)(PriorityPicker.SelectedItem ?? saved.Priority));

    private void CanSaveDraft(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = !saving;

    private async void SaveDraft(object sender, ExecutedRoutedEventArgs e) => await SaveChanges();

    private Task<bool> SaveChanges()
    {
        var draft = Draft();
        if (draft == saved)
        {
            SetFeedback("Perubahan sudah tersimpan.", false);
            return Task.FromResult(true);
        }

        form.ClearErrors();
        return Write(() => tickets.Save(detail.Summary.Id, draft), "Perubahan gagal disimpan.", summary =>
        {
            saved = draft;
            Updated = summary;
            TicketHeading.Text = summary.Title;
            SetFeedback("Perubahan disimpan.", false);
        });
    }

    private async void AddNote(object sender, RoutedEventArgs e)
    {
        var body = NoteInput.Text;
        NoteError.Text = "";
        if (await Write(() => tickets.AddNote(detail.Summary.Id, body), "Catatan gagal ditambahkan.", note =>
        {
            var index = 0;
            while (index < notes.Count && (notes[index].CreatedAt < note.CreatedAt ||
                (notes[index].CreatedAt == note.CreatedAt && string.CompareOrdinal(notes[index].Id, note.Id) < 0)))
            {
                index++;
            }

            notes.Insert(index, note);
            Updated = (Updated ?? detail.Summary) with { UpdatedAt = note.CreatedAt };
            NoteInput.Clear();
            SetFeedback("Catatan ditambahkan.", false);
        }))
        {
            NoteInput.Focus();
        }
    }

    private async void MoveToTrash(object sender, RoutedEventArgs e)
    {
        if (saving) return;

        var persisted = Updated ?? detail.Summary;
        var message = $"Pindahkan “{persisted.Title}” ke Sampah? Tiket dapat dipulihkan dari Pengaturan.";
        if (Draft() != saved || !string.IsNullOrWhiteSpace(NoteInput.Text))
        {
            message += " Perubahan dan catatan yang belum disimpan akan dibuang.";
        }

        if (MessageBox.Show(this, message, "Pindah ke Sampah", MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;

        if (await Write(() => tickets.MoveToTrash(persisted.Id), "Tiket gagal dipindah ke Sampah.",
            summary => Updated = summary))
        {
            closeApproved = true;
            DialogResult = true;
        }
    }

    private async Task<bool> Write<T>(Func<T> action, string fallback, Action<T> onSuccess)
    {
        if (saving) return false;

        SetBusy(true);
        SetFeedback("Menyimpan…", false);
        T result;
        try
        {
            result = await Task.Run(action);
        }
        catch (TicketInputException error)
        {
            if (error.Field == nameof(ProgressNote.Body))
            {
                NoteError.Text = error.Message;
            }
            else
            {
                form.SetError(error);
            }
            SetFeedback(error.Message, true);
            _ = Dispatcher.BeginInvoke(() => FocusField(error.Field));
            return false;
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            SetFeedback(TicketUiErrors.Message(error, fallback), true);
            return false;
        }
        finally
        {
            SetBusy(false);
        }

        onSuccess(result);
        return true;
    }

    private void SetBusy(bool busy)
    {
        saving = busy;
        EditorContent.IsEnabled = TrashButton.IsEnabled = CloseButton.IsEnabled = !busy;
        CommandManager.InvalidateRequerySuggested();
    }

    private void SetFeedback(string text, bool error)
    {
        Feedback.SetResourceReference(TextBlock.ForegroundProperty, error ? "DangerTextBrush" : "TextMutedBrush");
        Feedback.Text = text;
        MainWindow.RaiseLiveRegion(Feedback);
    }

    private void FocusField(string field)
    {
        var control = field switch
        {
            nameof(TicketFields.Priority) => PriorityPicker,
            nameof(ProgressNote.Body) => (Control)NoteInput,
            _ => FindField(EditorContent, field)
        };
        control?.Focus();
        control?.BringIntoView();
    }

    private static TextBox? FindField(DependencyObject visual, string field)
    {
        if (visual is TextBox entry && Equals(entry.Tag, field)) return entry;
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(visual); index++)
        {
            if (FindField(VisualTreeHelper.GetChild(visual, index), field) is { } found) return found;
        }
        return null;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (saving)
        {
            e.Cancel = true;
            return;
        }

        if (closeApproved) return;

        if (!string.IsNullOrWhiteSpace(NoteInput.Text) && MessageBox.Show(this,
            "Catatan baru belum ditambahkan. Buang draf catatan saat menutup?", "Catatan belum ditambahkan",
            MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK)
        {
            e.Cancel = true;
            return;
        }

        if (Draft() == saved) return;

        var answer = MessageBox.Show(this, "Simpan perubahan detail sebelum menutup? Pilih Tidak untuk membuang draf.",
            "Perubahan belum disimpan", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
        e.Cancel = answer != MessageBoxResult.No;
        if (answer == MessageBoxResult.Yes)
        {
            Dispatcher.BeginInvoke(async () =>
            {
                if (await SaveChanges())
                {
                    closeApproved = true;
                    Close();
                }
            });
        }
    }
}
