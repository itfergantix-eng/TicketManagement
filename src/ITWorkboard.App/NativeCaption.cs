using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ITWorkboard.App;

internal static class NativeCaption
{
    private const int CaptionColor = 35;
    private const int TextColor = 36;
    private const uint SystemDefault = uint.MaxValue;

    public static void Apply(Window window)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            return;
        }

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        SetColor(handle, CaptionColor, window, "RailBrush");
        SetColor(handle, TextColor, window, "RailTextBrush");
    }

    private static void SetColor(IntPtr handle, int attribute, Window window, string key)
    {
        var color = SystemDefault;
        if (!SystemParameters.HighContrast && window.TryFindResource(key) is SolidColorBrush brush)
        {
            color = (uint)(brush.Color.R | (brush.Color.G << 8) | (brush.Color.B << 16));
        }

        // DWM keeps its existing caption color if the attribute is unavailable.
        _ = DwmSetWindowAttribute(handle, attribute, in color, sizeof(uint));
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, in uint value, uint size);
}
