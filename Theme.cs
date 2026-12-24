using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace BlackScreensWPF;

public enum AppTheme { Dark, Light, Windows }

/// <summary>Colors of the parameters window.</summary>
public static class Theme
{
    public static bool IsLight(AppTheme mode) => mode switch
    {
        AppTheme.Light => true,
        AppTheme.Windows => IsWindowsLight(),
        _ => false
    };

    private static bool IsWindowsLight() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is not 0;

    /// <summary>Replace the brushes: everything that uses them as DynamicResource follows.</summary>
    public static void Apply(ResourceDictionary resources, bool light)
    {
        void Set(string key, string dark, string clear) => resources[key] = Frozen(new SolidColorBrush(Parse(light ? clear : dark)));
        void SetGradient(string key, string dark, string clear) =>
            resources[key] = Frozen(new LinearGradientBrush(Parse((light ? clear : dark).Split(' ')[0]), Parse((light ? clear : dark).Split(' ')[1]), 90));

        Set("WindowBackgroundBrush", "#000000", "#F7F7F7");
        Set("TitleBackgroundBrush", "#262626", "#E4E4E4");
        Set("TextBrush", "#FFFFFF", "#1A1A1A");
        Set("WindowTextBrush", "#FFFFFF", "#1A1A1A");
        Set("SecondaryTextBrush", "#BBBBBB", "#555555");
        Set("HeadingBrush", "#90EE90", "#1B6E1B");
        Set("ErrorBrush", "#FF8888", "#B00020");
        Set("BaseBorderBrush", "#606060", "#A0A0A0");
        Set("LighterBaseBrush", "#222222", "#FFFFFF");
        Set("VeryLighterBaseBrush", "#555555", "#8A8A8A");
        Set("ScreenOnBrush", "#3A6EA5", "#A9CBEC");
        SetGradient("ButtonBackgroundBrush", "#606060 #111111", "#FFFFFF #DADADA");
        SetGradient("ButtonBackgroundPressedBrush", "#111111 #606060", "#DADADA #FFFFFF");
    }

    private static Color Parse(string color) => (Color)ColorConverter.ConvertFromString(color);

    private static Brush Frozen(Brush brush)
    {
        brush.Freeze();
        return brush;
    }
}
