using ITWorkboard.Core;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Storage;

public sealed partial class WorkboardDatabase
{
    public IReadOnlyList<HandoffCandidate> ListHandoffCandidates(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var connection = Open(paths.Database, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.id, t.title, t.status, t.priority, t.created_at, t.updated_at, t.deleted_at,
                   t.requester, t.department, t.category, t.due_date,
                   t.description, t.known_facts, t.blockers, t.expected_outcome,
                   n.id, n.body, n.created_at
            FROM Tickets t
            LEFT JOIN ProgressNotes n ON n.ticket_id = t.id
            WHERE t.deleted_at IS NULL AND t.status IN ('TODO', 'IN PROGRESS', 'DEFER')
            ORDER BY t.id, n.created_at, n.id;
            """;
        using var reader = command.ExecuteReader();
        var rows = new List<HandoffCandidate>();
        List<ProgressNote>? notes = null;
        string? previousId = null;
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            var id = reader.GetString(0);
            if (id != previousId)
            {
                notes = [];
                previousId = id;
                rows.Add(new HandoffCandidate(ReadSummary(reader), reader.GetString(11), reader.GetString(12),
                    reader.GetString(13), reader.GetString(14), notes));
            }
            if (!reader.IsDBNull(15))
            {
                notes!.Add(new ProgressNote(reader.GetString(15), reader.GetString(16), ReadTime(reader, 17)));
            }
        }
        return HandoffFormatter.Ordered(rows).ToArray();
    }
}
