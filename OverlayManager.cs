using System.Diagnostics;
using System.Windows.Threading;
using static BlackScreensWPF.NativeMethods;

namespace BlackScreensWPF;

/// <summary>Shows, places and keeps on top the black windows.</summary>
public sealed class OverlayManager
{
    private sealed class Overlay(BlackWindow window)
    {
        public BlackWindow Window { get; } = window;
        public RaiseLimiter Limiter { get; } = new(10, TimeSpan.FromSeconds(10));
        /// <summary>Windows that stay above even after a raise (Start menu, some system windows).</summary>
        public HashSet<IntPtr> Unbeatable { get; } = [];
    }

    private readonly Action<MonitorInfo, BlackWindow> applyPreferences;
    private readonly DispatcherTimer watchTimer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly Dictionary<string, Overlay> overlays = [];
    /// <summary>Screens the user wants black. Kept while a monitor is unplugged or asleep.</summary>
    private readonly HashSet<string> wanted = [];
    private HashSet<string> wantedBeforeKept = [];
    private readonly HashSet<string> loggedIntruders = [];

    public IReadOnlyList<MonitorInfo> Monitors { get; private set; } = [];

    /// <summary>A screen was switched, or a monitor was plugged or unplugged.</summary>
    public event Action? Changed;
    /// <summary>A black window went back on top: the parameters window must follow.</summary>
    public event Action? Raised;
    public event Action<MonitorInfo>? Blackened;
    public event Action? Clicked;

    /// <param name="applyPreferences">Applies opacity, image and texts to a window.</param>
    public OverlayManager(Action<MonitorInfo, BlackWindow> applyPreferences)
    {
        this.applyPreferences = applyPreferences;
        watchTimer.Tick += (_, _) => Watch();
    }

    public bool IsBlack(MonitorInfo monitor) => overlays.ContainsKey(monitor.Id);

    public bool AnyBlack => overlays.Count > 0;

    public bool AllBlack => Monitors.Count > 0 && Monitors.All(IsBlack);

    public void Toggle(int number)
    {
        var monitor = Monitors.FirstOrDefault(m => m.Number == number);
        if (monitor == null)
            return;
        if (!wanted.Remove(monitor.Id))
            wanted.Add(monitor.Id);
        ForgetKept();
        Synchronize();
    }

    /// <summary>All screens black, or all screens back if they were all black.</summary>
    public void ToggleAll()
    {
        bool allBlack = Monitors.Count > 0 && Monitors.All(m => wanted.Contains(m.Id));
        if (allBlack)
            wanted.Clear();
        else
            wanted.UnionWith(Monitors.Select(m => m.Id));
        ForgetKept();
        Synchronize();
    }

    /// <summary>The only screen kept on, or null.</summary>
    public string? KeptId { get; private set; }

    /// <summary>Switch off all the other screens. The same screen a second time: back to the previous state.</summary>
    public void KeepOnly(string id)
    {
        if (id == KeptId)
        {
            RestoreBeforeKept();
            return;
        }
        if (Monitors.All(m => m.Id != id) || Monitors.Count < 2)
            return;
        // From one kept screen to another: the state before the first one stays the one to restore
        if (KeptId == null)
            wantedBeforeKept = [.. wanted];
        KeptId = id;
        wanted.UnionWith(Monitors.Select(m => m.Id));
        wanted.Remove(id);
        Synchronize();
    }

    /// <summary>For the shortcut: keep this screen, or go back wherever the mouse is.</summary>
    public void ToggleKeepOnly(string id)
    {
        if (KeptId == null)
            KeepOnly(id);
        else
            RestoreBeforeKept();
    }

    private void RestoreBeforeKept()
    {
        wanted.Clear();
        wanted.UnionWith(wantedBeforeKept);
        ForgetKept();
        Synchronize();
    }

    /// <summary>The user switched a screen: the previous state has no meaning anymore.</summary>
    private void ForgetKept()
    {
        KeptId = null;
        wantedBeforeKept = [];
    }

    public void UpdateMonitors(IReadOnlyList<MonitorInfo> monitors)
    {
        Monitors = monitors;
        Synchronize();
    }

    public void ApplyPreferences()
    {
        foreach (var overlay in overlays.Values)
            applyPreferences(overlay.Window.Monitor, overlay.Window);
    }

    /// <summary>Make the windows match the wanted screens and the connected monitors.</summary>
    private void Synchronize()
    {
        foreach (var (id, overlay) in overlays.ToList())
        {
            if (!wanted.Contains(id) || Monitors.All(m => m.Id != id))
            {
                overlays.Remove(id);
                overlay.Window.Close();
            }
        }

        foreach (var monitor in Monitors.Where(m => wanted.Contains(m.Id)))
        {
            bool isNew = !overlays.TryGetValue(monitor.Id, out var overlay);
            if (isNew)
            {
                overlay = new Overlay(new BlackWindow(monitor));
                overlay.Window.Clicked += () => Clicked?.Invoke();
                overlays[monitor.Id] = overlay;
            }
            if (isNew || overlay!.Window.Monitor != monitor)
            {
                applyPreferences(monitor, overlay!.Window);
                overlay.Window.ShowOn(monitor);
                if (isNew)
                    Blackened?.Invoke(monitor);
            }
        }

        watchTimer.IsEnabled = overlays.Count > 0;
        Changed?.Invoke();
    }

    /// <summary>
    /// Being "topmost" once is not enough: another topmost application (video player, overlay...) can come above later.
    /// </summary>
    private void Watch()
    {
        foreach (var overlay in overlays.Values)
        {
            var window = overlay.Window;
            if (window.ActualBounds != window.Monitor.Bounds)
            {
                if (overlay.Limiter.TryRaise(DateTime.UtcNow))
                {
                    Log.Write($"Screen {window.Monitor.Number}: window moved to {window.ActualBounds}, placed again");
                    window.Place();
                }
                continue;
            }

            var intruder = FindWindowAbove(overlay);
            if (intruder == IntPtr.Zero || !overlay.Limiter.TryRaise(DateTime.UtcNow))
                continue;

            window.Place();
            bool stillAbove = FindWindowAbove(overlay) == intruder;
            if (stillAbove)
                overlay.Unbeatable.Add(intruder);
            LogIntruder(intruder, window.Monitor.Number, stillAbove);
            Raised?.Invoke();
        }
    }

    private static IntPtr FindWindowAbove(Overlay overlay)
    {
        var window = overlay.Window.Handle;
        // The order may change while reading it: the limit avoids an endless loop
        for (int i = 0; i < 2000; i++)
        {
            window = GetWindow(window, GW_HWNDPREV);
            if (window == IntPtr.Zero)
                break;
            if (!IsWindowVisible(window) || overlay.Unbeatable.Contains(window))
                continue;
            GetWindowThreadProcessId(window, out uint processId);
            if (processId == Environment.ProcessId)
                continue;
            // "Cloaked": said visible by Windows, but not displayed (other virtual desktop, suspended application)
            if (DwmGetWindowAttribute(window, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                continue;
            if (!GetWindowRect(window, out var rect))
                continue;
            var bounds = PixelRect.From(rect);
            if (bounds.Width > 0 && bounds.Height > 0 && bounds.Intersects(overlay.Window.Monitor.Bounds))
                return window;
        }
        return IntPtr.Zero;
    }

    /// <summary>Process and window class only: a window title may be private.</summary>
    private void LogIntruder(IntPtr window, int screen, bool stillAbove)
    {
        var buffer = new char[256];
        string className = new(buffer, 0, GetClassName(window, buffer, buffer.Length));
        GetWindowThreadProcessId(window, out uint processId);
        string process;
        try
        {
            using var p = Process.GetProcessById((int)processId);
            process = p.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { process = "?"; }

        string text = $"window above: {process} ({className}), {(stillAbove ? "STILL ABOVE" : "covered again")}";
        if (loggedIntruders.Add(text))
            Log.Write($"Screen {screen}: {text}");
    }

    public string Describe(MonitorInfo monitor) =>
        overlays.TryGetValue(monitor.Id, out var overlay) ? $"black, window {overlay.Window.ActualBounds}" : "normal";

    public void CloseAll()
    {
        watchTimer.Stop();
        foreach (var overlay in overlays.Values)
            overlay.Window.Close();
        overlays.Clear();
    }
}
