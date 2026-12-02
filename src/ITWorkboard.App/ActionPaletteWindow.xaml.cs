using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ITWorkboard.App;

internal enum PaletteAction { Add, SearchBoard, Board, Reports, Handoff, Settings }

public partial class ActionPaletteWindow : Window
{
    private sealed record Choice(PaletteAction Action, string Label, string Shortcut);

    private static readonly Choice[] Choices =
    [
        new(PaletteAction.Add, "Buat tiket", "Ctrl+N"),
        new(PaletteAction.SearchBoard, "Cari tiket di Board", ""),
        new(PaletteAction.Board, "Buka Board", "Ctrl+1"),
        new(PaletteAction.Reports, "Buka Laporan", "Ctrl+2"),
        new(PaletteAction.Handoff, "Buka AI Handoff", "Ctrl+3"),
        new(PaletteAction.Settings, "Buka Pengaturan", "")
    ];

    public ActionPaletteWindow()
    {
        InitializeComponent();
        ApplyFilter();
        Loaded += (_, _) => Query.Focus();
    }

    internal PaletteAction? Chosen { get; private set; }

    private void FilterCommands(object sender, TextChangedEventArgs e)
    {
        if (Results is not null) ApplyFilter();
    }

    private void ApplyFilter()
    {
        var term = Query.Text.Trim();
        Results.ItemsSource = Choices.Where(choice => choice.Label.Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToArray();
        Results.SelectedIndex = Results.Items.Count > 0 ? 0 : -1;
        NoMatch.Visibility = Results.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void HandlePaletteKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                DialogResult = false;
                break;
            case Key.Enter:
                Choose();
                break;
            case Key.Down or Key.Up when Query.IsKeyboardFocused && Results.Items.Count > 0:
                var offset = e.Key == Key.Down ? 1 : -1;
                Results.SelectedIndex = Math.Clamp(Results.SelectedIndex + offset, 0, Results.Items.Count - 1);
                Results.ScrollIntoView(Results.SelectedItem);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void ChooseWithPointer(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject item && ItemsControl.ContainerFromElement(Results, item) is ListBoxItem)
            Choose();
    }

    private void Choose()
    {
        if (Results.SelectedItem is not Choice choice) return;
        Chosen = choice.Action;
        DialogResult = true;
    }
}
