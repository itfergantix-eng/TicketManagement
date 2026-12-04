using System.IO;
using System.Windows;
using System.Windows.Input;
using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.App;

public partial class MainWindow
{
    private bool CanUseTickets => model.IsReady && !model.IsTicketBusy && !model.IsSavingAppearance && editor?.IsBusy != true;

    private void CanCreateTicket(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = CanUseTickets;

    private async void QuickAddTicket(object sender, ExecutedRoutedEventArgs e)
    {
        if (!CanUseTickets || model.TicketService is not { } tickets) return;

        var activeFocus = Keyboard.FocusedElement;
        var dialog = new QuickAddWindow(tickets) { Owner = this };
        dialog.ShowDialog();
        if (dialog.Created is { } created)
        {
            model.SelectedPage = WorkboardPage.Board;
            var visible = model.Board.IncludesNewTicket(created);
            model.TicketFeedback = visible
                ? $"Tiket {created.Id} disimpan."
                : $"Tiket {created.Id} disimpan. Tiket tersembunyi oleh filter aktif.";
            await model.UpdateTicketLists(created);
            if (visible && PageViewport.IsEnabled && model.SelectedPage == WorkboardPage.Board)
            {
                FocusBoardSelection();
            }
        }
        else if (activeFocus is not null)
        {
            Keyboard.Focus(activeFocus);
        }
    }

    private async void OpenSelectedTicket(object sender, RoutedEventArgs e)
    {
        if (model.SelectedTicket is { } selected)
            await OpenTicketDetail(selected, WorkboardPage.Board, e is MouseButtonEventArgs);
    }

    internal Task OpenInsightTicket(TicketSummary ticket, Action returnFocus, bool byPointer) =>
        OpenTicketDetail(ticket, WorkboardPage.Insights, byPointer, returnFocus);

    internal Task OpenTimelineTicket(TicketSummary ticket, bool byPointer) =>
        OpenTicketDetail(ticket, WorkboardPage.Board, byPointer);

    private async Task OpenTicketDetail(TicketSummary selected, WorkboardPage page, bool byPointer, Action? returnFocus = null)
    {
        if (!CanUseTickets || model.TicketService is not { } tickets) return;
        if (page == WorkboardPage.Insights) model.InsightsTicketFeedback = "";

        if (editor?.TicketId == selected.Id)
        {
            detailPage = page;
            detailReturnFocus = returnFocus;
            LayoutDetail();
            editor.FocusFirstField();
            return;
        }

        if (!await TryCloseDetail()) return;

        model.IsTicketBusy = true;
        TicketDetail detail;
        try
        {
            detail = await Task.Run(() => tickets.Open(selected.Id, includeAttachments: true));
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            var message = TicketUiErrors.Message(error, "Tiket gagal dibuka.");
            if (page == WorkboardPage.Insights) model.InsightsTicketFeedback = message;
            else model.TicketFeedback = message;
            return;
        }
        finally
        {
            model.IsTicketBusy = false;
        }

        ShowDetail(tickets, detail, byPointer, page, returnFocus);
    }

    private void OpenTicketByKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is System.Windows.Controls.ListBox { SelectedItem: TicketSummary ticket })
        {
            model.SelectedTicket = ticket;
            e.Handled = true;
            OpenSelectedTicket(sender, e);
        }
    }

    private void OpenTicketByDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject visual &&
            System.Windows.Controls.ItemsControl.ContainerFromElement((System.Windows.Controls.ListBox)sender, visual)
                is System.Windows.Controls.ListBoxItem { DataContext: TicketSummary ticket })
        {
            model.SelectedTicket = ticket;
            OpenSelectedTicket(sender, e);
        }
    }

    private async void RestoreSelectedTicket(object sender, RoutedEventArgs e)
    {
        if (!CanUseTickets || model.TicketService is not { } tickets || model.SelectedTrash is not { } selected) return;

        model.IsTicketBusy = true;
        try
        {
            var restored = await Task.Run(() => tickets.Restore(selected.Id));
            await model.UpdateTicketLists(restored);
            model.TrashFeedback = $"Tiket {restored.Id} dipulihkan ke Board.";
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            model.TrashFeedback = TicketUiErrors.Message(error, "Tiket gagal dipulihkan.");
        }
        finally
        {
            model.IsTicketBusy = false;
        }
    }
}

internal static class TicketUiErrors
{
    public static bool IsStorageFailure(Exception error) =>
        error is IOException or UnauthorizedAccessException or SqliteException or InvalidOperationException;

    public static string Message(Exception error, string fallback) => error is InvalidOperationException
        ? error.Message
        : $"{fallback} Periksa akses penyimpanan, lalu coba lagi.";
}
