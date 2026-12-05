using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ITWorkboard.Core;

namespace ITWorkboard.App;

public partial class StudioTimelineView : UserControl
{
    public StudioTimelineView() => InitializeComponent();

    private void SelectTicket(object sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(sender, e.OriginalSource) && e.AddedItems.Count > 0 &&
            e.AddedItems[0] is TicketSummary ticket && DataContext is ShellViewModel model &&
            ticket.Id != model.SelectedTicket?.Id)
        {
            model.SelectedTicket = ticket;
            if (model.IsCanvasView && Window.GetWindow(this) is MainWindow window)
                window.FocusBoardSelection(moveFocus: false);
        }
    }

    private async void OpenByKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not ListBox { SelectedItem: TicketSummary ticket } ||
            Window.GetWindow(this) is not MainWindow window) return;
        e.Handled = true;
        await window.OpenTimelineTicket(ticket, byPointer: false);
    }

    private async void OpenByDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source &&
            ItemsControl.ContainerFromElement((ListBox)sender, source) is ListBoxItem { DataContext: TicketSummary ticket } &&
            Window.GetWindow(this) is MainWindow window)
        {
            e.Handled = true;
            await window.OpenTimelineTicket(ticket, byPointer: true);
        }
    }

    private void PickDay(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: TimelineDayView day } || DataContext is not ShellViewModel { SelectedTicket: not null }) return;
        TimelineDateInput.SetCurrentValue(TextBox.TextProperty, day.Day.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        TimelineDateInput.Focus();
    }

    private void ShowTicketWeek(object sender, RoutedEventArgs e)
    {
        if (DataContext is ShellViewModel { SelectedTicket: { } ticket } model &&
            TimelineWeek.DueDateOf(ticket) is { } date && Window.GetWindow(this) is MainWindow window)
        {
            model.Timeline.ShowDate(date);
            window.FocusBoardSelection(moveFocus: false);
        }
    }

    private void OnDateInputChanged(object sender, TextChangedEventArgs e)
    {
        if (DateError is not null) DateError.Text = "";
    }

    private void OnDateTicketChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        ((TextBox)sender).Text = (e.NewValue as TicketSummary)?.DueDate ?? "";
        if (DateError is not null) DateError.Text = "";
    }

    private async void SaveDate(object sender, RoutedEventArgs e)
    {
        if (!DateOnly.TryParseExact(TimelineDateInput.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date))
        {
            DateError.Text = "Gunakan tanggal valid dengan format YYYY-MM-DD.";
            MainWindow.RaiseLiveRegion(DateError);
            TimelineDateInput.Focus();
            return;
        }
        await Schedule(date);
    }

    private async void ClearDate(object sender, RoutedEventArgs e) => await Schedule(null);

    private Task Schedule(DateOnly? date)
    {
        if (DataContext is ShellViewModel { SelectedTicket: { } ticket } && Window.GetWindow(this) is MainWindow window)
            return window.ScheduleTimelineTicket(ticket, date);
        return Task.CompletedTask;
    }
}
