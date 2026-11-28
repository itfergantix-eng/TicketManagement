using System.IO;
using System.Windows;
using System.Windows.Input;
using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.App;

public partial class MainWindow
{
    private bool CanUseTickets => model.IsReady && !model.IsTicketBusy && !model.IsSavingAppearance;

    private void CanCreateTicket(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = CanUseTickets;

    private void QuickAddTicket(object sender, ExecutedRoutedEventArgs e)
    {
        if (!CanUseTickets || model.TicketService is not { } tickets) return;

        var activeFocus = Keyboard.FocusedElement;
        var dialog = new QuickAddWindow(tickets) { Owner = this };
        dialog.ShowDialog();
        if (dialog.Created is { } created)
        {
            model.SelectedPage = WorkboardPage.Board;
            model.UpdateTicketLists(created);
            model.TicketFeedback = $"Tiket {created.Id} disimpan.";
        }
        else if (activeFocus is not null)
        {
            Keyboard.Focus(activeFocus);
        }
    }

    private async void OpenSelectedTicket(object sender, RoutedEventArgs e)
    {
        if (!CanUseTickets || model.TicketService is not { } tickets || model.SelectedTicket is not { } selected) return;

        model.IsTicketBusy = true;
        TicketDetail detail;
        try
        {
            detail = await Task.Run(() => tickets.Open(selected.Id));
        }
        catch (Exception error) when (TicketUiErrors.IsStorageFailure(error))
        {
            model.TicketFeedback = TicketUiErrors.Message(error, "Tiket gagal dibuka.");
            return;
        }
        finally
        {
            model.IsTicketBusy = false;
        }

        var editor = new TicketEditorWindow(tickets, detail) { Owner = this };
        editor.ShowDialog();
        if (editor.Updated is { } summary)
        {
            model.UpdateTicketLists(summary);
            model.TicketFeedback = summary.DeletedAt.HasValue
                ? $"Tiket {summary.Id} dipindah ke Sampah."
                : $"Tiket {summary.Id} diperbarui.";
        }
    }

    private void OpenTicketByKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            OpenSelectedTicket(sender, e);
        }
    }

    private void OpenTicketByDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject visual &&
            System.Windows.Controls.ItemsControl.ContainerFromElement((System.Windows.Controls.ListBox)sender, visual) is not null)
        {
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
            model.UpdateTicketLists(restored);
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
