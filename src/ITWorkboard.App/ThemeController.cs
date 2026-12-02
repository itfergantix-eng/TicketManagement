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
    private (bool Dark, bool Contrast)? appliedTheme;

    public ThemeController(Application app, AppearanceMode initialAppearance)
    {
        this.app = app;
        Apply(initialAppearance);
        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
        SystemParameters.StaticPropertyChanged += OnSystemParameterChanged;
    }

    public void Apply(AppearanceMode mode)
    {
        preference = mode;
        var highContrast = SystemParameters.HighContrast;
        var dark = mode == AppearanceMode.Dark || (mode == AppearanceMode.System && SystemUsesDarkTheme());
        var nextTheme = (dark, highContrast);
        if (appliedTheme == nextTheme) return;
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
        appliedTheme = nextTheme;
        if (app.MainWindow is { } window)
        {
            NativeCaption.Apply(window);
            if (window is MainWindow main) main.AnimateTheme();
        }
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
        ["ElevatedBrush"] = SystemColors.WindowBrush,
        ["TextBrush"] = SystemColors.WindowTextBrush,
        ["SecondaryTextBrush"] = SystemColors.WindowTextBrush,
        ["ReadableSecondaryBrush"] = SystemColors.WindowTextBrush,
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
        ["SelectionTextBrush"] = SystemColors.HighlightTextBrush,
        ["RailBrush"] = SystemColors.WindowBrush,
        ["RailTextBrush"] = SystemColors.WindowTextBrush,
        ["RailSelectedBrush"] = SystemColors.HighlightBrush,
        ["RailSelectedTextBrush"] = SystemColors.HighlightTextBrush,
        ["RailHoverBrush"] = SystemColors.WindowBrush,
        ["RailFocusBrush"] = SystemColors.WindowTextBrush,
        ["AmbientBrush"] = System.Windows.Media.Brushes.Transparent,
        ["RailGlassBrush"] = SystemColors.WindowBrush,
        ["PriorityLowBrush"] = SystemColors.WindowTextBrush,
        ["PriorityNormalBrush"] = SystemColors.WindowTextBrush,
        ["PriorityHighBrush"] = SystemColors.WindowTextBrush,
        ["PriorityUrgentBrush"] = SystemColors.WindowTextBrush,
        ["PriorityLowSurfaceBrush"] = SystemColors.WindowBrush,
        ["PriorityNormalSurfaceBrush"] = SystemColors.WindowBrush,
        ["PriorityHighSurfaceBrush"] = SystemColors.WindowBrush,
        ["PriorityUrgentSurfaceBrush"] = SystemColors.WindowBrush,
        ["CardBrush"] = SystemColors.WindowBrush,
        ["CardHoverBrush"] = SystemColors.WindowBrush,
        ["LaneBrush"] = SystemColors.WindowBrush,
        ["ToolbarBrush"] = SystemColors.WindowBrush,
        ["GlassPanelBrush"] = SystemColors.WindowBrush,
        ["PopupBrush"] = SystemColors.WindowBrush,
        ["GlassStrokeBrush"] = SystemColors.WindowTextBrush,
        ["OverlayBrush"] = SystemColors.WindowBrush,
        ["ShadowColor"] = System.Windows.Media.Colors.Transparent,
        ["SkeletonBrush"] = SystemColors.WindowTextBrush,
        ["ShimmerBrush"] = System.Windows.Media.Brushes.Transparent,
        ["ThemeVeilBrush"] = System.Windows.Media.Brushes.Transparent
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
