using ITWorkboard.Core;
using Xunit;

namespace ITWorkboard.Core.Tests;

public sealed class WorkspacePathsTests
{
    [Fact]
    public void DefaultPathsAreUnderLocalAppData()
    {
        var local = Path.Combine(Path.GetTempPath(), "profile");
        var paths = WorkspacePaths.Resolve([], local);

        Assert.Equal(Path.Combine(local, "ITWorkboard", "data", "workboard.db"), paths.Database);
        Assert.Equal(Path.Combine(local, "ITWorkboard", "backups"), paths.Backups);
        Assert.Equal(Path.Combine(local, "ITWorkboard", "workboard.lock"), paths.InstanceLock);
    }

    [Fact]
    public void OverrideUsesOnlyTheExplicitRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "mode uji");
        var paths = WorkspacePaths.Resolve(["--data-root", root + Path.DirectorySeparatorChar], "");

        Assert.Equal(root, paths.Root);
        Assert.Equal(Path.Combine(root, "data", "workboard.db"), paths.Database);
    }

    [Theory]
    [InlineData("--data-root", "relative")]
    [InlineData("--unknown", "/path")]
    [InlineData("--data-root", "")]
    public void InvalidOverridesFail(string option, string value)
    {
        Assert.Throws<ArgumentException>(() => WorkspacePaths.Resolve([option, value], ""));
    }

    [Fact]
    public void AValueIsRequiredForAnOverride()
    {
        Assert.Throws<ArgumentException>(() => WorkspacePaths.Resolve(["--data-root"], ""));
    }

    [Fact]
    public void NetworkRootsAreRejectedOnWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Throws<ArgumentException>(() => WorkspacePaths.Resolve(["--data-root", @"\\test\share"], ""));
        }
    }
}
