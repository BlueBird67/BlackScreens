using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using BlackScreens.Properties;

namespace BlackScreensWPF;

/// <summary>One screen in the parameters window.</summary>
public sealed class ScreenViewModel
{
    public required MonitorInfo Monitor { get; init; }
    public required string Shortcut { get; init; }
    public required bool HasConflict { get; init; }
    public required bool IsBlack { get; init; }
    public required string Image { get; init; }

    public string Name => $"{Monitor.Number}. {Monitor.Name}";
    public string ShortcutText => HasConflict ? string.Format(Resources.shortcutUnavailable, Shortcut) : Shortcut;
    public string SwitchLabel => IsBlack ? Resources.switchOn : Resources.switchOff;
    public string ImageLabel => Image.Length == 0 ? Resources.setImage : Resources.stopUsingImage;
    public string Details => $"{Monitor.Bounds}{Environment.NewLine}{Monitor.ScalePercent} %{Environment.NewLine}{Monitor.DeviceName}";
}

public sealed record HotkeyChoice(HotkeyMode Mode, string Label);

/// <summary>Options and screens displayed by the parameters window.</summary>
public sealed class MainViewModel(UserPreferences preferences, string preferencesFile) : INotifyPropertyChanged
{
    private string allScreensShortcut = "";
    private StartupState startup;

    public event PropertyChangedEventHandler? PropertyChanged;
    /// <summary>An option was changed by the user.</summary>
    public event Action? OptionChanged;
    public event Action? HotkeyModeChanged;

    public ObservableCollection<ScreenViewModel> Screens { get; } = [];

    public string OptionFileLocation => preferencesFile;

    public IReadOnlyList<HotkeyChoice> HotkeyChoices { get; } =
    [
        new(HotkeyMode.Alt, "Alt + 0-9"),
        new(HotkeyMode.AltShift, "Alt + Shift + 0-9"),
        new(HotkeyMode.CtrlShift, "Ctrl + Shift + 0-9"),
        new(HotkeyMode.None, Resources.shortcutsDisabled)
    ];

    public string AllScreensShortcut
    {
        get => allScreensShortcut;
        set { allScreensShortcut = value; Notify(); }
    }

    public int Opacity
    {
        get => preferences.Opacity;
        set
        {
            value = Math.Clamp(value, UserPreferences.MinOpacity, 100);
            if (value == preferences.Opacity)
                return;
            preferences.Opacity = value;
            NotifyOption();
        }
    }

    public bool HideTexts
    {
        get => !preferences.ShowTextsOnBlackScreens;
        set { preferences.ShowTextsOnBlackScreens = !value; NotifyOption(); }
    }

    public bool ClickThrough
    {
        get => preferences.ClickThrough;
        set { preferences.ClickThrough = value; NotifyOption(); }
    }

    public bool ReduceAppOnLaunch
    {
        get => preferences.ReduceAppOnLaunch;
        set { preferences.ReduceAppOnLaunch = value; NotifyOption(); }
    }

    /// <summary>Kept by Windows, not in the preferences file.</summary>
    public bool StartWithWindows
    {
        get => startup == StartupState.Enabled;
        set => _ = ChangeStartupAsync(value);
    }

    /// <summary>Explains why Windows refuses the option, or empty.</summary>
    public string StartupMessage => startup switch
    {
        StartupState.BlockedByUser => Resources.startupBlockedByUser,
        StartupState.BlockedByPolicy => Resources.startupBlockedByPolicy,
        _ => ""
    };

    public bool HasStartupMessage => StartupMessage.Length > 0;

    /// <summary>The option may have been changed in the Windows settings.</summary>
    public async Task RefreshStartupAsync() => ShowStartup(await StartupService.GetStateAsync());

    private async Task ChangeStartupAsync(bool enable) => ShowStartup(await StartupService.SetAsync(enable));

    private void ShowStartup(StartupState state)
    {
        startup = state;
        Notify(nameof(StartWithWindows));
        Notify(nameof(StartupMessage));
        Notify(nameof(HasStartupMessage));
    }

    public HotkeyMode Hotkeys
    {
        get => preferences.Hotkeys;
        set
        {
            if (value == preferences.Hotkeys)
                return;
            preferences.Hotkeys = value;
            HotkeyModeChanged?.Invoke();
            NotifyOption();
        }
    }

    private void NotifyOption([CallerMemberName] string? name = null)
    {
        Notify(name);
        OptionChanged?.Invoke();
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
