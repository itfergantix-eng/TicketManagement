using System.Text;

namespace ITWorkboard.Storage;

public static class AtomicExport
{
    public static void WriteText(string destination, string content, bool utf8Bom)
    {
        var target = Path.GetFullPath(destination);
        var directory = Path.GetDirectoryName(target) ?? throw new ArgumentException("Lokasi ekspor tidak valid.");
        var temporary = Path.Combine(directory, $".itworkboard-{Guid.NewGuid():N}.tmp");
        var created = false;
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                using var writer = new StreamWriter(stream, new UTF8Encoding(utf8Bom), leaveOpen: true);
                writer.Write(content);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, target, overwrite: true);
            created = false;
        }
        finally
        {
            if (created) File.Delete(temporary);
        }
    }
}
