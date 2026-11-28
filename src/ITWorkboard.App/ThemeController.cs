using System.ComponentModel;
using System.Windows;
using ITWorkboard.Core;
using Microsoft.Win32;

namespace ITWorkboard.App;

internal sealed class ThemeController : IDisposable
{
    private readonly Application app;
    private ResourceDictionary? palette;
    private AppearanceMode preference;

    public ThemeController(Application app)
    {
        this.app = app;
        Apply(AppearanceMode.System);
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
        SystemParameters.StaticPropertyChanged += OnSystemParameterChanged;
    }

    public void Apply(AppearanceMode mode)
    {
        preference = mode;
        var highContrast = SystemParameters.HighContrast;
        var dark = mode == AppearanceMode.Dark || (mode == AppearanceMode.System && SystemUsesDarkTheme());
        // Keep the experimental WPF API isolated. The app's own palette is independent of Fluent.
#pragma warning disable WPF0001
        app.ThemeMode = highContrast ? ThemeMode.None : dark ? ThemeMode.Dark : ThemeMode.Light;
#pragma warning restore WPF0001
        var next = highContrast ? HighContrastPalette() : new ResourceDictionary
        {
            Source = new Uri(dark
                ? "/ITWorkboard.App;component/Themes/Dark.xaml"
                : "/ITWorkboard.App;component/Themes/Light.xaml", UriKind.Relative)
        };
        var dictionaries = app.Resources.MergedDictionaries;
        if (palette is not null)
        {
            dictionaries.Remove(palette);
        }

        dictionaries.Add(next);
        palette = next;
    }

    private static bool SystemUsesDarkTheme()
    {
        using var preferences = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return preferences?.GetValue("AppsUseLightTheme") is 0;
    }

    private static ResourceDictionary HighContrastPalette() => new()
    {
        ["WindowBrush"] = SystemColors.WindowBrush,
        ["SurfaceBrush"] = SystemColors.WindowBrush,
        ["TextBrush"] = SystemColors.WindowTextBrush,
        ["TextMutedBrush"] = SystemColors.WindowTextBrush,
        ["SeparatorBrush"] = SystemColors.WindowTextBrush,
        ["ControlOutlineBrush"] = SystemColors.WindowTextBrush,
        ["AccentFillBrush"] = SystemColors.HighlightBrush,
        ["AccentTextBrush"] = SystemColors.HighlightTextBrush,
        ["FocusBrush"] = SystemColors.WindowTextBrush,
        ["DangerTextBrush"] = SystemColors.WindowTextBrush,
        ["StatusTodoBrush"] = SystemColors.WindowTextBrush,
        ["StatusInProgressBrush"] = SystemColors.WindowTextBrush,
        ["StatusDeferBrush"] = SystemColors.WindowTextBrush,
        ["StatusDoneBrush"] = SystemColors.WindowTextBrush,
        ["SelectionBrush"] = SystemColors.HighlightBrush,
        ["SelectionTextBrush"] = SystemColors.HighlightTextBrush
    };

    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.Color or UserPreferenceCategory.General or UserPreferenceCategory.VisualStyle)
        {
            app.Dispatcher.BeginInvoke(() => Apply(preference));
        }
    }

    private void OnSystemParameterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.HighContrast))
        {
            app.Dispatcher.BeginInvoke(() => Apply(preference));
        }
    }

    public void Dispose()
    {
        SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
        SystemParameters.StaticPropertyChanged -= OnSystemParameterChanged;
    }
}
