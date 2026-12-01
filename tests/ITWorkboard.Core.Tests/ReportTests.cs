using ITWorkboard.Core;
using Xunit;

namespace ITWorkboard.Core.Tests;

public sealed class ReportTests
{
    [Theory]
    [InlineData(ReportPreset.ThisWeek, "2028-02-28", "2028-03-05")]
    [InlineData(ReportPreset.LastWeek, "2028-02-21", "2028-02-27")]
    [InlineData(ReportPreset.ThisMonth, "2028-02-01", "2028-02-29")]
    [InlineData(ReportPreset.LastMonth, "2028-01-01", "2028-01-31")]
    public void PresetsUseMondaysAndCalendarMonths(ReportPreset preset, string start, string end)
    {
        var period = ReportPeriod.Resolve(preset, new DateOnly(2028, 2, 29), TimeZoneInfo.Utc);
        Assert.Equal((DateOnly.ParseExact(start, "yyyy-MM-dd"), DateOnly.ParseExact(end, "yyyy-MM-dd")),
            (period.Start, period.End));
    }

    [Fact]
    public void SingleDayCustomRangeIncludesAllOfTheLocalDay()
    {
        var local = TimeZoneInfo.CreateCustomTimeZone("UTC+7", TimeSpan.FromHours(7), "UTC+7", "UTC+7");
        var day = new DateOnly(2026, 11, 26);
        var period = ReportPeriod.Resolve(ReportPreset.Custom, day, local, day, day);
        Assert.Equal((Utc(11, 25, 17), Utc(11, 26, 17)), period.UtcRange());
        Assert.Equal(day, period.LocalDate(Utc(11, 25, 17)));
        Assert.Equal(day.AddDays(1), period.LocalDate(Utc(11, 26, 17)));
        Assert.Throws<ArgumentException>(() => ReportPeriod.Resolve(ReportPreset.Custom, day, local, day, day.AddDays(-1)));
    }

    [Fact]
    public void InvalidMidnightAdvancesToTheFirstValidInstant()
    {
        var zone = DaylightZone();
        var day = new DateOnly(2026, 3, 8);
        Assert.True(zone.IsInvalidTime(day.ToDateTime(TimeOnly.MinValue)));
        var period = ReportPeriod.Resolve(ReportPreset.Custom, day, zone, day, day);
        Assert.Equal((Utc(3, 8, 5), Utc(3, 9, 4)), period.UtcRange());
    }

    [Fact]
    public void AmbiguousMidnightUsesTheEarlierUtcInstant()
    {
        var zone = DaylightZone();
        var day = new DateOnly(2026, 11, 1);
        Assert.True(zone.IsAmbiguousTime(day.ToDateTime(TimeOnly.MinValue)));
        var period = ReportPeriod.Resolve(ReportPreset.Custom, day, zone, day, day);
        Assert.Equal((Utc(11, 1, 4), Utc(11, 2, 5)), period.UtcRange());
    }

    [Fact]
    public void WeeklyTextIsGoldenAndDefaultsToNoIdentities()
    {
        var period = ReportPeriod.Resolve(ReportPreset.ThisWeek, new DateOnly(2026, 11, 28), TimeZoneInfo.Utc);
        var report = ReportFormatter.Build(period, [Printer()], ReportTemplate.Weekly, ReportFormat.Text, false);
        var expected = """
            Laporan IT Mingguan | 23–29 November 2026 | 1 pekerjaan

            26 November — Printer ruang HR
            Masalah — Dokumen tidak keluar dari antrean.
            Tindakan — Antrean dibersihkan dan printer diuji.
            Hasil — Pencetakan kembali normal.
            """;
        Assert.Equal(Crlf(expected), report.Content);
        Assert.DoesNotContain("Rué", report.Content);
        Assert.DoesNotContain("HRD", report.Content);
    }

    [Fact]
    public void MonthlyMarkdownEscapesUserTextAndIncludesIdentityOnlyOnRequest()
    {
        var period = ReportPeriod.Resolve(ReportPreset.ThisMonth, new DateOnly(2026, 11, 28), TimeZoneInfo.Utc);
        var row = Printer() with { Title = "[Café](x)", Issue = "<tag>\nBaris berikut", Action = "  " };
        var payload = ReportFormatter.Build(period, [row], ReportTemplate.Monthly, ReportFormat.Markdown, true);
        var expected = """
            # Laporan IT Bulanan | 1–30 November 2026 | 1 pekerjaan

            ## 26 November — \[Café\]\(x\)
            - **Peminta** — Rué
            - **Departemen** — HRD
            - **Masalah** — \<tag\> Baris berikut
            - **Tindakan** — Belum dicatat
            - **Hasil** — Pencetakan kembali normal\.
            """;
        Assert.Equal(Crlf(expected), payload.Content);
        Assert.Equal("laporan-it-20261101-20261130.md", payload.FileName);
    }

    [Fact]
    public void CsvQuotesCommaQuoteAndNewlineAndProtectsFormulaPrefixes()
    {
        var day = new DateOnly(2026, 11, 26);
        var period = ReportPeriod.Resolve(ReportPreset.Custom, day, TimeZoneInfo.Utc, day, day);
        var row = Printer() with
        {
            Title = "Café, \"ruang HR\"",
            Issue = "Buka\nCek",
            Action = "  =2+2",
            Resolution = "\t@sample",
            Requester = "＋1"
        };
        var csv = ReportFormatter.Build(period, [row], ReportTemplate.Monthly, ReportFormat.Csv, true);
        Assert.Equal("\"ID\",\"Tanggal selesai\",\"Judul\",\"Masalah\",\"Tindakan\",\"Hasil\",\"Peminta\",\"Departemen\"\r\n" +
                     "\"IT-ABCD00000001\",\"2026-11-26\",\"Café, \"\"ruang HR\"\"\",\"Buka\r\nCek\",\"'  =2+2\",\"'\t@sample\",\"'＋1\",\"HRD\"\r\n",
            csv.Content);
        var text = ReportFormatter.Build(period, [row], ReportTemplate.Monthly, ReportFormat.Text, false);
        Assert.StartsWith("Laporan IT Bulanan | Periode 26 November 2026", text.Content);
    }

    [Fact]
    public void RowsAreSortedByCompletionThenId()
    {
        var period = ReportPeriod.Resolve(ReportPreset.ThisMonth, new DateOnly(2026, 11, 28), TimeZoneInfo.Utc);
        var rows = new[]
        {
            Printer() with { TicketId = "IT-C", Title = "Tiket C", CompletedAt = Utc(11, 25, 18) },
            Printer() with { TicketId = "IT-B", Title = "Tiket B" },
            Printer() with { TicketId = "IT-A", Title = "Tiket A" }
        };
        var csv = ReportFormatter.Build(period, rows, ReportTemplate.Monthly, ReportFormat.Csv, false);
        Assert.Equal(new[] { "\"IT-A\"", "\"IT-B\"", "\"IT-C\"" }, csv.Content.Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
            .Skip(1).Select(line => line.Split(',')[0]));
    }

    private static CompletionCandidate Printer() => new(1, "IT-ABCD00000001", Utc(11, 26, 14), TicketStatuses.Done,
        "Printer ruang HR", "Rué", "HRD", "Perangkat", TicketPriority.High,
        "Dokumen tidak keluar dari antrean.", "Antrean dibersihkan dan printer diuji.", "Pencetakan kembali normal.");

    private static DateTimeOffset Utc(int month, int day, int hour) => new(2026, month, day, hour, 0, 0, TimeSpan.Zero);
    private static string Crlf(string text) => text.Replace("\r\n", "\n").Replace("\n", "\r\n") + "\r\n";

    private static TimeZoneInfo DaylightZone()
    {
        var start = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 3, 8);
        var end = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 1, 0, 0), 11, 1);
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2026, 1, 1), new DateTime(2026, 12, 31),
            TimeSpan.FromHours(1), start, end);
        return TimeZoneInfo.CreateCustomTimeZone("Report DST", TimeSpan.FromHours(-5), "Report DST", "Standard", "Daylight", [rule]);
    }
}
