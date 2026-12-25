using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Cliperino.Core;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using RadioButton = System.Windows.Controls.RadioButton;
using TextBox = System.Windows.Controls.TextBox;

namespace Cliperino.UI.Shell;

sealed record ShellServices(
    Func<AppSettings> Settings,
    Func<string?> Ffmpeg,
    Action<string> OpenEditor,
    Func<CaptureChoice, PreviewSource> Preview,
    Func<string?> Pipeline,
    Action<AppSettings, bool> Apply,
    Action<bool> PauseHotkey,
    DiscordShare Discord);

sealed partial class MainWindow : Window
{
    readonly ShellServices services;
    readonly LibraryView library;
    readonly PlayerView player;
    SettingsView? settings;
    readonly DispatcherTimer snackTimer = new() { Interval = TimeSpan.FromSeconds(2.6) };

    public MainWindow(ShellServices services)
    {
        this.services = services;
        InitializeComponent();
        ShellHost.Track(this);
        ClipsText.Text = Text.Clips;
        SettingsNav.Content = Text.Settings;

        library = new LibraryView(services);
        player = new PlayerView(services);
        library.Open += ShowPlayer;
        library.GamesChanged += BuildGames;
        player.Back += ShowLibrary;
        player.Deleted += () =>
        {
            ShowLibrary();
            library.Reload();
        };
        ClipsNav.Click += (_, _) => ShowGame("");
        SettingsNav.Checked += (_, _) => ShowSettings();
        snackTimer.Tick += (_, _) =>
        {
            snackTimer.Stop();
            Snack.Visibility = Visibility.Collapsed;
        };
        PreviewKeyDown += OnKey;
        services.Discord.Changed += player.ShowShare;
        Closed += (_, _) =>
        {
            services.Discord.Changed -= player.ShowShare;
            player.Stop();
            settings?.SetActive(false);
            library.Dispose();
        };
        Page.Content = library;
    }

    public void ShowClip(string path)
    {
        var clip = library.Find(path) ?? ClipScanner.Single(path);
        if (clip != null) ShowPlayer(clip);
    }

    public void Refresh()
    {
        library.Reload();
        settings?.Reload();
    }

    public void ShowSettings()
    {
        if (SettingsNav.IsChecked != true)
        {
            SettingsNav.IsChecked = true;
            return;
        }
        player.Stop();
        library.Filter("");
        MarkGame("");
        settings ??= new SettingsView(services);
        Page.Content = settings;
        settings.SetActive(true);
    }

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
        settings?.SetActive(false);
        ClipsNav.IsChecked = true;
        player.Load(clip);
        Page.Content = player;
    }

    void BuildGames()
    {
        ClipsCount.Text = library.Total > 0 ? library.Total.ToString() : "";
        GameList.Children.Clear();
        foreach (var (name, count) in library.Games)
        {
            var item = new RadioButton
            {
                Content = name,
                Tag = count.ToString(),
                ToolTip = name,
                GroupName = "Games",
                Style = (Style)FindResource("SideGame"),
                IsChecked = ClipsNav.IsChecked == true && name == library.Game,
            };
            item.Click += (_, _) => ShowGame(name);
            GameList.Children.Add(item);
        }
    }

    void ShowGame(string game)
    {
        ClipsNav.IsChecked = true;
        library.Filter(game);
        MarkGame(game);
        ShowLibrary();
    }

    void MarkGame(string game)
    {
        foreach (var item in GameList.Children.OfType<RadioButton>()) item.IsChecked = game.Length > 0 && (string)item.Content == game;
    }

    void ShowLibrary()
    {
        settings?.SetActive(false);
        player.Stop();
        Page.Content = library;
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        if (Page.Content == player && Keyboard.FocusedElement is not TextBox) player.HandleKey(e);
    }
}
