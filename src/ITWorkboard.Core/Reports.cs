using System.Globalization;
using System.Text;

namespace ITWorkboard.Core;

public enum ReportFormat { Text, Markdown, Csv }

public sealed record CompletionCandidate(long EventId, string TicketId, DateTimeOffset CompletedAt, string CurrentStatus,
    string Title, string Requester, string Department, string Category, TicketPriority Priority,
    string Issue, string Action, string Resolution, DateOnly? HistoricalDate = null)
{
    public bool Reopened => CurrentStatus != TicketStatuses.Done;
    public DateOnly CompletionDate(ReportPeriod period) => HistoricalDate ?? period.LocalDate(CompletedAt);
}

public sealed record ReportFilter(string Category = "", string Department = "", TicketPriority? Priority = null)
{
    public bool Matches(CompletionCandidate candidate) =>
        (Category.Length == 0 || BoardQuery.FacetKey(candidate.Category) == BoardQuery.FacetKey(Category))
        && (Department.Length == 0 || BoardQuery.FacetKey(candidate.Department) == BoardQuery.FacetKey(Department))
        && (!Priority.HasValue || candidate.Priority == Priority);
}

public sealed record ReportPayload(ReportFormat Format, string Content, string FileName);

public static class ReportFormatter
{
    private const string Missing = "Belum dicatat";
    private const string Line = "\r\n";
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    public static ReportPayload Build(ReportPeriod period, IEnumerable<CompletionCandidate> selected,
        ReportTemplate template, ReportFormat format, bool includeIdentity)
    {
        var rows = selected.OrderByDescending(candidate => candidate.CompletedAt)
            .ThenBy(candidate => candidate.TicketId, StringComparer.Ordinal).ToArray();
        var type = template == ReportTemplate.Weekly ? "Mingguan" : "Bulanan";
        var range = period.Preset == ReportPreset.Custom ? $"Periode {period.DisplayRange()}" : period.DisplayRange();
        var caption = $"Laporan IT {type} | {range} | {rows.Length} pekerjaan";
        var extension = format switch { ReportFormat.Markdown => ".md", ReportFormat.Csv => ".csv", _ => ".txt" };
        var fileName = FormattableString.Invariant($"laporan-it-{period.Start:yyyyMMdd}-{period.End:yyyyMMdd}{extension}");
        return new ReportPayload(format, format == ReportFormat.Csv
            ? Csv(period, rows, includeIdentity)
            : Narrative(period, rows, caption, format == ReportFormat.Markdown, includeIdentity), fileName);
    }

    private static string Narrative(ReportPeriod period, IReadOnlyList<CompletionCandidate> rows, string caption,
        bool markdown, bool includeIdentity)
    {
        var builder = new StringBuilder();
        if (markdown) builder.Append("# ");
        builder.Append(caption).Append(Line);
        foreach (var item in rows)
        {
            builder.Append(Line);
            if (markdown) builder.Append("## ");
            builder.Append(item.CompletionDate(period).ToString("d MMMM", Indonesian))
                .Append(" — ").Append(NarrativeValue(item.Title, markdown)).Append(Line);
            if (includeIdentity)
            {
                if (!string.IsNullOrWhiteSpace(item.Requester)) Add("Peminta", item.Requester);
                if (!string.IsNullOrWhiteSpace(item.Department)) Add("Departemen", item.Department);
            }
            Add("Masalah", item.Issue);
            Add("Tindakan", item.Action);
            Add("Hasil", item.Resolution);
        }
        return builder.ToString();

        void Add(string label, string value)
        {
            if (markdown) builder.Append("- **").Append(label).Append("** — ");
            else builder.Append(label).Append(" — ");
            builder.Append(NarrativeValue(OrMissing(value), markdown)).Append(Line);
        }
    }

    private static string Csv(ReportPeriod period, IReadOnlyList<CompletionCandidate> rows, bool includeIdentity)
    {
        var builder = new StringBuilder();
        if (includeIdentity)
        {
            Add(["ID", "Tanggal selesai", "Judul", "Masalah", "Tindakan", "Hasil", "Peminta", "Departemen"]);
        }
        else
        {
            Add(["ID", "Tanggal selesai", "Judul", "Masalah", "Tindakan", "Hasil"]);
        }

        foreach (var item in rows)
        {
            string[] cells =
            [
                item.TicketId, item.CompletionDate(period).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                item.Title, OrMissing(item.Issue), OrMissing(item.Action), OrMissing(item.Resolution)
            ];
            Add(includeIdentity ? [.. cells, item.Requester, item.Department] : cells);
        }
        return builder.ToString();

        void Add(IEnumerable<string> cells) => builder.AppendJoin(',', cells.Select(CsvCell)).Append(Line);
    }

    private static string CsvCell(string value)
    {
        var normalized = value.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", Line);
        var trimmed = normalized.AsSpan().TrimStart();
        if ((normalized.Length > 0 && normalized[0] is '\t' or '\r' or '\n') ||
            (!trimmed.IsEmpty && trimmed[0] is '=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠'))
        {
            normalized = "'" + normalized;
        }
        return "\"" + normalized.Replace("\"", "\"\"") + "\"";
    }

    private static string NarrativeValue(string value, bool markdown)
    {
        var normalized = value.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalized.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0);
        return string.Join(" ", markdown ? lines.Select(EscapeMarkdown) : lines);
    }

    private static string EscapeMarkdown(string value)
    {
        const string punctuation = "\\`*_{}[]()#+-.!|<>~&";
        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (punctuation.Contains(character)) builder.Append('\\');
            builder.Append(character);
        }
        return builder.ToString();
    }

    private static string OrMissing(string value) => string.IsNullOrWhiteSpace(value) ? Missing : value;
}
