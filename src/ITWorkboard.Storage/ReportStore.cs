using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed partial class WorkboardDatabase
{
    public IReadOnlyList<CompletionCandidate> ListReportCandidates(ReportPeriod period, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var (start, end) = period.UtcRange();
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = """
            WITH ranked AS (
                SELECT e.event_id, e.ticket_id, e.occurred_at, t.status,
                       s.title, s.requester, s.department, s.category, s.priority, s.hrd_issue, s.hrd_action, s.resolution,
                       ROW_NUMBER() OVER (PARTITION BY e.ticket_id ORDER BY e.occurred_at DESC, e.event_id DESC) AS ordinal
                FROM TicketEvents e
                JOIN CompletionSnapshots s ON s.event_id = e.event_id
                JOIN Tickets t ON t.id = e.ticket_id
                WHERE e.kind = 'STATUS' AND e.to_status = 'DONE' AND t.deleted_at IS NULL
                  AND e.occurred_at >= $start AND e.occurred_at < $end
            )
            SELECT event_id, ticket_id, occurred_at, status, title, requester, department, category, priority,
                   hrd_issue, hrd_action, resolution
            FROM ranked WHERE ordinal = 1 ORDER BY occurred_at DESC, ticket_id;
            """;
        command.Parameters.AddWithValue("$start", start.ToUnixTimeMilliseconds());
        command.Parameters.AddWithValue("$end", end.ToUnixTimeMilliseconds());
        using var reader = command.ExecuteReader();
        var rows = new List<CompletionCandidate>();
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            rows.Add(new CompletionCandidate(reader.GetInt64(0), reader.GetString(1), ReadTime(reader, 2),
                reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7),
                Enum.Parse<TicketPriority>(reader.GetString(8)), reader.GetString(9), reader.GetString(10), reader.GetString(11)));
        }
        return rows;
    }
}
