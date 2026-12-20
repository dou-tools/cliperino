using System.ComponentModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Cliperino.Core;
using Cliperino.Ffmpeg;

namespace Cliperino.UI.Shell;

sealed class ClipItem : INotifyPropertyChanged
{
    ImageSource? thumbnail;
    TimeSpan? duration;

    public required string Path { get; init; }
    public required string Game { get; init; }
    public required DateTime Date { get; init; }
    public required long Size { get; init; }
    public required DateTime Modified { get; init; }
    public string Kind { get; init; } = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    public ImageSource? Thumbnail
    {
        get => thumbnail;
        set { thumbnail = value; Changed(nameof(Thumbnail)); }
    }

    public TimeSpan? Duration
    {
        get => duration;
        set { duration = value; Changed(nameof(Duration)); Changed(nameof(DurationText)); }
    }

    public string Name => System.IO.Path.GetFileName(Path);
    public string Title => Game;
    public string Subtitle => $"{Date:HH:mm} · {Format.Size(Size)}";
    public string DurationText => Duration is { } value ? Format.Duration(value) : "";
    public bool HasKind => Kind.Length > 0;

    void Changed(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

static class Format
{
    public static CultureInfo Culture => Lang.English ? CultureInfo.GetCultureInfo("en-US") : CultureInfo.GetCultureInfo("es-AR");

    public static string Size(long bytes) => bytes >= 1_000_000_000
        ? (bytes / 1e9).ToString("0.0", Culture) + " GB"
        : (bytes / 1e6).ToString(bytes < 100_000_000 ? "0.0" : "0", Culture) + " MB";

    public static string Duration(TimeSpan value) =>
        value.TotalHours >= 1 ? $"{(int)value.TotalHours}:{value.Minutes:00}:{value.Seconds:00}" : $"{(int)value.TotalMinutes}:{value.Seconds:00}";

    public static string Day(DateTime date)
    {
        var today = DateTime.Today;
        if (date.Date == today) return Text.Today;
        if (date.Date == today.AddDays(-1)) return Text.Yesterday;
        var pattern = Lang.English
            ? date.Year == today.Year ? "dddd, MMMM d" : "dddd, MMMM d, yyyy"
            : date.Year == today.Year ? "dddd d 'de' MMMM" : "dddd d 'de' MMMM 'de' yyyy";
        var text = date.ToString(pattern, Culture);
        return char.ToUpper(text[0], Culture) + text[1..];
    }
}

static class ClipScanner
{
    static readonly Regex Stamp = new(@"^Cliperino_(\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2})", RegexOptions.Compiled);
    static readonly Regex Compressed = new(@"_(\d+)MB(_\d+)?$", RegexOptions.Compiled);
    static readonly Regex Edited = new(@"_(editado|edited)(_\d+)?$", RegexOptions.Compiled);
    static readonly EnumerationOptions Options = new() { IgnoreInaccessible = true };

    public static List<ClipItem> Scan(string folder)
    {
        var root = new DirectoryInfo(folder);
        if (!root.Exists) return [];
        var files = root.EnumerateFiles("*.mp4", Options).Select(f => (File: f, Game: Text.NoGame))
            .Concat(root.EnumerateDirectories("*", Options).SelectMany(d => d.EnumerateFiles("*.mp4", Options).Select(f => (File: f, Game: d.Name))));
        return files
            .Where(f => !f.File.Name.EndsWith(".editando.mp4", StringComparison.OrdinalIgnoreCase))
            .Select(f => Read(f.File, f.Game))
            .OrderByDescending(c => c.Date)
            .ThenByDescending(c => c.Modified)
            .ToList();
    }

    public static ClipItem? Single(string path)
    {
        var file = new FileInfo(path);
        if (!file.Exists) return null;
        var root = Directory.GetParent(file.DirectoryName ?? "")?.FullName;
        var folder = file.Directory?.Name ?? Text.NoGame;
        return Read(file, file.Name.StartsWith("Cliperino_", StringComparison.OrdinalIgnoreCase) && root != null ? folder : Text.NoGame);
    }

    static ClipItem Read(FileInfo file, string game)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(file.Name);
        var stamp = Stamp.Match(name);
        var date = stamp.Success && DateTime.TryParseExact(stamp.Groups[1].Value, "yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : file.LastWriteTime;
        var size = Compressed.Match(name);
        return new ClipItem
        {
            Path = file.FullName,
            Game = game,
            Date = date,
            Size = file.Length,
            Modified = file.LastWriteTimeUtc,
            Kind = size.Success ? $"{size.Groups[1].Value} MB" : Edited.IsMatch(name) ? Text.Edited : "",
        };
    }
}

sealed class ThumbnailCache
{
    static readonly string Folder = System.IO.Path.Combine(AppPaths.Data, "thumbs");
    static readonly Regex DurationLine = new(@"Duration: (\d+):(\d{2}):(\d{2}(?:\.\d+)?)", RegexOptions.Compiled);
    static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);
    const int Width = 480;

    readonly SemaphoreSlim gate = new(2);
    readonly HashSet<string> busy = [];

    public async Task FillAsync(ClipItem item, string? ffmpeg, Dispatcher dispatcher)
    {
        var key = Key(item);
        lock (busy)
            if (!busy.Add(key)) return;
        try
        {
            var image = System.IO.Path.Combine(Folder, key + ".jpg");
            var meta = System.IO.Path.Combine(Folder, key + ".txt");
            if (!File.Exists(meta))
            {
                if (ffmpeg == null) return;
                await gate.WaitAsync();
                try { await GenerateAsync(ffmpeg, item.Path, image, meta); }
                finally { gate.Release(); }
            }
            var thumbnail = await Task.Run(() => Load(image));
            var seconds = ReadSeconds(meta);
            await dispatcher.InvokeAsync(() =>
            {
                if (thumbnail != null) item.Thumbnail = thumbnail;
                if (seconds > 0) item.Duration = TimeSpan.FromSeconds(seconds);
            });
        }
        catch (Exception ex)
        {
            Log.Write($"No se pudo armar la miniatura de {item.Path}: {ex.Message}");
        }
        finally
        {
            lock (busy) busy.Remove(key);
        }
    }

    public static void Prune(IEnumerable<ClipItem> clips)
    {
        try
        {
            if (!Directory.Exists(Folder)) return;
            var keep = clips.Select(Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var file in Directory.EnumerateFiles(Folder))
                if (!keep.Contains(System.IO.Path.GetFileNameWithoutExtension(file))) File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write($"No se pudieron limpiar las miniaturas viejas: {ex.Message}");
        }
    }

    static async Task GenerateAsync(string ffmpeg, string clip, string image, string meta)
    {
        Directory.CreateDirectory(Folder);
        double seconds = 0;
        foreach (var seek in new[] { "1.5", "0" })
        {
            var (_, output) = await FfmpegProcess.RunAsync(ffmpeg,
                $"-hide_banner -nostdin -y -ss {seek} -i \"{clip}\" -frames:v 1 -vf \"scale={Width}:-2\" -q:v 4 \"{image}\"", Timeout);
            var match = DurationLine.Match(output);
            if (match.Success)
                seconds = int.Parse(match.Groups[1].Value) * 3600 + int.Parse(match.Groups[2].Value) * 60 + double.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
            if (File.Exists(image)) break;
        }
        File.WriteAllText(meta, seconds.ToString(CultureInfo.InvariantCulture));
    }

    static ImageSource? Load(string path)
    {
        if (!File.Exists(path)) return null;
        using var stream = File.OpenRead(path);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.DecodePixelWidth = Width;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    static double ReadSeconds(string meta) =>
        File.Exists(meta) && double.TryParse(File.ReadAllText(meta), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0;

    static string Key(ClipItem item)
    {
        var bytes = SHA1.HashData(Encoding.UTF8.GetBytes($"{item.Path.ToLowerInvariant()}|{item.Size}|{item.Modified.Ticks}"));
        return Convert.ToHexString(bytes)[..20].ToLowerInvariant();
    }
}
