using static Cliperino.Core.Lang;

namespace Cliperino.UI.Shell;

static class Text
{
    public static string Clips => T("Clips", "Clips");
    public static string Settings => T("Ajustes", "Settings");
    public static string Search => T("Buscar clips", "Search clips");
    public static string OpenFolder => T("Abrir carpeta", "Open folder");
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
    public static string ShareDiscord => T("Compartir en Discord", "Share on Discord");
    public static string Preparing => T("Preparando…", "Preparing…");
    public static string SharePreparing => T("Preparando el clip para Discord…", "Getting the clip ready for Discord…");
    public static string ShareReady(string size) => T($"Listo para Discord ({size}). Pegalo en el chat con Ctrl+V.", $"Ready for Discord ({size}). Paste it in the chat with Ctrl+V.");
    public static string ShareFailed => T("No se pudo preparar el clip", "Couldn't get the clip ready");
    public static string DiscordSize => T("Tamaño para Discord", "Discord size");
    public static string DiscordSizeHint => T("Al compartir, el clip se achica hasta este tamaño y queda listo para pegar.", "When sharing, the clip is shrunk to this size and ready to paste.");
    public static string DiscordFree => T("10 MB (gratis)", "10 MB (free)");
    public static string DiscordBasic => "50 MB (Nitro Basic)";
    public static string DiscordNitro => "500 MB (Nitro)";

    public static string SettingsHint => T("Todo queda guardado en tu PC.", "Everything stays on your PC.");
    public static string TabCapture => T("Captura", "Capture");
    public static string TabAudio => "Audio";
    public static string TabClips => "Clips";
    public static string TabAdvanced => T("Avanzado", "Advanced");
    public static string TabExtras => "Extras";
    public static string LivePreview => T("Vista previa en vivo", "Live preview");
    public static string NoPicture => T("Sin imagen por ahora", "No picture yet");
    public static string SaveLast => T("Guardar los últimos", "Save the last");
    public static string SaveLastHint => T("Cuántos segundos hacia atrás guarda cada clip.", "How many seconds back each clip keeps.");
    public static string Seconds => T("seg", "sec");
    public static string CaptureWhat => T("Qué grabar", "What to record");
    public static string CaptureWhatHint => T("En modo Juego graba solo la ventana del juego; en Pantalla, todo el monitor.", "Game mode records just the game window; Screen, the whole monitor.");
    public static string ModeGame => T("Juego: solo la ventana del juego (recomendado)", "Game: just the game window (recommended)");
    public static string ModeScreen => T("Pantalla: todo lo que se ve en el monitor", "Screen: everything on the monitor");
    public static string Monitor => "Monitor";
    public static string MonitorHint => T("El que se graba en modo Pantalla.", "The one recorded in Screen mode.");
    public static string Fps => "FPS";
    public static string FpsHint => T("120 solo si tu monitor llega a 120 Hz.", "120 only if your monitor reaches 120 Hz.");
    public static string Games => T("Juegos", "Games");
    public static string GamesHint => T("Cliperino graba el primero de estos que encuentre abierto. El nombre que elijas se usa para su carpeta.", "Cliperino records the first of these it finds open. The name you choose is used for its folder.");
    public static string GamesOnlyGameMode => T("Solo se usan en modo Juego.", "Only used in Game mode.");
    public static string AddGame => T("Agregar", "Add");
    public static string BrowseExe => T("Buscar ejecutable…", "Browse for executable…");
    public static string Rename => T("Renombrar", "Rename");
    public static string Remove => T("Quitar", "Remove");
    public static string NoGames => T("Todavía no agregaste juegos. Abrí uno y tocá Agregar.", "You haven't added any games yet. Open one and click Add.");
    public static string RenameTitle => T("Renombrar juego", "Rename game");
    public static string RenameHint => T("Dejalo vacío para usar el nombre del ejecutable.", "Leave it empty to use the executable name.");
    public static string ChooseExe => T("Elegí el ejecutable del juego", "Choose the game's executable");
    public static string Executables => T("Ejecutables (*.exe)|*.exe", "Executables (*.exe)|*.exe");
    public static string PcSound => T("Sonido de la PC", "PC sound");
    public static string PcSoundHint => T("Lo que escuchás mientras jugás.", "What you hear while you play.");
    public static string SoundAll => T("Todo lo que suena", "Everything that plays");
    public static string SoundGame => T("Solo el juego (Windows 11)", "Just the game (Windows 11)");
    public static string Mic => T("Micrófono", "Microphone");
    public static string MicHint => T("Tu voz queda también en una pista aparte, para editarla o sacarla después.", "Your voice also goes on its own track, so you can edit or remove it later.");
    public static string MicDefault => T("Predeterminado de Windows", "Windows default");
    public static string Offset => T("Desfase de audio (ms)", "Audio offset (ms)");
    public static string PcVolume => T("Volumen de la PC", "PC volume");
    public static string PcVolumeHint => T("Cuánto se escucha el juego o la PC en el clip.", "How loud the game or the PC sounds in the clip.");
    public static string MicVolume => T("Volumen del micrófono", "Microphone volume");
    public static string MicVolumeHint => T("Subilo si tu voz queda baja frente al juego.", "Raise it if your voice is quiet next to the game.");
    public static string OffsetHint => T("Subilo si el sonido llega antes que la imagen.", "Raise it if the sound comes before the picture.");
    public static string HotkeyTitle => T("Atajo para guardar", "Save shortcut");
    public static string HotkeyHint => T("Hacé clic en el cuadro y apretá las teclas.", "Click the box and press the keys.");
    public static string Notice => T("Aviso", "Notice");
    public static string NoticeHint => T("Al activar, desactivar y guardar un clip.", "When turning on, off and saving a clip.");
    public static string NoticeScreen => T("En pantalla", "On screen");
    public static string NoticeSound => T("Sonido de Windows", "Windows sound");
    public static string Folder => T("Carpeta de clips", "Clips folder");
    public static string ChangeFolder => T("Cambiar", "Change");
    public static string FolderDialog => T("Carpeta donde se guardan los clips", "Folder where clips are saved");
    public static string FolderPerGame => T("Una carpeta por juego", "One folder per game");
    public static string FolderPerGameHint => T("Guarda cada clip en una subcarpeta con el nombre del juego.", "Saves each clip in a subfolder named after the game.");
    public static string Limit => T("Límite de espacio", "Space limit");
    public static string Encoder => T("Codificador", "Encoder");
    public static string EncoderHint => T("Qué parte de la PC comprime el video.", "Which part of the PC compresses the video.");
    public static string EncoderAuto => T("Automático (recomendado)", "Automatic (recommended)");
    public static string EncoderCpu => T("Procesador (x264, exige más a la PC)", "Processor (x264, heavier on the PC)");
    public static string InUse => T("En uso", "In use");
    public static string InUseIdle => T("Se elige al empezar a grabar.", "Chosen when recording starts.");
    public static string InUseRedetect => T("Se vuelve a elegir al guardar.", "It will be chosen again when you save.");
    public static string Redetect => T("Volver a detectar", "Detect again");
    public static string FormatTitle => T("Formato", "Format");
    public static string FormatHint => T("HEVC ocupa menos, pero algunas apps no lo reproducen.", "HEVC takes less space, but some apps can't play it.");
    public static string FormatH264 => T("H.264 (el más compatible)", "H.264 (most compatible)");
    public static string FormatHevc => T("HEVC / H.265 (archivos más livianos)", "HEVC / H.265 (smaller files)");
    public static string Quality => T("Calidad", "Quality");
    public static string QualityLow => T("Baja (clips más livianos)", "Low (smaller clips)");
    public static string QualityBalanced => T("Equilibrada (recomendado)", "Balanced (recommended)");
    public static string QualityHigh => T("Alta (más nítido, más pesado)", "High (sharper, bigger)");
    public static string QualityCustom => T("Personalizada", "Custom");
    public static string Bitrate => "Bitrate (Mbps)";
    public static string BitrateAuto => T("Se calcula según el monitor, los FPS y el formato.", "Worked out from the monitor, FPS and format.");
    public static string BitrateCustom => T("Más alto: mejor imagen y clips más pesados.", "Higher: sharper picture and bigger clips.");
    public static string StartWithWindows => T("Iniciar con Windows", "Start with Windows");
    public static string StartOnLaunch => T("Empezar a grabar al abrir Cliperino", "Start recording when Cliperino opens");
    public static string Updates => T("Avisarme cuando haya una versión nueva", "Let me know when there's a new version");
    public static string Language => T("Idioma", "Language");
    public static string LanguageHint => T("Se aplica al reiniciar Cliperino.", "Applies after restarting Cliperino.");
    public static string Automatic => T("Automático (el de Windows)", "Automatic (same as Windows)");
    public static string ThemeTitle => T("Tema", "Theme");
    public static string ThemeLight => T("Claro", "Light");
    public static string ThemeDark => T("Oscuro", "Dark");
    public static string About => T("Acerca de Cliperino", "About Cliperino");
    public static string GitHub => T("Ver en GitHub", "View on GitHub");
    public static string Report => T("Contar un bug o una idea", "Report a bug or an idea");
    public static string Unsaved => T("Tenés cambios sin guardar.", "You have unsaved changes.");
    public static string Discard => T("Descartar", "Discard");
    public static string Save => T("Guardar", "Save");
    public static string Saved => T("Ajustes guardados.", "Settings saved.");
    public static string Cancel => T("Cancelar", "Cancel");
    public static string Ok => T("Aceptar", "OK");
    public static string Continue => T("Seguir", "Continue");
    public static string BadHotkey => T("Ese atajo no sirve, probá con otra combinación.", "That shortcut doesn't work, try another combination.");
    public static string NoFolder => T("Elegí una carpeta para los clips.", "Choose a folder for your clips.");
    public static string DeleteTitle => T("Eliminar clip", "Delete clip");

    public static string Version(string version) => T($"Versión {version}", $"Version {version}");

    public static string LimitHint(string used) =>
        T($"Al pasarlo, los clips más viejos van a la papelera. Ahora ocupan {used}. Si renombrás un clip, no se borra.",
          $"Above it, the oldest clips go to the Recycle Bin. They take {used} now. Clips you rename are never removed.");

    public static string ConfirmLimit(string used, int gigabytes) =>
        T($"Tus clips ocupan {used}. Cuando guardes el próximo, los más viejos van a ir a la papelera hasta bajar de {gigabytes} GB.",
          $"Your clips take {used}. When you save the next one, the oldest will go to the Recycle Bin until they're under {gigabytes} GB.");

    public static string RenameText(string executable) => T($"Nombre para {executable}:", $"Name for {executable}:");

    public static string EmptyHint(string hotkey) =>
        T($"Apretá {hotkey} mientras jugás y tus clips van a aparecer acá.", $"Press {hotkey} while you play and your clips will show up here.");

    public static string Summary(int count, string size) => count == 1 ? $"1 clip · {size}" : $"{count} clips · {size}";

    public static string ConfirmDelete(string name) =>
        T($"\"{name}\" va a ir a la papelera de Windows.", $"\"{name}\" will go to the Windows Recycle Bin.");
}
