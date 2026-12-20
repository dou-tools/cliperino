using Cliperino.Capture;
using Cliperino.Core;

namespace Cliperino.UI;

public sealed record CaptureChoice(CaptureMode Mode, MonitorInfo? Monitor, IReadOnlyList<string> Games, IReadOnlyDictionary<string, string> Aliases);

public sealed record PreviewSource(Func<LivePreview>? Create, string Key, string Caption);
