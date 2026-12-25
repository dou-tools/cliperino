using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Cliperino.Capture;
using Cliperino.Core;
using Cliperino.Update;
using ComboBox = System.Windows.Controls.ComboBox;
using ContextMenu = System.Windows.Controls.ContextMenu;
using Image = System.Windows.Controls.Image;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MenuItem = System.Windows.Controls.MenuItem;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using Rectangle = System.Drawing.Rectangle;
using UserControl = System.Windows.Controls.UserControl;

namespace Cliperino.UI.Shell;

sealed partial class SettingsView : UserControl
{
    sealed record Item(string Text, object? Value)
    {
        public override string ToString() => Text;
    }

    sealed record GameEntry(string Executable, string? Alias)
    {
        public string Name => Alias ?? Executable;
        public bool HasAlias => Alias != null;
    }

    const string RepoUrl = "https://github.com/dou-tools/cliperino";
    const string TwitterUrl = "https://x.com/nosoylostdou";
    const double ContentWidth = 900;

    readonly ShellServices services;
    readonly ObservableCollection<GameEntry> games = [];
    readonly DispatcherTimer captionTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    AppSettings saved = new();
    GpuSnapshot gpus = new([], []);
    bool loading;
    bool active;
    bool forceRedetect;
    int customBitrate;
    LivePreview? livePreview;
    string? previewKey;
    int framePending;

    public SettingsView(ShellServices services)
    {
        this.services = services;
        InitializeComponent();
        GameList.ItemsSource = games;
        VersionText.Text = Text.Version(Updater.CurrentVersion.ToString(3));
        UpdatesRow.Visibility = UpdatesDivider.Visibility = Channel.IsStore ? Visibility.Collapsed : Visibility.Visible;

        foreach (var tab in new[] { CaptureTab, AudioTab, ClipsTab, AdvancedTab, ExtrasTab }) tab.Checked += (_, _) => ShowTab();
        foreach (var combo in new[] { CaptureMode, Monitor, Fps, AudioSource, MicDevice, Feedback, DiscordSize, Encoder, Codec, Quality, LanguageBox, ThemeBox })
            combo.SelectionChanged += (_, _) => Changed();
        foreach (var toggle in new[] { SystemAudio, Mic, FolderPerGame, LimitStorage, StartWithWindows, StartOnLaunch, CheckUpdates })
        {
            toggle.Checked += (_, _) => Changed();
            toggle.Unchecked += (_, _) => Changed();
        }
        foreach (var number in new[] { Seconds, Offset, MaxStorage, Bitrate }) number.ValueChanged += (_, _) => Changed();
        foreach (var volume in new[] { PcVolume, MicVolume }) volume.ValueChanged += (_, _) => Changed();
        CaptureMode.SelectionChanged += (_, _) => UpdatePreview();
        Monitor.SelectionChanged += (_, _) => UpdatePreview();
        Quality.SelectionChanged += (_, _) => UpdateBitrate();
        Codec.SelectionChanged += (_, _) => UpdateBitrate();
        Fps.SelectionChanged += (_, _) => UpdateBitrate();
        Monitor.SelectionChanged += (_, _) => UpdateBitrate();
        Bitrate.ValueChanged += (_, _) =>
        {
            if (!loading && SelectedQuality == QualityPreset.Custom) customBitrate = (int)Bitrate.Value;
        };

        Hotkey.GotKeyboardFocus += (_, _) => services.PauseHotkey(true);
        Hotkey.LostKeyboardFocus += (_, _) => services.PauseHotkey(false);
        Hotkey.PreviewKeyDown += OnHotkey;
        AddGameButton.Click += (_, _) => ShowOpenWindows();
        FolderButton.Click += (_, _) => ChooseFolder();
        RedetectButton.Click += (_, _) =>
        {
            forceRedetect = true;
            Detected.Text = Text.InUseRedetect;
            UpdateDirty();
        };
        GitHubButton.Click += (_, _) => Open(RepoUrl);
        IssuesButton.Click += (_, _) => Open(RepoUrl + "/issues");
        TwitterButton.Click += (_, _) => Open(TwitterUrl);
        SaveButton.Click += (_, _) => Save();
        DiscardButton.Click += (_, _) =>
        {
            forceRedetect = false;
            Load(saved);
        };
        captionTimer.Tick += (_, _) => UpdatePreview();
        Scroll.SizeChanged += (_, e) =>
        {
            double width = Math.Clamp(e.NewSize.Width - 72, 0, ContentWidth);
            Body.Width = width;
            SaveBar.Width = width;
        };
        Reload();
    }

    bool Dirty => SaveBar.Visibility == Visibility.Visible;

    public void Reload()
    {
        if (Dirty) return;
        saved = services.Settings().Clone();
        gpus = GpuInfo.Enumerate();
        Load(saved);
    }

    public void SetActive(bool value)
    {
        active = value;
        if (active)
        {
            Reload();
            captionTimer.Start();
        }
        else
        {
            captionTimer.Stop();
            services.PauseHotkey(false);
        }
        UpdatePreview();
    }

    void Load(AppSettings s)
    {
        loading = true;
        Seconds.Value = s.ReplaySeconds;
        Fill(CaptureMode, [new Item(Text.ModeGame, Core.CaptureMode.Window), new Item(Text.ModeScreen, Core.CaptureMode.Monitor)], s.CaptureMode);
        games.Clear();
        foreach (var exe in s.GameExecutables) games.Add(new GameEntry(exe, s.AliasOf(exe)));
        var current = gpus.FindMonitor(s.MonitorDeviceName);
        Fill(Monitor, gpus.Monitors.Select(m => new Item(m.Label, m)), current);
        Fill(Fps, [new Item("30", 30), new Item("60", 60), new Item("120", 120)], s.Fps);

        SystemAudio.IsChecked = s.CaptureSystemAudio;
        Fill(AudioSource, [new Item(Text.SoundAll, Core.AudioSource.Desktop), new Item(Text.SoundGame, Core.AudioSource.Game)], s.AudioSource);
        Mic.IsChecked = s.CaptureMicrophone;
        var microphones = new List<Item> { new(Text.MicDefault, null) };
        microphones.AddRange(Cliperino.Audio.AudioRecorder.ListMicrophones().Select(m => new Item(m.Name, m.Id)));
        Fill(MicDevice, microphones, s.MicrophoneDeviceId);
        Offset.Value = s.AudioOffsetMs;
        PcVolume.Value = s.SystemVolume;
        MicVolume.Value = s.MicrophoneVolume;

        Hotkey.Text = s.Hotkey;
        Fill(Feedback, [new Item(Text.NoticeScreen, FeedbackStyle.Overlay), new Item(Text.NoticeSound, FeedbackStyle.Sound)], s.Feedback);
        Fill(DiscordSize, [new Item(Text.DiscordFree, 10), new Item(Text.DiscordBasic, 50), new Item(Text.DiscordNitro, 500)], s.DiscordMegabytes);
        FolderPath.Text = s.OutputFolder;
        FolderPerGame.IsChecked = s.FolderPerGame;
        LimitStorage.IsChecked = s.LimitStorage;
        MaxStorage.Value = s.MaxStorageGb;
        StorageHint.Text = Text.LimitHint(Format.Size(ClipStorage.UsedBytes(s.OutputFolder)));

        var vendors = gpus.Adapters.Select(a => a.Vendor).ToHashSet();
        var encoders = new List<Item> { new(Text.EncoderAuto, EncoderPreference.Auto) };
        if (vendors.Contains(GpuVendor.Nvidia)) encoders.Add(new Item("NVIDIA (NVENC)", EncoderPreference.Nvenc));
        if (vendors.Contains(GpuVendor.Amd)) encoders.Add(new Item("AMD (AMF)", EncoderPreference.Amf));
        if (vendors.Contains(GpuVendor.Intel)) encoders.Add(new Item("Intel (Quick Sync)", EncoderPreference.Qsv));
        encoders.Add(new Item(Text.EncoderCpu, EncoderPreference.X264));
        Fill(Encoder, encoders, s.Encoder);
        Fill(Codec, [new Item(Text.FormatH264, VideoCodec.H264), new Item(Text.FormatHevc, VideoCodec.Hevc)], s.Codec);
        Detected.Text = forceRedetect ? Text.InUseRedetect : services.Pipeline() ?? Text.InUseIdle;
        Fill(Quality, [new Item(Text.QualityLow, QualityPreset.Low), new Item(Text.QualityBalanced, QualityPreset.Balanced),
            new Item(Text.QualityHigh, QualityPreset.High), new Item(Text.QualityCustom, QualityPreset.Custom)], s.EffectiveQuality);
        customBitrate = s.BitrateMbps;

        StartWithWindows.IsChecked = s.StartWithWindows;
        StartOnLaunch.IsChecked = s.StartReplayOnLaunch;
        CheckUpdates.IsChecked = s.CheckForUpdates;
        Fill(LanguageBox, [new Item(Text.Automatic, Core.Language.Auto), new Item("Español", Core.Language.Spanish), new Item("English", Core.Language.English)], s.Language);
        Fill(ThemeBox, [new Item(Text.Automatic, ColorTheme.Auto), new Item(Text.ThemeLight, ColorTheme.Light), new Item(Text.ThemeDark, ColorTheme.Dark)], s.Theme);
        loading = false;

        UpdateBitrate();
        UpdateDependent();
        UpdateDirty();
        UpdatePreview();
    }

    AppSettings Read()
    {
        var s = saved.Clone();
        s.ReplaySeconds = (int)Seconds.Value;
        s.CaptureMode = (Core.CaptureMode)Value(CaptureMode)!;
        s.GameExecutables = games.Select(g => g.Executable).ToList();
        s.GameAliases = games.Where(g => g.Alias != null).ToDictionary(g => g.Executable, g => g.Alias!, StringComparer.OrdinalIgnoreCase);
        if (Value(Monitor) is MonitorInfo monitor) s.MonitorDeviceName = monitor.DeviceName;
        s.Fps = (int)Value(Fps)!;
        s.CaptureSystemAudio = SystemAudio.IsChecked == true;
        s.AudioSource = (Core.AudioSource)Value(AudioSource)!;
        s.CaptureMicrophone = Mic.IsChecked == true;
        s.MicrophoneDeviceId = Value(MicDevice) as string;
        s.AudioOffsetMs = (int)Offset.Value;
        s.SystemVolume = (int)Math.Round(PcVolume.Value);
        s.MicrophoneVolume = (int)Math.Round(MicVolume.Value);
        s.Hotkey = Hotkey.Text;
        s.Feedback = (FeedbackStyle)Value(Feedback)!;
        s.DiscordMegabytes = (int)Value(DiscordSize)!;
        s.OutputFolder = FolderPath.Text.Trim();
        s.FolderPerGame = FolderPerGame.IsChecked == true;
        s.LimitStorage = LimitStorage.IsChecked == true;
        s.MaxStorageGb = (int)MaxStorage.Value;
        s.Encoder = (EncoderPreference)Value(Encoder)!;
        s.Codec = (VideoCodec)Value(Codec)!;
        s.Quality = SelectedQuality;
        s.BitrateMbps = customBitrate;
        s.StartWithWindows = StartWithWindows.IsChecked == true;
        s.StartReplayOnLaunch = StartOnLaunch.IsChecked == true;
        s.CheckForUpdates = CheckUpdates.IsChecked == true;
        s.Language = (Core.Language)Value(LanguageBox)!;
        s.Theme = (ColorTheme)Value(ThemeBox)!;
        return s;
    }

    QualityPreset SelectedQuality => Value(Quality) is QualityPreset preset ? preset : QualityPreset.Balanced;

    void Changed()
    {
        if (loading) return;
        UpdateDependent();
        UpdateDirty();
    }

    void UpdateDependent()
    {
        bool window = Value(CaptureMode) is Core.CaptureMode.Window;
        GamesCard.IsEnabled = window;
        GamesCard.Opacity = window ? 1 : 0.55;
        GamesHint.Text = window ? Text.GamesHint : Text.GamesOnlyGameMode;
        NoGames.Visibility = games.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        AudioSource.IsEnabled = window && SystemAudio.IsChecked == true;
        MicDevice.IsEnabled = Mic.IsChecked == true;
        PcVolume.IsEnabled = SystemAudio.IsChecked == true;
        MicVolume.IsEnabled = Mic.IsChecked == true;
        PcVolumeText.Text = $"{PcVolume.Value:0} %";
        MicVolumeText.Text = $"{MicVolume.Value:0} %";
        MaxStorage.IsEnabled = LimitStorage.IsChecked == true;
        SecondsText.Text = "= " + TrayApp.FormatDuration((int)Seconds.Value);
    }

    void UpdateDirty()
    {
        if (loading) return;
        bool dirty = forceRedetect || JsonSerializer.Serialize(Read()) != JsonSerializer.Serialize(saved);
        SaveBar.Visibility = dirty ? Visibility.Visible : Visibility.Collapsed;
    }

    void UpdateBitrate()
    {
        if (loading || Value(Codec) is not VideoCodec codec || Value(Fps) is not int fps) return;
        var preset = SelectedQuality;
        var resolution = (Value(Monitor) as MonitorInfo)?.Bounds.Size ?? new System.Drawing.Size(1920, 1080);
        loading = true;
        Bitrate.IsEnabled = preset == QualityPreset.Custom;
        Bitrate.Value = AppSettings.BitrateFor(preset, customBitrate, resolution, fps, codec);
        BitrateHint.Text = preset == QualityPreset.Custom ? Text.BitrateCustom : Text.BitrateAuto;
        loading = false;
        UpdateDirty();
    }

    void ShowTab()
    {
        CapturePage.Visibility = CaptureTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        AudioPage.Visibility = AudioTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        ClipsPage.Visibility = ClipsTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        AdvancedPage.Visibility = AdvancedTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        ExtrasPage.Visibility = ExtrasTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
        UpdatePreview();
    }

    void Save()
    {
        var owner = Window.GetWindow(this);
        if (!HotkeyWindow.TryParse(Hotkey.Text, out _, out _))
        {
            ShellDialog.Tell(owner, Text.HotkeyTitle, Text.BadHotkey);
            return;
        }
        if (string.IsNullOrWhiteSpace(FolderPath.Text))
        {
            ShellDialog.Tell(owner, Text.Folder, Text.NoFolder);
            return;
        }
        var updated = Read();
        if (updated.LimitStorage && (!saved.LimitStorage || updated.MaxStorageGb < saved.MaxStorageGb ||
            !string.Equals(updated.OutputFolder, saved.OutputFolder, StringComparison.OrdinalIgnoreCase)))
        {
            long used = ClipStorage.UsedBytes(updated.OutputFolder);
            if (used > (long)updated.MaxStorageGb * ClipStorage.BytesPerGigabyte &&
                !ShellDialog.Ask(owner, Text.Limit, Text.ConfirmLimit(Format.Size(used), updated.MaxStorageGb), Text.Continue))
                return;
        }
        services.Apply(updated, forceRedetect);
        forceRedetect = false;
        saved = services.Settings().Clone();
        Load(saved);
        (owner as MainWindow)?.Notice(Text.Saved);
    }

    void OnHotkey(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var keys = (System.Windows.Forms.Keys)KeyInterop.VirtualKeyFromKey(key);
        var modifiers = Keyboard.Modifiers;
        if (modifiers.HasFlag(ModifierKeys.Control)) keys |= System.Windows.Forms.Keys.Control;
        if (modifiers.HasFlag(ModifierKeys.Alt)) keys |= System.Windows.Forms.Keys.Alt;
        if (modifiers.HasFlag(ModifierKeys.Shift)) keys |= System.Windows.Forms.Keys.Shift;
        if (HotkeyWindow.Format(keys) is { } text) Hotkey.Text = text;
        Changed();
    }

    void ChooseFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = Text.FolderDialog };
        if (Directory.Exists(FolderPath.Text)) dialog.InitialDirectory = FolderPath.Text;
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        FolderPath.Text = dialog.FolderName;
        StorageHint.Text = Text.LimitHint(Format.Size(ClipStorage.UsedBytes(dialog.FolderName)));
        Changed();
    }

    void ShowOpenWindows()
    {
        var menu = new ContextMenu { PlacementTarget = AddGameButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var window in GameWindow.ListOpen())
        {
            var item = new MenuItem { Header = $"{window.Title}   ({window.Executable})", Icon = IconOf(window.Path) };
            item.Click += (_, _) => AddGame(window.Executable, window.Title);
            menu.Items.Add(item);
        }
        if (menu.Items.Count > 0) menu.Items.Add(new Separator());
        var browse = new MenuItem { Header = Text.BrowseExe, Tag = "\uE721" };
        browse.Click += (_, _) => BrowseGame();
        menu.Items.Add(browse);
        menu.IsOpen = true;
    }

    void BrowseGame()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Text.Executables, Title = Text.ChooseExe };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) AddGame(Path.GetFileName(dialog.FileName), null);
    }

    void AddGame(string executable, string? title)
    {
        if (!games.Any(g => string.Equals(g.Executable, executable, StringComparison.OrdinalIgnoreCase)))
            games.Add(new GameEntry(executable, string.IsNullOrWhiteSpace(title) ? null : title.Trim()));
        Changed();
        UpdatePreview();
    }

    void OnRenameGame(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not GameEntry entry) return;
        var name = ShellDialog.Prompt(Window.GetWindow(this), Text.RenameTitle, Text.RenameText(entry.Executable), entry.Alias ?? "", Text.RenameHint);
        if (name == null) return;
        var alias = name.Trim();
        games[games.IndexOf(entry)] = entry with { Alias = alias.Length > 0 ? alias : null };
        Changed();
    }

    void OnRemoveGame(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not GameEntry entry) return;
        games.Remove(entry);
        Changed();
        UpdatePreview();
    }

    void UpdatePreview()
    {
        bool show = active && CaptureTab.IsChecked == true && IsVisible;
        if (!show || Value(CaptureMode) is not Core.CaptureMode mode)
        {
            StopPreview();
            return;
        }
        var aliases = games.Where(g => g.Alias != null).ToDictionary(g => g.Executable, g => g.Alias!, StringComparer.OrdinalIgnoreCase);
        var source = services.Preview(new CaptureChoice(mode, Value(Monitor) as MonitorInfo, games.Select(g => g.Executable).ToList(), aliases));
        PreviewCaption.Text = source.Caption;
        if (source.Create == null)
        {
            StopPreview();
            SetFrame(null);
            return;
        }
        if (source.Key != previewKey)
        {
            StopPreview();
            SetFrame(null);
            previewKey = source.Key;
        }
        if (livePreview != null) return;
        livePreview = source.Create();
        livePreview.FrameReady += ShowFrame;
        livePreview.Start();
    }

    void StopPreview()
    {
        if (livePreview == null) return;
        livePreview.FrameReady -= ShowFrame;
        livePreview.Dispose();
        livePreview = null;
    }

    void ShowFrame(System.Drawing.Bitmap frame)
    {
        if (Interlocked.Exchange(ref framePending, 1) == 1)
        {
            frame.Dispose();
            return;
        }
        var image = ToSource(frame);
        frame.Dispose();
        Dispatcher.BeginInvoke(() =>
        {
            if (livePreview != null) SetFrame(image);
            framePending = 0;
        });
    }

    void SetFrame(ImageSource? image)
    {
        PreviewImage.Source = image;
        PreviewEmpty.Visibility = image == null ? Visibility.Visible : Visibility.Collapsed;
    }

    static BitmapSource ToSource(System.Drawing.Bitmap frame)
    {
        var data = frame.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            var source = BitmapSource.Create(frame.Width, frame.Height, 96, 96, PixelFormats.Bgr24, null, data.Scan0, data.Stride * frame.Height, data.Stride);
            source.Freeze();
            return source;
        }
        finally
        {
            frame.UnlockBits(data);
        }
    }

    static Image? IconOf(string? path)
    {
        if (path == null || !File.Exists(path)) return null;
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon == null) return null;
            var source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return new Image { Source = source, Width = 16, Height = 16 };
        }
        catch (Exception)
        {
            return null;
        }
    }

    static void Fill(ComboBox combo, IEnumerable<Item> items, object? selected)
    {
        var list = items.ToList();
        combo.ItemsSource = list;
        combo.SelectedItem = list.FirstOrDefault(i => Equals(i.Value, selected)) ?? list.FirstOrDefault();
    }

    static object? Value(ComboBox combo) => (combo.SelectedItem as Item)?.Value;

    static void Open(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}
