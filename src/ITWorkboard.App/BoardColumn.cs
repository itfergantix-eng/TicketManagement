using System.Collections;
using System.Windows.Data;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed class BoardColumn
{
    public BoardColumn(string status, IList source)
    {
        Status = status;
        Tickets = new ListCollectionView(source)
        {
            Filter = item => item is TicketSummary ticket && ticket.Status == status
        };
    }

    public string Status { get; }
    public ListCollectionView Tickets { get; }
}
