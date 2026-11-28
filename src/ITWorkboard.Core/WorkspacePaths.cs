namespace ITWorkboard.Core;

public sealed class WorkspacePaths
{
    private WorkspacePaths(string root)
    {
        Root = root;
    }

    public string Root { get; }
    public string DataDirectory => Path.Combine(Root, "data");
    public string Database => Path.Combine(DataDirectory, "workboard.db");
    public string Backups => Path.Combine(Root, "backups");
    public string InstanceLock => Path.Combine(Root, "workboard.lock");

    public static WorkspacePaths Resolve(IReadOnlyList<string> args, string localAppData)
    {
        var root = args.Count switch
        {
            0 => Path.Combine(localAppData, "ITWorkboard"),
            2 when args[0] == "--data-root" => args[1],
            _ => throw new ArgumentException("Gunakan --data-root dengan satu path absolut.")
        };

        if (!Path.IsPathFullyQualified(root))
        {
            throw new ArgumentException("Lokasi data harus berupa path lokal absolut.");
        }

        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var volume = Path.GetPathRoot(root)!;
        if (OperatingSystem.IsWindows() && (volume.StartsWith(@"\\") || new DriveInfo(volume).DriveType == DriveType.Network))
        {
            throw new ArgumentException("Pilih lokasi data di drive lokal.");
        }

        return new WorkspacePaths(root);
    }
}
