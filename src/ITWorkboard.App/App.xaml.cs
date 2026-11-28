using System.Windows;

namespace ITWorkboard.App;

public partial class App : Application
{
    private ThemeController? theme;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        theme = new ThemeController(this);
        var model = new ShellViewModel(e.Args,
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), theme.Apply);
        var window = new MainWindow(model);
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        theme?.Dispose();
        base.OnExit(e);
    }
}
