using AITokenSaver.App.Models;
using AITokenSaver.App.Services;
using AITokenSaver.App.ViewModel;
using AITokenSaver.Core.Diagnostics;
using System.Windows;

namespace AITokenSaver.App.View.Main
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            var viewModel = new MainWindowVM(this);
            DataContext = viewModel;

            ((App)Application.Current).MainWindowViewModel = viewModel;

            StateChanged += MainWindow_StateChanged;
            Closing += MainWindow_Closing;
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            TrayDebugLog.Write("MainWindow",
                $"StateChanged windowState={WindowState} visibility={Visibility} showInTaskbar={ShowInTaskbar}");

            if (WindowState == WindowState.Minimized)
            {
                try
                {
                    var settings = DatabaseHelper.QuerySingle<SettingsModel>(
                        "SELECT * FROM Settings WHERE Id = ?", 1);

                    TrayDebugLog.Write("MainWindow",
                        $"MinimizeToTray setting loaded={(settings != null)} value={settings?.MinimizeToTray}");

                    if (settings != null && settings.MinimizeToTray)
                    {
                        ShowInTaskbar = false;
                        Hide();

                        TrayDebugLog.Write("MainWindow", "Window hidden to tray");
                    }
                }
                catch (Exception ex)
                {
                    TrayDebugLog.WriteException("MainWindow", ex);

                    ShowInTaskbar = false;
                    Hide();

                    TrayDebugLog.Write("MainWindow", "Window hidden to tray after exception");
                }
            }
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            var app = (App)Application.Current;

            TrayDebugLog.Write("MainWindow",
                $"Closing fired forcedShutdown={app.IsTrayForcedShutdown}");

            if (app.IsTrayForcedShutdown)
                return;

            try
            {
                var settings = DatabaseHelper.QuerySingle<SettingsModel>(
                    "SELECT * FROM Settings WHERE Id = ?", 1);

                TrayDebugLog.Write("MainWindow",
                    $"Closing settings loaded={(settings != null)} minimizeToTray={settings?.MinimizeToTray}");

                if (settings != null && settings.MinimizeToTray)
                {
                    e.Cancel = true;
                    WindowState = WindowState.Minimized;
                    ShowInTaskbar = false;
                    Hide();

                    TrayDebugLog.Write("MainWindow", "Closing canceled and redirected to tray");
                    return;
                }
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("MainWindow", ex);
            }

            TrayDebugLog.Write("MainWindow", "MinimizeToTray OFF — killing Tray process");
            KillTrayProcess();
        }

        private static void KillTrayProcess()
        {
            try
            {
                foreach (var proc in System.Diagnostics.Process.GetProcessesByName("AITokenSaverTray"))
                {
                    TrayDebugLog.Write("MainWindow", $"Killing Tray process PID={proc.Id}");
                    proc.Kill();
                    proc.Dispose();
                }
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("MainWindow", ex);
            }
        }
    }
}