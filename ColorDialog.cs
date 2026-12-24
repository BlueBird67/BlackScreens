using System.Runtime.InteropServices;
using System.Windows.Media;
using static BlackScreensWPF.NativeMethods;

namespace BlackScreensWPF;

/// <summary>Color choice of Windows: WPF has none.</summary>
public static class ColorDialog
{
    /// <summary>The 16 "custom colors" of the dialog, kept while the application runs.</summary>
    private static readonly int[] customColors = Enumerable.Repeat(0xFFFFFF, 16).ToArray();

    public static Color? Show(IntPtr owner, Color initial)
    {
        var pinned = GCHandle.Alloc(customColors, GCHandleType.Pinned);
        try
        {
            var request = new CHOOSECOLOR
            {
                Size = Marshal.SizeOf<CHOOSECOLOR>(),
                Owner = owner,
                Result = initial.R | initial.G << 8 | initial.B << 16, // Windows order: 0x00BBGGRR
                CustomColors = pinned.AddrOfPinnedObject(),
                Flags = CC_RGBINIT | CC_FULLOPEN | CC_ANYCOLOR
            };
            return ChooseColor(ref request)
                ? Color.FromRgb((byte)request.Result, (byte)(request.Result >> 8), (byte)(request.Result >> 16))
                : null;
        }
        finally { pinned.Free(); }
    }
}
