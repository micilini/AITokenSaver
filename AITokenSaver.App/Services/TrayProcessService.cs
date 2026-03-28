using System.Diagnostics;
using System.IO;

namespace AITokenSaver.App.Services
{
    public class TrayProcessService
    {
        public void StartTrayIfNeeded()
        {
            try
            {
                if (Process.GetProcessesByName("AITokenSaverTray").Any())
                    return;

                var trayExePath = ResolveTrayExecutablePath();
                if (string.IsNullOrWhiteSpace(trayExePath) || !File.Exists(trayExePath))
                    return;

                var startInfo = new ProcessStartInfo
                {
                    FileName = trayExePath,
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(trayExePath)
                };

                Process.Start(startInfo);
            }
            catch
            {
            }
        }

        private string? ResolveTrayExecutablePath()
        {
            var baseDir = AppContext.BaseDirectory;

            var candidates = new List<string>
            {
                Path.GetFullPath(Path.Combine(baseDir, @"..\Tray\AITokenSaverTray.exe")),

                Path.Combine(baseDir, "AITokenSaverTray.exe"),

                Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\AITokenSaver.Tray\bin\Debug\net8.0-windows\AITokenSaverTray.exe")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\AITokenSaver.Tray\bin\Release\net8.0-windows\AITokenSaverTray.exe"))
            };

            return candidates.FirstOrDefault(File.Exists);
        }
    }
}