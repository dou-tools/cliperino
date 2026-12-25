using static Cliperino.Core.Lang;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Cliperino.Capture;
using Cliperino.Core;
using Cliperino.Ffmpeg;

namespace Cliperino.UI;

sealed class EditorForm : Form
{
    const string ClipHost = "clip.cliperino";
    const string PageHost = "editor.cliperino";
    static readonly string WorkRoot = Path.Combine(AppPaths.Temp, "editor");
    static readonly TimeSpan TrackTimeout = TimeSpan.FromSeconds(30);
    static readonly TimeSpan StaleWork = TimeSpan.FromDays(1);
    const string PageResource = "Cliperino.editor.html";
    const string WebView2Download = "https://go.microsoft.com/fwlink/p/?LinkId=2124703";
    static Color Background => Theme.IsDark ? Color.FromArgb(20, 20, 20) : Color.FromArgb(243, 243, 243);
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    sealed record EditorMessage(string Action, double Start, double End, bool RemoveAudio, int SystemVolume, int MicrophoneVolume, bool Exact, bool Replace, int? MaxMegabytes);

    readonly WebView2 view = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Background };
    readonly string ffmpeg;
    readonly string clipPath;
    readonly Func<VideoCodec, string> exactEncoderArgs;
    readonly Func<int, string> sizedEncoderArgs;
    readonly string work = Path.Combine(WorkRoot, Guid.NewGuid().ToString("N"));
    int trackVersion;
    string? lastOutput;
    bool exporting;

    public EditorForm(string ffmpeg, string clipPath, Func<VideoCodec, string> exactEncoderArgs, Func<int, string> sizedEncoderArgs)
    {
        this.ffmpeg = ffmpeg;
        this.clipPath = clipPath;
        this.exactEncoderArgs = exactEncoderArgs;
        this.sizedEncoderArgs = sizedEncoderArgs;
        Text = $"Cliperino - {Path.GetFileName(clipPath)}";
        Icon = AppIcon.Value;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1100, 760);
        MinimumSize = new Size(720, 480);
        BackColor = Background;
        Controls.Add(view);
        Shown += async (_, _) => await InitializeAsync();
        FormClosed += (_, _) => DeleteWork(work);
    }

    string ClipUrl =>
        $"https://{ClipHost}/{Uri.EscapeDataString(Path.GetFileName(clipPath))}?v={File.GetLastWriteTimeUtc(clipPath).Ticks}";

    async Task InitializeAsync()
    {
        try
        {
            var options = new CoreWebView2EnvironmentOptions { AdditionalBrowserArguments = "--enable-blink-features=AudioVideoTracks" };
            var environment = await CoreWebView2Environment.CreateAsync(null, Path.Combine(AppPaths.Data, "webview2"), options);
            await view.EnsureCoreWebView2Async(environment);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MessageBox.Show(this, T($"El editor necesita Microsoft Edge WebView2 Runtime.\n\nInstalalo desde {WebView2Download} y volvé a abrirlo.", $"The editor needs the Microsoft Edge WebView2 Runtime.\n\nInstall it from {WebView2Download} and open the editor again."),
                "Cliperino", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Close();
            return;
        }

        var core = view.CoreWebView2;
        core.Profile.PreferredColorScheme = Theme.IsDark ? CoreWebView2PreferredColorScheme.Dark : CoreWebView2PreferredColorScheme.Light;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.SetVirtualHostNameToFolderMapping(ClipHost, Path.GetDirectoryName(clipPath)!, CoreWebView2HostResourceAccessKind.Allow);
        PrepareWork();
        core.SetVirtualHostNameToFolderMapping(PageHost, work, CoreWebView2HostResourceAccessKind.Allow);
        core.WebMessageReceived += OnWebMessage;
        var info = await ClipEditor.ProbeAsync(ffmpeg, clipPath);
        var tracks = await ExtractTracksAsync(info);
        core.NavigationCompleted += (_, _) => Post(new { type = "load", url = ClipUrl, hasAudio = info.HasAudio, separateMicrophone = info.SeparateMicrophone, fps = info.Fps, tracks });
        core.Navigate($"https://{PageHost}/index.html");
    }

    void PrepareWork()
    {
        if (Directory.Exists(WorkRoot))
        {
            foreach (var old in Directory.EnumerateDirectories(WorkRoot).Where(d => DateTime.UtcNow - Directory.GetLastWriteTimeUtc(d) > StaleWork))
                DeleteWork(old);
        }
        Directory.CreateDirectory(work);
        File.WriteAllText(Path.Combine(work, "index.html"), ReadPage());
    }

    async Task<object?> ExtractTracksAsync(ClipInfo info)
    {
        if (!info.SeparateMicrophone) return null;
        trackVersion++;
        var system = $"system{trackVersion}.m4a";
        var microphone = $"microphone{trackVersion}.m4a";
        var (code, log) = await FfmpegProcess.RunAsync(ffmpeg,
            $"-hide_banner -loglevel error -nostdin -y -i \"{clipPath}\" -vn -map 0:a:1 -c copy -movflags +faststart \"{Path.Combine(work, system)}\" " +
            $"-vn -map 0:a:2 -c copy -movflags +faststart \"{Path.Combine(work, microphone)}\"", TrackTimeout);
        if (code == 0) return new { system = $"https://{PageHost}/{system}", microphone = $"https://{PageHost}/{microphone}" };
        Log.Write($"No se pudieron separar las pistas de {clipPath}: {log}");
        return null;
    }

    static void DeleteWork(string folder)
    {
        try { Directory.Delete(folder, true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    async void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        var message = JsonSerializer.Deserialize<EditorMessage>(e.WebMessageAsJson, Json);
        if (message?.Action == "reveal") Process.Start("explorer.exe", $"/select,\"{lastOutput ?? clipPath}\"");
        else if (message?.Action == "export") await ExportAsync(message);
    }

    async Task ExportAsync(EditorMessage message)
    {
        if (exporting) return;
        exporting = true;
        var edit = new ClipEdit(message.Start, message.End, message.RemoveAudio, message.SystemVolume, message.MicrophoneVolume, message.Exact, message.Replace, message.MaxMegabytes);
        try
        {
            var info = await ClipEditor.ProbeAsync(ffmpeg, clipPath);
            var output = await Task.Run(() => ClipEditor.ExportAsync(ffmpeg, clipPath, edit, info, exactEncoderArgs(info.Codec), sizedEncoderArgs));
            var size = edit.MaxMegabytes != null ? $" ({new FileInfo(output).Length / 1_000_000.0:0.0} MB)" : "";
            lastOutput = output;
            if (edit.Replace)
            {
                var replaced = await ClipEditor.ProbeAsync(ffmpeg, clipPath);
                var tracks = await ExtractTracksAsync(replaced);
                Post(new { type = "done", text = T($"Listo, se reemplazó el original{size}.", $"Done, the original was replaced{size}."), reload = true, url = ClipUrl, hasAudio = replaced.HasAudio, separateMicrophone = replaced.SeparateMicrophone, tracks });
            }
            else
            {
                Post(new { type = "done", text = T($"Listo, se guardó como {Path.GetFileName(output)}{size}", $"Done, saved as {Path.GetFileName(output)}{size}"), reload = false });
            }
        }
        catch (Exception ex)
        {
            Log.Write($"Error editando {clipPath}: {ex}");
            Post(new { type = "error", text = T($"No se pudo guardar: {ex.Message}", $"Couldn't save: {ex.Message}"), reload = edit.Replace, url = ClipUrl });
        }
        finally
        {
            exporting = false;
        }
    }

    void Post(object message)
    {
        if (IsDisposed || view.CoreWebView2 == null) return;
        view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(message));
    }

    static string ReadPage()
    {
        using var stream = typeof(EditorForm).Assembly.GetManifestResourceStream(PageResource)!;
        using var reader = new StreamReader(stream);
        var page = reader.ReadToEnd();
        return English ? page.Replace("<html lang=\"es\">", "<html lang=\"en\">") : page;
    }
}
