using System.IO;
using System.Windows;
using ITWorkboard.Core;
using ITWorkboard.Storage;
using Microsoft.Data.Sqlite;

namespace ITWorkboard.App;

public partial class App : Application
{
    private ThemeController? theme;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        theme = new ThemeController(this, ReadStartupAppearance(e.Args, localData));
        var model = new ShellViewModel(e.Args, localData, theme.Apply);
        var window = new MainWindow(model);
        window.SourceInitialized += (_, _) => NativeCaption.Apply(window);
        MainWindow = window;
        window.Show();
    }

    private static AppearanceMode ReadStartupAppearance(string[] args, string localData)
    {
        try
        {
            var paths = WorkspacePaths.Resolve(args, localData);
            if (File.Exists(paths.Database)) return new WorkboardDatabase(paths).ReadAppearance();
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException or InvalidDataException or SqliteException)
        {
            // Workspace initialization reports storage errors through the recovery screen.
        }

        return AppearanceMode.Dark;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        theme?.Dispose();
        base.OnExit(e);
    }
}
