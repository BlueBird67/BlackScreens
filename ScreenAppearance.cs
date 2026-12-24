using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BlackScreensWPF;

/// <summary>What a hidden screen displays: an image, a color, or black if both are empty.</summary>
/// <param name="Color">"#RRGGBB", or empty for black.</param>
/// <param name="Image">Image file, or empty. It takes precedence over the color.</param>
public sealed record ScreenAppearance(string Color, string Image)
{
    public static readonly ScreenAppearance Black = new("", "");

    /// <summary>Transparency is ignored: only the opacity option can let the screen appear.</summary>
    public Color ParsedColor
    {
        get
        {
            try
            {
                if (Color.Length > 0 && ColorConverter.ConvertFromString(Color) is Color color)
                    return System.Windows.Media.Color.FromRgb(color.R, color.G, color.B);
            }
            catch (FormatException) { Log.Write("Color not readable, black color used"); }
            return Colors.Black;
        }
    }

    /// <summary>Texts must be readable on the color. An image keeps white texts.</summary>
    public bool NeedsDarkText
    {
        get
        {
            var c = ParsedColor;
            return Image.Length == 0 && 0.299 * c.R + 0.587 * c.G + 0.114 * c.B > 150;
        }
    }

    public static string ToText(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    /// <param name="decodeWidth">Width of a preview in pixels, or zero for the full image.</param>
    public Brush ToBrush(int decodeWidth = 0)
    {
        var brush = LoadImage(decodeWidth) ?? new SolidColorBrush(ParsedColor);
        brush.Freeze();
        return brush;
    }

    private Brush? LoadImage(int decodeWidth)
    {
        if (Image.Length == 0)
            return null;
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad; // the file is not locked
            bitmap.DecodePixelWidth = decodeWidth;
            bitmap.UriSource = new Uri(Image);
            bitmap.EndInit();
            bitmap.Freeze();
            // Cropped rather than distorted when the screen has another shape
            return new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill };
        }
        catch (Exception e) when (e is IOException or UriFormatException or NotSupportedException or UnauthorizedAccessException or ArgumentException or COMException)
        {
            Log.Write("Image not readable, color used", e);
            return null;
        }
    }
}
