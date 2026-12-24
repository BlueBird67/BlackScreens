using System.IO;
using System.Windows.Media;
using BlackScreensWPF;
using Xunit;

public class AppearanceTests
{
    [Theory]
    [InlineData("", "#FF000000", false)]
    [InlineData("#FFFFFF", "#FFFFFFFF", true)]
    [InlineData("#1B3A6B", "#FF1B3A6B", false)]
    [InlineData("#00FFFFFF", "#FFFFFFFF", true)] // never transparent
    [InlineData("nonsense", "#FF000000", false)]
    public void Color_is_opaque_and_texts_readable(string color, string expected, bool darkText)
    {
        var appearance = new ScreenAppearance(color, "");
        Assert.Equal(expected, ((SolidColorBrush)appearance.ToBrush()).Color.ToString());
        Assert.Equal(darkText, appearance.NeedsDarkText);
    }

    [Fact]
    public void Missing_image_gives_a_plain_screen() =>
        Assert.IsType<SolidColorBrush>(new ScreenAppearance("", @"c:\missing\image.png").ToBrush());

    [Fact]
    public void Color_and_theme_are_saved()
    {
        string file = Path.GetTempFileName();
        try
        {
            var preferences = new UserPreferences { Theme = AppTheme.Windows };
            preferences.Monitors.Add(new KnownMonitor { Id = "A", Appearance = new ScreenAppearance("#123456", "") });
            Assert.True(preferences.Save(file));
            var loaded = UserPreferences.Load(file);
            Assert.Equal((AppTheme.Windows, new ScreenAppearance("#123456", "")), (loaded.Theme, loaded.Monitors.Single().Appearance));
        }
        finally { File.Delete(file); }
    }
}
