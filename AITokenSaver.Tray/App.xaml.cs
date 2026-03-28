using AITokenSaver.Core.Diagnostics;
using AITokenSaver.Core.Models;
using AITokenSaver.Tray.Services;
using Hardcodet.Wpf.TaskbarNotification;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AITokenSaver.Tray
{
    public partial class App : Application
    {
        private Mutex? _mutex;
        private DispatcherTimer? _summaryTimer;
        private readonly NamedPipeClientService _pipeClient = new();

        private TaskbarIcon? _taskbarIcon;
        private ContextMenu? _contextMenu;
        private MenuItem? _summaryItem;
        private MenuItem? _pauseResumeItem;

        private bool _watchersPaused = false;
        private bool _isRefreshingSummary = false;
        private bool _isCheckingNotification = false;

        protected override void OnStartup(StartupEventArgs e)
        {
            TrayDebugLog.Separator("TRAY STARTUP");
            TrayDebugLog.Write("Tray.App", "OnStartup begin");

            bool createdNew;
            _mutex = new Mutex(true, @"Local\AITokenSaver.Tray", out createdNew);

            TrayDebugLog.Write("Tray.App", $"Mutex createdNew={createdNew}");

            if (!createdNew)
            {
                TrayDebugLog.Write("Tray.App", "Another tray instance already exists. Shutdown.");
                Shutdown();
                return;
            }

            base.OnStartup(e);

            _taskbarIcon = FindResource("AppTrayIcon") as TaskbarIcon;
            _contextMenu = FindResource("TrayMenu") as ContextMenu;

            TrayDebugLog.Write("Tray.App", $"TaskbarIcon loaded={_taskbarIcon != null}");
            TrayDebugLog.Write("Tray.App", $"ContextMenu loaded={_contextMenu != null}");

            if (_taskbarIcon == null)
                throw new InvalidOperationException("Resource 'AppTrayIcon' was not found.");

            if (_contextMenu == null)
                throw new InvalidOperationException("Resource 'TrayMenu' was not found.");

            _summaryItem = FindMenuItemByName(_contextMenu, "TraySummaryMenuItem");
            _pauseResumeItem = FindMenuItemByName(_contextMenu, "TrayPauseResumeMenuItem");

            TrayDebugLog.Write("Tray.App", $"SummaryItem found={_summaryItem != null}");
            TrayDebugLog.Write("Tray.App", $"PauseResumeItem found={_pauseResumeItem != null}");

            StartSummaryTimer();
            _ = RefreshSummaryAsync();

            TrayDebugLog.Write("Tray.App", "OnStartup end");
        }

        protected override void OnExit(ExitEventArgs e)
        {
            TrayDebugLog.Write("Tray.App", "OnExit begin");

            _summaryTimer?.Stop();
            _summaryTimer = null;

            _taskbarIcon?.Dispose();
            _taskbarIcon = null;

            try
            {
                _mutex?.ReleaseMutex();
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("Tray.App", ex);
            }

            _mutex?.Dispose();
            _mutex = null;

            TrayDebugLog.Write("Tray.App", "OnExit end");

            base.OnExit(e);
        }

        private MenuItem? FindMenuItemByName(ContextMenu menu, string name)
        {
            foreach (var item in menu.Items)
            {
                if (item is MenuItem menuItem && menuItem.Name == name)
                    return menuItem;
            }

            return null;
        }

        private void TaskbarIcon_LeftMouseUp(object sender, RoutedEventArgs e)
        {
            TrayDebugLog.Write("Tray.App", "TaskbarIcon_LeftMouseUp fired");
        }

        private void TaskbarIcon_RightMouseUp(object sender, RoutedEventArgs e)
        {
            TrayDebugLog.Write("Tray.App", "TaskbarIcon_RightMouseUp fired");
        }

        private async void TrayMenu_Opened(object sender, RoutedEventArgs e)
        {
            TrayDebugLog.Write("Tray.App", "TrayMenu_Opened fired");
            await RefreshSummaryAsync();
        }

        private async void TaskbarIcon_DoubleClick(object sender, RoutedEventArgs e)
        {
            TrayDebugLog.Write("Tray.App", "TaskbarIcon_DoubleClick fired");

            var response = await _pipeClient.SendAsync("open-dashboard");

            TrayDebugLog.Write("Tray.App",
                $"DoubleClick response success={response.Success} message={response.Message}");

            if (!response.Success)
            {
                TrayDebugLog.Write("Tray.App", "App unreachable — attempting to relaunch");
                TryRelaunchApp();
            }
        }

        private async void TaskbarIcon_TrayBalloonTipClicked(object sender, RoutedEventArgs e)
        {
            TrayDebugLog.Write("Tray.App", "TaskbarIcon_TrayBalloonTipClicked fired");
            await _pipeClient.SendAsync("open-dashboard");
        }

        private async void OpenDashboardItem_Click(object sender, RoutedEventArgs e)
        {
            TrayDebugLog.Write("Tray.App", "OpenDashboardItem_Click fired");

            var response = await _pipeClient.SendAsync("open-dashboard");

            TrayDebugLog.Write("Tray.App",
                $"OpenDashboardItem response success={response.Success} message={response.Message}");

            if (!response.Success)
            {
                TrayDebugLog.Write("Tray.App", "App unreachable — attempting to relaunch");
                TryRelaunchApp();
            }
        }

        private async void PauseResumeItem_Click(object sender, RoutedEventArgs e)
        {
            TrayDebugLog.Write("Tray.App",
                $"PauseResumeItem_Click fired watchersPaused={_watchersPaused}");

            TrayPipeResponseModel response;

            if (_watchersPaused)
            {
                response = await _pipeClient.SendAsync("resume-all-watchers");
                TrayDebugLog.Write("Tray.App",
                    $"Resume response success={response.Success} message={response.Message}");
            }
            else
            {
                response = await _pipeClient.SendAsync("pause-all-watchers");
                TrayDebugLog.Write("Tray.App",
                    $"Pause response success={response.Success} message={response.Message}");
            }

            await RefreshSummaryAsync();
        }

        private async void ReindexAllItem_Click(object sender, RoutedEventArgs e)
        {
            TrayDebugLog.Write("Tray.App", "ReindexAllItem_Click fired");

            var response = await _pipeClient.SendAsync("reindex-all");

            TrayDebugLog.Write("Tray.App",
                $"ReindexAll response success={response.Success} message={response.Message}");

            if (_taskbarIcon != null && response.Success)
            {
                _taskbarIcon.ShowBalloonTip(
                    "Re-indexing started",
                    "All indexed projects are being updated in the background.",
                    BalloonIcon.Info);
            }
        }

        private async void QuitItem_Click(object sender, RoutedEventArgs e)
        {
            TrayDebugLog.Write("Tray.App", "QuitItem_Click fired");

            var response = await _pipeClient.SendAsync("quit-app");

            TrayDebugLog.Write("Tray.App",
                $"Quit response success={response.Success} message={response.Message}");

            Shutdown();
        }

        private void StartSummaryTimer()
        {
            TrayDebugLog.Write("Tray.App", "StartSummaryTimer");

            _summaryTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };

            _summaryTimer.Tick += async (_, __) =>
            {
                TrayDebugLog.Write("Tray.App", "Summary timer tick");
                await RefreshSummaryAsync();
                await CheckPendingNotificationAsync();
            };

            _summaryTimer.Start();
        }

        private async Task RefreshSummaryAsync()
        {
            if (_summaryItem == null || _pauseResumeItem == null)
            {
                TrayDebugLog.Write("Tray.App", "RefreshSummaryAsync aborted: menu items are null");
                return;
            }

            if (_isRefreshingSummary)
            {
                TrayDebugLog.Write("Tray.App", "RefreshSummaryAsync skipped: already running");
                return;
            }

            _isRefreshingSummary = true;
            TrayDebugLog.Write("Tray.App", "RefreshSummaryAsync begin");

            try
            {
                var response = await _pipeClient.SendAsync("get-dashboard-summary");

                TrayDebugLog.Write("Tray.App",
                    $"Summary response success={response.Success} message={response.Message} projects={response.ProjectCount} tokens={response.TotalTokensSaved} paused={response.WatchersPaused}");

                if (!response.Success)
                {
                    _summaryItem.Header = "App offline / starting...";

                    if (_taskbarIcon != null)
                        _taskbarIcon.ToolTipText = "AITokenSaver - Offline";

                    return;
                }

                var projectsText = response.ProjectCount == 1
                    ? "1 project"
                    : $"{response.ProjectCount} projects";

                var tokensText = $"{FormatCompactNumber(response.TotalTokensSaved)} tokens saved";
                var summaryText = $"{projectsText} / {tokensText}";

                _summaryItem.Header = summaryText;

                if (_taskbarIcon != null)
                    _taskbarIcon.ToolTipText = $"AITokenSaver - {summaryText}";

                _watchersPaused = response.WatchersPaused;
                _pauseResumeItem.Header = _watchersPaused
                    ? "Resume all watchers"
                    : "Pause all watchers";
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("Tray.App", ex);

                _summaryItem.Header = "App offline / starting...";

                if (_taskbarIcon != null)
                    _taskbarIcon.ToolTipText = "AITokenSaver - Offline";
            }
            finally
            {
                _isRefreshingSummary = false;
                TrayDebugLog.Write("Tray.App", "RefreshSummaryAsync end");
            }
        }

        private async Task CheckPendingNotificationAsync()
        {
            if (_taskbarIcon == null || _isCheckingNotification)
                return;

            _isCheckingNotification = true;

            try
            {
                var response = await _pipeClient.SendAsync("get-pending-notification");

                TrayDebugLog.Write("Tray.App",
                    $"Notification poll success={response.Success} pending={response.HasPendingNotification} message={response.Message}");

                if (!response.Success || !response.HasPendingNotification)
                    return;

                _taskbarIcon.ShowBalloonTip(
                    response.NotificationTitle,
                    response.NotificationBody,
                    BalloonIcon.Info);
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("Tray.App", ex);
            }
            finally
            {
                _isCheckingNotification = false;
            }
        }

        private string FormatCompactNumber(long value)
        {
            if (value >= 1_000_000)
                return $"{value / 1_000_000d:0.#}M";

            if (value >= 1_000)
                return $"{value / 1_000d:0.#}K";

            return value.ToString("N0");
        }

        private void TryRelaunchApp()
        {
            try
            {
                var existing = System.Diagnostics.Process.GetProcessesByName("AITokenSaver");
                TrayDebugLog.Write("Tray.App", $"TryRelaunchApp: found {existing.Length} AITokenSaver process(es)");

                foreach (var p in existing)
                {
                    TrayDebugLog.Write("Tray.App", $"  PID={p.Id} HasExited={p.HasExited} MainModule={SafeGetModuleName(p)}");
                    p.Dispose();
                }

                if (existing.Length > 0)
                {
                    TrayDebugLog.Write("Tray.App", "App process found but pipe is dead — skipping relaunch");
                    return;
                }

                var appExePath = ResolveAppExecutablePath();

                TrayDebugLog.Write("Tray.App", $"ResolveAppExecutablePath baseDir={AppContext.BaseDirectory}");
                TrayDebugLog.Write("Tray.App", $"ResolveAppExecutablePath result={appExePath ?? "(null)"}");

                if (string.IsNullOrWhiteSpace(appExePath) || !System.IO.File.Exists(appExePath))
                {
                    TrayDebugLog.Write("Tray.App", "App executable not found. Candidates tried:");
                    foreach (var c in GetAppCandidatePaths())
                        TrayDebugLog.Write("Tray.App", $"  {c} exists={System.IO.File.Exists(c)}");
                    return;
                }

                TrayDebugLog.Write("Tray.App", $"Relaunching App from: {appExePath}");

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = appExePath,
                    UseShellExecute = true,
                    WorkingDirectory = System.IO.Path.GetDirectoryName(appExePath)
                });
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("Tray.App", ex);
            }
        }

        private static string SafeGetModuleName(System.Diagnostics.Process p)
        {
            try { return p.MainModule?.FileName ?? "(unknown)"; }
            catch { return "(access denied)"; }
        }

        private static List<string> GetAppCandidatePaths()
        {
            var baseDir = AppContext.BaseDirectory;
            var candidates = new List<string>
            {
                System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, @"..\App\AITokenSaver.exe")),
                System.IO.Path.Combine(baseDir, "AITokenSaver.exe"),
            };

            var solutionRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, @"..\..\..\..\"));
            var appBinDir = System.IO.Path.Combine(solutionRoot, "AITokenSaver.App", "bin");

            if (System.IO.Directory.Exists(appBinDir))
            {
                foreach (var config in new[] { "Debug", "Release" })
                {
                    var configDir = System.IO.Path.Combine(appBinDir, config);
                    if (!System.IO.Directory.Exists(configDir)) continue;

                    try
                    {
                        foreach (var tfmDir in System.IO.Directory.GetDirectories(configDir, "net8.0-windows*"))
                        {
                            var candidate = System.IO.Path.Combine(tfmDir, "AITokenSaver.exe");
                            candidates.Add(candidate);
                        }
                    }
                    catch { }
                }
            }

            return candidates;
        }

        private static string? ResolveAppExecutablePath()
        {
            return GetAppCandidatePaths().FirstOrDefault(System.IO.File.Exists);
        }
    }
}