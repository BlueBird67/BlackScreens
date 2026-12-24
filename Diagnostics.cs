using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackScreensWPF;

/// <summary>Text that a tester can paste in a message. No window title, file name or user name.</summary>
public static class Diagnostics
{
    public static string Version { get; } =
        typeof(Diagnostics).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";

    /// <summary>Never the image name: it may be private.</summary>
    private static string DescribeAppearance(KnownMonitor? monitor) => monitor?.Appearance switch
    {
        { Image.Length: > 0 } => "image",
        { Color.Length: > 0 } a => a.Color,
        _ => "black"
    };

    public static string Build(UserPreferences preferences, OverlayManager overlays, HotkeyService hotkeys)
    {
        var text = new StringBuilder();
        text.AppendLine($"BlackScreens {Version}");
        text.AppendLine($"{RuntimeInformation.OSDescription} {RuntimeInformation.OSArchitecture}, {RuntimeInformation.FrameworkDescription}");
        text.AppendLine($"Options: opacity={preferences.Opacity} texts={preferences.ShowTextsOnBlackScreens} clickThrough={preferences.ClickThrough} blockMouse={preferences.BlockMouse} hiddenStart={preferences.ReduceAppOnLaunch} theme={preferences.Theme}");
        text.AppendLine($"Packaged: {StartupService.IsPackaged}");
        text.AppendLine($"Shortcuts: {hotkeys.Mode}, refused: {(hotkeys.Conflicts.Count == 0 ? "none" : string.Join(", ", hotkeys.Conflicts.Order()))}");
        text.AppendLine();

        text.AppendLine("Screens (Windows order):");
        foreach (var current in MonitorInfo.GetConnected())
        {
            var known = overlays.Monitors.FirstOrDefault(m => m.Id == current.Id);
            text.AppendLine($"- number {known?.Number.ToString() ?? "NOT DETECTED"}, \"{current.Name}\", {current.DeviceName}, {current.Bounds}, {current.ScalePercent} %{(current.IsPrimary ? ", main" : "")}");
            text.AppendLine($"  id {current.Id}");
            if (known != null)
                text.AppendLine($"  state: {overlays.Describe(known)}, {(known.Id == overlays.KeptId ? "only one kept, " : "")}appearance: {DescribeAppearance(preferences.Monitors.FirstOrDefault(k => k.Id == known.Id))}");
        }
        text.AppendLine();
        text.AppendLine("Last events:");
        foreach (string line in Log.Recent())
            text.AppendLine(line);
        return text.ToString();
    }
}
