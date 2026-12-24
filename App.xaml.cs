using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Strings = BlackScreens.Properties.Resources;
using Microsoft.Win32;

namespace BlackScreensWPF;

/// <summary>Starts the application and links screens, shortcuts, black windows and parameters.</summary>
public partial class App : Application
{
    private readonly DispatcherTimer saveTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly DispatcherTimer displayTimer = new();
    private Mutex? singleInstance;
    private string preferencesFile = "";
    private UserPreferences preferences = null!;
    private OverlayManager overlays = null!;
    private HotkeyService hotkeys = null!;
    private readonly MouseGuard mouseGuard = new();
    private MainViewModel viewModel = null!;
    private MainWindow parameters = null!;
    private int displayChecksLeft;
    private bool started;

    private void App_Startup(object sender, StartupEventArgs e)
    {
        if (IsAlreadyRunning())
        {
            MessageBox.Show(Strings.alreadyRunning, "BlackScreens", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        // --data-dir: use other preferences, for tests
        int option = Array.IndexOf(e.Args, "--data-dir");
        string folder = option >= 0 && option + 1 < e.Args.Length
            ? Path.GetFullPath(e.Args[option + 1])
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlackScreens");
        Directory.CreateDirectory(folder);

        Log.Start(Path.Combine(folder, "BlackScreens.log"));
        Log.Write($"Start {Diagnostics.Version}");
        DispatcherUnhandledException += (_, error) =>
        {
            // A black screen that cannot be removed is worse than a feature that fails
            Log.Write("Unexpected error", error.Exception);
            error.Handled = started;
        };

        preferencesFile = Path.Combine(folder, "BlackScreensPrefs.xml");
        preferences = UserPreferences.Load(preferencesFile);
        saveTimer.Tick += (_, _) => SaveNow();

        overlays = new OverlayManager((monitor, window) =>
            window.ApplyPreferences(preferences, KnownOf(monitor).Appearance, ShortcutOf(monitor.Number)));
        hotkeys = new HotkeyService();
        viewModel = new MainViewModel(preferences, preferencesFile);
        ApplyTheme();
        parameters = new MainWindow(this, viewModel);

        hotkeys.Pressed += digit =>
        {
            if (digit == 0)
                overlays.ToggleAll();
            else if (digit == HotkeyService.KeepOnlyKey)
            {
                if (MonitorInfo.UnderMouse(overlays.Monitors) is { } monitor)
                    overlays.ToggleKeepOnly(monitor.Id);
            }
            else
                overlays.Toggle(digit);
        };
        overlays.Changed += OnOverlaysChanged;
        overlays.Raised += parameters.StayAboveBlackWindows;
        overlays.Blackened += parameters.OnScreenBlackened;
        overlays.Clicked += parameters.ToggleVisibility;
        viewModel.OptionChanged += () =>
        {
            overlays.ApplyPreferences();
            UpdateMouseGuard();
            SaveSoon();
        };
        viewModel.HotkeyModeChanged += RegisterHotkeys;
        viewModel.ThemeChanged += ApplyTheme;

        RefreshMonitors();

        displayTimer.Tick += DisplayTimer_Tick;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.UserPreferenceChanged += OnWindowsPreferenceChanged;

        // Started by Windows: always hidden, even if the option "hide on start" is off
        if (!StartupService.IsStartedByWindows(e.Args) && (preferences.FirstAppLaunch || !preferences.ReduceAppOnLaunch))
            parameters.ShowParameters();
        preferences.FirstAppLaunch = false;
        SaveSoon();
        started = true;
    }

    private bool IsAlreadyRunning()
    {
        singleInstance = new Mutex(true, @"Local\BlackScreens_SingleInstance", out bool isFirst);
        if (!isFirst)
            return true;
        // Versions before 1.15 have no mutex, and would take the same shortcuts
        using var current = Process.GetCurrentProcess();
        var others = Process.GetProcessesByName(current.ProcessName);
        bool found = others.Any(p => p.Id != current.Id && p.SessionId == current.SessionId);
        foreach (var process in others)
            process.Dispose();
        return found;
    }

    // ---- Monitors ----

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(CheckMonitorsSoon);

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
            Dispatcher.BeginInvoke(CheckMonitorsSoon);
    }

    /// <summary>Monitors wake up one after the other: check a first time, then again a little later.</summary>
    private void CheckMonitorsSoon()
    {
        displayChecksLeft = 2;
        displayTimer.Stop();
        displayTimer.Interval = TimeSpan.FromMilliseconds(500);
        displayTimer.Start();
    }

    private void DisplayTimer_Tick(object? sender, EventArgs e)
    {
        displayTimer.Interval = TimeSpan.FromSeconds(3);
        if (--displayChecksLeft <= 0)
            displayTimer.Stop();
        RefreshMonitors();
    }

    private void RefreshMonitors()
    {
        var connected = MonitorInfo.GetConnected();
        if (connected.Count == 0)
            return; // all monitors asleep: wait for the next change

        var numbers = MonitorNumbering.Assign(connected.Select(m => m.Id).ToList(), preferences.Monitors);
        var monitors = new List<MonitorInfo>();
        foreach (var monitor in connected)
        {
            int number = numbers[monitor.Id];
            var known = KnownOf(monitor);
            if (monitor.Name.Length > 0)
                known.Name = monitor.Name;
            if (known.Image.Length == 0)
                known.Image = preferences.TakeLegacyImage(number);
            monitors.Add(monitor with
            {
                Number = number,
                Name = known.Name.Length > 0 ? known.Name : string.Format(Strings.unnamedScreen, number)
            });
        }
        monitors = monitors.OrderBy(m => m.Number).ToList();
        if (monitors.SequenceEqual(overlays.Monitors))
            return;

        Log.Write("Screens: " + string.Join(" | ", monitors.Select(m => $"{m.Number}={m.Name} {m.DeviceName} {m.Bounds} {m.ScalePercent}%")));
        overlays.UpdateMonitors(monitors);
        RegisterHotkeys();
        SaveSoon();
    }

    private KnownMonitor KnownOf(MonitorInfo monitor) => preferences.Monitors.First(k => k.Id == monitor.Id);

    // ---- Shortcuts ----

    private void RegisterHotkeys()
    {
        // Only the connected screens: the other digits stay available for other applications
        hotkeys.Register(preferences.Hotkeys, overlays.Monitors.Select(m => m.Number).Append(0)
            .Concat(overlays.Monitors.Count > 1 ? [HotkeyService.KeepOnlyKey] : []));
        overlays.ApplyPreferences();
        UpdateScreenList();
        UpdateMouseGuard();
    }

    /// <summary>Never without a shortcut: the notification area may be on a screen that the mouse cannot reach.</summary>
    private void UpdateMouseGuard() => mouseGuard.Update(preferences.BlockMouse && hotkeys.AnyRegistered,
        overlays.Monitors.Where(m => !overlays.IsBlack(m)).Select(m => m.Bounds).ToList(),
        overlays.Monitors.Where(overlays.IsBlack).Select(m => m.Bounds).ToList());

    public string ActiveShortcut(int number) => ShortcutOf(number);

    private string ShortcutOf(int number) =>
        hotkeys.Conflicts.Contains(number) ? "" : HotkeyService.Describe(preferences.Hotkeys, number);

    // ---- Parameters window ----

    private void OnOverlaysChanged()
    {
        UpdateScreenList();
        UpdateMouseGuard();
        parameters.OnBlackWindowsChanged(overlays.AnyBlack);
    }

    private void UpdateScreenList()
    {
        viewModel.Screens.Clear();
        var map = ScreenMap.Layout(overlays.Monitors.Select(m => m.Bounds).ToList(), 600, 90);
        viewModel.SetMapSize(map);
        foreach (var (monitor, tile) in overlays.Monitors.Zip(map))
        {
            viewModel.Screens.Add(new ScreenViewModel
            {
                Monitor = monitor,
                Shortcut = HotkeyService.Describe(preferences.Hotkeys, monitor.Number),
                HasConflict = hotkeys.Conflicts.Contains(monitor.Number),
                IsBlack = overlays.IsBlack(monitor),
                MapTile = tile,
                IsKept = overlays.KeptId == monitor.Id,
                CanBeKept = overlays.Monitors.Count > 1,
                Appearance = KnownOf(monitor).Appearance,
                Preview = PreviewOf(KnownOf(monitor).Appearance)
            });
        }
        viewModel.AllScreensShortcut = HelpOf(0, Strings.allScreens);
        viewModel.KeepOnlyShortcut = overlays.Monitors.Count > 1 ? HelpOf(HotkeyService.KeepOnlyKey, Strings.keepOnlyShortcut) : "";
    }

    private string HelpOf(int key, string help)
    {
        string shortcut = HotkeyService.Describe(preferences.Hotkeys, key);
        if (shortcut.Length == 0)
            return "";
        return string.Format(hotkeys.Conflicts.Contains(key) ? Strings.shortcutUnavailable : help, shortcut);
    }

    /// <summary>Kept: the list is rebuilt each time a screen is switched, and images may be large.</summary>
    private readonly Dictionary<ScreenAppearance, Brush> previews = [];

    private Brush PreviewOf(ScreenAppearance appearance)
    {
        if (!previews.TryGetValue(appearance, out var preview))
            previews[appearance] = preview = appearance.ToBrush(96);
        return preview;
    }

    private void ApplyTheme() => Theme.Apply(Resources, Theme.IsLight(preferences.Theme));

    private void OnWindowsPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General && preferences.Theme == AppTheme.Windows)
            Dispatcher.BeginInvoke(ApplyTheme);
    }

    public void ToggleScreen(MonitorInfo monitor) => overlays.Toggle(monitor.Number);

    public bool AllScreensBlack => overlays.AllBlack;

    public void ToggleAllScreens() => overlays.ToggleAll();

    public void KeepOnlyScreen(MonitorInfo monitor) => overlays.KeepOnly(monitor.Id);

    public void SetAppearance(MonitorInfo monitor, ScreenAppearance appearance)
    {
        previews.Clear(); // the image file may have changed
        KnownOf(monitor).Appearance = appearance;
        overlays.ApplyPreferences();
        UpdateScreenList();
        SaveSoon();
    }

    public string BuildDiagnostic() => Diagnostics.Build(preferences, overlays, hotkeys);

    // ---- Preferences ----

    /// <summary>Grouped: moving the opacity slider does not write the file at each step.</summary>
    private void SaveSoon()
    {
        saveTimer.Stop();
        saveTimer.Start();
    }

    private void SaveNow()
    {
        saveTimer.Stop();
        preferences.Save(preferencesFile);
    }

    private void App_Exit(object sender, ExitEventArgs e)
    {
        if (!started)
            return;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.UserPreferenceChanged -= OnWindowsPreferenceChanged;
        displayTimer.Stop();
        mouseGuard.Update(false, [], []);
        hotkeys.Dispose();
        overlays.CloseAll();
        SaveNow();
        Log.Write("Exit");
    }
}
