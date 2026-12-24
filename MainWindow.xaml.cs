using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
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

    private void KeepOnly_Click(object sender, RoutedEventArgs e) => app.KeepOnlyScreen(ScreenOf(sender).Monitor);

    private void Appearance_Click(object sender, RoutedEventArgs e)
    {
        var menu = BuildAppearanceMenu(ScreenOf(sender));
        menu.PlacementTarget = (UIElement)sender;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    public ContextMenu BuildAppearanceMenu(ScreenViewModel screen)
    {
        var current = screen.Appearance;
        (string Color, string Label)[] colors =
        [
            ("", Strings.colorBlack), ("#404040", Strings.colorGray), ("#FFFFFF", Strings.colorWhite), ("#8B1A1A", Strings.colorRed),
            ("#B5651D", Strings.colorOrange), ("#1E5631", Strings.colorGreen), ("#1B3A6B", Strings.colorBlue), ("#4B2A6B", Strings.colorPurple)
        ];
        var menu = new ContextMenu();

        void Add(string label, bool isCurrent, Brush? swatch, Action action)
        {
            var item = new MenuItem { Header = label, FontWeight = isCurrent ? FontWeights.Bold : FontWeights.Normal };
            if (swatch != null)
                item.Icon = new Border { Width = 16, Height = 16, Background = swatch, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1) };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }

        foreach (var (color, label) in colors)
        {
            var appearance = new ScreenAppearance(color, "");
            Add(label, appearance == current, appearance.ToBrush(), () => app.SetAppearance(screen.Monitor, appearance));
        }
        bool isOther = current.Image.Length == 0 && colors.All(c => c.Color != current.Color);
        Add(Strings.colorOther, isOther, isOther ? current.ToBrush() : null, () => ChooseColor(screen));
        menu.Items.Add(new Separator());
        Add(Strings.setImage, current.Image.Length > 0, null, () => ChooseImage(screen));
        return menu;
    }

    private void ChooseColor(ScreenViewModel screen)
    {
        if (ColorDialog.Show(new WindowInteropHelper(this).Handle, screen.Appearance.ParsedColor) is { } color)
            app.SetAppearance(screen.Monitor, new ScreenAppearance(ScreenAppearance.ToText(color), ""));
    }

    private void ChooseImage(ScreenViewModel screen)
    {
        var dialog = new OpenFileDialog
        {
            Filter = Strings.imageFiles + "|*.png;*.jpg;*.jpeg;*.bmp",
            Title = screen.Name
        };
        if (dialog.ShowDialog(this) == true)
            app.SetAppearance(screen.Monitor, new ScreenAppearance("", dialog.FileName));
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

    private void NotifyIcon_TrayRightMouseDown(object sender, RoutedEventArgs e)
    {
        miShowHideParameters.Header = IsVisible ? Strings.hideParameters : Strings.showParameters;
        FillTrayMenu();
    }

    private readonly List<Control> trayScreenItems = [];

    /// <summary>Rebuilt each time: the screens, their state and their shortcuts may have changed.</summary>
    public void FillTrayMenu()
    {
        foreach (var item in trayScreenItems)
            trayMenu.Items.Remove(item);
        trayScreenItems.Clear();

        MenuItem Item(string label, Action? action, string shortcut = "")
        {
            var item = new MenuItem { Header = new TextBlock { Text = label }, InputGestureText = shortcut };
            if (action != null)
                item.Click += (_, _) => action();
            return item;
        }

        var screens = ((MainViewModel)DataContext).Screens.ToList();
        foreach (var screen in screens)
            trayScreenItems.Add(Item($"{screen.SwitchLabel} {screen.Name}", () => app.ToggleScreen(screen.Monitor), screen.HasConflict ? "" : screen.Shortcut));
        if (screens.Count > 1)
        {
            trayScreenItems.Add(Item(app.AllScreensBlack ? Strings.switchAllOn : Strings.switchAllOff, app.ToggleAllScreens, app.ActiveShortcut(0)));
            trayScreenItems.Add(new Separator());
            if (screens.FirstOrDefault(s => s.IsKept) is { } kept)
                trayScreenItems.Add(Item(Strings.restoreScreens, () => app.KeepOnlyScreen(kept.Monitor), app.ActiveShortcut(HotkeyService.KeepOnlyKey)));
            else
            {
                var keep = Item(Strings.keepOnly, null);
                foreach (var screen in screens)
                    keep.Items.Add(Item(screen.Name, () => app.KeepOnlyScreen(screen.Monitor)));
                trayScreenItems.Add(keep);
            }
        }
        trayScreenItems.Add(new Separator());
        for (int i = 0; i < trayScreenItems.Count; i++)
            trayMenu.Items.Insert(i, trayScreenItems[i]);
    }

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
