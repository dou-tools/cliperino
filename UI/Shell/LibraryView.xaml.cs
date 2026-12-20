using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using RadioButton = System.Windows.Controls.RadioButton;
using UserControl = System.Windows.Controls.UserControl;

namespace Cliperino.UI.Shell;

sealed partial class LibraryView : UserControl, IDisposable
{
    const int PageSize = 60;

    readonly ShellServices services;
    readonly ThumbnailCache thumbnails = new();
    readonly DispatcherTimer debounce = new() { Interval = TimeSpan.FromMilliseconds(1200) };
    List<ClipItem> clips = [];
    string game = "";
    int limit = PageSize;
    FileSystemWatcher? watcher;
    string watched = "";
    int generation;

    public event Action<ClipItem>? Open;

    public LibraryView(ShellServices services)
    {
        this.services = services;
        InitializeComponent();
        Heading.Text = Text.Clips;
        Search.Tag = Text.Search;
        OpenFolderText.Text = Text.OpenFolder;
        MoreButton.Content = Text.ShowMore;

        Search.TextChanged += (_, _) =>
        {
            limit = PageSize;
            Render();
        };
        OpenFolderButton.Click += (_, _) =>
        {
            var folder = services.Settings().OutputFolder;
            Directory.CreateDirectory(folder);
            Process.Start("explorer.exe", $"\"{folder}\"");
        };
        MoreButton.Click += (_, _) =>
        {
            limit += PageSize;
            Render();
        };
        debounce.Tick += (_, _) =>
        {
            debounce.Stop();
            Reload();
        };
        Reload();
    }

    public ClipItem? Find(string path) => clips.FirstOrDefault(c => string.Equals(c.Path, path, StringComparison.OrdinalIgnoreCase));

    public void Reload()
    {
        int current = ++generation;
        var folder = services.Settings().OutputFolder;
        Task.Run(() => ClipScanner.Scan(folder)).ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                Cliperino.Core.Log.Write($"No se pudieron leer los clips de {folder}: {task.Exception?.GetBaseException().Message}");
                return;
            }
            Dispatcher.BeginInvoke(() => Apply(task.Result, folder, current));
        });
    }

    void Apply(List<ClipItem> scanned, string folder, int current)
    {
        if (current != generation) return;
        var previous = clips.ToDictionary(c => (c.Path.ToLowerInvariant(), c.Modified));
        foreach (var clip in scanned)
        {
            if (!previous.TryGetValue((clip.Path.ToLowerInvariant(), clip.Modified), out var old)) continue;
            clip.Thumbnail = old.Thumbnail;
            clip.Duration = old.Duration;
        }
        clips = scanned;
        Watch(folder);
        BuildChips();
        Render();
        _ = Task.Run(() => ThumbnailCache.Prune(scanned));
    }

    public void Dispose()
    {
        debounce.Stop();
        watcher?.Dispose();
    }

    void Watch(string folder)
    {
        if (string.Equals(folder, watched, StringComparison.OrdinalIgnoreCase) && watcher != null) return;
        watcher?.Dispose();
        watcher = null;
        watched = folder;
        if (!Directory.Exists(folder)) return;
        watcher = new FileSystemWatcher(folder, "*.mp4")
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite,
        };
        FileSystemEventHandler changed = (_, _) => Dispatcher.BeginInvoke(() =>
        {
            debounce.Stop();
            debounce.Start();
        });
        watcher.Created += changed;
        watcher.Deleted += changed;
        watcher.Changed += changed;
        watcher.Renamed += (s, e) => changed(s, e);
        watcher.EnableRaisingEvents = true;
    }

    void BuildChips()
    {
        var games = clips.GroupBy(c => c.Game).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).ToList();
        if (game.Length > 0 && games.All(g => g.Key != game)) game = "";
        Games.Children.Clear();
        Games.Children.Add(Chip($"{Text.All}  {clips.Count}", ""));
        foreach (var group in games) Games.Children.Add(Chip($"{group.Key}  {group.Count()}", group.Key));
        Games.Visibility = clips.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    RadioButton Chip(string label, string value)
    {
        var chip = new RadioButton { Content = label, Style = (Style)FindResource("Chip"), GroupName = "Games", IsChecked = value == game };
        chip.Checked += (_, _) =>
        {
            game = value;
            limit = PageSize;
            Render();
        };
        return chip;
    }

    List<ClipItem> Visible()
    {
        var query = Search.Text.Trim();
        return clips
            .Where(c => game.Length == 0 || c.Game == game)
            .Where(c => query.Length == 0 || c.Game.Contains(query, StringComparison.OrdinalIgnoreCase) || c.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    void Render()
    {
        var visible = Visible();
        Summary.Text = Text.Summary(visible.Count, Format.Size(visible.Sum(c => c.Size)));
        Groups.Children.Clear();
        var shown = visible.Take(limit).ToList();
        foreach (var day in shown.GroupBy(c => c.Date.Date))
        {
            Groups.Children.Add(new TextBlock { Text = Format.Day(day.Key), Style = (Style)FindResource("Section") });
            Groups.Children.Add(new ItemsControl
            {
                ItemsSource = day.ToList(),
                ItemTemplate = (DataTemplate)Resources["ClipCard"],
                ItemsPanel = (ItemsPanelTemplate)Resources["Wrap"],
                Focusable = false,
            });
        }
        MoreButton.Visibility = visible.Count > limit ? Visibility.Visible : Visibility.Collapsed;

        bool empty = visible.Count == 0;
        EmptyState.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        Scroll.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        EmptyTitle.Text = clips.Count == 0 ? Text.Empty : Text.NoMatches;
        EmptyText.Text = clips.Count == 0 ? Text.EmptyHint(services.Settings().Hotkey) : Text.NoMatchesHint;

        var ffmpeg = services.Ffmpeg();
        foreach (var clip in shown.Where(c => c.Thumbnail == null)) _ = thumbnails.FillAsync(clip, ffmpeg, Dispatcher);
    }

    static ClipItem ItemOf(object sender) => (ClipItem)((FrameworkElement)sender).DataContext;

    void OnCardClick(object sender, MouseButtonEventArgs e) => Open?.Invoke(ItemOf(sender));

    void OnPlay(object sender, RoutedEventArgs e) => Open?.Invoke(ItemOf(sender));

    void OnEdit(object sender, RoutedEventArgs e) => services.OpenEditor(ItemOf(sender).Path);

    void OnShowInFolder(object sender, RoutedEventArgs e) => ClipActions.ShowInFolder(ItemOf(sender).Path);

    void OnCopy(object sender, RoutedEventArgs e)
    {
        ClipActions.Copy(ItemOf(sender).Path);
        (Window.GetWindow(this) as MainWindow)?.Notice(Text.Copied);
    }

    void OnShare(object sender, RoutedEventArgs e)
    {
        var path = ItemOf(sender).Path;
        if (services.Discord.IsBusy(path)) return;
        (Window.GetWindow(this) as MainWindow)?.Notice(Text.SharePreparing);
        services.Discord.Start(path);
    }

    void OnDelete(object sender, RoutedEventArgs e)
    {
        if (ClipActions.Delete(Window.GetWindow(this), ItemOf(sender))) Reload();
    }
}
