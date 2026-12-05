using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ITWorkboard.Core;

namespace ITWorkboard.App;

public partial class MainWindow
{
    private TicketEditorView? editor;
    private WorkboardPage detailPage;
    private Action? detailReturnFocus;
    private bool windowCloseApproved;
    private Point dragOrigin;
    private Point dragAnchor;
    private CardDrag? pendingDrag;
    private CardDrag? activeDrag;
    private Border? highlightedColumn;
    private double sourceCardOpacity;

    private sealed record CardDrag(TicketSummary Ticket, ListBoxItem Card);

    private void ShowDetail(TicketService tickets, TicketDetail detail, bool byPointer, WorkboardPage page, Action? returnFocus)
    {
        editor = new TicketEditorView(tickets, detail, OnDetailSummaryChanged, CloseDetailFromEditor, ChangeStatus);
        detailPage = page;
        detailReturnFocus = returnFocus;
        DetailContent.Content = editor;
        LayoutDetail();
        if (byPointer) WorkspaceMotion.Enter(DetailSurface, DetailOffset);
        if (model.SelectedPage == page) _ = Dispatcher.BeginInvoke(editor.FocusFirstField);
    }

    private void OnDetailSummaryChanged(TicketSummary summary)
    {
        _ = model.UpdateTicketLists(summary);
        if (summary.DeletedAt.HasValue)
        {
            var message = $"Tiket {summary.Id} dipindah ke Sampah.";
            if (detailPage == WorkboardPage.Insights) model.InsightsTicketFeedback = message;
            else model.TicketFeedback = message;
            ClearDetail();
        }
    }

    private async Task<bool> TryCloseDetail()
    {
        if (editor is null) return true;
        if (!await editor.ConfirmClose()) return false;

        ClearDetail();
        return true;
    }

    private void ClearDetail()
    {
        editor = null;
        detailReturnFocus = null;
        DetailContent.Content = null;
        LayoutDetail();
    }

    private async Task CloseDetailFromEditor()
    {
        var returnFocus = detailReturnFocus;
        if (await TryCloseDetail())
        {
            if (model.SelectedPage == WorkboardPage.Insights) returnFocus?.Invoke();
            else FocusBoardSelection();
        }
    }

    private async void CloseDetailOverlay(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        await CloseDetailFromEditor();
    }

    private async void ConfirmWindowClosing(object? sender, CancelEventArgs e)
    {
        if (isMaintaining || model.IsStarting || model.IsBackingUp || model.IsSavingAppearance ||
            model.IsTicketBusy || model.IsExporting || editor?.IsBusy == true)
        {
            e.Cancel = true;
            return;
        }

        if (windowCloseApproved || editor?.HasDraft != true) return;

        e.Cancel = true;
        if (await TryCloseDetail())
        {
            windowCloseApproved = true;
            _ = Dispatcher.BeginInvoke(Close);
        }
    }

    private void LayoutDetail()
    {
        var show = editor is not null && model.SelectedPage == detailPage;
        var docked = show && ActualWidth >= 1440;
        var overlay = show && !docked;
        Grid.SetColumn(DetailSurface, docked ? 1 : 0);
        DetailColumn.Width = new GridLength(docked ? 420 : 0);
        DetailSurface.Width = overlay ? 520 : double.NaN;
        DetailSurface.MaxWidth = overlay && PageViewport.ActualWidth > 0
            ? PageViewport.ActualWidth : double.PositiveInfinity;
        DetailSurface.HorizontalAlignment = overlay ? HorizontalAlignment.Right : HorizontalAlignment.Stretch;
        DetailSurface.Margin = docked ? new Thickness(14, 0, 0, 0) : new Thickness(0);
        DetailSurface.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        DetailShade.Visibility = overlay ? Visibility.Visible : Visibility.Collapsed;
        PageViewport.IsEnabled = !overlay;
        KeyboardNavigation.SetTabNavigation(DetailSurface,
            overlay ? KeyboardNavigationMode.Cycle : KeyboardNavigationMode.Continue);
    }

    private void SelectBoardTicket(object sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(sender, e.OriginalSource) && e.AddedItems.Count > 0 && e.AddedItems[0] is TicketSummary selected)
        {
            model.SelectedTicket = selected;
        }
    }

    private void SelectStudioTableTicket(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, e.OriginalSource) || e.AddedItems.Count == 0 ||
            e.AddedItems[0] is not TicketSummary selected || selected.Id == model.SelectedTicket?.Id) return;

        model.SelectedTicket = selected;
        if (!model.IsCanvasView) return;
        if (TimelineWeek.DueDateOf(selected) is { } date) model.Timeline.ShowDate(date);
        FocusBoardSelection(moveFocus: false);
    }

    private static IEnumerable<T> VisualChildren<T>(DependencyObject visual) where T : DependencyObject
    {
        if (visual is T match)
        {
            yield return match;
            yield break;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(visual); i++)
        {
            foreach (var child in VisualChildren<T>(VisualTreeHelper.GetChild(visual, i))) yield return child;
        }
    }

    internal void FocusBoardSelection(bool moveFocus = true)
    {
        _ = Dispatcher.BeginInvoke(() =>
        {
            if (model.SelectedPage != WorkboardPage.Board) return;
            ListBoxItem? focusTarget = null;
            if (model.SelectedTicket is { } selected)
            {
                var lists = VisualChildren<ListBox>(PageViewport).Where(view => view.IsVisible && view.Items.Contains(selected));
                foreach (var list in lists)
                {
                    list.ScrollIntoView(selected);
                    list.UpdateLayout();
                    if (list.ItemContainerGenerator.ContainerFromItem(selected) is ListBoxItem card)
                    {
                        card.BringIntoView();
                        focusTarget ??= card;
                    }
                }
            }

            if (moveFocus) ((Control?)focusTarget ?? NavigationList).Focus();
        });
    }

    private void ShowStudioMode(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { Tag: StudioView mode } || mode == model.StudioMode) return;
        model.StudioMode = mode;
        FocusBoardSelection(moveFocus: false);
    }

    internal async Task ScheduleTimelineTicket(TicketSummary ticket, DateOnly? date)
    {
        if (!CanUseTickets || model.TicketService is not { } tickets) return;
        var activeEditor = editor?.TicketId == ticket.Id ? editor : null;
        model.IsTicketBusy = true;
        try
        {
            var summary = activeEditor is null
                ? await Task.Run(() => tickets.SetDueDate(ticket.Id, date))
                : await activeEditor.SetTimelineDueDate(date);
            if (summary is null) return;

            var reveal = model.IsTimelineVisible && model.SelectedTicket?.Id == ticket.Id;
            if (reveal && date is { } scheduled) model.Timeline.ShowDate(scheduled);
            await model.UpdateTicketLists(summary, select: false);
            model.TicketFeedback = date.HasValue
                ? $"Jatuh tempo {ticket.Id} diatur ke {summary.DueDate}."
                : $"Jatuh tempo {ticket.Id} dihapus.";
            if (reveal && model.IsTimelineVisible) FocusBoardSelection(moveFocus: false);
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            model.TicketFeedback = TicketUiErrors.Message(error, "Jatuh tempo gagal disimpan.");
        }
        finally
        {
            model.IsTicketBusy = false;
        }
    }

    internal async Task OpenInsightInStudio(InsightSegment segment, string? ticketId, StudioView view)
    {
        if (!CanUseTickets || model.SelectedPage != WorkboardPage.Insights) return;
        if (editor is not null && editor.TicketId != ticketId && !await TryCloseDetail()) return;

        model.InsightsTicketFeedback = "";
        await model.Board.OpenInsightScope(segment);
        if (model.SelectedPage != WorkboardPage.Insights || model.Board.InsightHeading != segment.Heading || model.Board.IsSearching)
            return;
        if (model.Board.QueryFailed)
        {
            model.InsightsTicketFeedback = "Pilihan tiket dari Insights gagal dibuka. Coba lagi.";
            return;
        }

        if (editor is not null && editor.TicketId == ticketId)
        {
            detailPage = WorkboardPage.Board;
            detailReturnFocus = null;
        }

        model.SelectedTicket = model.StudioTickets.FirstOrDefault(ticket => ticket.Id == ticketId);
        model.StudioMode = view;
        if (view == StudioView.Canvas && model.SelectedTicket is { } selected && TimelineWeek.DueDateOf(selected) is { } date)
            model.Timeline.ShowDate(date);
        model.SelectedPage = WorkboardPage.Board;
        if (editor is null) FocusBoardSelection();
    }

    private async Task ChangeStatus(TicketSummary ticket, string target)
    {
        if (!CanUseTickets || target == ticket.Status || model.TicketService is not { } tickets) return;

        var openEditor = editor?.TicketId == ticket.Id ? editor : null;
        model.IsTicketBusy = true;
        try
        {
            if (openEditor is not null)
            {
                await openEditor.ChangeStatus(target);
                return;
            }

            var changed = await Task.Run(() => tickets.ChangeStatus(ticket.Id, target));
            if (changed.Event is not null)
            {
                await model.UpdateTicketLists(changed.Summary);
                model.TicketFeedback = $"Tiket {ticket.Id} dipindah ke {target}.";
                FocusBoardSelection();
            }
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            model.TicketFeedback = TicketUiErrors.Message(error, "Status gagal diubah.");
        }
        finally
        {
            model.IsTicketBusy = false;
        }
    }

    private void PrepareCardStatusMenu(object sender, RoutedEventArgs e)
    {
        if (sender is not ListBoxItem card || card.ContextMenu is not null) return;

        var menu = new ContextMenu();
        AutomationProperties.SetName(menu, "Pindah status");
        card.ContextMenu = menu;
        card.DataContextChanged += (_, _) => Refresh();
        menu.Opened += (_, _) => Refresh();
        Refresh();

        void Refresh()
        {
            if (card.DataContext is TicketSummary ticket)
            {
                PopulateStatusMenu(menu, ticket.Status, CanUseTickets, status => ChangeStatus(ticket, status));
            }
        }
    }

    internal static void PopulateStatusMenu(ContextMenu menu, string current, bool enabled, Func<string, Task> move)
    {
        menu.Items.Clear();
        foreach (var status in TicketStatuses.All)
        {
            var item = new MenuItem { Header = status, IsEnabled = enabled && status != current };
            item.Click += async (_, _) => await move(status);
            menu.Items.Add(item);
        }
    }

    private void StartCardGesture(object sender, MouseButtonEventArgs e)
    {
        pendingDrag = null;
        if (!CanUseTickets || e.ClickCount != 1 || e.OriginalSource is not DependencyObject visual
            || ItemsControl.ContainerFromElement((ListBox)sender, visual)
                is not ListBoxItem { DataContext: TicketSummary ticket } card) return;

        dragOrigin = e.GetPosition(this);
        dragAnchor = e.GetPosition(card);
        pendingDrag = new CardDrag(ticket, card);
    }

    private async void EndCardGesture(object sender, MouseButtonEventArgs e)
    {
        pendingDrag = null;
        if (activeDrag is not { } candidate) return;

        e.Handled = true;
        var target = FindCardDropZone(e.GetPosition(this), candidate.Ticket)?.DataContext as BoardColumn;
        ClearCardGesture();
        if (target is not null) await ChangeStatus(candidate.Ticket, target.Status);
    }

    private void MoveCardGesture(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            ClearCardGesture();
            return;
        }

        var position = e.GetPosition(this);
        if (activeDrag is null)
        {
            if (pendingDrag is not { } candidate || !CanUseTickets) return;
            if (Math.Abs(position.X - dragOrigin.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(position.Y - dragOrigin.Y) < SystemParameters.MinimumVerticalDragDistance) return;

            pendingDrag = null;
            // Keep this Board-only gesture in WPF so the preview renders during mouse movement.
            if (!Mouse.Capture(this)) return;
            activeDrag = candidate;
            sourceCardOpacity = candidate.Card.Opacity;
            if (ShowDragPreview(candidate.Card) && !SystemParameters.HighContrast)
                candidate.Card.SetCurrentValue(OpacityProperty, sourceCardOpacity * 0.55);
        }

        e.Handled = true;
        var point = e.GetPosition(CardDragLayer);
        CardDragOffset.X = point.X - dragAnchor.X;
        CardDragOffset.Y = point.Y - dragAnchor.Y;
        HighlightColumn(FindCardDropZone(position, activeDrag.Ticket));
    }

    private bool ShowDragPreview(ListBoxItem card)
    {
        var size = card.RenderSize;
        if (size.Width <= 0 || size.Height <= 0) return false;

        var dpi = VisualTreeHelper.GetDpi(card);
        var bounds = new Rect(size);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
            drawing.DrawRectangle(new VisualBrush(card) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = bounds }, null, bounds);
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width * dpi.DpiScaleX),
            (int)Math.Ceiling(size.Height * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        CardDragImage.Source = bitmap;
        CardDragImage.Width = size.Width;
        CardDragImage.Height = size.Height;
        CardDragImage.Visibility = Visibility.Visible;
        return true;
    }

    private Border? FindCardDropZone(Point position, TicketSummary ticket)
    {
        if (!CanUseTickets) return null;
        for (var element = InputHitTest(position) as DependencyObject; element is not null;)
        {
            if (element is Border { Name: "StatusDropZone", DataContext: BoardColumn column } border)
                return column.Status != ticket.Status ? border : null;
            element = element is Visual ? VisualTreeHelper.GetParent(element) : LogicalTreeHelper.GetParent(element);
        }
        return null;
    }

    private void OnCardGestureKey(object sender, KeyEventArgs e)
    {
        if (activeDrag is null) return;
        e.Handled = true;
        if (e.Key == Key.Escape) ClearCardGesture();
    }

    private void OnCardGestureCaptureLost(object sender, MouseEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, this)) ClearCardGesture();
    }

    private void CancelCardGesture(object? sender, EventArgs e) => ClearCardGesture();

    private void ClearCardGesture()
    {
        pendingDrag = null;
        if (activeDrag is not { } candidate) return;

        activeDrag = null;
        candidate.Card.SetCurrentValue(OpacityProperty, sourceCardOpacity);
        CardDragImage.Visibility = Visibility.Collapsed;
        CardDragImage.Source = null;
        HighlightColumn(null);
        if (IsMouseCaptured) Mouse.Capture(null);
    }

    private void HighlightColumn(Border? target)
    {
        if (ReferenceEquals(highlightedColumn, target)) return;

        highlightedColumn?.ClearValue(Border.BorderBrushProperty);
        highlightedColumn?.ClearValue(Border.BackgroundProperty);
        highlightedColumn = target;
        if (target is null) return;
        target.SetResourceReference(Border.BorderBrushProperty, "FocusBrush");
        target.SetResourceReference(Border.BackgroundProperty, "SelectionBrush");
        WorkspaceMotion.Feedback(target);
    }
}
