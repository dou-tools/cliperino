using Cliperino.Core;

namespace Cliperino.UI;

static class Theme
{
    public static readonly Color Accent = Color.FromArgb(229, 72, 77);

    public static bool IsDark => Application.IsDarkModeEnabled;

    public static Color PreviewBackground => IsDark ? Color.FromArgb(12, 12, 12) : Color.FromArgb(32, 32, 32);

    public static void Apply(ColorTheme theme)
    {
        Application.SetColorMode(theme switch
        {
            ColorTheme.Light => SystemColorMode.Classic,
            ColorTheme.Dark => SystemColorMode.Dark,
            _ => SystemColorMode.System,
        });
        Shell.ShellHost.ApplyTheme();
    }
}
