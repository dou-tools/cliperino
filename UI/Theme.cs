using Cliperino.Core;

namespace Cliperino.UI;

static class Theme
{
    public static readonly Color Accent = Color.FromArgb(229, 72, 77);

    public static bool IsDark => Application.IsDarkModeEnabled;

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
