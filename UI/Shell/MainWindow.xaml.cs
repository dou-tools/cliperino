using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Cliperino.Core;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using TextBox = System.Windows.Controls.TextBox;

namespace Cliperino.UI.Shell;

sealed record ShellServices(Func<AppSettings> Settings, Func<string?> Ffmpeg, Action<string> OpenEditor, Action OpenSettings);

sealed partial class MainWindow : Window
{
    readonly LibraryView library;
    readonly PlayerView player;
    readonly DispatcherTimer snackTimer = new() { Interval = TimeSpan.FromSeconds(2.6) };

    public MainWindow(ShellServices services)
    {
        InitializeComponent();
        ShellHost.Track(this);
        ClipsNav.Content = Text.Clips;
        SettingsNav.Content = Text.Settings;

        library = new LibraryView(services);
        player = new PlayerView(services);
        library.Open += ShowPlayer;
        player.Back += ShowLibrary;
        player.Deleted += () =>
        {
            ShowLibrary();
            library.Reload();
        };
        ClipsNav.Checked += (_, _) => ShowLibrary();
        SettingsNav.Click += (_, _) =>
        {
            SettingsNav.IsChecked = false;
            player.Pause();
            services.OpenSettings();
        };
        snackTimer.Tick += (_, _) =>
        {
            snackTimer.Stop();
            Snack.Visibility = Visibility.Collapsed;
        };
        PreviewKeyDown += OnKey;
        Closed += (_, _) =>
        {
            player.Stop();
            library.Dispose();
        };
        Page.Content = library;
    }

    public void ShowClip(string path)
    {
        var clip = library.Find(path) ?? ClipScanner.Single(path);
        if (clip != null) ShowPlayer(clip);
    }

    public void Refresh() => library.Reload();

    public void SetStatus(string text, bool recording)
    {
        StatusText.Text = text;
        StatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, recording ? "Accent" : "Faint");
    }

    public void Notice(string text)
    {
        SnackText.Text = text;
        Snack.Visibility = Visibility.Visible;
        snackTimer.Stop();
        snackTimer.Start();
    }

    void ShowPlayer(ClipItem clip)
    {
        ClipsNav.IsChecked = true;
        player.Load(clip);
        Page.Content = player;
    }

    void ShowLibrary()
    {
        player.Stop();
        Page.Content = library;
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        if (Page.Content == player && Keyboard.FocusedElement is not TextBox) player.HandleKey(e);
    }
}
