using System.IO;

namespace BlackScreensWPF;

/// <summary>Small log file, next to the preferences. Nothing is ever sent.</summary>
public static class Log
{
    private const int MaxFileSize = 256 * 1024;
    private const int MaxRecentLines = 60;
    private static readonly object sync = new();
    private static readonly Queue<string> recent = new();
    private static string? file;

    public static void Start(string logFile)
    {
        lock (sync)
        {
            file = logFile;
            try
            {
                if (File.Exists(file) && new FileInfo(file).Length > MaxFileSize)
                    File.Delete(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { file = null; }
        }
    }

    public static void Write(string message, Exception? error = null)
    {
        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {message}" + (error == null ? "" : Environment.NewLine + error);
        // The user folder contains the user name: hide it, testers share this text
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.Length > 0)
            line = line.Replace(home, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);

        lock (sync)
        {
            recent.Enqueue(line);
            while (recent.Count > MaxRecentLines)
                recent.Dequeue();
            if (file == null)
                return;
            try { File.AppendAllText(file, line + Environment.NewLine); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* a log failure must not stop the application */ }
        }
    }

    public static string[] Recent()
    {
        lock (sync)
            return recent.ToArray();
    }
}
