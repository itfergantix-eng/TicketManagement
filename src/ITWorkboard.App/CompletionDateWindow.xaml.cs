using System.Globalization;
using System.Windows;
using ITWorkboard.Storage;

namespace ITWorkboard.App;

public partial class CompletionDateWindow : Window
{
    public CompletionDateWindow(IReadOnlyList<PendingNotepadCompletion> items)
    {
        InitializeComponent();
        TicketPicker.ItemsSource = items;
        TicketPicker.SelectedIndex = 0;
    }

    public string TicketId { get; private set; } = "";
    public DateOnly Date { get; private set; }

    private void SaveDate(object sender, RoutedEventArgs e)
    {
        if (TicketPicker.SelectedValue is not string ticketId ||
            !DateOnly.TryParseExact(DateInput.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            Feedback.Text = "Pilih tiket dan masukkan tanggal selesai yang valid.";
            return;
        }
        TicketId = ticketId;
        Date = date;
        DialogResult = true;
    }
}
