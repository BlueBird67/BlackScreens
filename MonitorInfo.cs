using System.Runtime.InteropServices;
using static BlackScreensWPF.NativeMethods;

namespace BlackScreensWPF;

/// <summary>Position and size in physical pixels.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public bool Intersects(PixelRect other) =>
        X < other.X + other.Width && other.X < X + Width && Y < other.Y + other.Height && other.Y < Y + Height;

    public bool Contains(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;

    internal static PixelRect From(RECT r) => new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);

    public override string ToString() => $"X={X} Y={Y} {Width}x{Height}";
}

/// <summary>One connected monitor.</summary>
/// <param name="Id">Stable identifier: survives sleep, reboot and reordering by Windows.</param>
/// <param name="DeviceName">Windows name such as \\.\DISPLAY1: may change at any time.</param>
public sealed record MonitorInfo(string Id, string DeviceName, string Name, PixelRect Bounds, int ScalePercent, bool IsPrimary)
{
    /// <summary>Number used by the shortcuts (Alt+1...).</summary>
    public int Number { get; init; }

    /// <summary>Read the monitors currently connected, in Windows order.</summary>
    public static List<MonitorInfo> GetConnected()
    {
        var names = ReadNames();
        var result = new List<MonitorInfo>();
        var usedIds = new HashSet<string>();

        bool Add(IntPtr handle, IntPtr hdc, ref RECT rect, IntPtr data)
        {
            var info = new MONITORINFOEX { Size = Marshal.SizeOf<MONITORINFOEX>() };
            if (!GetMonitorInfo(handle, ref info))
                return true;

            names.TryGetValue(info.DeviceName, out var found);
            string id = string.IsNullOrEmpty(found.Id) ? info.DeviceName : found.Id;
            if (!usedIds.Add(id))
            {
                id += "|" + info.DeviceName;
                usedIds.Add(id);
            }
            int scale = GetDpiForMonitor(handle, 0, out uint dpi, out _) == 0 ? (int)Math.Round(dpi * 100 / 96.0) : 100;
            result.Add(new MonitorInfo(id, info.DeviceName, found.Name ?? "", PixelRect.From(info.Monitor), scale,
                (info.Flags & MONITORINFOF_PRIMARY) != 0));
            return true;
        }

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, Add, IntPtr.Zero);
        return result;
    }

    /// <summary>The monitor of this list where the mouse is, or the main one.</summary>
    public static MonitorInfo? UnderMouse(IReadOnlyList<MonitorInfo> monitors) =>
        (GetCursorPos(out var p) ? monitors.FirstOrDefault(m => m.Bounds.Contains(p.X, p.Y)) : null)
        ?? monitors.FirstOrDefault(m => m.IsPrimary)
        ?? monitors.FirstOrDefault();

    /// <summary>Windows name of the monitor showing this window.</summary>
    public static string DeviceNameOf(IntPtr hwnd)
    {
        var info = new MONITORINFOEX { Size = Marshal.SizeOf<MONITORINFOEX>() };
        return GetMonitorInfo(MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST), ref info) ? info.DeviceName : "";
    }

    /// <summary>\\.\DISPLAYx -> stable identifier and commercial name ("DELL U2720Q").</summary>
    private static Dictionary<string, (string Id, string Name)> ReadNames()
    {
        var result = new Dictionary<string, (string, string)>();
        // The configuration may change between the two calls: retry in that case
        for (int attempt = 0; attempt < 3; attempt++)
        {
            int error = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out uint pathCount, out uint modeCount);
            if (error != ERROR_SUCCESS)
            {
                Log.Write($"GetDisplayConfigBufferSizes error {error}");
                return result;
            }
            var paths = new PATH_INFO[pathCount];
            error = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathCount, paths, ref modeCount, new MODE_INFO[modeCount], IntPtr.Zero);
            if (error == ERROR_INSUFFICIENT_BUFFER)
                continue;
            if (error != ERROR_SUCCESS)
            {
                Log.Write($"QueryDisplayConfig error {error}");
                return result;
            }

            foreach (var path in paths.Take((int)pathCount))
            {
                var source = new SOURCE_DEVICE_NAME
                {
                    Header = new() { Type = GET_SOURCE_NAME, Size = (uint)Marshal.SizeOf<SOURCE_DEVICE_NAME>(), Adapter = path.SourceAdapter, Id = path.SourceId }
                };
                var target = new TARGET_DEVICE_NAME
                {
                    Header = new() { Type = GET_TARGET_NAME, Size = (uint)Marshal.SizeOf<TARGET_DEVICE_NAME>(), Adapter = path.TargetAdapter, Id = path.TargetId }
                };
                // Duplicated screens share one source: the first target is kept
                if (GetSourceName(ref source) == ERROR_SUCCESS && GetTargetName(ref target) == ERROR_SUCCESS)
                    result.TryAdd(source.DeviceName, (target.DevicePath, target.FriendlyName));
            }
            return result;
        }
        return result;
    }
}
