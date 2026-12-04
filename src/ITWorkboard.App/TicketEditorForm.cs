using CommunityToolkit.Mvvm.ComponentModel;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed partial class TicketField(string name, string label, string value, bool multiline = false) : ObservableObject
{
    public string Name { get; } = name;
    public string Label { get; } = label;
    public bool Multiline { get; } = multiline;

    [ObservableProperty]
    public partial string Value { get; set; } = value;

    [ObservableProperty]
    public partial string Error { get; set; } = "";

    partial void OnValueChanged(string value) => Error = "";
}

internal sealed record TicketFieldSection(string Heading, IReadOnlyList<TicketField> Fields);

internal sealed class TicketEditorForm
{
    private readonly Dictionary<string, TicketField> values;

    public TicketEditorForm(TicketFields fields)
    {
        Sections =
        [
            new("Ringkasan",
            [
                new(nameof(fields.Title), "Judul tiket", fields.Title),
                new(nameof(fields.Description), "Deskripsi", fields.Description, true),
                new(nameof(fields.Requester), "Peminta", fields.Requester),
                new(nameof(fields.Department), "Departemen", fields.Department),
                new(nameof(fields.Category), "Kategori atau proyek", fields.Category),
                new(nameof(fields.DueDate), "Jatuh tempo (YYYY-MM-DD)", fields.DueDate)
            ]),
            new("Investigasi",
            [
                new(nameof(fields.KnownFacts), "Fakta diketahui", fields.KnownFacts, true),
                new(nameof(fields.Blockers), "Kendala", fields.Blockers, true),
                new(nameof(fields.ExpectedOutcome), "Hasil diharapkan", fields.ExpectedOutcome, true)
            ]),
            new("Laporan HRD",
            [
                new(nameof(fields.HrdIssue), "Ringkasan masalah", fields.HrdIssue, true),
                new(nameof(fields.HrdAction), "Tindakan", fields.HrdAction, true),
                new(nameof(fields.Resolution), "Resolusi", fields.Resolution, true)
            ])
        ];
        values = Sections.SelectMany(section => section.Fields).ToDictionary(field => field.Name);
    }

    private IReadOnlyList<TicketFieldSection> Sections { get; }
    public IReadOnlyList<TicketFieldSection> SummarySections => [Sections[0], Sections[2]];
    public IReadOnlyList<TicketFieldSection> InvestigationSections => [Sections[1]];
    public TicketPriority[] Priorities { get; } = Enum.GetValues<TicketPriority>();
    public string DueDate
    {
        get => Value(nameof(TicketFields.DueDate));
        set => values[nameof(TicketFields.DueDate)].Value = value;
    }

    public TicketFields ToFields(TicketPriority priority) => new(
        Value(nameof(TicketFields.Title)), priority, Value(nameof(TicketFields.Requester)), Value(nameof(TicketFields.Department)),
        Value(nameof(TicketFields.Category)), Value(nameof(TicketFields.DueDate)), Value(nameof(TicketFields.Description)),
        Value(nameof(TicketFields.KnownFacts)), Value(nameof(TicketFields.Blockers)), Value(nameof(TicketFields.ExpectedOutcome)),
        Value(nameof(TicketFields.HrdIssue)), Value(nameof(TicketFields.HrdAction)), Value(nameof(TicketFields.Resolution)));

    public void ClearErrors()
    {
        foreach (var field in values.Values) field.Error = "";
    }

    public void SetError(TicketInputException error)
    {
        if (values.TryGetValue(error.Field, out var field)) field.Error = error.Message;
    }

    private string Value(string field) => values[field].Value;
}
