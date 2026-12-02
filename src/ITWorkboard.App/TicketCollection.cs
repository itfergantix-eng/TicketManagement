using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed class TicketCollection : ObservableCollection<TicketSummary>
{
    public void ReplaceWith(IReadOnlyList<TicketSummary> tickets)
    {
        CheckReentrancy();
        Items.Clear();
        foreach (var ticket in tickets) Items.Add(ticket);
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
