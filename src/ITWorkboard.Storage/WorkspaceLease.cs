using ITWorkboard.Core;

namespace ITWorkboard.Storage;

public sealed class WorkspaceLease : IDisposable
{
    private readonly FileStream handle;

    private WorkspaceLease(FileStream handle)
    {
        this.handle = handle;
    }

    public static WorkspaceLease? TryAcquire(WorkspacePaths paths)
    {
        Directory.CreateDirectory(paths.Root);
        try
        {
            return new WorkspaceLease(new FileStream(paths.InstanceLock, FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None));
        }
        catch (IOException error) when ((error.HResult & 0xffff) is 32 or 33)
        {
            return null;
        }
    }

    public void Dispose() => handle.Dispose();
}
