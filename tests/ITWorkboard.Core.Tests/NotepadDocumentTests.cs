using System.Text;
using ITWorkboard.Core;
using Xunit;

namespace ITWorkboard.Core.Tests;

public sealed class NotepadDocumentTests
{
    [Fact]
    public void WipHeadingSuggestsInProgressForEachCandidate()
    {
        var doc = Parse("# WIP:\n- Printer\n- UPS\n# TODO\n- Kabel");
        var candidates = doc.Blocks.Where(block => block.Kind == NotepadKind.Candidate);
        Assert.Equal([TicketStatuses.InProgress, TicketStatuses.InProgress, TicketStatuses.Todo],
            candidates.Select(block => block.Status));
    }

    [Fact]
    public void ParsesSectionsNumberedEntriesAndMultilineNotesWithExactLineRanges()
    {
        var doc = Parse("""
            # Selesai

            1. Perbaiki UPS
              Bukti – Café 📎
              Tanggal selesai: 2026-04-06
            2. Uji printer
            # Rencana
            Catatan umum.
            - Ganti kabel
              Jatuh tempo: 2026-05-01
            """);
        Assert.Equal(10, doc.LineCount);
        Assert.Equal([NotepadKind.Information, NotepadKind.Candidate, NotepadKind.Candidate,
            NotepadKind.Information, NotepadKind.NeedsReview, NotepadKind.Candidate], doc.Blocks.Select(row => row.Kind));
        var first = doc.Blocks[1];
        Assert.Equal((3, 5), (first.FirstLine, first.LastLine));
        Assert.Equal("Perbaiki UPS", first.Title);
        Assert.Equal("1. Perbaiki UPS\n  Bukti – Café 📎\n  Tanggal selesai: 2026-04-06", first.Text);
        Assert.Equal(TicketStatuses.Done, first.Status);
        Assert.Equal(new DateOnly(2026, 4, 6), first.CompletedOn);
        Assert.Null(doc.Blocks[2].CompletedOn);
        Assert.Equal(new DateOnly(2026, 5, 1), doc.Blocks[^1].DueOn);
        Assert.Contains("2. Uji printer", doc.Slice(3, 6).Text);
    }

    [Fact]
    public void LeavesAmbiguousDatesUnsetAndRecognizesUnchangedContentAfterLinesShift()
    {
        const string text = "- [x] Uji printer\n  Selesai pada: 2026-03-01\n  Selesai pada: 2026-03-02";
        var before = Parse(text);
        var after = Parse("# Arsip baru\r\n\r\n" + text);
        var candidate = Assert.Single(before.Blocks);
        Assert.Equal(candidate.Fingerprint, after.Blocks[^1].Fingerprint);
        Assert.NotEqual(before.SourceHash, after.SourceHash);
        Assert.Equal(TicketStatuses.Done, candidate.Status);
        Assert.Null(candidate.CompletedOn);
        Assert.Null(Assert.Single(Parse("- Cek perangkat 05/03/26").Blocks).DueOn);
    }

    [Fact]
    public void RetainsFencedInformationAndValidatesEditedSelection()
    {
        var doc = Parse("~~~text\n# Informasi\n- data\n~~~\n\n- Tiket\n  baris rangkap");
        Assert.Equal(NotepadKind.Information, doc.Blocks[0].Kind);
        Assert.Contains("# Informasi\n- data", doc.Blocks[0].Text);
        Assert.Equal(NotepadKind.Candidate, doc.Blocks[1].Kind);
        var chosen = new NotepadSelection(6, 7, "Judul baru", TicketStatuses.Defer, null, null);
        var fields = doc.ValidateSelection(doc.Slice(6, 7), chosen);
        Assert.Equal("Judul baru", fields.Title);
        Assert.Equal("- Tiket\n  baris rangkap", fields.Description);
        Assert.Throws<TicketInputException>(() => doc.ValidateSelection(doc.Slice(6, 7),
            chosen with { CompletedOn = new DateOnly(2026, 1, 1) }));
        Assert.Throws<ArgumentException>(() => doc.Slice(0, 7));
        Assert.Throws<DecoderFallbackException>(() => NotepadDocument.Parse([0xff]));
        Assert.Throws<InvalidDataException>(() => NotepadDocument.Parse(new byte[NotepadDocument.MaxBytes + 1]));
    }

    private static NotepadDocument Parse(string text) => NotepadDocument.Parse(Encoding.UTF8.GetBytes(text));
}
