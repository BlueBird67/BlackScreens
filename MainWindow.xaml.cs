using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Win32;
using static BlackScreensWPF.NativeMethods;
using Strings = BlackScreens.Properties.Resources;

namespace BlackScreensWPF;

/// <summary>Parameters window and notification area icon.</summary>
public partial class MainWindow : Window
{
    private readonly App app;

    public MainWindow(App app, MainViewModel viewModel)
    {
        InitializeComponent();
        this.app = app;
        DataContext = viewModel;
        tbTitle.Text = "BlackScreens " + Diagnostics.Version;
    }

    // ---- Visibility ----

    public void ShowParameters()
    {
        Show();
        Activate();
        StayAboveBlackWindows();
    }

    public void ToggleVisibility()
    {
        if (IsVisible)
            Hide();
        else
            ShowParameters();
    }

    public void StayAboveBlackWindows()
    {
        if (IsVisible && Topmost)
            SetWindowPos(new WindowInteropHelper(this).Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    public void OnBlackWindowsChanged(bool anyBlack) => Topmost = anyBlack;

    /// <summary>Hide the parameters if their screen has just been switched off.</summary>
    public void OnScreenBlackened(MonitorInfo monitor)
    {
        if (IsVisible && MonitorInfo.DeviceNameOf(new WindowInteropHelper(this).Handle) == monitor.DeviceName)
            Hide();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Alt+F4 hides the window: the application stays in the notification area
        if (!exiting)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    private bool exiting;

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        exiting = true;
        notifyIcon.Dispose();
        Application.Current.Shutdown();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => Hide();

    // ---- Screens ----

    /// <summary>A link is not a FrameworkElement, unlike a button.</summary>
    public static ScreenViewModel ScreenOf(object sender) => (ScreenViewModel)(sender is FrameworkContentElement link
        ? link.DataContext
        : ((FrameworkElement)sender).DataContext);

    private void Switch_Click(object sender, RoutedEventArgs e) => app.ToggleScreen(ScreenOf(sender).Monitor);

    private void Image_Click(object sender, RoutedEventArgs e)
    {
        var screen = ScreenOf(sender);
        if (screen.Image.Length > 0)
        {
            app.SetImage(screen.Monitor, "");
            return;
        }
        var dialog = new OpenFileDialog
        {
            Filter = Strings.imageFiles + "|*.png;*.jpg;*.jpeg;*.bmp",
            Title = screen.Name
        };
        if (dialog.ShowDialog(this) == true)
            app.SetImage(screen.Monitor, dialog.FileName);
    }

    // ---- Other actions ----

    private void Diagnostic_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(app.BuildDiagnostic());
            tbDiagnostic.Text = Strings.diagnosticCopied;
        }
        catch (COMException error)
        {
            // Clipboard used by another application
            Log.Write("Clipboard not available", error);
            tbDiagnostic.Text = Strings.diagnosticFailed;
        }
    }

    private void StartupSettings_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true });

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        _ = ((MainViewModel)DataContext).RefreshStartupAsync();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is System.Windows.Controls.ComboBox or System.Windows.Controls.ComboBoxItem)
            return;
        if (e.Key is Key.Down or Key.Left)
            sOpacity.Value--;
        else if (e.Key is Key.Up or Key.Right)
            sOpacity.Value++;
        else
            return;
        e.Handled = true;
    }

    private void NotifyIcon_TrayLeftMouseDown(object sender, RoutedEventArgs e) => ToggleVisibility();

    private void NotifyIcon_TrayRightMouseDown(object sender, RoutedEventArgs e) =>
        miShowHideParameters.Header = IsVisible ? Strings.hideParameters : Strings.showParameters;

    private void ShowHideParameters_Click(object sender, RoutedEventArgs e) => ToggleVisibility();

    private void About_Click(object sender, RoutedEventArgs e)
    {
        spUpdatesHistory.Visibility = Visibility.Visible;
        ShowParameters();
    }

    private void Title_MouseDown(object sender, MouseButtonEventArgs e) =>
        spUpdatesHistory.Visibility = spUpdatesHistory.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    private void UpdatesHistory_Collapsed(object sender, RoutedEventArgs e)
    {
        spUpdatesHistory.Visibility = Visibility.Collapsed;
        expUpdatesHistory.IsExpanded = true;
    }

    private void Hyperlink_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var link = (Hyperlink)sender;
        Process.Start(new ProcessStartInfo(link.NavigateUri.AbsoluteUri) { UseShellExecute = true });
    }
}
