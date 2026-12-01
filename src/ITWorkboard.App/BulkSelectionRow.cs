using CommunityToolkit.Mvvm.ComponentModel;

namespace ITWorkboard.App;

internal class BulkSelectionRow<T>(T candidate, Action selectionChanged) : ObservableObject
{
    private bool isSelected;

    public T Candidate { get; } = candidate;

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            if (SetProperty(ref isSelected, value)) selectionChanged();
        }
    }
}

internal static class BulkSelection
{
    public static bool? CheckState(int selected, int total) => selected == 0 ? false : selected == total ? true : null;

    public static void SetAll<T>(IEnumerable<BulkSelectionRow<T>> rows, bool selected)
    {
        foreach (var row in rows) row.IsSelected = selected;
    }
}
