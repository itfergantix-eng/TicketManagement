using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace ITWorkboard.App;

internal static class OutputTransfer
{
    public static bool TryCopy(string content)
    {
        try
        {
            Clipboard.SetText(content, TextDataFormat.UnicodeText);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }

    public static string? ChooseDestination(Window owner, string fileName, string extension, string filter)
    {
        var dialog = new SaveFileDialog
        {
            FileName = fileName,
            DefaultExt = extension,
            Filter = filter,
            AddExtension = true,
            OverwritePrompt = true,
            CheckPathExists = true
        };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }
}
