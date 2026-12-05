using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using ITWorkboard.Core;

namespace ITWorkboard.App;

public partial class InsightsView : UserControl
{
    private Button? selectedChartButton;

    public InsightsView() => InitializeComponent();

    private async void LoadInsights(object sender, RoutedEventArgs e)
    {
        if (DataContext is not InsightsViewModel model) return;
        await model.Refresh();
        if (!IsLoaded) return;
        if (TicketResults.SelectedIndex < 0 && model.Selected is { Count: > 0 })
            TicketResults.SelectedIndex = 0;
        InsightsScroll.ScrollToTop();
    }

    private async void OpenSegmentInCanvas(object sender, RoutedEventArgs e)
    {
        if (DataContext is not InsightsViewModel model || sender is not Button { DataContext: InsightSegment segment } button
            || Window.GetWindow(this) is not MainWindow window) return;

        selectedChartButton = button;
        model.Select(segment);
        TicketResults.SelectedIndex = segment.Count > 0 ? 0 : -1;
        await window.OpenInsightInStudio(segment, segment.Tickets.FirstOrDefault()?.Id, StudioView.Canvas);
    }

    private void BackToCharts(object sender, RoutedEventArgs e)
    {
        var button = selectedChartButton is { IsVisible: true } selected ? selected : OverdueTickets;
        button.BringIntoView();
        button.Focus();
    }

    private void FocusTicketResults()
    {
        if (TicketResults.SelectedItem is { } item)
        {
            TicketResults.ScrollIntoView(item);
            if (TicketResults.ItemContainerGenerator.ContainerFromItem(item) is ListBoxItem row && row.Focus()) return;
        }

        ReturnToChart.Focus();
    }

    private async void OpenTicket(object sender, RoutedEventArgs e)
    {
        if (TicketResults.SelectedItem is TicketSummary ticket && Window.GetWindow(this) is MainWindow window)
            await window.OpenInsightTicket(ticket, FocusTicketResults, e is MouseButtonEventArgs);
    }

    private async void OpenInStudio(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: StudioView mode } && DataContext is InsightsViewModel { Selected: { } segment }
            && Window.GetWindow(this) is MainWindow window)
        {
            var ticketId = (TicketResults.SelectedItem as TicketSummary)?.Id;
            await window.OpenInsightInStudio(segment, ticketId, mode);
        }
    }

    private void OpenByKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || TicketResults.SelectedItem is null) return;
        e.Handled = true;
        OpenTicket(sender, e);
    }

    private void OpenByDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source &&
            ItemsControl.ContainerFromElement(TicketResults, source) is ListBoxItem)
        {
            e.Handled = true;
            OpenTicket(sender, e);
        }
    }

    private void LiveFeedback(object sender, DataTransferEventArgs e) => MainWindow.RaiseLiveRegion((UIElement)sender);
}
