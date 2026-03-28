using AITokenSaver.App.Models;
using AITokenSaver.App.Services;
using AITokenSaver.App.ViewModel;
using AITokenSaver.Core.Diagnostics;
using AITokenSaver.Core.Models;
using SQLite;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace AITokenSaver.App
{
    public partial class App : Application, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private static Mutex _appMutex;

        private NamedPipeServerService? _trayPipeServer;
        private TrayProcessService? _trayProcessService;

        public WatcherNotificationService WatcherNotificationService { get; } = new();

        
        public AITokenSaver.Core.Packs.PackManager PackManager { get; } = new();
        public bool IsTrayForcedShutdown { get; set; }
        public MainWindowVM? MainWindowViewModel { get; set; }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            TrayDebugLog.Separator("APP STARTUP");
            TrayDebugLog.Write("App", "OnStartup begin");

            string appName = @"Local\AITokenSaver";
            bool createdNew;

            _appMutex = new Mutex(true, appName, out createdNew);

            TrayDebugLog.Write("App", $"Mutex createdNew={createdNew}");

            if (!createdNew)
            {
                TrayDebugLog.Write("App", "Another app instance already exists. Exiting.");
                Environment.Exit(0);
                return;
            }

            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            CreateApplicationFolderIfNeeded("AITokenSaver");
            TrayDebugLog.Write("App", "Application folders ensured");

            ConfigureTrayPipeServer();
            _trayPipeServer?.Start();

            base.OnStartup(e);

            _trayProcessService = new TrayProcessService();
            _trayProcessService.StartTrayIfNeeded();

            TrayDebugLog.Write("App", "OnStartup end");
        }

        protected override void OnExit(ExitEventArgs e)
        {
            TrayDebugLog.Write("App", "OnExit begin");

            _trayPipeServer?.Dispose();
            _trayPipeServer = null;

            if (!IsTrayForcedShutdown)
            {
                TrayDebugLog.Write("App", "OnExit — not a tray shutdown, killing Tray process");
                KillTrayProcess();
            }

            try
            {
                _appMutex?.ReleaseMutex();
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("App", ex);
            }

            _appMutex = null;

            TrayDebugLog.Write("App", "OnExit end");

            base.OnExit(e);
        }

        private static void KillTrayProcess()
        {
            try
            {
                foreach (var proc in System.Diagnostics.Process.GetProcessesByName("AITokenSaverTray"))
                {
                    TrayDebugLog.Write("App", $"Killing Tray process PID={proc.Id}");
                    proc.Kill();
                    proc.Dispose();
                }
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("App", ex);
            }
        }

        private void ConfigureTrayPipeServer()
        {
            TrayDebugLog.Write("App", "ConfigureTrayPipeServer");

            _trayPipeServer = new NamedPipeServerService();

            _trayPipeServer.GetDashboardSummaryHandler = BuildTraySummaryResponse;
            _trayPipeServer.ReindexAllHandler = BuildReindexAllResponse;
            _trayPipeServer.GetPendingNotificationHandler = BuildPendingNotificationResponse;
            _trayPipeServer.OpenDashboardHandler = RestoreMainWindowFromTray;
            _trayPipeServer.PauseAllWatchersHandler = PauseAllWatchersFromTray;
            _trayPipeServer.ResumeAllWatchersHandler = ResumeAllWatchersFromTray;
            _trayPipeServer.QuitApplicationHandler = QuitApplicationFromTray;
        }

        private TrayPipeResponseModel BuildTraySummaryResponse()
        {
            TrayDebugLog.Write("App", "BuildTraySummaryResponse begin");

            try
            {
                var response = Dispatcher.Invoke(() =>
                {
                    if (MainWindowViewModel != null)
                    {
                        var vmResponse = MainWindowViewModel.BuildTraySummaryResponse();

                        TrayDebugLog.Write("App",
                            $"BuildTraySummaryResponse from VM success={vmResponse.Success} projects={vmResponse.ProjectCount} tokens={vmResponse.TotalTokensSaved} paused={vmResponse.WatchersPaused}");

                        return vmResponse;
                    }

                    if (DBConnection == null)
                    {
                        return new TrayPipeResponseModel
                        {
                            Success = false,
                            Message = "App is still starting..."
                        };
                    }

                    var projects = DatabaseHelper.Read<ProjectModel>();

                    return new TrayPipeResponseModel
                    {
                        Success = true,
                        Message = "OK",
                        ProjectCount = projects.Count,
                        TotalTokensSaved = projects.Sum(p => p.TotalTokensSaved),
                        WatchersPaused = projects.Count > 0 && projects.All(p => !p.IsWatcherActive)
                    };
                });

                TrayDebugLog.Write("App",
                    $"BuildTraySummaryResponse end success={response.Success} message={response.Message}");

                return response;
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("App", ex);

                return new TrayPipeResponseModel
                {
                    Success = false,
                    Message = ex.Message
                };
            }
        }

        private TrayPipeResponseModel BuildReindexAllResponse()
        {
            try
            {
                var vm = MainWindowViewModel;
                if (vm == null)
                    return new TrayPipeResponseModel { Success = false, Message = "App not ready." };

                
                Dispatcher.InvokeAsync(() => vm.ReindexAllProjects());

                return new TrayPipeResponseModel
                {
                    Success = true,
                    Message = "Reindexing all projects in background."
                };
            }
            catch (Exception ex)
            {
                return new TrayPipeResponseModel { Success = false, Message = ex.Message };
            }
        }

        private TrayPipeResponseModel BuildPendingNotificationResponse()
        {
            try
            {
                return WatcherNotificationService.TryDequeuePendingNotification();
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("App", ex);

                return new TrayPipeResponseModel
                {
                    Success = false,
                    Message = ex.Message,
                    HasPendingNotification = false
                };
            }
        }

        private void RestoreMainWindowFromTray()
        {
            TrayDebugLog.Write("App", "RestoreMainWindowFromTray begin");

            Dispatcher.Invoke(() =>
            {
                var mainWindow = Current?.MainWindow as View.Main.MainWindow;
                TrayDebugLog.Write("App", $"MainWindow resolved={mainWindow != null}");

                if (mainWindow == null)
                    return;

                TrayDebugLog.Write("App",
                    $"Before restore visibility={mainWindow.Visibility} windowState={mainWindow.WindowState} showInTaskbar={mainWindow.ShowInTaskbar}");

                if (mainWindow.Visibility != Visibility.Visible)
                    mainWindow.Show();

                if (mainWindow.WindowState == WindowState.Minimized)
                    mainWindow.WindowState = WindowState.Normal;

                mainWindow.ShowInTaskbar = true;

                mainWindow.Topmost = true;
                mainWindow.Activate();
                mainWindow.Topmost = false;

                mainWindow.Focus();

                TrayDebugLog.Write("App",
                    $"After restore visibility={mainWindow.Visibility} windowState={mainWindow.WindowState} showInTaskbar={mainWindow.ShowInTaskbar}");
            });

            TrayDebugLog.Write("App", "RestoreMainWindowFromTray end");
        }

        private void PauseAllWatchersFromTray()
        {
            TrayDebugLog.Write("App", "PauseAllWatchersFromTray");

            Dispatcher.Invoke(() =>
            {
                MainWindowViewModel?.PauseAllWatchers();
            });
        }

        private void ResumeAllWatchersFromTray()
        {
            TrayDebugLog.Write("App", "ResumeAllWatchersFromTray");

            Dispatcher.Invoke(() =>
            {
                MainWindowViewModel?.ResumeAllWatchers();
            });
        }

        private void QuitApplicationFromTray()
        {
            TrayDebugLog.Write("App", "QuitApplicationFromTray");

            Dispatcher.Invoke(() =>
            {
                IsTrayForcedShutdown = true;
                Shutdown();
            });
        }

        public void CreateApplicationFolderIfNeeded(string appName)
        {
            string appFolderPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                appName
            );

            if (!Directory.Exists(appFolderPath))
            {
                Directory.CreateDirectory(appFolderPath);
            }

            string indexesFolderPath = Path.Combine(appFolderPath, "Indexes");
            if (!Directory.Exists(indexesFolderPath))
            {
                Directory.CreateDirectory(indexesFolderPath);
            }

            string logsFolderPath = Path.Combine(appFolderPath, "Logs");
            if (!Directory.Exists(logsFolderPath))
            {
                Directory.CreateDirectory(logsFolderPath);
            }

            string documentsRootPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                appName
            );

            if (!Directory.Exists(documentsRootPath))
            {
                Directory.CreateDirectory(documentsRootPath);
            }

            string backupsFolderPath = Path.Combine(documentsRootPath, "Backups");
            if (!Directory.Exists(backupsFolderPath))
            {
                Directory.CreateDirectory(backupsFolderPath);
            }
        }

        public string KeyDatabase = string.Empty;
        public string DatabaseFileName = "ats-data.db";
        public string ApplicationVersion = "1.0.0";
        public string ApplicationName = "AITokenSaver";

        public string DocumentsRootPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            ApplicationName
        );

        public string BackupsRootPath => Path.Combine(DocumentsRootPath, "Backups");

        public SQLiteConnection DBConnection { get; set; }

        private string currentView = "Dashboard";
        public string CurrentView
        {
            get => currentView;
            set
            {
                if (currentView != value)
                {
                    currentView = value;
                    OnPropertyChanged(nameof(CurrentView));
                }
            }
        }
    }
}