using System.Collections;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed class BoardColumn(string status, IList source) : ObservableObject
{
    public string Status { get; } = status;
    public ListCollectionView Tickets { get; } = new(source)
    {
        Filter = item => item is TicketSummary ticket && ticket.Status == status
    };
    public string EmptyMessage => HasHiddenTickets ? "Tidak ada hasil filter" : "Belum ada tiket";
    private bool hasHiddenTickets;

    private bool HasHiddenTickets
    {
        get => hasHiddenTickets;
        set => SetProperty(ref hasHiddenTickets, value, nameof(EmptyMessage));
    }
    private bool isDefaultView = true;

    public void Apply(BoardCriteria criteria, BoardResult result)
    {
        var unchanged = !criteria.IsFiltered && criteria.Sort == BoardSort.Recent;
        if (unchanged && isDefaultView) return;

        isDefaultView = unchanged;
        using (Tickets.DeferRefresh())
        {
            Tickets.Filter = item => item is TicketSummary ticket && ticket.Status == Status
                && (!criteria.IsFiltered || result.Positions.ContainsKey(ticket.Id));
            Tickets.CustomSort = criteria.Sort == BoardSort.Recent ? null : new RankedCards(result.Positions, criteria.Sort);
        }

        HasHiddenTickets = criteria.IsFiltered && Tickets.IsEmpty &&
            source.Cast<TicketSummary>().Any(ticket => ticket.Status == Status);
    }

    private sealed class RankedCards(IReadOnlyDictionary<string, int> positions, BoardSort sort) : IComparer
    {
        public int Compare(object? x, object? y)
        {
            if (x is not TicketSummary first || y is not TicketSummary second) return 0;

            var firstRanked = positions.TryGetValue(first.Id, out var firstPosition);
            var secondRanked = positions.TryGetValue(second.Id, out var secondPosition);
            if (firstRanked && secondRanked) return firstPosition.CompareTo(secondPosition);
            if (firstRanked != secondRanked) return firstRanked ? -1 : 1;
            return BoardQuery.Compare(first, second, sort);
        }
    }
}
