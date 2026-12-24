using System.Runtime.InteropServices;
using System.Windows.Interop;
using static BlackScreensWPF.NativeMethods;

namespace BlackScreensWPF;

/// <summary>Global shortcuts declared to Windows. The application never sees any other key.</summary>
public sealed class HotkeyService : IDisposable
{
    /// <summary>Not a digit: the key at the left of 1, to keep only one screen.</summary>
    public const int KeepOnlyKey = 100;
    private const uint LeftOfOneScanCode = 0x29;

    private readonly HwndSource window;
    private readonly HashSet<int> registered = [];

    /// <summary>Digit pressed with the chosen keys (0 for all screens), or KeepOnlyKey.</summary>
    public event Action<int>? Pressed;

    public HotkeyMode Mode { get; private set; } = HotkeyMode.None;

    /// <summary>Digits already taken by another application.</summary>
    public HashSet<int> Conflicts { get; } = [];

    public bool AnyRegistered => registered.Count > 0;

    public HotkeyService()
    {
        window = new HwndSource(new HwndSourceParameters("BlackScreensHotkeys") { ParentWindow = HWND_MESSAGE, WindowStyle = 0 });
        window.AddHook(WndProc);
    }

    /// <summary>Replace all the shortcuts. Digits above 9 are ignored, except KeepOnlyKey.</summary>
    public void Register(HotkeyMode mode, IEnumerable<int> digits)
    {
        Clear();
        Mode = mode;
        uint modifiers = mode switch
        {
            HotkeyMode.Alt => MOD_ALT,
            HotkeyMode.AltShift => MOD_ALT | MOD_SHIFT,
            HotkeyMode.CtrlShift => MOD_CONTROL | MOD_SHIFT,
            _ => 0
        };
        if (modifiers == 0)
            return;

        foreach (int digit in digits.Where(d => d is >= 0 and <= 9 or KeepOnlyKey).Distinct())
        {
            // The virtual key codes of the top row digits are the characters '0' to '9', on every keyboard layout
            uint key = digit == KeepOnlyKey ? MapVirtualKey(LeftOfOneScanCode, MAPVK_VSC_TO_VK) : (uint)('0' + digit);
            if (key != 0 && RegisterHotKey(window.Handle, digit, modifiers | MOD_NOREPEAT, key))
                registered.Add(digit);
            else
            {
                Conflicts.Add(digit);
                Log.Write($"Shortcut {Describe(mode, digit)} refused, error {Marshal.GetLastWin32Error()}");
            }
        }
    }

    public static string Describe(HotkeyMode mode, int digit) => mode switch
    {
        _ when digit is > 9 and not KeepOnlyKey => "",
        HotkeyMode.Alt => $"Alt+{KeyName(digit)}",
        HotkeyMode.AltShift => $"Alt+Shift+{KeyName(digit)}",
        HotkeyMode.CtrlShift => $"Ctrl+Shift+{KeyName(digit)}",
        _ => ""
    };

    /// <summary>The key at the left of 1 depends on the keyboard: ² in French, ` in English (US).</summary>
    private static string KeyName(int digit)
    {
        if (digit != KeepOnlyKey)
            return digit.ToString();
        // The high bit only says that it is a dead key
        char name = (char)(MapVirtualKey(MapVirtualKey(LeftOfOneScanCode, MAPVK_VSC_TO_VK), MAPVK_VK_TO_CHAR) & 0xFFFF);
        return name > ' ' ? name.ToString() : "²";
    }

    private void Clear()
    {
        foreach (int digit in registered)
            UnregisterHotKey(window.Handle, digit);
        registered.Clear();
        Conflicts.Clear();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            handled = true;
            Pressed?.Invoke(wParam.ToInt32());
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Clear();
        window.Dispose();
    }
}
