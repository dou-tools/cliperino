using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using UserControl = System.Windows.Controls.UserControl;

namespace Cliperino.UI.Shell;

sealed partial class PlayerView : UserControl
{
    const double CornerRadius = 14;
    const double SeekStep = 5;
    const double DefaultVolume = 0.8;
    const string PlayIcon = "\uE768";
    const string PauseIcon = "\uE769";
    const string VolumeIcon = "\uE767";
    const string MuteIcon = "\uE74F";

    readonly ShellServices services;
    readonly DispatcherTimer ticker = new() { Interval = TimeSpan.FromMilliseconds(100) };
    readonly DoubleAnimation spin = new(0, 360, TimeSpan.FromSeconds(0.9)) { RepeatBehavior = RepeatBehavior.Forever };
    ClipItem? clip;
    bool playing;
    bool dragging;
    bool updating;
    double unmutedVolume = DefaultVolume;

    public event Action? Back;
    public event Action? Deleted;

    public PlayerView(ShellServices services)
    {
        this.services = services;
        InitializeComponent();
        BackText.Text = Text.Clips;
        EditText.Text = Text.Edit;
        ShareText.Text = Text.ShareDiscord;
        FolderText.Text = Text.ShowInFolder;
        DeleteButton.ToolTip = Text.Delete;
        ErrorTitle.Text = Text.CantPlay;
        ErrorText.Text = Text.CantPlayHint;
        VolumeGlyph.Text = VolumeIcon;

        Stage.SizeChanged += (_, e) => Stage.Clip = new RectangleGeometry(new Rect(e.NewSize), CornerRadius, CornerRadius);
        BackButton.Click += (_, _) => Back?.Invoke();
        ShareButton.Click += (_, _) => { if (clip != null) services.Discord.Start(clip.Path); };
        EditButton.Click += (_, _) =>
        {
            if (clip == null) return;
            Pause();
            services.OpenEditor(clip.Path);
        };
        FolderButton.Click += (_, _) => { if (clip != null) ClipActions.ShowInFolder(clip.Path); };
        DeleteButton.Click += (_, _) =>
        {
            if (clip == null) return;
            var target = clip;
            Pause();
            Stop();
            if (ClipActions.Delete(Window.GetWindow(this), target)) Deleted?.Invoke();
            else Load(target);
        };
        PlayButton.Click += (_, _) => Toggle();
        Stage.MouseLeftButtonUp += (_, _) => Toggle();

        Media.MediaOpened += (_, _) =>
        {
            SeekBar.Maximum = Media.NaturalDuration.HasTimeSpan ? Media.NaturalDuration.TimeSpan.TotalSeconds : 0;
            ShowTime();
        };
        Media.MediaEnded += (_, _) =>
        {
            Pause();
            Media.Position = TimeSpan.Zero;
            ShowTime();
        };
        Media.MediaFailed += (_, e) =>
        {
            Cliperino.Core.Log.Write($"No se pudo reproducir {clip?.Path}: {e.ErrorException?.Message}");
            ErrorBox.Visibility = Visibility.Visible;
            BigPlay.Visibility = Visibility.Collapsed;
            playing = false;
            ShowGlyphs();
        };

        SeekBar.PreviewMouseLeftButtonDown += (_, _) => dragging = true;
        SeekBar.PreviewMouseLeftButtonUp += (_, _) =>
        {
            dragging = false;
            Media.Position = TimeSpan.FromSeconds(SeekBar.Value);
        };
        SeekBar.ValueChanged += (_, _) =>
        {
            if (updating) return;
            Media.Position = TimeSpan.FromSeconds(SeekBar.Value);
            ShowTime();
        };
        VolumeBar.ValueChanged += (_, _) =>
        {
            Media.Volume = VolumeBar.Value;
            VolumeGlyph.Text = VolumeBar.Value > 0 ? VolumeIcon : MuteIcon;
        };
        MuteButton.Click += (_, _) =>
        {
            if (VolumeBar.Value > 0)
            {
                unmutedVolume = VolumeBar.Value;
                VolumeBar.Value = 0;
            }
            else
            {
                VolumeBar.Value = unmutedVolume > 0 ? unmutedVolume : DefaultVolume;
            }
        };
        ticker.Tick += (_, _) =>
        {
            if (dragging) return;
            updating = true;
            SeekBar.Value = Media.Position.TotalSeconds;
            updating = false;
            ShowTime();
        };
    }

    public void Load(ClipItem item)
    {
        clip = item;
        ClipTitle.Text = item.Game;
        var kind = item.HasKind ? $" · {item.Kind}" : "";
        ClipInfo.Text = $"{Format.Day(item.Date)} · {item.Date:HH:mm} · {Format.Size(item.Size)}{kind}";
        ErrorBox.Visibility = Visibility.Collapsed;
        SeekBar.Value = 0;
        SeekBar.Maximum = item.Duration?.TotalSeconds ?? 0;
        Media.Volume = VolumeBar.Value;
        Media.Source = new Uri(item.Path);
        Play();
        ticker.Start();
        ShowShare();
    }

    public void ShowShare()
    {
        bool busy = clip != null && services.Discord.IsBusy(clip.Path);
        ShareButton.IsHitTestVisible = !busy;
        ShareText.Text = busy ? Text.Preparing : Text.ShareDiscord;
        ShareGlyph.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
        Spinner.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        SpinnerAngle.BeginAnimation(RotateTransform.AngleProperty, busy ? spin : null);
    }

    public void Stop()
    {
        ticker.Stop();
        Media.Stop();
        Media.Close();
        Media.Source = null;
        playing = false;
        ShowGlyphs();
    }

    public void Pause()
    {
        Media.Pause();
        playing = false;
        ShowGlyphs();
    }

    public void HandleKey(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Space:
                Toggle();
                break;
            case Key.Left:
                Jump(-SeekStep);
                break;
            case Key.Right:
                Jump(SeekStep);
                break;
            case Key.Escape:
                Back?.Invoke();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    void Play()
    {
        Media.Play();
        playing = true;
        ShowGlyphs();
    }

    void Toggle()
    {
        if (clip == null || ErrorBox.Visibility == Visibility.Visible) return;
        if (playing) Pause();
        else Play();
    }

    void Jump(double seconds)
    {
        var target = Media.Position + TimeSpan.FromSeconds(seconds);
        Media.Position = target < TimeSpan.Zero ? TimeSpan.Zero : target;
        ShowTime();
    }

    void ShowGlyphs()
    {
        PlayGlyph.Text = playing ? PauseIcon : PlayIcon;
        PlayGlyph.Margin = playing ? new Thickness(0) : new Thickness(3, 0, 0, 0);
        BigPlay.Visibility = !playing && clip != null && ErrorBox.Visibility != Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
    }

    void ShowTime()
    {
        var total = TimeSpan.FromSeconds(SeekBar.Maximum);
        TimeText.Text = $"{Format.Duration(Media.Position)} / {Format.Duration(total)}";
    }
}
