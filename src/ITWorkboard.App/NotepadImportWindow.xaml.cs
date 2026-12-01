using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using ITWorkboard.Core;

namespace ITWorkboard.App;

public partial class NotepadImportWindow : Window
{
    private sealed record Row(NotepadBlock Block, string Label);
    private readonly NotepadDocument document;
    private readonly IReadOnlySet<string> duplicates;
    private readonly Dictionary<(int First, int Last), NotepadSelection> selections = [];
    private readonly ObservableCollection<Row> rows = [];
    private NotepadBlock? current;

    public NotepadImportWindow(NotepadDocument document, IReadOnlySet<string> duplicates)
    {
        this.document = document;
        this.duplicates = duplicates;
        InitializeComponent();
        TicketStatus.ItemsSource = TicketStatuses.All;
        foreach (var block in document.Blocks) rows.Add(MakeRow(block));
        Blocks.ItemsSource = rows;
        Blocks.SelectedIndex = 0;
        UpdateCount();
    }

    public IReadOnlyList<NotepadSelection> SelectedEntries => selections.Values.OrderBy(entry => entry.FirstLine).ToArray();

    private Row MakeRow(NotepadBlock block)
    {
        var status = duplicates.Contains(block.Fingerprint) ? "Sudah diimpor" :
            selections.ContainsKey((block.FirstLine, block.LastLine)) ? "Dipilih" : block.Kind switch
            {
                NotepadKind.Candidate => "Calon tiket",
                NotepadKind.NeedsReview => "Perlu ditinjau",
                _ => "Informasi"
            };
        return new Row(block, $"{block.FirstLine}–{block.LastLine} · {status}\n{block.Title}");
    }

    private void ShowBlock(object sender, SelectionChangedEventArgs e) => ShowSelectedBlock();

    private void ShowSelectedBlock()
    {
        if (Blocks.SelectedItem is not Row row) return;
        var block = row.Block;
        current = block;
        selections.TryGetValue((block.FirstLine, block.LastLine), out var selection);
        FirstLine.Text = block.FirstLine.ToString(CultureInfo.InvariantCulture);
        LastLine.Text = block.LastLine.ToString(CultureInfo.InvariantCulture);
        TicketTitle.Text = selection?.Title ?? block.Title;
        TicketStatus.SelectedItem = selection is null ? block.Status : selection.Status;
        DueOn.Text = FormatDate(selection is null ? block.DueOn : selection.DueOn);
        CompletedOn.Text = FormatDate(selection is null ? block.CompletedOn : selection.CompletedOn);
        OriginalText.Text = block.Text;
        SourceLabel.Text = duplicates.Contains(block.Fingerprint) ? "Rentang ini sudah pernah diimpor." : block.Heading;
        SelectEntry.IsEnabled = !duplicates.Contains(block.Fingerprint);
        RemoveEntry.IsEnabled = selection is not null;
        Feedback.Text = "";
    }

    private void ReviewRange(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!int.TryParse(FirstLine.Text, out var first) || !int.TryParse(LastLine.Text, out var last))
                throw new ArgumentException("Masukkan nomor baris awal dan akhir.");
            var row = rows.FirstOrDefault(item => item.Block.FirstLine == first && item.Block.LastLine == last);
            if (row is null)
            {
                row = MakeRow(document.Slice(first, last));
                rows.Insert(rows.TakeWhile(item => item.Block.FirstLine <= first).Count(), row);
            }
            Blocks.SelectedItem = row;
            Blocks.ScrollIntoView(row);
            ShowSelectedBlock();
        }
        catch (ArgumentException error)
        {
            Feedback.Text = error.Message;
        }
    }

    private void AddSelection(object sender, RoutedEventArgs e)
    {
        if (current is not { } block || duplicates.Contains(block.Fingerprint)) return;
        try
        {
            if (FirstLine.Text.Trim() != block.FirstLine.ToString(CultureInfo.InvariantCulture)
                || LastLine.Text.Trim() != block.LastLine.ToString(CultureInfo.InvariantCulture))
                throw new ArgumentException("Klik Tinjau rentang setelah mengubah batas baris.");
            var selection = new NotepadSelection(block.FirstLine, block.LastLine, TicketTitle.Text,
                TicketStatus.SelectedItem as string ?? "", ParseDate(DueOn.Text), ParseDate(CompletedOn.Text));
            document.ValidateSelection(block, selection);
            if (selections.Values.Any(entry => (entry.FirstLine, entry.LastLine) != (block.FirstLine, block.LastLine)
                && entry.FirstLine <= block.LastLine && block.FirstLine <= entry.LastLine))
                throw new ArgumentException("Rentang bertumpang tindih. Lepas pilihan lama sebelum menyimpan rentang baru.");
            selections[(block.FirstLine, block.LastLine)] = selection;
            RefreshRow(block, "Pilihan disimpan.");
        }
        catch (Exception error) when (error is ArgumentException or TicketInputException)
        {
            Feedback.Text = error.Message;
        }
    }

    private void RemoveSelection(object sender, RoutedEventArgs e)
    {
        if (current is not { } block) return;
        selections.Remove((block.FirstLine, block.LastLine));
        RefreshRow(block, "Pilihan dilepas.");
    }

    private void RefreshRow(NotepadBlock block, string message)
    {
        var index = Blocks.SelectedIndex;
        rows[index] = MakeRow(block);
        Blocks.SelectedIndex = index;
        UpdateCount();
        Feedback.Text = message;
    }

    private void UpdateCount()
    {
        SelectedTotal.Text = $"{selections.Count} dipilih · {document.LineCount} baris sumber";
        ImportButton.IsEnabled = selections.Count > 0;
    }

    private void Approve(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this, $"Tambahkan {selections.Count} tiket terpilih setelah membuat backup?",
                "Konfirmasi impor", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            DialogResult = true;
    }

    private static DateOnly? ParseDate(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (DateOnly.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)) return day;
        throw new ArgumentException("Gunakan tanggal yang valid dengan format YYYY-MM-DD.");
    }

    private static string FormatDate(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
}
