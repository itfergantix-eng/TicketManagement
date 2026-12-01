using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ITWorkboard.Storage.Tests;

public sealed partial class TicketStoreTests
{
    [Fact]
    public void BackupIncludesCommittedWalAndRotatesOnlyVerifiedDailyFiles()
    {
        var db = Open();
        var service = new TicketService(db, clock);
        using var wal = WorkboardDatabase.Open(Paths.Database, SqliteOpenMode.ReadWrite);
        var ticket = service.Create("Printer");
        var latest = service.AddNote(ticket.Id, "Transaksi terakhir");
        Assert.True(File.Exists(Paths.Database + "-wal"));
        var first = new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
        db.BackupIfDue(first, afterMutation: true);
        var firstDay = Assert.Single(Directory.GetFiles(Paths.Backups, "daily-*.db"));
        using (var preview = db.PreviewRestore(firstDay, json: false))
        {
            Assert.Equal(1, preview.Info.Notes);
            var snapshot = new WorkboardDatabase(preview.Staged);
            Assert.Equal(latest, Assert.Single(snapshot.ReadTicket(ticket.Id)!.Notes));
        }
        var copy = Path.Combine(Paths.Backups, "manual.db");
        db.CreateBackup(copy);
        for (var day = 1; day < 9; day++) db.BackupIfDue(first.AddDays(day), afterMutation: true);
        Assert.Equal(7, Directory.GetFiles(Paths.Backups, "daily-*.db").Length);
        Assert.False(File.Exists(firstDay));
        Assert.True(File.Exists(copy));
        Assert.Throws<ArgumentException>(() => db.CreateBackup(Paths.Database));
        Assert.ThrowsAny<IOException>(() => db.CreateBackup(Path.Combine(temp.FullName, "missing", "backup.db")));
        Assert.Equal(7, Directory.GetFiles(Paths.Backups, "daily-*.db").Length);
    }

    [Fact]
    public void FailedBackupValidationAndPublishPreserveExistingBackup()
    {
        var db = Open();
        var ticket = new TicketService(db, clock).Create("Fixture");
        var backup = Path.Combine(temp.FullName, "guard.db");
        db.CreateBackup(backup);
        var original = File.ReadAllBytes(backup);
        using (File.Open(backup, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var failure = Record.Exception(() => db.CreateBackup(backup));
            Assert.True(failure is IOException or UnauthorizedAccessException);
        }
        Assert.Equal(original, File.ReadAllBytes(backup));

        Execute("UPDATE Tickets SET status = 'DEFER';");
        Assert.Throws<InvalidDataException>(() => db.CreateBackup(backup));
        Assert.Equal(original, File.ReadAllBytes(backup));
        Assert.Empty(Directory.GetFiles(temp.FullName, "*.tmp"));
        using var preview = db.PreviewRestore(backup, false);
        Assert.Equal(ticket.Id, Assert.Single(new WorkboardDatabase(preview.Staged).ListTickets(false)).Id);
    }

    [Fact]
    public void SqliteAndJsonRestoreRoundTripDomainRowsAndKeepGuardBackup()
    {
        var db = Open();
        var service = new TicketService(db, clock);
        db.SaveAppearance(AppearanceMode.Dark);
        var done = service.Create("Printer Café");
        service.AddNote(done.Id, "Simpan catatan");
        service.ChangeStatus(done.Id, TicketStatuses.Done, new TicketFields(done.Title, HrdIssue: "Antrean"));
        var trashed = service.Create("Arsip");
        service.MoveToTrash(trashed.Id);
        var active = service.Create("UPS");
        var history = service.Open(done.Id).History;
        var period = Day(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime));
        var sql = Path.Combine(temp.FullName, "backup.db");
        var json = Path.Combine(temp.FullName, "restore.json");
        db.CreateBackup(sql);
        db.ExportJson(json);

        foreach (var (source, isJson) in new[] { (sql, false), (json, true) })
        {
            service.MoveToTrash(active.Id);
            db.SaveAppearance(AppearanceMode.Light);
            using var preview = db.PreviewRestore(source, isJson);
            Assert.Equal(3, preview.Info.Tickets);
            Assert.Equal(1, preview.Info.Notes);
            Assert.Contains(db.ListTickets(true), ticket => ticket.Id == active.Id);
            db.Restore(preview);
            Assert.Equal(AppearanceMode.Dark, db.ReadAppearance());
            Assert.Equal(trashed.Id, Assert.Single(db.ListTickets(true)).Id);
            Assert.Equal(history, service.Open(done.Id).History);
            Assert.Equal("Simpan catatan", Assert.Single(service.Open(done.Id).Notes).Body);
            Assert.Equal("Antrean", Assert.Single(db.ListReportCandidates(period, TestContext.Current.CancellationToken)).Issue);
            Assert.Equal(active.Id, Assert.Single(db.ListHandoffCandidates(TestContext.Current.CancellationToken)).Summary.Id);
        }
        Assert.Equal(2, Directory.GetFiles(Paths.Backups, "pre-restore-*.db").Length);
    }

    [Fact]
    public void RejectsInvalidOversizeJsonAndRollsBackHealthyRestoreOnWriteFailure()
    {
        var db = Open();
        var service = new TicketService(db, clock);
        var before = service.Create("Sebelum");
        var json = Path.Combine(temp.FullName, "data.json");
        db.ExportJson(json);
        using var preview = db.PreviewRestore(json, true);
        var after = service.Create("Sesudah");
        Execute("""
            CREATE TRIGGER block_restore BEFORE INSERT ON Tickets WHEN NEW.title = 'Sebelum'
            BEGIN SELECT RAISE(ABORT, 'Synthetic fault'); END;
            """);
        Assert.Equal(1811, Assert.Throws<SqliteException>(() => db.Restore(preview)).SqliteExtendedErrorCode);
        Assert.Equal(new[] { before.Id, after.Id }.Order(), db.ListTickets(false).Select(ticket => ticket.Id).Order());
        Assert.Single(Directory.GetFiles(Paths.Backups, "pre-restore-*.db"));

        var content = File.ReadAllText(json);
        var data = JsonNode.Parse(content)!.AsObject();
        var rows = data["Tickets"]!.AsArray();
        rows.Add(rows[0]!.DeepClone());
        File.WriteAllText(json, data.ToJsonString());
        Assert.Throws<SqliteException>(() => db.PreviewRestore(json, true));
        data = JsonNode.Parse(content)!.AsObject();
        data["TicketEvents"] = new JsonArray();
        File.WriteAllText(json, data.ToJsonString());
        Assert.Throws<InvalidDataException>(() => db.PreviewRestore(json, true));
        File.WriteAllText(json, "{invalid}");
        Assert.ThrowsAny<JsonException>(() => db.PreviewRestore(json, true));
        using (var oversized = File.OpenWrite(json)) oversized.SetLength(50 * 1024 * 1024 + 1);
        Assert.Throws<InvalidDataException>(() => db.PreviewRestore(json, true));
        Assert.Equal(2, db.ListTickets(false).Count);
    }

    [Theory]
    [InlineData("prepared")]
    [InlineData("quarantined")]
    [InlineData("installed")]
    public void RecoveryResumesAtEachCrashCheckpointAndRetainsCorruptSource(string phase)
    {
        var database = Open();
        var restored = new TicketService(database, clock).Create("Fixture");
        var backup = Path.Combine(temp.FullName, "recovery.db");
        database.CreateBackup(backup);
        var corrupt = "Data rusak sintetis"u8.ToArray();
        File.WriteAllBytes(Paths.Database, corrupt);
        File.WriteAllText(Path.Combine(Paths.DataDirectory, "workboard.db-wal"), "Sidecar fixture");
        using (var preview = database.PreviewRestore(backup, json: false))
        {
            Assert.Throws<InjectedFailure>(() => database.Recover(preview, checkpoint =>
            {
                if (checkpoint == phase) throw new InjectedFailure();
            }));
        }
        var restarted = new WorkboardDatabase(Paths);
        restarted.Initialize();
        Assert.Equal(restored.Id, Assert.Single(restarted.ListTickets(false)).Id);
        var quarantine = Assert.Single(Directory.GetDirectories(Paths.Root, "quarantine-*"));
        Assert.Equal(corrupt, File.ReadAllBytes(Path.Combine(quarantine, "workboard.db")));
        Assert.Equal("Sidecar fixture", File.ReadAllText(Path.Combine(quarantine, "workboard.db-wal")));
        Assert.False(File.Exists(Path.Combine(Paths.Root, "recovery.pending")));
    }

    [Fact]
    public void MissingRecoveryStageReturnsOriginalFilesInsteadOfCreatingEmptyWorkspace()
    {
        var db = Open();
        var backup = Path.Combine(temp.FullName, "candidate.db");
        db.CreateBackup(backup);
        var original = "Content to preserve"u8.ToArray();
        File.WriteAllBytes(Paths.Database, original);
        using var preview = db.PreviewRestore(backup, false);
        Assert.Throws<InjectedFailure>(() => db.Recover(preview, phase =>
        {
            if (phase == "quarantined") throw new InjectedFailure();
        }));
        Directory.Delete(Assert.Single(Directory.GetDirectories(Paths.Root, "recovery-*")), recursive: true);
        var restarted = new WorkboardDatabase(Paths);
        Assert.Throws<InvalidDataException>(restarted.Initialize);
        Assert.Equal(original, File.ReadAllBytes(Paths.Database));
        Assert.False(File.Exists(Path.Combine(Paths.Root, "recovery.pending")));
    }

    [Fact]
    public void NotepadImportIsAtomicDeduplicatedAndReportsUseHistoricalDates()
    {
        var db = Open();
        var service = new TicketService(db, clock);
        var existing = service.Create("Tiket lama");
        const string source = "# Selesai\n- Printer\n  Tanggal selesai: 2026-10-02\n  Bukti baris kedua\n- UPS\n# TODO\n- Kabel";
        var document = NotepadDocument.Parse(Encoding.UTF8.GetBytes(source));
        var selected = document.Blocks.Where(block => block.Kind == NotepadKind.Candidate).Select(block =>
            new NotepadSelection(block.FirstLine, block.LastLine, block.Title, block.Status!, block.DueOn, block.CompletedOn)).ToArray();
        Assert.Single(db.ListTickets(false));
        Assert.Empty(db.ImportedNotepadEntries());
        Assert.Equal(3, db.ImportNotepad(document, selected, clock.GetUtcNow()).Count);
        Assert.Contains(db.ListTickets(false), row => row.Id == existing.Id);
        var printer = db.ListTickets(false).Single(row => row.Title == "Printer");
        Assert.Contains("  Bukti baris kedua", service.Open(printer.Id).Fields.Description);
        Assert.Equal(clock.GetUtcNow(), service.Open(printer.Id).History[0].OccurredAt);
        Assert.Single(Directory.GetFiles(Paths.Backups, "pre-import-*.db"));
        var shifted = NotepadDocument.Parse(Encoding.UTF8.GetBytes("\n\n" + source));
        Assert.Throws<InvalidDataException>(() => db.ImportNotepad(shifted,
            [selected[0] with { FirstLine = selected[0].FirstLine + 2, LastLine = selected[0].LastLine + 2 }], clock.GetUtcNow()));

        var token = TestContext.Current.CancellationToken;
        var historical = Day(new DateOnly(2026, 10, 2));
        Assert.Equal(printer.Id, Assert.Single(db.ListReportCandidates(historical, token)).TicketId);
        Assert.Empty(db.ListReportCandidates(Day(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)), token));
        var pending = Assert.Single(db.PendingNotepadCompletions());
        db.ConfirmNotepadCompletion(pending.TicketId, new DateOnly(2026, 10, 2));
        Assert.Equal(2, db.ListReportCandidates(historical, token).Count);
        Assert.Empty(db.PendingNotepadCompletions());
        var json = Path.Combine(temp.FullName, "imported.json");
        db.ExportJson(json);
        using var roundTrip = db.PreviewRestore(json, true);
        var restored = new WorkboardDatabase(roundTrip.Staged);
        Assert.Equal(db.ImportedNotepadEntries().Order(), restored.ImportedNotepadEntries().Order());
        Assert.Equal(2, restored.ListReportCandidates(historical, token).Count);

        Execute("""
            CREATE TRIGGER reject_second BEFORE INSERT ON Tickets WHEN NEW.title = 'Tolak'
            BEGIN SELECT RAISE(ABORT, 'Synthetic fault'); END;
            """);
        var failed = NotepadDocument.Parse("- Masuk\n- Tolak"u8.ToArray());
        var batch = failed.Blocks.Select(block => new NotepadSelection(block.FirstLine, block.LastLine, block.Title,
            TicketStatuses.Todo, null, null)).ToArray();
        Assert.Throws<SqliteException>(() => db.ImportNotepad(failed, batch, clock.GetUtcNow()));
        Assert.Equal(4, db.ListTickets(false).Count);
        Assert.Equal(3, db.ImportedNotepadEntries().Count);
        Assert.Equal(2, Directory.GetFiles(Paths.Backups, "pre-import-*.db").Length);
    }

    private static ReportPeriod Day(DateOnly date) => new(date, date, ReportPreset.Custom, TimeZoneInfo.Utc);

    private sealed class InjectedFailure : Exception;
}
