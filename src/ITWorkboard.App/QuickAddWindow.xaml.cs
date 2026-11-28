using System.ComponentModel;
using System.Windows;
using ITWorkboard.Core;

namespace ITWorkboard.App;

public partial class QuickAddWindow : Window
{
    private readonly TicketService tickets;
    private bool saving;

    internal QuickAddWindow(TicketService tickets)
    {
        InitializeComponent();
        this.tickets = tickets;
        Loaded += (_, _) => TitleInput.Focus();
    }

    public TicketSummary? Created { get; private set; }

    private async void SaveTicket(object sender, RoutedEventArgs e) => await SaveAsync();

    private async Task SaveAsync()
    {
        if (saving) return;

        var title = TitleInput.Text;
        saving = true;
        TitleInput.IsReadOnly = true;
        SaveButton.IsEnabled = CancelButton.IsEnabled = false;
        Feedback.Text = "";
        try
        {
            Created = await Task.Run(() => tickets.Create(title));
        }
        catch (TicketInputException error)
        {
            Feedback.Text = error.Message;
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            Feedback.Text = TicketUiErrors.Message(error, "Tiket gagal disimpan.");
        }
        finally
        {
            saving = false;
            TitleInput.IsReadOnly = false;
            SaveButton.IsEnabled = CancelButton.IsEnabled = true;
        }

        if (Created is not null)
        {
            DialogResult = true;
        }
        else
        {
            System.Windows.Automation.AutomationProperties.SetHelpText(TitleInput, Feedback.Text);
            TitleInput.Focus();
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

        if (Created is not null || string.IsNullOrWhiteSpace(TitleInput.Text)) return;

        var answer = MessageBox.Show(this, "Simpan draf tiket sebelum menutup? Pilih Tidak untuk membuang draf.",
            "Draf tiket", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
        e.Cancel = answer != MessageBoxResult.No;
        if (answer == MessageBoxResult.Yes) Dispatcher.BeginInvoke(async () => await SaveAsync());
    }
}
