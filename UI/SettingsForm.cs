using static Cliperino.Core.Lang;
using System.Diagnostics;
using Cliperino.Capture;
using Cliperino.Core;
using Cliperino.Update;

namespace Cliperino.UI;

public sealed record CaptureChoice(CaptureMode Mode, MonitorInfo? Monitor, IReadOnlyList<string> Games, IReadOnlyDictionary<string, string> Aliases);

public sealed record PreviewSource(Func<LivePreview>? Create, string Key, string Caption);

sealed class SettingsForm : Form
{
    sealed record Item(string Text, object? Value)
    {
        public override string ToString() => Text;
    }

    sealed record GameEntry(string Executable, string? Alias)
    {
        public override string ToString() => Alias == null ? Executable : $"{Alias}   ({Executable})";
    }

    const string RepoUrl = "https://github.com/dou-tools/cliperino";
    const string TwitterUrl = "https://x.com/nosoylostdou";
    const int FieldWidth = 360;
    const int VisibleGames = 5;
    static readonly Size PreviewSize = new(448, 252);

    readonly AppSettings s;
    readonly Func<CaptureChoice, PreviewSource> previewSource;
    readonly TabStrip tabs = new() { Dock = DockStyle.Fill };
    readonly Panel content = new() { Margin = new Padding(0, 12, 0, 0) };
    readonly List<Control> pages = [];
    readonly List<TableLayoutPanel> grids = [];
    readonly PictureBox preview = new() { Size = PreviewSize, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.PreviewBackground };
    readonly Label previewCaption = new() { AutoSize = true, MaximumSize = new Size(PreviewSize.Width, 0), ForeColor = SystemColors.GrayText };
    readonly System.Windows.Forms.Timer captionTimer = new() { Interval = 1000 };
    LivePreview? livePreview;
    string? previewKey;
    int framePending;

    readonly NumericUpDown seconds = Number(5, 1200, 5);
    readonly Label secondsHint = Hint("");
    readonly ComboBox captureMode = Dropdown(FieldWidth);
    readonly ListBox games = new() { Width = FieldWidth, DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
    readonly Button addGame = new() { Text = T("Agregar…", "Add…"), AutoSize = true };
    readonly Button renameGame = new() { Text = T("Renombrar…", "Rename…"), AutoSize = true };
    readonly Button removeGame = new() { Text = T("Quitar", "Remove"), AutoSize = true };
    readonly ComboBox monitor = Dropdown(FieldWidth);
    readonly ComboBox fps = Dropdown(90);
    readonly CheckBox systemAudio = Check(T("Sonido de la PC:", "PC sound:"));
    readonly ComboBox audioSource = Dropdown(FieldWidth);
    readonly CheckBox mic = Check(T("Micrófono:", "Microphone:"));
    readonly ComboBox micDevice = Dropdown(FieldWidth);
    readonly TextBox hotkeyBox = new() { ReadOnly = true, Width = 160, BackColor = SystemColors.Window, BorderStyle = BorderStyle.FixedSingle };
    readonly ComboBox feedback = Dropdown(FieldWidth);
    readonly TextBox folder = new() { Width = FieldWidth - 40, BorderStyle = BorderStyle.FixedSingle };
    readonly CheckBox folderPerGame = Check(T("Guardar cada juego en su carpeta", "Save each game in its own folder"));
    readonly CheckBox limitStorage = Check(T("Mandar a la papelera los clips más viejos al pasar de", "Send the oldest clips to the Recycle Bin above"));
    readonly NumericUpDown maxStorage = Number(1, 10000, 5);
    readonly Label storageHint = Hint("");

    readonly ComboBox encoder = Dropdown(FieldWidth);
    readonly ComboBox codec = Dropdown(FieldWidth);
    readonly Label detected = Hint("");
    readonly ComboBox quality = Dropdown(FieldWidth);
    readonly NumericUpDown bitrate = Number(2, 150, 1);
    readonly Label bitrateHint = Hint("");
    int customBitrate;
    readonly NumericUpDown offset = Number(-2000, 2000, 10);

    readonly CheckBox startWithWindows = Check(T("Iniciar con Windows", "Start with Windows"));
    readonly CheckBox startOnLaunch = Check(T("Empezar a grabar al abrir Cliperino", "Start recording when Cliperino opens"));
    readonly ComboBox language = Dropdown(FieldWidth);
    readonly ComboBox theme = Dropdown(FieldWidth);
    readonly CheckBox checkUpdates = Check(T("Avisarme cuando haya una versión nueva", "Let me know when there's a new version"));

    public AppSettings Result => s;
    public bool ForceRedetect { get; private set; }

    public SettingsForm(AppSettings settings, GpuSnapshot gpus, string? activePipeline,
        IReadOnlyList<(string Id, string Name)> microphones, Func<CaptureChoice, PreviewSource> previewSource, Action<IWin32Window> editClip)
    {
        s = settings;
        this.previewSource = previewSource;
        Text = T("Cliperino - Ajustes", "Cliperino - Settings");
        Icon = AppIcon.Value;
        Font = SystemFonts.MessageBoxFont ?? Font;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        LoadCaptureValues(gpus, microphones);
        LoadAdvancedValues(gpus, activePipeline);
        startWithWindows.Checked = s.StartWithWindows;
        startOnLaunch.Checked = s.StartReplayOnLaunch;
        checkUpdates.Checked = s.CheckForUpdates;
        language.Items.Add(new Item(T("Automático (el de Windows)", "Automatic (same as Windows)"), Language.Auto));
        language.Items.Add(new Item("Español", Language.Spanish));
        language.Items.Add(new Item("English", Language.English));
        language.SelectedItem = language.Items.Cast<Item>().First(i => Equals(i.Value, s.Language));
        theme.Items.Add(new Item(T("Automático (el de Windows)", "Automatic (same as Windows)"), ColorTheme.Auto));
        theme.Items.Add(new Item(T("Claro", "Light"), ColorTheme.Light));
        theme.Items.Add(new Item(T("Oscuro", "Dark"), ColorTheme.Dark));
        theme.SelectedItem = theme.Items.Cast<Item>().First(i => Equals(i.Value, s.Theme));

        AddPage(T("Captura", "Capture"), CapturePage());
        AddPage("Audio", AudioPage());
        AddPage("Clips", ClipsPage());
        AddPage(T("Avanzado", "Advanced"), AdvancedPage());
        AddPage("Extras", ExtrasPage());
        tabs.SelectedIndexChanged += (_, _) =>
        {
            for (int i = 0; i < pages.Count; i++) pages[i].Visible = i == tabs.SelectedIndex;
            UpdatePreview();
        };
        captureMode.SelectedIndexChanged += (_, _) => UpdatePreview();
        monitor.SelectedIndexChanged += (_, _) => UpdatePreview();

        var save = new Button { Text = T("Guardar", "Save"), AutoSize = true };
        save.Click += OnSave;
        var cancel = new Button { Text = T("Cancelar", "Cancel"), AutoSize = true, DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft, WrapContents = false, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, Anchor = AnchorStyles.Right, Margin = Padding.Empty,
        };
        buttons.Controls.AddRange(new Control[] { cancel, save });

        var edit = new Button { Text = T("Editar clip…", "Edit clip…"), AutoSize = true, Anchor = AnchorStyles.Left };
        edit.Click += (_, _) => editClip(this);
        var footer = new TableLayoutPanel
        {
            ColumnCount = 2, RowCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill, Margin = new Padding(0, 16, 0, 0),
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(edit);
        footer.Controls.Add(buttons);

        var root = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill };
        root.Controls.Add(tabs);
        root.Controls.Add(content);
        root.Controls.Add(footer);
        Controls.Add(root);
        AcceptButton = save;
        CancelButton = cancel;

        Load += (_, _) =>
        {
            games.ItemHeight = games.Font.Height + LogicalToDeviceUnits(10);
            games.Height = games.ItemHeight * VisibleGames + LogicalToDeviceUnits(4);
            AlignLabels();
            FitPages();
        };
        Shown += (_, _) =>
        {
            Activate();
            captionTimer.Start();
            UpdatePreview();
        };
        captionTimer.Tick += (_, _) => UpdatePreview();
        FormClosing += (_, _) =>
        {
            captionTimer.Stop();
            StopPreview();
        };
    }

    void LoadCaptureValues(GpuSnapshot gpus, IReadOnlyList<(string Id, string Name)> microphones)
    {
        seconds.Value = s.ReplaySeconds;
        seconds.ValueChanged += (_, _) => secondsHint.Text = "= " + TrayApp.FormatDuration((int)seconds.Value);
        secondsHint.Text = "= " + TrayApp.FormatDuration(s.ReplaySeconds);

        captureMode.Items.Add(new Item(T("Juego: solo la ventana del juego (recomendado)", "Game: just the game window (recommended)"), CaptureMode.Window));
        captureMode.Items.Add(new Item(T("Pantalla: todo lo que se ve en el monitor", "Screen: everything on the monitor"), CaptureMode.Monitor));
        captureMode.SelectedItem = captureMode.Items.Cast<Item>().First(i => Equals(i.Value, s.CaptureMode));

        games.Items.AddRange(s.GameExecutables.Select(g => (object)new GameEntry(g, s.AliasOf(g))).ToArray());
        games.DrawItem += DrawGame;
        addGame.Click += (_, _) => ShowOpenWindows(addGame);
        renameGame.Click += (_, _) => RenameSelectedGame();
        removeGame.Click += (_, _) =>
        {
            if (games.SelectedItem != null) games.Items.Remove(games.SelectedItem);
            UpdatePreview();
        };

        foreach (var m in gpus.Monitors) monitor.Items.Add(new Item(m.Label, m));
        var currentMonitor = gpus.FindMonitor(s.MonitorDeviceName);
        monitor.SelectedItem = monitor.Items.Cast<Item>().FirstOrDefault(i => ReferenceEquals(i.Value, currentMonitor));

        fps.Items.AddRange(new object[] { 30, 60, 120 });
        fps.SelectedItem = s.Fps;

        systemAudio.Checked = s.CaptureSystemAudio;
        audioSource.Items.Add(new Item(T("Todo lo que suena", "Everything that plays"), AudioSource.Desktop));
        audioSource.Items.Add(new Item(T("Solo el juego (Windows 11)", "Just the game (Windows 11)"), AudioSource.Game));
        audioSource.SelectedItem = audioSource.Items.Cast<Item>().First(i => Equals(i.Value, s.AudioSource));

        mic.Checked = s.CaptureMicrophone;
        micDevice.Items.Add(new Item(T("Predeterminado de Windows", "Windows default"), null));
        foreach (var (id, name) in microphones) micDevice.Items.Add(new Item(name, id));
        micDevice.SelectedItem = micDevice.Items.Cast<Item>().FirstOrDefault(i => Equals(i.Value, s.MicrophoneDeviceId)) ?? micDevice.Items[0];

        void UpdateEnabled()
        {
            bool window = Equals((captureMode.SelectedItem as Item)?.Value, CaptureMode.Window);
            games.Enabled = addGame.Enabled = renameGame.Enabled = removeGame.Enabled = window;
            audioSource.Enabled = window && systemAudio.Checked;
            micDevice.Enabled = mic.Checked;
        }
        captureMode.SelectedIndexChanged += (_, _) => UpdateEnabled();
        systemAudio.CheckedChanged += (_, _) => UpdateEnabled();
        mic.CheckedChanged += (_, _) => UpdateEnabled();
        UpdateEnabled();

        hotkeyBox.Text = s.Hotkey;
        feedback.Items.Add(new Item(T("En pantalla", "On screen"), FeedbackStyle.Overlay));
        feedback.Items.Add(new Item(T("Sonido de Windows", "Windows sound"), FeedbackStyle.Sound));
        feedback.SelectedItem = feedback.Items.Cast<Item>().First(i => Equals(i.Value, s.Feedback));
        hotkeyBox.KeyDown += (_, e) =>
        {
            e.SuppressKeyPress = true;
            if (HotkeyWindow.Format(e.KeyData) is { } text) hotkeyBox.Text = text;
        };

        folder.Text = s.OutputFolder;
        folderPerGame.Checked = s.FolderPerGame;
        limitStorage.Checked = s.LimitStorage;
        maxStorage.Value = s.MaxStorageGb;
        maxStorage.Enabled = s.LimitStorage;
        limitStorage.CheckedChanged += (_, _) => maxStorage.Enabled = limitStorage.Checked;
        storageHint.Text = T($"Ahora ocupan {Gigabytes(ClipStorage.UsedBytes(s.OutputFolder))}. Si renombrás un clip, no se borra.",
            $"They take {Gigabytes(ClipStorage.UsedBytes(s.OutputFolder))} now. Clips you rename are never removed.");
    }

    void LoadAdvancedValues(GpuSnapshot gpus, string? activePipeline)
    {
        var vendors = gpus.Adapters.Select(a => a.Vendor).ToHashSet();
        encoder.Items.Add(new Item(T("Automático (recomendado)", "Automatic (recommended)"), EncoderPreference.Auto));
        if (vendors.Contains(GpuVendor.Nvidia)) encoder.Items.Add(new Item("NVIDIA (NVENC)", EncoderPreference.Nvenc));
        if (vendors.Contains(GpuVendor.Amd)) encoder.Items.Add(new Item("AMD (AMF)", EncoderPreference.Amf));
        if (vendors.Contains(GpuVendor.Intel)) encoder.Items.Add(new Item("Intel (Quick Sync)", EncoderPreference.Qsv));
        encoder.Items.Add(new Item(T("Procesador (x264, exige más a la PC)", "Processor (x264, heavier on the PC)"), EncoderPreference.X264));
        encoder.SelectedItem = encoder.Items.Cast<Item>().FirstOrDefault(i => Equals(i.Value, s.Encoder)) ?? encoder.Items[0];

        codec.Items.Add(new Item(T("H.264 (el más compatible)", "H.264 (most compatible)"), VideoCodec.H264));
        codec.Items.Add(new Item(T("HEVC / H.265 (archivos más livianos)", "HEVC / H.265 (smaller files)"), VideoCodec.Hevc));
        codec.SelectedItem = codec.Items.Cast<Item>().First(i => Equals(i.Value, s.Codec));

        detected.Text = activePipeline ?? T("Se elige al empezar a grabar", "Chosen when recording starts");
        quality.Items.Add(new Item(T("Baja (clips más livianos)", "Low (smaller clips)"), QualityPreset.Low));
        quality.Items.Add(new Item(T("Equilibrada (recomendado)", "Balanced (recommended)"), QualityPreset.Balanced));
        quality.Items.Add(new Item(T("Alta (más nítido, más pesado)", "High (sharper, bigger)"), QualityPreset.High));
        quality.Items.Add(new Item(T("Personalizada", "Custom"), QualityPreset.Custom));
        quality.SelectedItem = quality.Items.Cast<Item>().First(i => Equals(i.Value, s.EffectiveQuality));
        customBitrate = s.BitrateMbps;
        bitrate.ValueChanged += (_, _) =>
        {
            if (SelectedQuality == QualityPreset.Custom) customBitrate = (int)bitrate.Value;
        };
        quality.SelectedIndexChanged += (_, _) => UpdateBitrate();
        codec.SelectedIndexChanged += (_, _) => UpdateBitrate();
        fps.SelectedIndexChanged += (_, _) => UpdateBitrate();
        monitor.SelectedIndexChanged += (_, _) => UpdateBitrate();
        UpdateBitrate();
        offset.Value = s.AudioOffsetMs;
    }

    Control CapturePage()
    {
        var grid = Grid();
        Row(grid, T("Guardar los últimos (seg):", "Save the last (sec):"), seconds, secondsHint);
        Row(grid, T("Captura:", "Capture:"), captureMode);
        TopRow(grid, T("Juegos:", "Games:"), games);
        Row(grid, "", Flow([addGame, renameGame, removeGame]));
        HintRow(grid, T("Abrí el juego y elegilo con Agregar…; con Renombrar elegís cómo se muestra.", "Open the game and pick it with Add…; Rename changes how it's shown."));
        Row(grid, "Monitor:", monitor);
        Row(grid, "FPS:", fps);
        HintRow(grid, T("120 solo si tu monitor llega a 120 Hz.", "120 only if your monitor reaches 120 Hz."));

        preview.Paint += DrawPreviewPlaceholder;
        var title = new Label { Text = T("Vista previa en vivo", "Live preview"), AutoSize = true, Margin = new Padding(0, 0, 0, 6) };
        var previewPanel = Stack(title, preview, previewCaption);
        previewPanel.Margin = new Padding(24, 0, 0, 0);
        var layout = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
        layout.Controls.Add(grid);
        layout.Controls.Add(previewPanel);
        return layout;
    }

    Control AudioPage()
    {
        var grid = Grid();
        CheckRow(grid, systemAudio, audioSource);
        CheckRow(grid, mic, micDevice);
        HintRow(grid, T("Tu voz también queda en una pista aparte, para editarla o sacarla después.", "Your voice also goes on its own track, so you can edit or remove it later."));
        Row(grid, T("Desfase de audio (ms):", "Audio offset (ms):"), offset);
        HintRow(grid, T("Subilo si el sonido llega antes que la imagen.", "Raise it if the sound comes before the picture."));
        return grid;
    }

    Control ClipsPage()
    {
        var browse = new Button { Text = "…", Width = 32 };
        browse.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog
            {
                SelectedPath = folder.Text,
                UseDescriptionForTitle = true,
                Description = T("Carpeta donde se guardan los clips", "Folder where clips are saved"),
            };
            if (dialog.ShowDialog(this) == DialogResult.OK) folder.Text = dialog.SelectedPath;
        };

        var grid = Grid();
        Row(grid, T("Atajo para guardar:", "Save shortcut:"), hotkeyBox);
        HintRow(grid, T("Hacé clic acá y apretá las teclas.", "Click here and press the keys."));
        Row(grid, T("Aviso:", "Notice:"), feedback);
        HintRow(grid, T("Al activar, desactivar y guardar un clip.", "When turning on, off and saving a clip."));
        Row(grid, T("Carpeta:", "Folder:"), Flow([folder, browse]));
        Row(grid, "", folderPerGame);
        Row(grid, "", Flow([limitStorage, maxStorage, new Label { Text = "GB", AutoSize = true, Anchor = AnchorStyles.Left }]));
        HintRow(grid, storageHint);
        return grid;
    }

    Control AdvancedPage()
    {
        var redetect = new Button { Text = T("Volver a detectar", "Detect again"), AutoSize = true };
        redetect.Click += (_, _) =>
        {
            ForceRedetect = true;
            detected.Text = T("Se vuelve a elegir al guardar", "It will be chosen again when you save");
        };

        var grid = Grid();
        Row(grid, T("Codificador:", "Encoder:"), encoder);
        Row(grid, T("En uso:", "In use:"), Flow([detected, redetect]));
        Row(grid, T("Formato:", "Format:"), codec);
        HintRow(grid, T("HEVC ocupa menos, pero algunas apps no lo reproducen.", "HEVC takes less space, but some apps can't play it."));
        Row(grid, T("Calidad:", "Quality:"), quality);
        Row(grid, "Bitrate (Mbps):", bitrate);
        HintRow(grid, bitrateHint);
        return grid;
    }

    Control ExtrasPage()
    {
        var grid = Grid();
        Row(grid, T("Inicio:", "Startup:"), startWithWindows);
        Row(grid, "", startOnLaunch);
        if (!Channel.IsStore) Row(grid, T("Actualizaciones:", "Updates:"), checkUpdates);
        Row(grid, T("Idioma:", "Language:"), language);
        HintRow(grid, T("Se aplica al reiniciar Cliperino.", "Applies after restarting Cliperino."));
        Row(grid, T("Tema:", "Theme:"), theme);
        Row(grid, T("Versión:", "Version:"), new Label { Text = Updater.CurrentVersion.ToString(3), AutoSize = true, Anchor = AnchorStyles.Left });
        Row(grid, T("Proyecto:", "Project:"), Link(T("Mirá el proyecto en GitHub", "Check out the project on GitHub"), T("Abrir GitHub", "Open GitHub"), RepoUrl));
        Row(grid, "", Link(T("¿Encontraste un bug o tenés una idea?", "Found a bug or have an idea?"), T("Contarlo", "Tell me"), RepoUrl + "/issues"));
        Row(grid, "", Link(T("Seguime en Twitter", "Follow me on Twitter"), "@nosoylostdou", TwitterUrl));
        return grid;
    }

    void AddPage(string title, Control page)
    {
        tabs.Add(title);
        page.Location = Point.Empty;
        page.Visible = pages.Count == 0;
        pages.Add(page);
        content.Controls.Add(page);
    }

    void AlignLabels()
    {
        int width = grids.SelectMany(g => g.Controls.Cast<Control>().Where(c => g.GetPositionFromControl(c).Column == 0))
            .Max(c => c.PreferredSize.Width + c.Margin.Horizontal);
        foreach (var grid in grids)
        {
            grid.ColumnStyles.Clear();
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, width));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }
    }

    void FitPages() => content.Size = new Size(pages.Max(p => p.PreferredSize.Width), pages.Max(p => p.PreferredSize.Height));

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is (Keys.Control | Keys.Tab) or (Keys.Control | Keys.Shift | Keys.Tab))
        {
            int step = keyData.HasFlag(Keys.Shift) ? tabs.Count - 1 : 1;
            tabs.SelectedIndex = (tabs.SelectedIndex + step) % tabs.Count;
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    void DrawGame(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0 || e.Index >= games.Items.Count || games.Items[e.Index] is not GameEntry entry) return;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        var main = !games.Enabled ? SystemColors.GrayText : selected ? SystemColors.HighlightText : games.ForeColor;
        var secondary = selected && games.Enabled ? SystemColors.HighlightText : SystemColors.GrayText;
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        var area = Rectangle.Inflate(e.Bounds, -LogicalToDeviceUnits(8), 0);
        var name = entry.Alias ?? entry.Executable;
        TextRenderer.DrawText(e.Graphics, name, e.Font, area, main, flags);
        if (entry.Alias != null)
        {
            int used = TextRenderer.MeasureText(e.Graphics, name, e.Font, area.Size, flags).Width + LogicalToDeviceUnits(10);
            var rest = new Rectangle(area.X + used, area.Y, area.Width - used, area.Height);
            if (rest.Width > LogicalToDeviceUnits(40)) TextRenderer.DrawText(e.Graphics, entry.Executable, e.Font, rest, secondary, flags);
        }
        e.DrawFocusRectangle();
    }

    void DrawPreviewPlaceholder(object? sender, PaintEventArgs e)
    {
        if (preview.Image != null) return;
        TextRenderer.DrawText(e.Graphics, T("Sin imagen por ahora", "No picture yet"), Font, preview.ClientRectangle,
            Color.FromArgb(150, 150, 150), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    static Control Link(string text, string button, string url)
    {
        var open = new Button { Text = button, AutoSize = true };
        open.Click += (_, _) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        var label = new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, MinimumSize = new Size(260, 0) };
        return Flow([label, open]);
    }

    QualityPreset SelectedQuality => (QualityPreset)((Item)quality.SelectedItem!).Value!;

    void UpdateBitrate()
    {
        var preset = SelectedQuality;
        var resolution = ((monitor.SelectedItem as Item)?.Value as MonitorInfo)?.Bounds.Size ?? new Size(1920, 1080);
        var selectedCodec = (VideoCodec)((Item)codec.SelectedItem!).Value!;
        bitrate.Enabled = preset == QualityPreset.Custom;
        bitrate.Value = AppSettings.BitrateFor(preset, customBitrate, resolution, (int)fps.SelectedItem!, selectedCodec);
        bitrateHint.Text = preset == QualityPreset.Custom
            ? T("Más alto: mejor imagen y clips más pesados.", "Higher: sharper picture and bigger clips.")
            : T("Se calcula según el monitor, los FPS y el formato.", "Worked out from the monitor, FPS and format.");
    }

    void UpdatePreview()
    {
        var source = previewSource(new CaptureChoice(
            (CaptureMode)((Item)captureMode.SelectedItem!).Value!,
            (monitor.SelectedItem as Item)?.Value as MonitorInfo,
            Games().Select(g => g.Executable).ToList(),
            Aliases()));
        previewCaption.Text = source.Caption;
        if (tabs.SelectedIndex == 0 && source.Create != null) StartPreview(source);
        else StopPreview();
    }

    void StartPreview(PreviewSource source)
    {
        if (source.Key != previewKey)
        {
            StopPreview();
            var old = preview.Image;
            preview.Image = null;
            old?.Dispose();
            previewKey = source.Key;
        }
        if (livePreview != null) return;
        livePreview = source.Create!();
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

    void ShowFrame(Bitmap frame)
    {
        if (Interlocked.Exchange(ref framePending, 1) == 1 || IsDisposed || !IsHandleCreated)
        {
            frame.Dispose();
            return;
        }
        try
        {
            BeginInvoke(() =>
            {
                var previous = preview.Image;
                preview.Image = frame;
                previous?.Dispose();
                framePending = 0;
            });
        }
        catch (InvalidOperationException)
        {
            frame.Dispose();
        }
    }

    void ShowOpenWindows(Control anchor)
    {
        var menu = new ContextMenuStrip();
        foreach (var window in GameWindow.ListOpen())
        {
            var item = new ToolStripMenuItem($"{window.Title}   ({window.Executable})", IconOf(window.Path));
            item.Click += (_, _) => AddGame(window.Executable, window.Title);
            menu.Items.Add(item);
        }
        if (menu.Items.Count > 0) menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(T("Buscar ejecutable…", "Browse for executable…"), null, (_, _) => BrowseGame());
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(anchor, new Point(0, anchor.Height));
    }

    void BrowseGame()
    {
        using var dialog = new OpenFileDialog { Filter = T("Ejecutables (*.exe)|*.exe", "Executables (*.exe)|*.exe"), Title = T("Elegí el ejecutable del juego", "Choose the game's executable") };
        if (dialog.ShowDialog(this) == DialogResult.OK) AddGame(Path.GetFileName(dialog.FileName), null);
    }

    IEnumerable<GameEntry> Games() => games.Items.Cast<GameEntry>();

    Dictionary<string, string> Aliases() => Games()
        .Where(g => g.Alias != null)
        .ToDictionary(g => g.Executable, g => g.Alias!, StringComparer.OrdinalIgnoreCase);

    void AddGame(string executable, string? title)
    {
        var existing = Games().FirstOrDefault(g => string.Equals(g.Executable, executable, StringComparison.OrdinalIgnoreCase));
        if (existing == null)
        {
            var alias = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
            existing = new GameEntry(executable, alias);
            games.Items.Add(existing);
        }
        games.SelectedItem = existing;
        UpdatePreview();
    }

    void RenameSelectedGame()
    {
        if (games.SelectedItem is not GameEntry entry) return;
        using var dialog = new Form
        {
            Text = T("Renombrar juego", "Rename game"),
            Font = Font,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.CenterParent,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12),
        };
        var name = new TextBox { Text = entry.Alias ?? "", Width = 280 };
        var ok = new Button { Text = T("Aceptar", "OK"), AutoSize = true, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = T("Cancelar", "Cancel"), AutoSize = true, DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
        buttons.Controls.AddRange(new Control[] { cancel, ok });
        dialog.Controls.Add(Stack(
            new Label { Text = T($"Nombre para {entry.Executable}:", $"Name for {entry.Executable}:"), AutoSize = true },
            name,
            Hint(T("Vacío para usar el nombre del ejecutable", "Leave it empty to use the executable name")),
            buttons));
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var alias = name.Text.Trim();
        var index = games.SelectedIndex;
        games.Items[index] = entry with { Alias = alias.Length > 0 ? alias : null };
        games.SelectedIndex = index;
        UpdatePreview();
    }

    void OnSave(object? sender, EventArgs e)
    {
        if (!HotkeyWindow.TryParse(hotkeyBox.Text, out _, out _))
        {
            MessageBox.Show(this, T("Ese atajo no sirve, probá con otra combinación.", "That shortcut doesn't work, try another combination."), "Cliperino", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(folder.Text))
        {
            MessageBox.Show(this, T("Elegí una carpeta para los clips.", "Choose a folder for your clips."), "Cliperino", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (limitStorage.Checked && (!s.LimitStorage || maxStorage.Value < s.MaxStorageGb || !string.Equals(folder.Text.Trim(), s.OutputFolder, StringComparison.OrdinalIgnoreCase)))
        {
            long used = ClipStorage.UsedBytes(folder.Text.Trim());
            if (used > (long)maxStorage.Value * ClipStorage.BytesPerGigabyte && MessageBox.Show(this,
                    T($"Tus clips ocupan {Gigabytes(used)}. Cuando guardes el próximo, los más viejos van a ir a la papelera hasta bajar de {maxStorage.Value} GB.\n\n¿Seguir?",
                      $"Your clips take {Gigabytes(used)}. When you save the next one, the oldest will go to the Recycle Bin until they're under {maxStorage.Value} GB.\n\nContinue?"),
                    "Cliperino", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
        }

        s.ReplaySeconds = (int)seconds.Value;
        s.CaptureMode = (CaptureMode)((Item)captureMode.SelectedItem!).Value!;
        s.GameExecutables = Games().Select(g => g.Executable).ToList();
        s.GameAliases = Aliases();
        if ((monitor.SelectedItem as Item)?.Value is MonitorInfo m) s.MonitorDeviceName = m.DeviceName;
        s.Fps = (int)fps.SelectedItem!;
        s.CaptureSystemAudio = systemAudio.Checked;
        s.AudioSource = (AudioSource)((Item)audioSource.SelectedItem!).Value!;
        s.CaptureMicrophone = mic.Checked;
        s.MicrophoneDeviceId = (micDevice.SelectedItem as Item)?.Value as string;
        s.Hotkey = hotkeyBox.Text;
        s.Feedback = (FeedbackStyle)((Item)feedback.SelectedItem!).Value!;
        s.OutputFolder = folder.Text.Trim();
        s.FolderPerGame = folderPerGame.Checked;
        s.LimitStorage = limitStorage.Checked;
        s.MaxStorageGb = (int)maxStorage.Value;
        s.Encoder = (EncoderPreference)((Item)encoder.SelectedItem!).Value!;
        s.Codec = (VideoCodec)((Item)codec.SelectedItem!).Value!;
        s.Quality = SelectedQuality;
        s.BitrateMbps = customBitrate;
        s.AudioOffsetMs = (int)offset.Value;
        s.StartWithWindows = startWithWindows.Checked;
        s.StartReplayOnLaunch = startOnLaunch.Checked;
        s.CheckForUpdates = checkUpdates.Checked;
        s.Language = (Language)((Item)language.SelectedItem!).Value!;
        s.Theme = (ColorTheme)((Item)theme.SelectedItem!).Value!;
        DialogResult = DialogResult.OK;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            captionTimer.Dispose();
            StopPreview();
            preview.Image?.Dispose();
        }
        base.Dispose(disposing);
    }

    TableLayoutPanel Grid()
    {
        var grid = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
        grids.Add(grid);
        return grid;
    }

    static Label RowLabel(string text, AnchorStyles anchor) =>
        new() { Text = text, AutoSize = true, Anchor = anchor, Margin = new Padding(0, 6, 16, 6) };

    static void Row(TableLayoutPanel grid, string label, params Control[] controls)
    {
        grid.Controls.Add(RowLabel(label, AnchorStyles.Left));
        grid.Controls.Add(Spaced(controls.Length == 1 ? controls[0] : Flow(controls)));
    }

    static void TopRow(TableLayoutPanel grid, string label, Control control)
    {
        var title = RowLabel(label, AnchorStyles.Left | AnchorStyles.Top);
        title.Margin = title.Margin with { Top = 9 };
        grid.Controls.Add(title);
        grid.Controls.Add(Spaced(control));
    }

    static void CheckRow(TableLayoutPanel grid, CheckBox check, Control control)
    {
        check.Anchor = AnchorStyles.Left;
        check.Margin = new Padding(0, 6, 16, 6);
        grid.Controls.Add(check);
        grid.Controls.Add(Spaced(control));
    }

    static void HintRow(TableLayoutPanel grid, string text) => HintRow(grid, Hint(text));

    static void HintRow(TableLayoutPanel grid, Label hint)
    {
        hint.MaximumSize = new Size(FieldWidth, 0);
        hint.Margin = new Padding(3, 0, 0, 8);
        grid.Controls.Add(new Label { AutoSize = true, Margin = Padding.Empty });
        grid.Controls.Add(hint);
    }

    static Control Spaced(Control control)
    {
        control.Margin = new Padding(3, 4, 3, 4);
        return control;
    }

    static Image? IconOf(string? path)
    {
        if (path == null || !File.Exists(path)) return null;
        using var icon = Icon.ExtractAssociatedIcon(path);
        return icon?.ToBitmap();
    }

    static string Gigabytes(long bytes) => $"{bytes / (double)ClipStorage.BytesPerGigabyte:0.0} GB";

    static NumericUpDown Number(int min, int max, int increment) =>
        new() { Minimum = min, Maximum = max, Increment = increment, Width = 90 };

    static ComboBox Dropdown(int width) => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = width };

    static CheckBox Check(string text) => new() { Text = text, AutoSize = true };

    static Label Hint(string text) =>
        new() { Text = text, AutoSize = true, ForeColor = SystemColors.GrayText, Anchor = AnchorStyles.Left };

    static FlowLayoutPanel Flow(Control[] controls)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        panel.Controls.AddRange(controls);
        return panel;
    }

    static FlowLayoutPanel Stack(params Control[] controls)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
        panel.Controls.AddRange(controls);
        return panel;
    }
}
