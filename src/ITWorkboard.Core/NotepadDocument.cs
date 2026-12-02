using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ITWorkboard.Core;

public enum NotepadKind { Candidate, NeedsReview, Information }

public sealed record NotepadBlock(int FirstLine, int LastLine, string Heading, string Title, string Text,
    NotepadKind Kind, string? Status, DateOnly? DueOn, DateOnly? CompletedOn, string Fingerprint);

public sealed record NotepadSelection(int FirstLine, int LastLine, string Title, string Status,
    DateOnly? DueOn, DateOnly? CompletedOn);

public sealed partial class NotepadDocument
{
    public const int MaxBytes = 2 * 1024 * 1024;
    private readonly string[] lines;
    private readonly string[] headings;
    private readonly string?[] sectionStatuses;

    private NotepadDocument(string[] lines, string sourceHash)
    {
        this.lines = lines;
        SourceHash = sourceHash;
        headings = new string[lines.Length];
        sectionStatuses = new string?[lines.Length];
        Blocks = ParseBlocks().ToArray();
    }

    public string SourceHash { get; }
    public int LineCount => lines.Length;
    public IReadOnlyList<NotepadBlock> Blocks { get; }

    public static NotepadDocument Open(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > MaxBytes) throw new InvalidDataException("File catatan melebihi 2 MiB.");
        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        return Parse(bytes);
    }

    public static NotepadDocument Parse(byte[] bytes)
    {
        if (bytes.Length > MaxBytes) throw new InvalidDataException("File catatan melebihi 2 MiB.");
        var content = new UTF8Encoding(false, true).GetString(bytes);
        if (content.Contains('\0')) throw new InvalidDataException("File catatan harus berupa teks UTF-8.");
        var lines = content.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        if (lines.Length > 0 && lines[^1].Length == 0) lines = lines[..^1];
        return new NotepadDocument(lines, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    public NotepadBlock Slice(int firstLine, int lastLine)
    {
        if (firstLine < 1 || lastLine < firstLine || lastLine > lines.Length)
            throw new ArgumentException("Rentang baris di luar file catatan.");
        return Build(firstLine - 1, lastLine - 1, NotepadKind.NeedsReview);
    }

    public TicketFields ValidateSelection(NotepadBlock block, NotepadSelection selection)
    {
        if (!TicketStatuses.All.Contains(selection.Status))
            throw new TicketInputException(nameof(selection.Status), "Pilih status untuk setiap tiket yang akan diimpor.");
        if (selection.CompletedOn is not null && selection.Status != TicketStatuses.Done)
            throw new TicketInputException(nameof(selection.CompletedOn), "Tanggal selesai memerlukan status DONE.");
        if (string.IsNullOrWhiteSpace(block.Text) || block.Text.Length > 16_000)
            throw new TicketInputException(nameof(block.Text), "Pilih rentang berisi teks dengan panjang maksimal 16.000 karakter.");
        var fields = TicketService.Validate(new TicketFields(selection.Title,
            Category: block.Heading.Length <= 120 ? block.Heading : "",
            DueDate: selection.DueOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
            Description: block.Text,
            HrdIssue: selection.Status == TicketStatuses.Done ? selection.Title : ""));
        return fields with { Description = block.Text };
    }

    private IEnumerable<NotepadBlock> ParseBlocks()
    {
        var sections = new List<(int Level, string Name, string? Status)>();
        var headingLines = new bool[lines.Length];
        var codeLines = new bool[lines.Length];
        char fence = '\0';
        var fenceLength = 0;
        for (var index = 0; index < lines.Length; index++)
        {
            var trimmed = lines[index].TrimStart();
            var delimiter = trimmed.Length > 0 && trimmed[0] is '`' or '~' ? trimmed[0] : '\0';
            var run = delimiter == '\0' ? 0 : trimmed.TakeWhile(character => character == delimiter).Count();
            if (fence != '\0')
            {
                codeLines[index] = true;
                if (delimiter == fence && run >= fenceLength && trimmed[run..].Trim().Length == 0) fence = '\0';
            }
            else if (run >= 3)
            {
                codeLines[index] = true;
                (fence, fenceLength) = (delimiter, run);
            }
            else if (HeadingPattern().Match(lines[index]) is { Success: true } head)
            {
                headingLines[index] = true;
                var name = head.Groups[2].Value.Trim().TrimEnd('#').TrimEnd();
                var level = head.Groups[1].Length;
                while (sections.Count > 0 && sections[^1].Level >= level) sections.RemoveAt(sections.Count - 1);
                sections.Add((level, name, ReadStatus(name)));
            }
            headings[index] = sections.Count == 0 ? "" : sections[^1].Name;
            sectionStatuses[index] = sections.FindLast(section => section.Status is not null).Status;
        }

        var line = 0;
        while (line < lines.Length)
        {
            if (string.IsNullOrWhiteSpace(lines[line])) { line++; continue; }
            var first = line++;
            if (headingLines[first])
            {
                yield return Build(first, first, NotepadKind.Information);
                continue;
            }
            var bullet = !codeLines[first] && ItemPattern().IsMatch(lines[first]);
            while (line < lines.Length && !headingLines[line])
            {
                if (!codeLines[line] && (ItemPattern().IsMatch(lines[line]) || string.IsNullOrWhiteSpace(lines[line]))) break;
                line++;
            }
            var kind = codeLines[first] ? NotepadKind.Information
                : bullet ? NotepadKind.Candidate : NotepadKind.NeedsReview;
            yield return Build(first, line - 1, kind);
        }
    }

    private NotepadBlock Build(int first, int last, NotepadKind kind)
    {
        var source = lines[first..(last + 1)];
        var text = string.Join("\n", source);
        var lead = ItemPattern().Replace(source[0].Trim(), "");
        lead = HeadingPattern().Replace(lead, "$2");
        var checkedBox = lead.StartsWith("[x] ", StringComparison.OrdinalIgnoreCase);
        if (checkedBox || lead.StartsWith("[ ] ", StringComparison.Ordinal)) lead = lead[4..];
        var title = lead.Trim().Trim('*').Trim();
        if (title.Length > 160)
        {
            var end = char.IsHighSurrogate(title[159]) ? 159 : 160;
            title = title[..end];
        }
        var completedOn = DateMetadata(source, "tanggal selesai", "selesai pada", "completed");
        var status = Metadata(source, "status").Select(ReadStatus).OfType<string>().Distinct().ToArray();
        var suggested = status.Length == 1 ? status[0] : status.Length > 1 ? null
            : checkedBox || completedOn.HasValue ? TicketStatuses.Done : sectionStatuses[first];
        var fingerprintText = string.Join("\n", source.Select(entry => entry.Trim())).Trim().Normalize(NormalizationForm.FormC);
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprintText)));
        return new NotepadBlock(first + 1, last + 1, headings[first], title, text, kind,
            suggested ?? (kind == NotepadKind.Candidate && status.Length == 0 ? TicketStatuses.Todo : null),
            DateMetadata(source, "jatuh tempo", "due"),
            completedOn, fingerprint);
    }

    private static IEnumerable<string> Metadata(IEnumerable<string> source, string label) =>
        source.Select(line => line.Trim().TrimStart('-', '*', ' ').Replace("**", ""))
            .Where(line => line.StartsWith(label + ":", StringComparison.OrdinalIgnoreCase))
            .Select(line => line[(label.Length + 1)..].Trim());

    private static DateOnly? DateMetadata(IEnumerable<string> source, params string[] labels)
    {
        var values = labels.SelectMany(label => Metadata(source, label)).Distinct(StringComparer.Ordinal).ToArray();
        return values.Length == 1 && DateOnly.TryParseExact(values[0], "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date) ? date : null;
    }

    private static string? ReadStatus(string value) => value.Trim().TrimEnd(':').TrimEnd().ToUpperInvariant() switch
    {
        "TODO" or "TO DO" => TicketStatuses.Todo,
        "IN PROGRESS" or "WIP" => TicketStatuses.InProgress,
        "DEFER" => TicketStatuses.Defer,
        "DONE" or "SELESAI" => TicketStatuses.Done,
        _ => null
    };

    [GeneratedRegex(@"^[ ]{0,3}(#{1,6})[ \t]+(.+)$")]
    private static partial Regex HeadingPattern();

    [GeneratedRegex(@"^(?:[-+*]|[0-9]{1,8}[.)])[ \t]+")]
    private static partial Regex ItemPattern();
}
