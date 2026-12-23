using System.Runtime.InteropServices;
using System.Windows.Interop;
using static BlackScreensWPF.NativeMethods;

namespace BlackScreensWPF;

/// <summary>Global shortcuts declared to Windows. The application never sees any other key.</summary>
public sealed class HotkeyService : IDisposable
{
    private readonly HwndSource window;
    private readonly HashSet<int> registered = [];

    /// <summary>Digit pressed with the chosen keys (0 for all screens).</summary>
    public event Action<int>? Pressed;

    public HotkeyMode Mode { get; private set; } = HotkeyMode.None;

    /// <summary>Digits already taken by another application.</summary>
    public HashSet<int> Conflicts { get; } = [];

    public HotkeyService()
    {
        window = new HwndSource(new HwndSourceParameters("BlackScreensHotkeys") { ParentWindow = HWND_MESSAGE, WindowStyle = 0 });
        window.AddHook(WndProc);
    }

    /// <summary>Replace all the shortcuts. Digits above 9 are ignored.</summary>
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

        foreach (int digit in digits.Where(d => d is >= 0 and <= 9).Distinct())
        {
            // The virtual key codes of the top row digits are the characters '0' to '9', on every keyboard layout
            if (RegisterHotKey(window.Handle, digit, modifiers | MOD_NOREPEAT, (uint)('0' + digit)))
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
        _ when digit > 9 => "",
        HotkeyMode.Alt => $"Alt+{digit}",
        HotkeyMode.AltShift => $"Alt+Shift+{digit}",
        HotkeyMode.CtrlShift => $"Ctrl+Shift+{digit}",
        _ => ""
    };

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
