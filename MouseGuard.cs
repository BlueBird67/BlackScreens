using System.Windows.Threading;
using static BlackScreensWPF.NativeMethods;

namespace BlackScreensWPF;

/// <summary>Keeps the mouse out of the screens switched off. Only looks at the position: nothing is hooked into Windows.</summary>
public sealed class MouseGuard
{
    private readonly DispatcherTimer timer = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(15) };
    private IReadOnlyList<PixelRect> lit = [];
    private IReadOnlyList<PixelRect> black = [];
    private (int X, int Y)? last;

    public MouseGuard() => timer.Tick += (_, _) => Check();

    public bool IsActive => timer.IsEnabled;

    /// <summary>Does nothing if all screens are off: the mouse would have nowhere to go.</summary>
    public void Update(bool enabled, IReadOnlyList<PixelRect> litScreens, IReadOnlyList<PixelRect> blackScreens)
    {
        lit = litScreens;
        black = blackScreens;
        timer.IsEnabled = enabled && lit.Count > 0 && black.Count > 0;
        if (IsActive)
            Check();
        else
            last = null;
    }

    private void Check()
    {
        if (!GetCursorPos(out var p))
            return; // session locked
        var target = Redirect(last, (p.X, p.Y), lit, black);
        if (target is { } t)
            SetCursorPos(t.X, t.Y);
        last = target ?? (p.X, p.Y);
    }

    /// <summary>Where the mouse must go, or null if it can stay.</summary>
    /// <param name="from">Previous position, if known.</param>
    public static (int X, int Y)? Redirect((int X, int Y)? from, (int X, int Y) to, IReadOnlyList<PixelRect> lit, IReadOnlyList<PixelRect> black)
    {
        int entered = IndexOf(black, to);
        if (entered < 0 || lit.Count == 0)
            return null;

        int left = from is { } f ? IndexOf(lit, f) : -1;
        if (left < 0) // the screen was switched off under the mouse
            return lit.Select(r => Nearest(r, to)).MinBy(p => Square(p.X - to.X) + Square(p.Y - to.Y));

        return Across(lit[left], black[entered], to, lit) ?? Nearest(lit[left], to);
    }

    /// <summary>A lit screen on the other side: the mouse jumps over the black one, otherwise that screen could not be reached.</summary>
    private static (int X, int Y)? Across(PixelRect start, PixelRect crossed, (int X, int Y) to, IReadOnlyList<PixelRect> lit)
    {
        var row = lit.Where(r => to.Y >= r.Y && to.Y < r.Y + r.Height);
        var column = lit.Where(r => to.X >= r.X && to.X < r.X + r.Width);
        if (crossed.X >= start.X + start.Width)
            return First(row.Where(r => r.X >= crossed.X + crossed.Width).OrderBy(r => r.X), r => (r.X, to.Y));
        if (crossed.X + crossed.Width <= start.X)
            return First(row.Where(r => r.X + r.Width <= crossed.X).OrderByDescending(r => r.X), r => (r.X + r.Width - 1, to.Y));
        if (crossed.Y >= start.Y + start.Height)
            return First(column.Where(r => r.Y >= crossed.Y + crossed.Height).OrderBy(r => r.Y), r => (to.X, r.Y));
        return First(column.Where(r => r.Y + r.Height <= crossed.Y).OrderByDescending(r => r.Y), r => (to.X, r.Y + r.Height - 1));
    }

    private static (int X, int Y)? First(IEnumerable<PixelRect> screens, Func<PixelRect, (int X, int Y)> landing)
    {
        foreach (var screen in screens)
            return landing(screen);
        return null;
    }

    private static (int X, int Y) Nearest(PixelRect r, (int X, int Y) p) =>
        (Math.Clamp(p.X, r.X, r.X + r.Width - 1), Math.Clamp(p.Y, r.Y, r.Y + r.Height - 1));

    private static int IndexOf(IReadOnlyList<PixelRect> screens, (int X, int Y) p)
    {
        for (int i = 0; i < screens.Count; i++)
            if (screens[i].Contains(p.X, p.Y))
                return i;
        return -1;
    }

    private static long Square(long value) => value * value;
}
