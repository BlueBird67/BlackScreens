using System.IO;
using System.Xml.Serialization;

namespace BlackScreensWPF;

/// <summary>Keys to hold with the screen number. Ctrl+Alt is not offered: it is AltGr on many keyboards (AltGr+0 = @ in French).</summary>
public enum HotkeyMode { Alt, AltShift, CtrlShift, None }

/// <summary>A monitor already seen on this computer.</summary>
public class KnownMonitor
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Number { get; set; }
    public string Image { get; set; } = "";
    /// <summary>"#RRGGBB", or empty for black.</summary>
    public string Color { get; set; } = "";

    [XmlIgnore]
    public ScreenAppearance Appearance
    {
        get => new(Color ?? "", Image ?? "");
        set => (Color, Image) = (value.Color, value.Image);
    }
}

/// <summary>User options. The file stays readable by version 1.14 and older.</summary>
public class UserPreferences
{
    public const int MinOpacity = 5;

    public int Opacity { get; set; } = 100;
    public bool ShowTextsOnBlackScreens { get; set; } = true;
    public bool ClickThrough { get; set; }
    public bool BlockMouse { get; set; }
    public int MsDelayMouseCursorHide { get; set; } = 3000;
    public bool ReduceAppOnLaunch { get; set; }
    public bool FirstAppLaunch { get; set; } = true;
    public HotkeyMode Hotkeys { get; set; } = HotkeyMode.Alt;
    public AppTheme Theme { get; set; } = AppTheme.Dark;

    // Images by screen position, from version 1.14 and older: moved to Monitors when the screen is seen
    public string ImageFileNameScreen1 { get; set; } = "";
    public string ImageFileNameScreen2 { get; set; } = "";
    public string ImageFileNameScreen3 { get; set; } = "";
    public string ImageFileNameScreen4 { get; set; } = "";
    public string ImageFileNameScreen5 { get; set; } = "";
    public string ImageFileNameScreen6 { get; set; } = "";

    public List<KnownMonitor> Monitors { get; set; } = [];

    /// <summary>Return the image of an older version for this screen, and forget it.</summary>
    public string TakeLegacyImage(int number)
    {
        string image;
        switch (number)
        {
            case 1: image = ImageFileNameScreen1; ImageFileNameScreen1 = ""; break;
            case 2: image = ImageFileNameScreen2; ImageFileNameScreen2 = ""; break;
            case 3: image = ImageFileNameScreen3; ImageFileNameScreen3 = ""; break;
            case 4: image = ImageFileNameScreen4; ImageFileNameScreen4 = ""; break;
            case 5: image = ImageFileNameScreen5; ImageFileNameScreen5 = ""; break;
            case 6: image = ImageFileNameScreen6; ImageFileNameScreen6 = ""; break;
            default: image = ""; break;
        }
        return image ?? "";
    }

    public static UserPreferences Load(string file)
    {
        if (!File.Exists(file))
            return new UserPreferences();
        try
        {
            UserPreferences preferences;
            using (var stream = File.OpenRead(file))
                preferences = (UserPreferences)new XmlSerializer(typeof(UserPreferences)).Deserialize(stream)!;
            preferences.Opacity = Math.Clamp(preferences.Opacity, MinOpacity, 100);
            return preferences;
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            Log.Write("Preferences not readable, default values used", e);
            try { File.Copy(file, file + ".bak", true); }
            catch (Exception copyError) { Log.Write("Preferences backup failed", copyError); }
            return new UserPreferences();
        }
    }

    /// <summary>Written to a temporary file first: a crash never leaves a half written file.</summary>
    public bool Save(string file)
    {
        try
        {
            string temporary = file + ".tmp";
            using (var stream = File.Create(temporary))
                new XmlSerializer(typeof(UserPreferences)).Serialize(stream, this);
            File.Move(temporary, file, true);
            return true;
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            Log.Write("Preferences not saved", e);
            return false;
        }
    }
}
