using System.Windows.Controls;
using System.Windows.Documents;
using BlackScreensWPF;
using Xunit;

public class ParametersWindowTests
{
    /// <summary>v1.15.0: the image link did nothing, its handler only accepted buttons.</summary>
    [Fact]
    public void Screen_is_found_from_a_button_and_from_a_link()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var screen = new ScreenViewModel
                {
                    Monitor = new MonitorInfo("id", "D1", "Screen", new PixelRect(0, 0, 100, 60), 100, true) { Number = 1 },
                    Shortcut = "", HasConflict = false, IsBlack = false, Appearance = ScreenAppearance.Black
                };
                var link = new Hyperlink(new Run("image"));
                var button = new Button();
                _ = new StackPanel { DataContext = screen, Children = { new TextBlock(link), button } };

                Assert.Same(screen, MainWindow.ScreenOf(button));
                Assert.Same(screen, MainWindow.ScreenOf(link));
            }
            catch (Exception e) { error = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(error);
    }
}
