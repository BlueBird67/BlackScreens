using System.Windows.Threading;
using BlackScreensWPF;
using Xunit;

/// <summary>Real windows on three simulated small monitors.</summary>
public class OverlayTests
{
    private static MonitorInfo Monitor(int number, string deviceName, int x = 0) =>
        new("id" + number, deviceName, "Screen " + number, new PixelRect(x + number * 110, 0, 100, 60), 100, false) { Number = number };

    private static void RunOnUiThread(Action<OverlayManager> test)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            var overlays = new OverlayManager((monitor, window) => window.ApplyPreferences(new UserPreferences(), ScreenAppearance.Black, ""));
            try { test(overlays); }
            catch (Exception e) { error = e; }
            overlays.CloseAll();
            Dispatcher.CurrentDispatcher.InvokeShutdown();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null)
            throw new Exception(error.Message, error);
    }

    private static int[] Black(OverlayManager overlays) => overlays.Monitors.Where(overlays.IsBlack).Select(m => m.Number).ToArray();

    [Fact]
    public void Unplugged_screen_disappears_then_comes_back_black() => RunOnUiThread(overlays =>
    {
        overlays.UpdateMonitors([Monitor(1, "D1"), Monitor(2, "D2"), Monitor(3, "D3")]);
        overlays.Toggle(2);
        Assert.Equal([2], Black(overlays));

        overlays.UpdateMonitors([Monitor(1, "D1"), Monitor(3, "D3")]);
        Assert.Empty(Black(overlays));
        Assert.False(overlays.AnyBlack); // nothing left on another screen (issue 10)
        overlays.Toggle(3);
        Assert.Equal([3], Black(overlays));

        // Windows changed names, order and positions while waking up (issue 7)
        overlays.UpdateMonitors([Monitor(1, "D2", 50), Monitor(2, "D1", 50), Monitor(3, "D3", 50)]);
        Assert.Equal([2, 3], Black(overlays));
        Assert.Contains("X=270 Y=0 100x60", overlays.Describe(overlays.Monitors[1]));
    });

    [Fact]
    public void All_screens_switch_together_with_three_screens() => RunOnUiThread(overlays =>
    {
        overlays.UpdateMonitors([Monitor(1, "D1"), Monitor(2, "D2"), Monitor(3, "D3")]);
        overlays.Toggle(1);
        overlays.Toggle(2);
        overlays.ToggleAll();
        Assert.Equal([1, 2, 3], Black(overlays));
        overlays.ToggleAll();
        Assert.Empty(Black(overlays));
    });

    [Fact]
    public void Unknown_screen_number_does_nothing() => RunOnUiThread(overlays =>
    {
        overlays.UpdateMonitors([Monitor(1, "D1")]);
        overlays.Toggle(4);
        Assert.False(overlays.AnyBlack);
    });

    private static MonitorInfo[] Three => [Monitor(1, "D1"), Monitor(2, "D2"), Monitor(3, "D3")];

    [Fact]
    public void Keeping_a_screen_twice_restores_the_previous_state() => RunOnUiThread(overlays =>
    {
        overlays.UpdateMonitors(Three);
        overlays.Toggle(1);
        overlays.KeepOnly("id1"); // was black: it comes back, the others go off
        Assert.Equal([2, 3], Black(overlays));
        overlays.KeepOnly("id3");
        Assert.Equal([1, 2], Black(overlays));
        overlays.KeepOnly("id3");
        Assert.Equal([1], Black(overlays));
        Assert.Null(overlays.KeptId);
    });

    [Fact]
    public void Shortcut_goes_back_from_any_screen() => RunOnUiThread(overlays =>
    {
        overlays.UpdateMonitors(Three);
        overlays.ToggleKeepOnly("id2");
        Assert.Equal([1, 3], Black(overlays));
        overlays.ToggleKeepOnly("id1"); // the mouse moved
        Assert.Empty(Black(overlays));
    });

    [Fact]
    public void Switching_a_screen_ends_the_kept_mode() => RunOnUiThread(overlays =>
    {
        overlays.UpdateMonitors(Three);
        overlays.KeepOnly("id1");
        overlays.Toggle(2);
        Assert.Null(overlays.KeptId);
        Assert.Equal([3], Black(overlays));
        overlays.KeepOnly("id1");
        overlays.KeepOnly("id1");
        Assert.Equal([3], Black(overlays));
    });

    [Fact]
    public void Kept_screen_survives_sleep_and_can_always_be_left() => RunOnUiThread(overlays =>
    {
        overlays.UpdateMonitors(Three);
        overlays.KeepOnly("id2");
        overlays.UpdateMonitors([Monitor(1, "D1")]);
        overlays.UpdateMonitors(Three);
        Assert.Equal([1, 3], Black(overlays));
        overlays.UpdateMonitors([Monitor(1, "D1")]); // the kept screen is gone
        overlays.ToggleKeepOnly("id1");
        Assert.Empty(Black(overlays));
        overlays.ToggleKeepOnly("id1"); // nothing to switch off with a single screen
        Assert.Null(overlays.KeptId);
    });
}
