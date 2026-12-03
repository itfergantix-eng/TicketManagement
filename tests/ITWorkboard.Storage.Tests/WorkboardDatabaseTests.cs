using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ITWorkboard.Storage.Tests;

public sealed class WorkboardDatabaseTests : IDisposable
{
    private readonly DirectoryInfo temp = Directory.CreateTempSubdirectory("itworkboard-storage-");
    private WorkspacePaths Paths => WorkspacePaths.Resolve(["--data-root", temp.FullName], "");

    [Fact]
    public void InitializeCreatesStrictTablesAndIsIdempotent()
    {
        var db = new WorkboardDatabase(Paths);
        db.Initialize();
        Assert.Equal(AppearanceMode.Dark, db.ReadAppearance());
        db.SaveAppearance(AppearanceMode.Dark);

        var restarted = new WorkboardDatabase(Paths);
        restarted.Initialize();
        using var connection = OpenLive();
        Assert.Equal(3L, Scalar(connection, "PRAGMA user_version;"));
        Assert.Equal("wal", Scalar(connection, "PRAGMA journal_mode;"));
        Assert.Equal("ok", Scalar(connection, "PRAGMA integrity_check;"));
        Assert.Equal(1L, Scalar(connection, "PRAGMA foreign_keys;"));
        Assert.Equal(2L, Scalar(connection, "PRAGMA synchronous;"));
        Assert.Equal(7L, Scalar(connection, "SELECT count(*) FROM pragma_table_list WHERE strict = 1;"));
        Assert.False(Directory.Exists(Paths.Backups));
        Assert.Equal(AppearanceMode.Dark, restarted.ReadAppearance());
    }

    [Theory]
    [InlineData(AppearanceMode.System)]
    [InlineData(AppearanceMode.Light)]
    [InlineData(AppearanceMode.Dark)]
    public void AllThemeChoicesRoundTrip(AppearanceMode mode)
    {
        var db = CreateVersionOne();
        db.SaveAppearance(AppearanceMode.Dark);
        db.SaveAppearance(mode);
        Assert.Equal(mode, new WorkboardDatabase(Paths).ReadAppearance());
    }

    [Fact]
    public void CreateWithContextSavesDetailsAndHistoryTogether()
    {
        var db = new WorkboardDatabase(Paths);
        db.Initialize();
        var service = new TicketService(db, TimeProvider.System);
        var created = service.Create(" Printer kantor ", " Kertas tidak keluar.\nAntrean menumpuk. ", " Terjadi setelah pemadaman. ");
        var detail = new WorkboardDatabase(Paths).ReadTicket(created.Id)!;
        Assert.Equal("Printer kantor", detail.Fields.Title);
        Assert.Equal("Kertas tidak keluar.\nAntrean menumpuk.", detail.Fields.Description);
        Assert.Equal("Terjadi setelah pemadaman.", detail.Fields.KnownFacts);
        Assert.Equal(TicketStatuses.Todo, detail.Summary.Status);
        Assert.Equal("CREATE", Assert.Single(detail.History).Kind);

        using var connection = OpenLive();
        Scalar(connection, "CREATE TRIGGER fail_history BEFORE INSERT ON TicketEvents BEGIN SELECT RAISE(ABORT, 'fixture'); END;");
        Assert.Throws<SqliteException>(() => service.Create("Coba lagi", "Deskripsi", "Konteks"));
        Assert.Equal(created.Id, Assert.Single(service.List(false)).Id);
    }

    [Fact]
    public void AttachmentsSurviveVersionTwoUpgradeAndBackupRoundTrips()
    {
        var migration = typeof(WorkboardDatabase).Assembly.GetManifestResourceStream(
            "ITWorkboard.Storage.Migrations.0002.sql")!;
        using var sql = new StreamReader(migration);
        var previous = new WorkboardDatabase(Paths, sql.ReadToEnd());
        previous.Initialize();
        var existing = new TicketService(previous, TimeProvider.System).Create("Tiket lama");
        Assert.Empty(previous.ListTicketAttachments(existing.Id)!);
        var db = new WorkboardDatabase(Paths);
        db.Initialize();
        Assert.Single(Directory.GetFiles(Paths.Backups, "pre-migration-v2-*.db"));
        Assert.Empty(db.ReadTicket(existing.Id, includeAttachments: true)!.Attachments);

        var service = new TicketService(db, TimeProvider.System);
        NewTicketAttachment[] files =
            [new("tampilan.png", [137, 80, 78, 71]), new("panduan.pdf", "%PDF-1.7"u8.ToArray()), new("diagnostik.log", "hello"u8.ToArray())];
        var ticket = service.Create("Tiket dengan lampiran", "Deskripsi", "Konteks", files);
        Assert.Empty(service.Open(ticket.Id).Attachments);
        var attachments = service.Open(ticket.Id, includeAttachments: true).Attachments;
        Assert.Equal(3, attachments.Count);
        Assert.Equal(attachments, db.ListTicketAttachments(ticket.Id));
        Assert.Empty(db.ListTicketAttachments(existing.Id)!);
        foreach (var attachment in attachments)
            Assert.Equal(files.Single(file => file.FileName == attachment.FileName).Content, service.OpenAttachment(ticket.Id, attachment.Id));
        Assert.Null(db.ReadAttachment(existing.Id, attachments[0].Id));

        var sqliteBackup = Path.Combine(temp.FullName, "attachments.db");
        var json = Path.Combine(temp.FullName, "attachments.json");
        db.CreateBackup(sqliteBackup);
        db.ExportJson(json);
        foreach (var (source, isJson) in new[] { (sqliteBackup, false), (json, true) })
        {
            service.MoveToTrash(ticket.Id);
            Assert.Null(db.ReadAttachment(ticket.Id, attachments[0].Id));
            Assert.Null(db.ListTicketAttachments(ticket.Id));
            using var preview = db.PreviewRestore(source, isJson);
            db.Restore(preview);
            Assert.Equal(attachments, service.Open(ticket.Id, includeAttachments: true).Attachments);
            foreach (var attachment in attachments)
                Assert.Equal(files.Single(file => file.FileName == attachment.FileName).Content, service.OpenAttachment(ticket.Id, attachment.Id));
        }
    }

    [Fact]
    public void InvalidOrFailedAttachmentInsertLeavesNoPartialTicket()
    {
        var db = new WorkboardDatabase(Paths);
        db.Initialize();
        var service = new TicketService(db, TimeProvider.System);
        Assert.Throws<TicketInputException>(() => service.Create("Invalid", "", "", [new("file.exe", [42])]));
        using var connection = OpenLive();
        Scalar(connection, "CREATE TRIGGER reject_attachment BEFORE INSERT ON TicketAttachments BEGIN SELECT RAISE(ABORT, 'fixture'); END;");
        Assert.Throws<SqliteException>(() => service.Create("Roll back", "", "", [new("file.log", [42])]));
        Assert.Empty(service.List(false));
        Assert.Equal(0L, Scalar(connection, "SELECT count(*) FROM TicketEvents;"));
    }

    [Fact]
    public void AddAttachmentsChecksExistingLimitAndKeepsTicketFields()
    {
        var db = new WorkboardDatabase(Paths);
        db.Initialize();
        var service = new TicketService(db, TimeProvider.System);
        var ticket = service.Create("Review KPI", "Isi deskripsi", "Konteks");
        var added = service.AddAttachments(ticket.Id, [new("bukti.log", [42])]);
        Assert.Equal(TicketStatuses.Todo, added.Summary.Status);
        Assert.Equal("Isi deskripsi", service.Open(ticket.Id).Fields.Description);
        var attachment = Assert.Single(added.Attachments);
        Assert.Equal(new byte[] { 42 }, service.OpenAttachment(ticket.Id, attachment.Id));
        Assert.Throws<TicketInputException>(() => service.AddAttachments(ticket.Id,
            Enumerable.Range(1, 5).Select(i => new NewTicketAttachment($"{i}.log", [42])).ToArray()));
        var unchanged = service.Open(ticket.Id, includeAttachments: true);
        Assert.Equal(added.Summary, unchanged.Summary);
        Assert.Equal(attachment, Assert.Single(unchanged.Attachments));
        Assert.Single(unchanged.History);
        using var connection = OpenLive();
        Scalar(connection, "CREATE TRIGGER reject_new_attachment BEFORE INSERT ON TicketAttachments WHEN new.file_name = 'gagal.log' BEGIN SELECT RAISE(ABORT, 'fixture'); END;");
        Assert.Throws<SqliteException>(() => service.AddAttachments(ticket.Id,
            [new("sebagian.log", [1]), new("gagal.log", [2])]));
        Assert.Equal(attachment, Assert.Single(service.Open(ticket.Id, includeAttachments: true).Attachments));
        service.MoveToTrash(ticket.Id);
        Assert.Throws<InvalidOperationException>(() => service.AddAttachments(ticket.Id, [new("ditolak.log", [42])]));
    }

    [Fact]
    public void ForeignKeysAreEnforcedOnEachConnection()
    {
        CreateVersionOne();
        using var connection = OpenLive();
        var error = Assert.Throws<SqliteException>(() => Scalar(connection, """
            INSERT INTO ProgressNotes VALUES ('00000000-0000-0000-0000-000000000000', 'missing', 'Catatan', 0);
            """));
        Assert.Equal(787, error.SqliteExtendedErrorCode);
    }

    [Fact]
    public void MigratingExistingDatabaseVerifiesAndKeepsItsPreviousVersion()
    {
        var db = CreateVersionOne();
        db.SaveAppearance(AppearanceMode.Light);
        using var walWriter = OpenLive();
        Scalar(walWriter, """
            INSERT INTO Tickets (id, title, created_at, updated_at) VALUES ('IT-ABCDEF123456', 'Printer', 0, 0);
            INSERT INTO TicketEvents (ticket_id,kind,to_status,occurred_at) VALUES ('IT-ABCDEF123456','CREATE','TODO',0);
            """);
        Assert.True(File.Exists(Paths.Database + "-wal"));

        var updated = new WorkboardDatabase(Paths, "ALTER TABLE Tickets ADD COLUMN sample TEXT NOT NULL DEFAULT '';");
        updated.Initialize();

        var previous = Assert.Single(Directory.GetFiles(Paths.Backups));
        using var backup = WorkboardDatabase.Open(previous, SqliteOpenMode.ReadOnly);
        using var live = OpenLive();
        Assert.Equal(2L, Scalar(live, "PRAGMA user_version;"));
        Assert.Equal(1L, Scalar(backup, "PRAGMA user_version;"));
        Assert.Equal("delete", Scalar(backup, "PRAGMA journal_mode;"));
        Assert.Equal("ok", Scalar(backup, "PRAGMA integrity_check;"));
        Assert.Equal("Printer", Scalar(backup, "SELECT title FROM Tickets;"));
        Assert.Equal("Light", Scalar(backup, "SELECT value FROM Settings WHERE key = 'theme';"));
        Assert.Equal(AppearanceMode.Light, updated.ReadAppearance());
        Assert.Equal("", Scalar(live, "SELECT sample FROM Tickets;"));
    }

    [Fact]
    public void VersionOneCanUpgradeAndRestoreIntoVersionTwo()
    {
        var versionOne = CreateVersionOne();
        var service = new TicketService(versionOne, TimeProvider.System);
        var original = service.Create("Data dari versi satu");
        service.ChangeStatus(original.Id, TicketStatuses.Done);
        var current = new WorkboardDatabase(Paths);
        current.Initialize();
        Assert.Equal(original.Id, Assert.Single(current.ListTickets(false)).Id);
        Assert.Empty(current.ImportedNotepadEntries());

        var backup = Assert.Single(Directory.GetFiles(Paths.Backups, "pre-migration-v1-*.db"));
        using var preview = current.PreviewRestore(backup, json: false);
        Assert.Equal(1, preview.Info.Tickets);
        Assert.Empty(new WorkboardDatabase(preview.Staged).ImportedNotepadEntries());
        current.Restore(preview);
        Assert.Equal(TicketStatuses.Done, Assert.Single(current.ListTickets(false)).Status);
    }

    [Fact]
    public void FailureRollsBackAllPendingMigrations()
    {
        var db = CreateVersionOne();
        db.SaveAppearance(AppearanceMode.Dark);
        var failing = new WorkboardDatabase(Paths,
            "CREATE TABLE Stage (id INTEGER PRIMARY KEY);",
            "UPDATE Settings SET value = 'Light'; INSERT INTO Nonexistent VALUES (1);");

        Assert.Throws<SqliteException>(failing.Initialize);

        using var live = OpenLive();
        Assert.Equal(1L, Scalar(live, "PRAGMA user_version;"));
        Assert.Equal(0L, Scalar(live, "SELECT count(*) FROM sqlite_schema WHERE name = 'Stage';"));
        Assert.Equal(AppearanceMode.Dark, db.ReadAppearance());
        Assert.Single(Directory.GetFiles(Paths.Backups, "*.db"));
    }

    [Fact]
    public void UnavailableBackupPathPreventsMigration()
    {
        CreateVersionOne();
        File.WriteAllText(Paths.Backups, "File di lokasi folder backup");
        var blocked = new WorkboardDatabase(Paths, "CREATE TABLE Stage (id INTEGER PRIMARY KEY);");

        Assert.ThrowsAny<IOException>(blocked.Initialize);
        using var live = OpenLive();
        Assert.Equal(1L, Scalar(live, "PRAGMA user_version;"));
        Assert.Equal(0L, Scalar(live, "SELECT count(*) FROM sqlite_schema WHERE name = 'Stage';"));
    }

    [Fact]
    public void UnknownVersionIsPreserved()
    {
        var db = CreateVersionOne();
        db.SaveAppearance(AppearanceMode.Dark);
        using var live = OpenLive();
        Scalar(live, "PRAGMA user_version = 42;");

        Assert.Contains("42", Assert.Throws<InvalidDataException>(db.Initialize).Message);
        Assert.Equal(42L, Scalar(live, "PRAGMA user_version;"));
        Assert.Equal(AppearanceMode.Dark, db.ReadAppearance());
        Assert.False(Directory.Exists(Paths.Backups));
    }

    [Fact]
    public void ForeignKeyCheckDetectsInvalidExistingDataWithoutRemovingIt()
    {
        var db = CreateVersionOne();
        using var writer = OpenLive();
        Scalar(writer, """
            PRAGMA foreign_keys = OFF;
            INSERT INTO ProgressNotes VALUES ('00000000-0000-0000-0000-000000000000', 'missing', 'Catatan', 0);
            """);

        Assert.Throws<InvalidDataException>(db.Initialize);
        Assert.Equal(1L, Scalar(writer, "SELECT count(*) FROM ProgressNotes;"));
    }

    [Fact]
    public void UnexpectedSchemaIsReportedWithoutCreatingMissingTables()
    {
        var db = CreateVersionOne();
        using var writer = OpenLive();
        Scalar(writer, "DROP TABLE Settings;");

        Assert.Throws<InvalidDataException>(db.Initialize);
        Assert.Equal(0L, Scalar(writer, "SELECT count(*) FROM sqlite_schema WHERE name = 'Settings';"));
    }

    [Fact]
    public void InvalidDatabaseFileIsPreserved()
    {
        Directory.CreateDirectory(Paths.DataDirectory);
        var bytes = "This is not an SQLite database."u8.ToArray();
        File.WriteAllBytes(Paths.Database, bytes);
        var db = new WorkboardDatabase(Paths);

        Assert.Throws<SqliteException>(db.Initialize);
        Assert.Equal(bytes, File.ReadAllBytes(Paths.Database));
    }

    [Fact]
    public void WorkspaceLeaseBlocksSameRootAndReleasesOnDispose()
    {
        using (var first = WorkspaceLease.TryAcquire(Paths))
        {
            Assert.NotNull(first);
            Assert.Null(WorkspaceLease.TryAcquire(Paths));
            var separate = WorkspacePaths.Resolve(["--data-root", Path.Combine(temp.FullName, "separate")], "");
            using var independent = WorkspaceLease.TryAcquire(separate);
            Assert.NotNull(independent);
        }

        using var reopened = WorkspaceLease.TryAcquire(Paths);
        Assert.NotNull(reopened);
    }

    private WorkboardDatabase CreateVersionOne()
    {
        var db = new WorkboardDatabase(Paths, []);
        db.Initialize();
        return db;
    }

    private SqliteConnection OpenLive() => WorkboardDatabase.Open(Paths.Database, SqliteOpenMode.ReadWrite);

    private static object? Scalar(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    public void Dispose() => temp.Delete(recursive: true);
}
