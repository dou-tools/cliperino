using System.Collections.Specialized;
using System.Diagnostics;
using System.Windows;
using Cliperino.Capture;
using Cliperino.Core;
using Clipboard = System.Windows.Clipboard;

namespace Cliperino.UI.Shell;

static class ClipActions
{
    public static void ShowInFolder(string path) => Process.Start("explorer.exe", $"/select,\"{path}\"");

    public static void Copy(string path)
    {
        try
        {
            Clipboard.SetFileDropList(new StringCollection { path });
        }
        catch (Exception ex)
        {
            Log.Write($"No se pudo copiar el clip al portapapeles: {ex.Message}");
        }
    }

    public static bool Delete(Window? owner, ClipItem clip)
    {
        if (!ShellDialog.Ask(owner, Text.DeleteTitle, Text.ConfirmDelete(clip.Name), Text.Delete)) return false;
        if (ClipStorage.SendToRecycleBin(clip.Path)) return true;
        Log.Write($"No se pudo mandar a la papelera {clip.Path}.");
        return false;
    }
}
