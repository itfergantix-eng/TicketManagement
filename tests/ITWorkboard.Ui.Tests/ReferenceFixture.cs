using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.Ui.Tests;

internal static class ReferenceFixture
{
    public static void Seed(string root)
    {
        var paths = WorkspacePaths.Resolve(["--data-root", root], "");
        new WorkboardDatabase(paths).Initialize();
        using var database = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = paths.Database, ForeignKeys = true, Pooling = false
        }.ToString());
        database.Open();
        using var transaction = database.BeginTransaction();
        using var write = database.CreateCommand();
        write.Transaction = transaction;
        write.CommandText = """
            WITH RECURSIVE sequence(i) AS (VALUES(1) UNION ALL SELECT i + 1 FROM sequence WHERE i < 5000)
            INSERT INTO Tickets (id,title,status,category,department,description,hrd_issue,hrd_action,resolution,created_at,updated_at)
            SELECT printf('IT-%012X',i), printf('Tiket uji %04d',i),
                CASE i % 4 WHEN 0 THEN 'TODO' WHEN 1 THEN 'IN PROGRESS' WHEN 2 THEN 'DEFER' ELSE 'DONE' END,
                printf('Kategori %d',i % 5), printf('Departemen %d',i % 7),
                'Deskripsi sintetis untuk uji pencarian', 'Perangkat perlu diperiksa', 'Jalankan uji lokal',
                'Perangkat berfungsi kembali', $at, $at FROM sequence;
            INSERT INTO TicketEvents (ticket_id,kind,to_status,occurred_at)
            SELECT id,'CREATE','TODO',created_at FROM Tickets ORDER BY id;
            INSERT INTO TicketEvents (ticket_id,kind,from_status,to_status,occurred_at)
            SELECT id,'STATUS','TODO',status,updated_at FROM Tickets WHERE status <> 'TODO' ORDER BY id;
            INSERT INTO CompletionSnapshots (event_id,title,requester,department,category,priority,hrd_issue,hrd_action,resolution)
            SELECT e.event_id,t.title,t.requester,t.department,t.category,t.priority,t.hrd_issue,t.hrd_action,t.resolution
            FROM TicketEvents e JOIN Tickets t ON t.id=e.ticket_id WHERE e.to_status='DONE';
            UPDATE Tickets SET due_date=$yesterday WHERE id='IT-000000000001';
            WITH RECURSIVE sequence(i) AS (VALUES(1) UNION ALL SELECT i + 1 FROM sequence WHERE i < 25000)
            INSERT INTO ProgressNotes (id,ticket_id,body,created_at)
            SELECT printf('00000000-0000-0000-0000-%012X',i),printf('IT-%012X',1+(i-1)/5),
                CASE WHEN i % 5 = 0 THEN printf('Penanda uji %04d',i/5) ELSE 'Langkah pemeriksaan sintetis' END,$at
            FROM sequence;
            """;
        write.Parameters.AddWithValue("$at", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        write.Parameters.AddWithValue("$yesterday", DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture));
        write.ExecuteNonQuery();
        transaction.Commit();
    }
}
