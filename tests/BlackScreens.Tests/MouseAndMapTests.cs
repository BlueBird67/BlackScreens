using System.Windows;
using BlackScreensWPF;
using Xunit;

public class MouseGuardTests
{
    private static readonly PixelRect Left = new(-100, 0, 100, 60), Middle = new(0, 0, 100, 60), Right = new(100, 0, 100, 60), Below = new(0, 60, 100, 60);

    [Fact]
    public void Free_on_a_lit_screen() =>
        Assert.Null(MouseGuard.Redirect((-10, 5), (10, 5), [Left, Middle], [Right]));

    [Fact]
    public void Stops_at_the_edge_and_still_slides_along_it() =>
        Assert.Equal((99, 25), MouseGuard.Redirect((95, 20), (130, 25), [Left, Middle], [Right]));

    [Fact]
    public void Jumps_over_a_black_screen_in_both_directions()
    {
        Assert.Equal((100, 20), MouseGuard.Redirect((-5, 20), (3, 20), [Left, Right], [Middle]));
        Assert.Equal((-1, 20), MouseGuard.Redirect((105, 20), (97, 20), [Left, Right], [Middle]));
    }

    [Fact]
    public void Works_from_top_to_bottom() =>
        Assert.Equal((50, 59), MouseGuard.Redirect((50, 55), (50, 80), [Middle], [Below]));

    [Fact]
    public void Leaves_a_screen_switched_off_under_it()
    {
        Assert.Equal((-1, 20), MouseGuard.Redirect((10, 20), (10, 20), [Left, Right], [Middle]));
        Assert.Equal((-1, 20), MouseGuard.Redirect(null, (10, 20), [Left, Right], [Middle]));
    }

    [Fact]
    public void Nothing_to_do_when_all_screens_are_off() =>
        Assert.Null(MouseGuard.Redirect((10, 20), (10, 20), [], [Left, Middle]));
}

public class ScreenMapTests
{
    [Fact]
    public void Keeps_positions_and_shapes()
    {
        // Portrait screen at the left (negative position), lower than the main one
        var map = ScreenMap.Layout([new(0, 0, 200, 100), new(-100, 50, 100, 150)], 300, 100);
        Assert.Equal(new Rect(50, 0, 100, 50), map[0]);
        Assert.Equal(new Rect(0, 25, 50, 75), map[1]);
    }

    [Fact]
    public void No_screen() => Assert.Empty(ScreenMap.Layout([], 300, 100));
}
