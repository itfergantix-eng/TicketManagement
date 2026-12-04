using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ITWorkboard.Core;

namespace ITWorkboard.App;

public partial class TicketEditorView : UserControl
{
    private readonly TicketService tickets;
    private readonly Action<TicketSummary> summaryChanged;
    private readonly Func<Task> close;
    private readonly Func<TicketSummary, string, Task> moveStatus;
    private TicketEditorForm form;
    private readonly ObservableCollection<ProgressNote> notes;
    private readonly List<TicketEvent> history;
    private TicketSummary current;
    private TicketFields saved;
    private bool saving;

    internal TicketEditorView(TicketService tickets, TicketDetail detail, Action<TicketSummary> summaryChanged,
        Func<Task> close, Func<TicketSummary, string, Task> moveStatus)
    {
        InitializeComponent();
        this.tickets = tickets;
        this.summaryChanged = summaryChanged;
        this.close = close;
        this.moveStatus = moveStatus;
        current = detail.Summary;
        saved = detail.Fields;
        form = new TicketEditorForm(saved);
        notes = new ObservableCollection<ProgressNote>(detail.Notes);
        history = [.. detail.History];
        BindForm();
        NotesList.ItemsSource = notes;
        AttachmentList.ItemsSource = detail.Attachments;
        UpdateHeading();
        RefreshHistory();
        NoteInput.TextChanged += (_, _) => NoteError.Text = "";
    }

    internal string TicketId => current.Id;
    internal bool IsBusy => saving;

    private void EditTicket(object sender, RoutedEventArgs e) => FocusField(nameof(TicketFields.Description));

    private async void AddAttachments(object sender, RoutedEventArgs e)
    {
        if (saving || Window.GetWindow(this) is not { } owner) return;
        var paths = AttachmentFiles.Choose(owner);
        if (paths.Length == 0) return;

        var id = TicketId;
        if (await Write(() => tickets.AddAttachments(id, AttachmentFiles.Read(paths)), "Lampiran gagal ditambahkan.", result =>
        {
            AttachmentList.ItemsSource = result.Attachments;
            ApplySummary(result.Summary);
            SetFeedback($"{paths.Length} lampiran ditambahkan.", false);
        }))
        {
            AddDetailAttachmentButton.Focus();
        }
    }

    private async void OpenAttachment(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: TicketAttachment attachment } button) return;
        button.IsEnabled = false;
        var ticketId = TicketId;
        try
        {
            var file = await Task.Run(() =>
            {
                if (!TicketAttachmentLimits.SupportsExtension(attachment.Extension))
                    throw new InvalidOperationException("Tipe lampiran tidak didukung.");
                var content = tickets.OpenAttachment(ticketId, attachment.Id);
                var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "ITWorkboard-attachments", Guid.NewGuid().ToString("N")));
                var path = Path.Combine(folder.FullName, "Lampiran" + attachment.Extension);
                File.WriteAllBytes(path, content);
                if (attachment.Extension is ".log" or ".txt")
                    return new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe")) { ArgumentList = { path } };
                return new ProcessStartInfo(path) { UseShellExecute = true };
            });
            using var viewer = Process.Start(file);
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error) || error is Win32Exception)
        {
            SetFeedback(TicketUiErrors.Message(error, "Lampiran gagal dibuka."), true);
        }
        finally
        {
            button.IsEnabled = true;
        }
    }
    internal bool HasDraft => Draft() != saved || !string.IsNullOrWhiteSpace(NoteInput.Text);

    private void BindForm()
    {
        DataContext = form;
        PriorityPicker.SelectedItem = saved.Priority;
    }

    internal void FocusFirstField() => FocusField(nameof(TicketFields.Title));

    private TicketFields Draft() => form.ToFields((TicketPriority)(PriorityPicker.SelectedItem ?? saved.Priority));

    private void CanSaveDraft(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = !saving;

    private async void SaveDraft(object sender, ExecutedRoutedEventArgs e) => await SaveChanges();
    private async void CloseByCommand(object sender, ExecutedRoutedEventArgs e) => await close();
    private async void CloseDetail(object sender, RoutedEventArgs e) => await close();

    internal async Task<TicketSummary?> SetTimelineDueDate(DateOnly? date)
    {
        var proposed = date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
        if (form.DueDate != saved.DueDate && form.DueDate != proposed &&
            MessageBox.Show(Window.GetWindow(this), "Ganti draf tanggal di detail dengan tanggal dari Timeline?",
                "Draf jatuh tempo", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            return null;
        }

        TicketSummary? updated = null;
        await Write(() => tickets.SetDueDate(TicketId, date), "Jatuh tempo gagal disimpan.", summary =>
        {
            saved = saved with { DueDate = summary.DueDate };
            form.DueDate = summary.DueDate;
            current = updated = summary;
            UpdateHeading();
            SetFeedback("Jatuh tempo diperbarui dari Timeline.", false);
        });
        return updated;
    }

    private Task<bool> SaveChanges()
    {
        var draft = Draft();
        if (draft == saved)
        {
            SetFeedback("Perubahan sudah tersimpan.", false);
            return Task.FromResult(true);
        }

        form.ClearErrors();
        return Write(() => tickets.Save(TicketId, draft), "Perubahan gagal disimpan.", summary =>
        {
            saved = draft;
            ApplySummary(summary);
            SetFeedback("Perubahan disimpan.", false);
        });
    }

    private void OpenStatusMenu(object sender, RoutedEventArgs e)
    {
        var menu = StatusButton.ContextMenu ??= new ContextMenu { PlacementTarget = StatusButton };
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        MainWindow.PopulateStatusMenu(menu, current.Status, !saving, status => moveStatus(current, status));
        menu.IsOpen = true;
    }

    internal async Task ChangeStatus(string target)
    {
        if (saving || target == current.Status) return;

        var draft = Draft();
        var dirty = draft != saved;
        var choice = dirty ? MessageBox.Show(Window.GetWindow(this),
            "Simpan perubahan detail bersama status baru? Pilih Tidak untuk membuang draf setelah status berhasil diubah.",
            "Perubahan belum disimpan", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel)
            : MessageBoxResult.No;
        if (choice == MessageBoxResult.Cancel) return;

        form.ClearErrors();
        await Write(() => tickets.ChangeStatus(TicketId, target, choice == MessageBoxResult.Yes ? draft : null),
            "Status gagal diubah.", transition =>
            {
                if (transition.Event is not { } change) return;

                if (choice == MessageBoxResult.Yes)
                {
                    saved = draft;
                }
                else if (dirty)
                {
                    form = new TicketEditorForm(saved);
                    BindForm();
                }

                history.Insert(0, change);
                ApplySummary(transition.Summary);
                RefreshHistory();
                SetFeedback($"Status diubah ke {target}.", false);
            });
        if (StatusButton.IsEnabled && Feedback.Text.StartsWith("Status diubah", StringComparison.Ordinal))
        {
            StatusButton.Focus();
        }
    }

    private async void AddNote(object sender, RoutedEventArgs e)
    {
        var body = NoteInput.Text;
        NoteError.Text = "";
        if (await Write(() => tickets.AddNote(TicketId, body), "Catatan gagal ditambahkan.", note =>
        {
            var index = 0;
            while (index < notes.Count && (notes[index].CreatedAt < note.CreatedAt ||
                (notes[index].CreatedAt == note.CreatedAt && string.CompareOrdinal(notes[index].Id, note.Id) < 0)))
            {
                index++;
            }

            notes.Insert(index, note);
            ApplySummary(current with { UpdatedAt = note.CreatedAt });
            RefreshHistory();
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

        var message = $"Pindahkan “{current.Title}” ke Sampah? Tiket dapat dipulihkan dari Pengaturan.";
        if (HasDraft)
        {
            message += " Perubahan dan catatan yang belum disimpan akan dibuang.";
        }

        if (MessageBox.Show(Window.GetWindow(this), message, "Pindah ke Sampah", MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;

        await Write(() => tickets.MoveToTrash(TicketId), "Tiket gagal dipindah ke Sampah.", ApplySummary);
    }

    private void ApplySummary(TicketSummary summary)
    {
        current = summary;
        UpdateHeading();
        summaryChanged(summary);
    }

    private void UpdateHeading()
    {
        TicketHeading.Text = current.Title;
        TicketMetadata.Text = $"{current.Id}   ·   {current.Status}   ·   Dibuat {current.CreatedAt.ToLocalTime():g}";
        var completed = current.Status == TicketStatuses.Done
            ? history.FirstOrDefault(item => item.Kind == "STATUS" && item.ToStatus == TicketStatuses.Done)
            : null;
        CompletionTime.Text = completed is null ? "" : $"Selesai {completed.OccurredAt.ToLocalTime():g}";
        CompletionTime.Visibility = completed is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private sealed record TimelineRow(string Label, DateTimeOffset Date, string Body);

    private void RefreshHistory()
    {
        var events = history.Select(item => new TimelineRow(item.Kind switch
        {
            "CREATE" => "Tiket dibuat",
            "TRASH" => "Dipindah ke Sampah",
            "RESTORE" => "Dipulihkan dari Sampah",
            "STATUS" when item.ToStatus == TicketStatuses.Done => "Pekerjaan selesai",
            "STATUS" when item.FromStatus == TicketStatuses.Done => "Tiket dibuka kembali",
            _ => "Status diubah"
        }, item.OccurredAt, item.Kind == "STATUS" ? $"{item.FromStatus} → {item.ToStatus}" : item.ToStatus));
        HistoryList.ItemsSource = events.Concat(notes.Reverse()
            .Select(note => new TimelineRow("Catatan progres", note.CreatedAt, note.Body)))
            .OrderByDescending(item => item.Date).ToArray();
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
        EditorContent.IsEnabled = TrashButton.IsEnabled = CloseButton.IsEnabled = StatusButton.IsEnabled =
            EditTicketButton.IsEnabled = !busy;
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
        if (field == nameof(TicketDetail.Attachments))
        {
            EditorContent.SelectedItem = AttachmentsTab;
            AddDetailAttachmentButton.Focus();
            return;
        }

        EditorContent.SelectedIndex = field is nameof(ProgressNote.Body) or nameof(TicketFields.KnownFacts)
            or nameof(TicketFields.Blockers) or nameof(TicketFields.ExpectedOutcome) ? 1 : 0;
        EditorContent.UpdateLayout();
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

    internal async Task<bool> ConfirmClose()
    {
        if (saving) return false;
        var owner = Window.GetWindow(this);
        if (!string.IsNullOrWhiteSpace(NoteInput.Text) && MessageBox.Show(owner,
            "Catatan baru belum ditambahkan. Buang draf catatan saat menutup?", "Catatan belum ditambahkan",
            MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK)
        {
            return false;
        }

        if (Draft() == saved) return true;
        var answer = MessageBox.Show(owner, "Simpan perubahan detail sebelum menutup? Pilih Tidak untuk membuang draf.",
            "Perubahan belum disimpan", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
        return answer switch
        {
            MessageBoxResult.Yes => await SaveChanges(),
            MessageBoxResult.No => true,
            _ => false
        };
    }
}
