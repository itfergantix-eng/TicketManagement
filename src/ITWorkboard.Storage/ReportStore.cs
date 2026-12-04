using System.Globalization;
using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed partial class WorkboardDatabase
{
    public IReadOnlyList<CompletionCandidate> ListReportCandidates(ReportPeriod period, CancellationToken token) =>
        ListReportCandidates(period, token, groupByWeek: false);

    public IReadOnlyList<CompletionCandidate> ListWeeklyCompletionCandidates(ReportPeriod period, CancellationToken token) =>
        ListReportCandidates(period, token, groupByWeek: true);

    private IReadOnlyList<CompletionCandidate> ListReportCandidates(ReportPeriod period, CancellationToken token, bool groupByWeek)
    {
        token.ThrowIfCancellationRequested();
        var (start, end) = period.UtcRange();
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        connection.CreateFunction<string?, long, long>("report_time", (historical, occurred) => historical is null
            ? occurred : period.StartOfDay(ParseHistoricalDate(historical)).ToUnixTimeMilliseconds(), isDeterministic: true);
        connection.CreateFunction<long, int>("report_week", occurred =>
            InsightsCalendar.WeekStart(period.LocalDate(DateTimeOffset.FromUnixTimeMilliseconds(occurred))).DayNumber,
            isDeterministic: true);
        using var command = connection.CreateCommand();
        command.CommandText = """
            WITH eligible AS (
                SELECT e.event_id, e.ticket_id, report_time(i.completed_on, e.occurred_at) AS occurred_at,
                       t.status, i.completed_on,
                       s.title, s.requester, s.department, s.category, s.priority, s.hrd_issue, s.hrd_action, s.resolution,
                       e.occurred_at AS audit_time
                FROM TicketEvents e
                JOIN CompletionSnapshots s ON s.event_id = e.event_id
                JOIN Tickets t ON t.id = e.ticket_id
                LEFT JOIN NotepadImports i ON i.completion_event = e.event_id
                WHERE e.kind = 'STATUS' AND e.to_status = 'DONE' AND t.deleted_at IS NULL
                  AND ((i.ticket_id IS NULL AND e.occurred_at >= $start AND e.occurred_at < $end)
                      OR i.completed_on BETWEEN $firstDay AND $lastDay)
            ), ranked AS (
                SELECT *, ROW_NUMBER() OVER (
                    PARTITION BY ticket_id, CASE WHEN $weekly THEN report_week(occurred_at) ELSE 0 END
                    ORDER BY occurred_at DESC, audit_time DESC, event_id DESC)
                    AS ordinal FROM eligible
            )
            SELECT event_id, ticket_id, occurred_at, status, title, requester, department, category, priority,
                   hrd_issue, hrd_action, resolution, completed_on
            FROM ranked WHERE ordinal = 1 ORDER BY occurred_at DESC, ticket_id;
            """;
        command.Parameters.AddWithValue("$start", start.ToUnixTimeMilliseconds());
        command.Parameters.AddWithValue("$end", end.ToUnixTimeMilliseconds());
        command.Parameters.AddWithValue("$firstDay", FormatDate(period.Start)!);
        command.Parameters.AddWithValue("$lastDay", FormatDate(period.End)!);
        command.Parameters.AddWithValue("$weekly", groupByWeek);
        using var reader = command.ExecuteReader();
        var rows = new List<CompletionCandidate>();
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            rows.Add(new CompletionCandidate(reader.GetInt64(0), reader.GetString(1), ReadTime(reader, 2),
                reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7),
                Enum.Parse<TicketPriority>(reader.GetString(8)), reader.GetString(9), reader.GetString(10), reader.GetString(11),
                reader.IsDBNull(12) ? null : ParseHistoricalDate(reader.GetString(12))));
        }
        return rows;
    }

    private static DateOnly ParseHistoricalDate(string value) => DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
