using System.ComponentModel;
using System.Runtime.InteropServices;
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
    private const string CardDragFormat = "ITWorkboard.TicketCard";
    private TicketEditorView? editor;
    private bool windowCloseApproved;
    private Point dragOrigin;
    private Point dragAnchor;
    private CardDrag? pendingDrag;
    private CardDrag? activeDrag;
    private Border? highlightedColumn;

    private sealed record CardDrag(TicketSummary Ticket, ListBoxItem Card, string Token);

    private void ShowDetail(TicketService tickets, TicketDetail detail, bool byPointer)
    {
        editor = new TicketEditorView(tickets, detail, OnDetailSummaryChanged, CloseDetailFromEditor, ChangeStatus);
        DetailContent.Content = editor;
        LayoutDetail();
        if (byPointer) WorkspaceMotion.Enter(DetailSurface, DetailOffset);
        _ = Dispatcher.BeginInvoke(editor.FocusFirstField);
    }

    private void OnDetailSummaryChanged(TicketSummary summary)
    {
        _ = model.UpdateTicketLists(summary);
        if (summary.DeletedAt.HasValue)
        {
            model.TicketFeedback = $"Tiket {summary.Id} dipindah ke Sampah.";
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
        DetailContent.Content = null;
        LayoutDetail();
    }

    private async Task CloseDetailFromEditor()
    {
        if (await TryCloseDetail())
        {
            FocusBoardSelection();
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
        var show = editor is not null && model.SelectedPage == WorkboardPage.Board;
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
            foreach (var other in VisualChildren<ListBox>(PageViewport))
            {
                if (other.DataContext is BoardColumn && !ReferenceEquals(other, sender))
                {
                    other.SelectedIndex = -1;
                }
            }
        }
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

    private void FocusBoardSelection()
    {
        _ = Dispatcher.BeginInvoke(() =>
        {
            if (model.SelectedTicket is { } selected)
            {
                var list = VisualChildren<ListBox>(PageViewport).FirstOrDefault(column => column.Items.Contains(selected));
                if (list is not null)
                {
                    list.SelectedItem = selected;
                    list.ScrollIntoView(selected);
                    list.UpdateLayout();
                    if (list.ItemContainerGenerator.ContainerFromItem(selected) is ListBoxItem card)
                    {
                        card.BringIntoView();
                        card.Focus();
                        return;
                    }
                }
            }

            NavigationList.Focus();
        });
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
        pendingDrag = new CardDrag(ticket, card, Guid.NewGuid().ToString("N"));
    }

    private void EndCardGesture(object sender, MouseButtonEventArgs e) => pendingDrag = null;

    private void MoveCardGesture(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            pendingDrag = null;
            return;
        }

        if (activeDrag is not null || pendingDrag is not { } candidate || !CanUseTickets) return;

        var position = e.GetPosition(this);
        if (Math.Abs(position.X - dragOrigin.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(position.Y - dragOrigin.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        pendingDrag = null;
        activeDrag = candidate;
        var sourceOpacity = candidate.Card.Opacity;
        candidate.Card.QueryContinueDrag += CancelDragOnEscape;
        candidate.Card.PreviewGiveFeedback += UpdateDragPreview;
        try
        {
            if (ShowDragPreview(candidate.Card) && !SystemParameters.HighContrast)
                candidate.Card.SetCurrentValue(OpacityProperty, sourceOpacity * 0.55);
            DragDrop.DoDragDrop(candidate.Card, new DataObject(CardDragFormat, candidate.Token), DragDropEffects.Move);
        }
        finally
        {
            candidate.Card.QueryContinueDrag -= CancelDragOnEscape;
            candidate.Card.PreviewGiveFeedback -= UpdateDragPreview;
            candidate.Card.SetCurrentValue(OpacityProperty, sourceOpacity);
            CardDragImage.Visibility = Visibility.Collapsed;
            CardDragImage.Source = null;
            activeDrag = null;
            HighlightColumn(null);
        }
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
        PositionDragPreview();
        return true;
    }

    private void UpdateDragPreview(object sender, GiveFeedbackEventArgs e) => PositionDragPreview();

    private void PositionDragPreview()
    {
        // WPF mouse coordinates can lag while the native drag loop owns mouse capture.
        if (CardDragImage.Source is null || !GetCursorPos(out var cursor)) return;
        var point = CardDragLayer.PointFromScreen(new Point(cursor.X, cursor.Y));
        CardDragOffset.X = point.X - dragAnchor.X;
        CardDragOffset.Y = point.Y - dragAnchor.Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorPosition
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out CursorPosition position);

    private static void CancelDragOnEscape(object sender, QueryContinueDragEventArgs e)
    {
        if (e.EscapePressed)
        {
            e.Action = DragAction.Cancel;
            e.Handled = true;
        }
    }

    private bool CanDropOn(DragEventArgs e, BoardColumn column) =>
        CanUseTickets && activeDrag is { } candidate && candidate.Ticket.Status != column.Status
        && e.Data.GetDataPresent(CardDragFormat, false)
        && e.Data.GetData(CardDragFormat, false) is string token && token == candidate.Token;

    private void OverStatusColumn(object sender, DragEventArgs e)
    {
        var column = (Border)sender;
        var accepted = column.DataContext is BoardColumn target && CanDropOn(e, target);
        e.Effects = accepted ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
        HighlightColumn(accepted ? column : null);
    }

    private void LeaveStatusColumn(object sender, DragEventArgs e)
    {
        if (ReferenceEquals(sender, highlightedColumn)) HighlightColumn(null);
    }

    private async void DropOnStatusColumn(object sender, DragEventArgs e)
    {
        e.Handled = true;
        e.Effects = DragDropEffects.None;
        HighlightColumn(null);
        if (((Border)sender).DataContext is BoardColumn target && activeDrag is { } candidate && CanDropOn(e, target))
        {
            e.Effects = DragDropEffects.Move;
            await ChangeStatus(candidate.Ticket, target.Status);
        }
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
