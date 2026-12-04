using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ITWorkboard.Storage.Tests;

public sealed partial class TicketStoreTests : IDisposable
{
    private readonly DirectoryInfo temp = Directory.CreateTempSubdirectory("itworkboard-tickets-");
    private readonly TestClock clock = new();
    private WorkspacePaths Paths => WorkspacePaths.Resolve(["--data-root", temp.FullName], "");

    [Fact]
    public void CreateRetriesOnlyIdCollisionAndKeepsOneCreateEventPerTicket()
    {
        var database = Open();
        var candidates = new Queue<string>(["IT-000000000001", "IT-000000000001", "IT-000000000002"]);
        var service = new TicketService(database, clock, candidates.Dequeue);

        var first = service.Create(" Printer HR ");
        var second = service.Create("VPN akuntansi");
        Assert.Equal("Printer HR", first.Title);
        Assert.Equal("TODO", first.Status);
        Assert.Equal(TicketPriority.Normal, first.Priority);
        Assert.Equal(clock.GetUtcNow(), first.CreatedAt);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(second.Id, new TicketService(Open(), clock).Open(second.Id).Summary.Id);
        Assert.Equal("CREATE,CREATE", EventKinds());
    }

    [Fact]
    public void EditAndProgressNotesPersistAcrossDatabaseReopen()
    {
        var service = new TicketService(Open(), clock);
        var initial = service.Create("Printer");
        clock.Advance();
        var fields = new TicketFields("Printer HR", TicketPriority.Urgent, "Peminta contoh", "HRD",
            "Perangkat", "2026-12-01", "Deskripsi\nlanjutan", "Lampu menyala",
            "Menunggu suku cadang", "Pencetakan normal", "Cetak gagal", "Bersihkan antrean", "Normal");
        var edited = service.Save(initial.Id, fields);
        var first = service.AddNote(initial.Id, " Cek antrean ");
        clock.Advance();
        var second = service.AddNote(initial.Id, " Lakukan uji cetak ");

        var reopened = new TicketService(Open(), clock).Open(initial.Id);
        Assert.Equal(fields, reopened.Fields);
        Assert.Equal(initial.CreatedAt, reopened.Summary.CreatedAt);
        Assert.True(reopened.Summary.UpdatedAt > edited.UpdatedAt);
        Assert.Equal(new[] { first, second }, reopened.Notes);
        Assert.Equal("Cek antrean", first.Body);
        Assert.Equal("CREATE", EventKinds());
    }

    [Fact]
    public void SchedulingOnlyChangesTheDueDateAndRecencyAndCanClearTheDate()
    {
        var service = new TicketService(Open(), clock);
        var initial = service.Create("Printer");
        var fields = new TicketFields("Printer HR", TicketPriority.High, "Peminta contoh", "HRD",
            "Perangkat", Description: "Cetak tidak keluar", KnownFacts: "Lampu menyala");
        service.Save(initial.Id, fields);
        var note = service.AddNote(initial.Id, "Cek antrean");
        clock.Advance();

        service.SetDueDate(initial.Id, new DateOnly(2026, 12, 8));
        var reopened = new TicketService(Open(), clock);
        var scheduled = reopened.Open(initial.Id);
        Assert.Equal(fields with { DueDate = "2026-12-08" }, scheduled.Fields);
        Assert.Equal("2026-12-08", scheduled.Summary.DueDate);
        Assert.Equal(clock.GetUtcNow(), scheduled.Summary.UpdatedAt);
        Assert.Equal(note, Assert.Single(scheduled.Notes));
        Assert.Equal("CREATE", EventKinds());

        clock.Advance();
        Assert.Equal(scheduled.Summary, reopened.SetDueDate(initial.Id, new DateOnly(2026, 12, 8)));
        var cleared = reopened.SetDueDate(initial.Id, null);
        Assert.Empty(cleared.DueDate);
        Assert.Equal(fields, new TicketService(Open(), clock).Open(initial.Id).Fields);
        reopened.MoveToTrash(initial.Id);
        Assert.Throws<InvalidOperationException>(() => reopened.SetDueDate(initial.Id, new DateOnly(2026, 12, 9)));
    }

    [Fact]
    public void TrashAndRestoreKeepTheSameTicketAndHistory()
    {
        var service = new TicketService(Open(), clock);
        var initial = service.Create("Printer");
        var note = service.AddNote(initial.Id, "Uji cetak");
        Execute("UPDATE Tickets SET status = 'IN PROGRESS';");
        clock.Advance();
        var deleted = service.MoveToTrash(initial.Id);
        Assert.Equal(clock.GetUtcNow(), deleted.DeletedAt);
        Assert.Empty(service.List(false));
        Assert.Equal(deleted, Assert.Single(service.List(true)));
        Assert.Throws<InvalidOperationException>(() => service.Open(initial.Id));
        Assert.Throws<InvalidOperationException>(() => service.AddNote(initial.Id, "Tidak boleh ditambahkan"));
        Assert.Throws<InvalidOperationException>(() => service.MoveToTrash(initial.Id));
        var restored = new TicketService(Open(), clock).Restore(initial.Id);
        Assert.Equal(initial.Id, restored.Id);
        Assert.Equal("IN PROGRESS", restored.Status);
        Assert.Null(restored.DeletedAt);
        Assert.Empty(service.List(true));
        Assert.Equal(note, Assert.Single(service.Open(initial.Id).Notes));
        Assert.Equal("CREATE,TRASH,RESTORE", EventKinds());
    }

    [Fact]
    public void FailedCreateEventRollsBackNewTicket()
    {
        var service = new TicketService(Open(), clock);
        Execute("""
            CREATE TRIGGER FailCreate BEFORE INSERT ON TicketEvents
            WHEN NEW.kind = 'CREATE' BEGIN SELECT RAISE(ABORT, 'Test fault'); END;
            """);
        Assert.Throws<SqliteException>(() => service.Create("Printer"));
        Assert.Empty(service.List(false));
        Assert.Null(EventKinds());
    }

    [Fact]
    public void FailedTrashEventAndNoteRollBackTheirTicketUpdates()
    {
        var service = new TicketService(Open(), clock);
        var initial = service.Create("Printer");
        clock.Advance();
        Execute("""
            CREATE TRIGGER FailTrash BEFORE INSERT ON TicketEvents
            WHEN NEW.kind = 'TRASH' BEGIN SELECT RAISE(ABORT, 'Test fault'); END;
            CREATE TRIGGER FailNote BEFORE INSERT ON ProgressNotes
            BEGIN SELECT RAISE(ABORT, 'Test fault'); END;
            """);
        Assert.Throws<SqliteException>(() => service.MoveToTrash(initial.Id));
        Assert.Throws<SqliteException>(() => service.AddNote(initial.Id, "Isi baru"));
        Assert.Empty(service.List(true));
        var detail = service.Open(initial.Id);
        Assert.Empty(detail.Notes);
        Assert.Equal(initial.UpdatedAt, detail.Summary.UpdatedAt);
        Assert.Equal("CREATE", EventKinds());
    }

    [Fact]
    public void FailedEditLeavesAllPersistedFieldsIntact()
    {
        var service = new TicketService(Open(), clock);
        var initial = service.Create("Printer");
        Execute("""
            CREATE TRIGGER FailSave BEFORE UPDATE ON Tickets
            BEGIN SELECT RAISE(ABORT, 'Test fault'); END;
            """);
        Assert.Throws<SqliteException>(() => service.Save(initial.Id, new TicketFields("Judul baru", Requester: "Nama")));
        Assert.Equal(new TicketFields("Printer"), service.Open(initial.Id).Fields);
    }

    [Fact]
    public void EmptyAndOversizedProgressNotesAreRejected()
    {
        var service = new TicketService(Open(), clock);
        var ticket = service.Create("Printer");
        foreach (var body in new[] { "  ", new string('n', 16_001) })
        {
            Assert.Equal(nameof(ProgressNote.Body),
                Assert.Throws<TicketInputException>(() => service.AddNote(ticket.Id, body)).Field);
        }
        Assert.Empty(service.Open(ticket.Id).Notes);
    }

    private WorkboardDatabase Open()
    {
        var database = new WorkboardDatabase(Paths);
        database.Initialize();
        return database;
    }

    private void Execute(string sql)
    {
        using var connection = WorkboardDatabase.Open(Paths.Database, SqliteOpenMode.ReadWrite);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private string? EventKinds()
    {
        using var connection = WorkboardDatabase.Open(Paths.Database, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT group_concat(kind) FROM (SELECT kind FROM TicketEvents ORDER BY event_id);";
        return command.ExecuteScalar() as string;
    }

    public void Dispose() => temp.Delete(recursive: true);

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 11, 28, 12, 30, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance() => now = now.AddMinutes(1);
    }
}
