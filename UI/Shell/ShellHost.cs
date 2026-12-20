using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace Cliperino.UI.Shell;

static class ShellHost
{
    const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    const int DWMWA_CAPTION_COLOR = 35;

    static readonly Dictionary<string, (string Dark, string Light)> Palette = new()
    {
        ["Bg"] = ("#111214", "#F6F6F7"),
        ["Sidebar"] = ("#0C0D0F", "#EDEDF0"),
        ["Surface"] = ("#1A1B1F", "#FFFFFF"),
        ["SurfaceHover"] = ("#24262C", "#EFEFF2"),
        ["Line"] = ("#2A2C33", "#E2E2E7"),
        ["Text"] = ("#EDEDEF", "#17181B"),
        ["Muted"] = ("#A0A4AC", "#5E626A"),
        ["Faint"] = ("#6C707A", "#9A9EA6"),
        ["Accent"] = ("#E5484D", "#E5484D"),
        ["AccentHover"] = ("#EF5D62", "#D63C41"),
        ["AccentSoft"] = ("#33E5484D", "#1FE5484D"),
        ["Placeholder"] = ("#0D0E10", "#E6E6EA"),
        ["Track"] = ("#3A3D45", "#C9CAD1"),
    };

    static readonly List<Window> windows = [];

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static bool Ready => Application.Current != null;

    public static void Initialize()
    {
        if (Ready) return;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Cliperino;component/UI/Shell/Styles.xaml") });
        ApplyTheme();
    }

    public static void ApplyTheme()
    {
        if (!Ready) return;
        bool dark = Theme.IsDark;
        var resources = Application.Current.Resources;
        foreach (var (key, (darkValue, lightValue)) in Palette)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? darkValue : lightValue)!);
            brush.Freeze();
            resources[key] = brush;
        }
        foreach (var window in windows) Decorate(window);
    }

    public static void Track(Window window)
    {
        windows.Add(window);
        window.SourceInitialized += (_, _) => Decorate(window);
        window.Closed += (_, _) => windows.Remove(window);
        System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(window);
    }

    static void Decorate(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        int dark = Theme.IsDark ? 1 : 0;
        DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
        var bg = ((SolidColorBrush)Application.Current.Resources["Bg"]).Color;
        int caption = bg.R | bg.G << 8 | bg.B << 16;
        DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
    }
}
