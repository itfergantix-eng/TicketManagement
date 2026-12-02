using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace ITWorkboard.App;

public partial class MainWindow
{
    public static RoutedUICommand OpenPaletteCommand { get; } = new("Palet perintah", nameof(OpenPaletteCommand), typeof(MainWindow));

    private void CanOpenPalette(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = CanUseTickets && PageViewport.IsEnabled;

    private void OpenPalette(object sender, ExecutedRoutedEventArgs e)
    {
        var palette = new ActionPaletteWindow { Owner = this };
        if (palette.ShowDialog() != true) return;

        switch (palette.Chosen)
        {
            case PaletteAction.Add:
                if (ApplicationCommands.New.CanExecute(null, this)) ApplicationCommands.New.Execute(null, this);
                break;
            case PaletteAction.SearchBoard:
                model.SelectedPage = WorkboardPage.Board;
                Dispatcher.BeginInvoke(() =>
                {
                    if (ApplicationCommands.Find.CanExecute(null, this)) ApplicationCommands.Find.Execute(null, this);
                }, DispatcherPriority.Input);
                break;
            case PaletteAction.Board:
                model.SelectedPage = WorkboardPage.Board;
                break;
            case PaletteAction.Reports:
                model.SelectedPage = WorkboardPage.Reports;
                break;
            case PaletteAction.Handoff:
                model.SelectedPage = WorkboardPage.Handoff;
                break;
            case PaletteAction.Settings:
                model.SelectedPage = WorkboardPage.Settings;
                break;
        }
    }
}
