using static Cliperino.Core.Lang;

namespace Cliperino.UI.Shell;

static class Text
{
    public static string Clips => T("Clips", "Clips");
    public static string Settings => T("Ajustes", "Settings");
    public static string Search => T("Buscar clips", "Search clips");
    public static string OpenFolder => T("Abrir carpeta", "Open folder");
    public static string All => T("Todos", "All");
    public static string NoGame => T("Sin juego", "No game");
    public static string Today => T("Hoy", "Today");
    public static string Yesterday => T("Ayer", "Yesterday");
    public static string ShowMore => T("Ver más", "Show more");
    public static string Empty => T("Todavía no hay clips", "No clips yet");
    public static string NoMatches => T("No hay clips que coincidan", "No clips match");
    public static string NoMatchesHint => T("Probá con otro juego o con otra búsqueda.", "Try another game or another search.");
    public static string Play => T("Reproducir", "Play");
    public static string Edit => T("Editar", "Edit");
    public static string ShowInFolder => T("Mostrar en carpeta", "Show in folder");
    public static string CopyFile => T("Copiar archivo", "Copy file");
    public static string Delete => T("Eliminar", "Delete");
    public static string Edited => T("Editado", "Edited");
    public static string CantPlay => T("Este clip no se puede reproducir acá.", "This clip can't be played here.");
    public static string CantPlayHint => T("Probá abrirlo con el editor o con tu reproductor de video.", "Try opening it with the editor or your video player.");
    public static string Copied => T("Copiado: pegalo donde quieras con Ctrl+V.", "Copied: paste it anywhere with Ctrl+V.");

    public static string EmptyHint(string hotkey) =>
        T($"Apretá {hotkey} mientras jugás y tus clips van a aparecer acá.", $"Press {hotkey} while you play and your clips will show up here.");

    public static string Summary(int count, string size) => count == 1 ? $"1 clip · {size}" : $"{count} clips · {size}";

    public static string ConfirmDelete(string name) =>
        T($"¿Mandar \"{name}\" a la papelera?", $"Send \"{name}\" to the Recycle Bin?");
}
