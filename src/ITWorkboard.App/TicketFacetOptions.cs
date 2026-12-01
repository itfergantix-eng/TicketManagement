using System.Collections.ObjectModel;
using ITWorkboard.Core;

namespace ITWorkboard.App;

internal sealed record FacetChoice(string Value, string Label);

internal static class TicketFacetOptions
{
    public static IReadOnlyList<FacetChoice> Priorities { get; } =
        [new("", "Semua prioritas"), .. Enum.GetNames<TicketPriority>().Select(priority => new FacetChoice(priority, priority))];

    public static void Update(ObservableCollection<FacetChoice> options, IReadOnlyList<string> labels, string? selected)
    {
        var desired = labels.ToDictionary(BoardQuery.FacetKey, label => label, StringComparer.Ordinal);
        for (var index = options.Count - 1; index >= 1; index--)
        {
            var option = options[index];
            if (option.Value != selected && !desired.ContainsKey(option.Value))
            {
                options.RemoveAt(index);
            }
        }

        var existing = options.Select(option => option.Value).ToHashSet(StringComparer.Ordinal);
        foreach (var (value, label) in desired)
        {
            if (!existing.Add(value)) continue;

            var index = 1;
            while (index < options.Count && StringComparer.OrdinalIgnoreCase.Compare(options[index].Label, label) < 0)
            {
                index++;
            }
            options.Insert(index, new FacetChoice(value, label));
        }
    }
}
