using System.Windows.Threading;
using Cliperino.Core;

namespace Cliperino.UI.Shell;

sealed class DiscordShare(Func<string, Task<string>> compress)
{
    readonly HashSet<string> busy = new(StringComparer.OrdinalIgnoreCase);
    readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;

    public event Action? Changed;
    public event Action<string>? Ready;
    public event Action<string>? Failed;

    public bool IsBusy(string path) => busy.Contains(Path.GetFullPath(path));

    public async void Start(string clip)
    {
        var path = Path.GetFullPath(clip);
        if (!busy.Add(path)) return;
        Changed?.Invoke();
        string? output = null;
        string? error = null;
        try
        {
            output = await compress(path);
        }
        catch (Exception ex)
        {
            Log.Write($"No se pudo preparar {path} para Discord: {ex}");
            error = ex.Message;
        }
        await dispatcher.InvokeAsync(() =>
        {
            busy.Remove(path);
            Changed?.Invoke();
            if (output != null)
            {
                ClipActions.Copy(output);
                Ready?.Invoke(Text.ShareReady(Format.Size(new FileInfo(output).Length)));
            }
            else
            {
                Failed?.Invoke(error ?? "");
            }
        });
    }
}
