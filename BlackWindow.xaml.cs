using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using static BlackScreensWPF.NativeMethods;

namespace BlackScreensWPF;

/// <summary>Black window (or image) covering one monitor.</summary>
public partial class BlackWindow : Window
{
    private readonly DispatcherTimer cursorTimer = new();
    private ScreenAppearance? currentAppearance;

    public IntPtr Handle { get; }
    public MonitorInfo Monitor { get; private set; }

    public BlackWindow(MonitorInfo monitor)
    {
        InitializeComponent();
        Monitor = monitor;
        Handle = new WindowInteropHelper(this).EnsureHandle();
        // Not in Alt+Tab, and never takes the keyboard from the application in use
        SetWindowLong(Handle, GWL_EXSTYLE, GetWindowLong(Handle, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        cursorTimer.Tick += (_, _) =>
        {
            cursorTimer.Stop();
            Cursor = Cursors.None;
        };
    }

    public void ApplyPreferences(UserPreferences preferences, ScreenAppearance appearance, string shortcut)
    {
        Opacity = preferences.Opacity / 100.0;
        spInfo.Visibility = preferences.ShowTextsOnBlackScreens ? Visibility.Visible : Visibility.Hidden;
        tbKeyboardHelp.Text = shortcut.Length == 0 ? "" : string.Format(BlackScreens.Properties.Resources.useKeyToSwitch, shortcut);
        tbClickHelp.Visibility = preferences.ClickThrough ? Visibility.Collapsed : Visibility.Visible;

        // Zero: the mouse cursor never disappears
        cursorTimer.Stop();
        cursorTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(0, preferences.MsDelayMouseCursorHide));
        Cursor = Cursors.Arrow;

        int style = GetWindowLong(Handle, GWL_EXSTYLE);
        SetWindowLong(Handle, GWL_EXSTYLE, preferences.ClickThrough ? style | WS_EX_TRANSPARENT : style & ~WS_EX_TRANSPARENT);

        if (appearance != currentAppearance)
        {
            currentAppearance = appearance;
            Background = appearance.ToBrush();
            foreach (var text in new[] { tbScreenName, tbKeyboardHelp, tbClickHelp })
                text.Foreground = appearance.NeedsDarkText ? Brushes.Black : Brushes.White;
        }
    }

    public void ShowOn(MonitorInfo monitor)
    {
        Monitor = monitor;
        tbScreenName.Text = monitor.Name;
        Place();
        if (!IsVisible)
            Show();
        // Windows may resize the window when it enters a monitor with another scale
        Place();
        spInfo.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromSeconds(4.5)));
    }

    /// <summary>Real pixels: Left/Top/Width/Height of WPF depend on the scale of each monitor.</summary>
    public void Place()
    {
        var b = Monitor.Bounds;
        if (!SetWindowPos(Handle, HWND_TOPMOST, b.X, b.Y, b.Width, b.Height, SWP_NOACTIVATE))
            Log.Write($"SetWindowPos error {Marshal.GetLastWin32Error()} on screen {Monitor.Number}");
    }

    public PixelRect ActualBounds => GetWindowRect(Handle, out var r) ? PixelRect.From(r) : default;

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => Clicked?.Invoke();

    public event Action? Clicked;

    private void Window_MouseMove(object sender, MouseEventArgs e)
    {
        if (cursorTimer.Interval > TimeSpan.Zero)
        {
            Cursor = Cursors.Arrow;
            cursorTimer.Stop();
            cursorTimer.Start();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        cursorTimer.Stop();
        base.OnClosed(e);
    }
}
