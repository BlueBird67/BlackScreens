using System.IO;
using BlackScreensWPF;
using Xunit;

public class MonitorNumberingTests
{
    [Fact]
    public void Numbers_survive_reordering_by_windows()
    {
        var known = new List<KnownMonitor>();
        MonitorNumbering.Assign(["A", "B", "C"], known);
        var numbers = MonitorNumbering.Assign(["C", "A", "B"], known);
        Assert.Equal((1, 2, 3), (numbers["A"], numbers["B"], numbers["C"]));
    }

    [Fact]
    public void Unplugged_monitor_finds_its_number_again()
    {
        var known = new List<KnownMonitor>();
        MonitorNumbering.Assign(["A", "B", "C"], known);
        Assert.Equal(3, MonitorNumbering.Assign(["A", "C"], known)["C"]);
        Assert.Equal(2, MonitorNumbering.Assign(["C", "B", "A"], known)["B"]);
    }

    [Fact]
    public void Temporary_monitor_during_sleep_does_not_take_a_number_for_good()
    {
        var known = new List<KnownMonitor>();
        MonitorNumbering.Assign(["A", "B"], known);
        Assert.Equal(1, MonitorNumbering.Assign(["PHANTOM"], known)["PHANTOM"]);
        var numbers = MonitorNumbering.Assign(["B", "A"], known);
        Assert.Equal((1, 2), (numbers["A"], numbers["B"]));
    }

    [Fact]
    public void Two_monitors_never_share_a_number()
    {
        var known = new List<KnownMonitor> { new() { Id = "A", Number = 1 }, new() { Id = "B", Number = 1 } };
        var numbers = MonitorNumbering.Assign(["B", "A"], known);
        Assert.Equal((1, 2), (numbers["A"], numbers["B"]));
    }

    [Fact]
    public void More_than_six_monitors()
    {
        var ids = Enumerable.Range(1, 8).Select(i => "M" + i).ToList();
        Assert.Equal(Enumerable.Range(1, 8), MonitorNumbering.Assign(ids, []).Values.Order());
    }
}

public sealed class UserPreferencesTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("BlackScreensTests").FullName;
    private string PreferencesFile => Path.Combine(folder, "prefs.xml");

    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void Can_be_saved_just_after_loading()
    {
        Assert.True(new UserPreferences { Opacity = 40 }.Save(PreferencesFile));
        var preferences = UserPreferences.Load(PreferencesFile);
        preferences.Opacity = 60;
        preferences.Hotkeys = HotkeyMode.CtrlShift;
        preferences.Monitors.Add(new KnownMonitor { Id = "A", Number = 3, Image = "x.png" });
        Assert.True(preferences.Save(PreferencesFile));

        var loaded = UserPreferences.Load(PreferencesFile);
        Assert.Equal((60, HotkeyMode.CtrlShift, 3), (loaded.Opacity, loaded.Hotkeys, loaded.Monitors.Single().Number));
    }

    [Fact]
    public void File_of_version_1_14_is_readable()
    {
        File.WriteAllText(PreferencesFile, """
            <?xml version="1.0" encoding="utf-8"?>
            <UserPreferences><Opacity>0</Opacity><ShowTextsOnBlackScreens>false</ShowTextsOnBlackScreens>
            <ReduceAppOnLaunch>true</ReduceAppOnLaunch><FirstAppLaunch>false</FirstAppLaunch>
            <ImageFileNameScreen1 /><ImageFileNameScreen2>c:\b.png</ImageFileNameScreen2></UserPreferences>
            """);
        var preferences = UserPreferences.Load(PreferencesFile);
        Assert.Equal(UserPreferences.MinOpacity, preferences.Opacity); // never an invisible "black" screen
        Assert.False(preferences.ShowTextsOnBlackScreens);
        Assert.True(preferences.ReduceAppOnLaunch);
        Assert.Equal("", preferences.TakeLegacyImage(1));
        Assert.Equal(@"c:\b.png", preferences.TakeLegacyImage(2));
        Assert.Equal("", preferences.TakeLegacyImage(2));
    }

    [Fact]
    public void Damaged_file_gives_default_values_and_a_backup()
    {
        File.WriteAllText(PreferencesFile, "<UserPref");
        Assert.Equal(100, UserPreferences.Load(PreferencesFile).Opacity);
        Assert.True(File.Exists(PreferencesFile + ".bak"));
    }
}

public class RaiseLimiterTests
{
    [Fact]
    public void Stops_then_allows_again()
    {
        var limiter = new RaiseLimiter(2, TimeSpan.FromSeconds(10));
        var start = new DateTime(2026, 1, 1);
        Assert.True(limiter.TryRaise(start));
        Assert.True(limiter.TryRaise(start.AddSeconds(1)));
        Assert.False(limiter.TryRaise(start.AddSeconds(2)));
        Assert.True(limiter.TryRaise(start.AddSeconds(10)));
    }
}
