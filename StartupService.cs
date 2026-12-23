using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;

namespace BlackScreensWPF;

public enum StartupState
{
    Disabled,
    Enabled,
    /// <summary>Switched off in the Windows settings: only the user can switch it on again, there.</summary>
    BlockedByUser,
    /// <summary>Decided by the administrator of the computer.</summary>
    BlockedByPolicy
}

/// <summary>
/// "Start with Windows" option. Windows is the only place where the choice is kept, so the option
/// always shows the real state, even when it is changed in the Windows settings.
/// </summary>
public static class StartupService
{
    /// <summary>Same name as in packaging\AppxManifest.xml.</summary>
    private const string TaskId = "BlackScreensStartup";
    private const string StartupArgument = "--startup";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ValueName = "BlackScreens";

    /// <summary>Installed from the Store, or simple folder.</summary>
    public static bool IsPackaged { get; } = HasPackageIdentity();

    public static async Task<StartupState> GetStateAsync()
    {
        try
        {
            if (IsPackaged)
                return Convert((await StartupTask.GetAsync(TaskId)).State);
            return GetRegistryState();
        }
        catch (Exception e) when (IsExpected(e))
        {
            Log.Write("Startup state not readable", e);
            return StartupState.Disabled;
        }
    }

    /// <summary>Returns the state really obtained: Windows may refuse.</summary>
    public static async Task<StartupState> SetAsync(bool enable)
    {
        try
        {
            if (IsPackaged)
            {
                var task = await StartupTask.GetAsync(TaskId);
                if (enable)
                    return Convert(await task.RequestEnableAsync());
                task.Disable();
                return Convert(task.State);
            }

            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enable)
                    key.SetValue(ValueName, $"\"{Environment.ProcessPath}\" {StartupArgument}");
                else
                    key.DeleteValue(ValueName, false);
            }
            return GetRegistryState();
        }
        catch (Exception e) when (IsExpected(e))
        {
            Log.Write("Startup option not changed", e);
            return await GetStateAsync();
        }
    }

    /// <summary>True if Windows started the application when the session was opened.</summary>
    public static bool IsStartedByWindows(string[] args)
    {
        if (!IsPackaged)
            return args.Contains(StartupArgument);
        try
        {
            return AppInstance.GetActivatedEventArgs()?.Kind == ActivationKind.StartupTask;
        }
        catch (Exception e) when (IsExpected(e))
        {
            Log.Write("Activation kind not readable", e);
            return false;
        }
    }

    private static StartupState GetRegistryState()
    {
        using var run = Registry.CurrentUser.OpenSubKey(RunKey);
        if (run?.GetValue(ValueName) is not string command)
            return StartupState.Disabled;
        // Entry of a copy that was moved or deleted
        if (!command.Contains($"\"{Environment.ProcessPath}\"", StringComparison.OrdinalIgnoreCase))
            return StartupState.Disabled;
        using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey);
        return IsSwitchedOffInWindows(approved?.GetValue(ValueName) as byte[]) ? StartupState.BlockedByUser : StartupState.Enabled;
    }

    /// <summary>Task Manager and Windows settings write an odd first byte when the entry is switched off.</summary>
    public static bool IsSwitchedOffInWindows(byte[]? approved) => approved is { Length: > 0 } && (approved[0] & 1) == 1;

    private static StartupState Convert(StartupTaskState state) => state switch
    {
        StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy => StartupState.Enabled,
        StartupTaskState.DisabledByUser => StartupState.BlockedByUser,
        StartupTaskState.DisabledByPolicy => StartupState.BlockedByPolicy,
        _ => StartupState.Disabled
    };

    private static bool IsExpected(Exception e) =>
        e is COMException or IOException or UnauthorizedAccessException or SecurityException or ArgumentException or InvalidOperationException;

    private static bool HasPackageIdentity()
    {
        const int APPMODEL_ERROR_NO_PACKAGE = 15700;
        uint length = 0;
        return NativeMethods.GetCurrentPackageFullName(ref length, null) != APPMODEL_ERROR_NO_PACKAGE;
    }
}
