using AITokenSaver.Core.Constants;
using System.IO;

namespace AITokenSaver.Core.Diagnostics
{
    public static class TrayDebugLog
    {
        private static readonly object _sync = new();

        public static bool IsEnabled { get; set; } = AppConstants.EnableTrayDebugLog;

        private static string LogFilePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AITokenSaver",
            "Logs",
            "tray-debug.log");

        public static void Write(string source, string message)
        {
            if (!IsEnabled)
                return;

            try
            {
                var directory = Path.GetDirectoryName(LogFilePath);
                if (!string.IsNullOrWhiteSpace(directory))
                    Directory.CreateDirectory(directory);

                var line =
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} | PID {Environment.ProcessId} | TID {Environment.CurrentManagedThreadId} | {source} | {message}{Environment.NewLine}";

                lock (_sync)
                {
                    File.AppendAllText(LogFilePath, line);
                }
            }
            catch
            {
            }
        }

        public static void WriteException(string source, Exception ex)
        {
            if (!IsEnabled)
                return;

            Write(source, $"EXCEPTION | {ex.GetType().Name} | {ex.Message}");
        }

        public static void Separator(string title)
        {
            if (!IsEnabled)
                return;

            Write("====", $"================ {title} ================");
        }
    }
}