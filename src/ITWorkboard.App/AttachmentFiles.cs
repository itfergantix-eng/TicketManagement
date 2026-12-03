using System.IO;
using System.Windows;
using ITWorkboard.Core;
using Microsoft.Win32;

namespace ITWorkboard.App;

internal static class AttachmentFiles
{
    internal sealed record PendingFile(string Path, string FileName, long Size);

    public static string[] Choose(Window owner)
    {
        const string supported = "*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif;*.pdf;*.log;*.txt";
        var dialog = new OpenFileDialog { Filter = $"Lampiran yang didukung|{supported}", Multiselect = true, CheckFileExists = true };
        return dialog.ShowDialog(owner) == true ? dialog.FileNames : [];
    }

    public static PendingFile[] Validate(IReadOnlyList<string> paths)
    {
        if (paths.Count > TicketAttachmentLimits.FileCount)
            throw new TicketInputException(nameof(TicketDetail.Attachments), "Pilih maksimal 5 lampiran.");
        var files = paths.Select(path =>
        {
            var file = new FileInfo(path);
            if (!TicketAttachmentLimits.SupportsExtension(file.Extension.ToLowerInvariant()) ||
                file.Length is 0 or > TicketAttachmentLimits.FileBytes)
                throw new TicketInputException(nameof(TicketDetail.Attachments),
                    $"Gunakan tipe yang didukung dan ukuran 1 byte–10 MiB untuk {file.Name}.");
            return new PendingFile(file.FullName, file.Name, file.Length);
        }).ToArray();
        if (files.Sum(file => file.Size) > TicketAttachmentLimits.TotalBytes)
            throw new TicketInputException(nameof(TicketDetail.Attachments), "Ukuran total lampiran melebihi 25 MiB.");
        return files;
    }

    public static NewTicketAttachment[] Read(IReadOnlyList<string> paths)
    {
        return Validate(paths).Select(file =>
        {
            using var input = new FileStream(file.Path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (input.Length != file.Size)
                throw new TicketInputException(nameof(TicketDetail.Attachments), $"Ukuran {file.FileName} berubah. Coba simpan lagi.");
            var content = new byte[(int)file.Size];
            input.ReadExactly(content);
            return new NewTicketAttachment(file.FileName, content);
        }).ToArray();
    }
}
