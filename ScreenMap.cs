using System.Windows;

namespace BlackScreensWPF;

/// <summary>Small drawing of the screens, placed as in Windows.</summary>
public static class ScreenMap
{
    /// <summary>Same scale for all the screens, so that the drawing fits. The first corner is at 0,0.</summary>
    public static IReadOnlyList<Rect> Layout(IReadOnlyList<PixelRect> screens, double maxWidth, double maxHeight)
    {
        if (screens.Count == 0)
            return [];
        double x = screens.Min(s => s.X), y = screens.Min(s => s.Y);
        double width = screens.Max(s => (double)s.X + s.Width) - x, height = screens.Max(s => (double)s.Y + s.Height) - y;
        if (width <= 0 || height <= 0)
            return screens.Select(_ => new Rect()).ToList();
        double scale = Math.Min(maxWidth / width, maxHeight / height);
        return screens.Select(s => new Rect((s.X - x) * scale, (s.Y - y) * scale, s.Width * scale, s.Height * scale)).ToList();
    }
}
