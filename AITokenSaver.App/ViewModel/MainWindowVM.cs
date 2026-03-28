using AITokenSaver.App.Models;
using AITokenSaver.App.Services;
using AITokenSaver.App.View.Components;
using AITokenSaver.App.View.Dashboard;
using AITokenSaver.App.View.Main;
using AITokenSaver.App.View.ProjectPanel;
using AITokenSaver.Core.Models;
using System.ComponentModel;
using System.Windows;

namespace AITokenSaver.App.ViewModel
{
    public class MainWindowVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string p) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public MainWindow MainWindow { get; set; }

        private object _headerContent;
        public object HeaderContent
        {
            get => _headerContent;
            set { _headerContent = value; OnPropertyChanged(nameof(HeaderContent)); }
        }

        private object _mainContent;
        public object MainContent
        {
            get => _mainContent;
            set { _mainContent = value; OnPropertyChanged(nameof(MainContent)); }
        }

        private string _statusText = "Loading...";
        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(nameof(StatusText)); }
        }

        private string _versionText = "v1.0.0";
        public string VersionText
        {
            get => _versionText;
            set { _versionText = value; OnPropertyChanged(nameof(VersionText)); }
        }

        private DashboardControl _dashboardControl;
        private DashboardControlVM _dashboardVM;

        public MainWindowVM(MainWindow mainWindow)
        {
            MainWindow = mainWindow;
            VersionText = $"v{((App)Application.Current).ApplicationVersion}";

            HeaderContent = new HeaderControl(this);

            _dashboardControl = new DashboardControl(this);
            _dashboardVM = (DashboardControlVM)_dashboardControl.DataContext;
            MainContent = _dashboardControl;

            MainWindow.Closing += (s, e) =>
            {
                _dashboardVM?.StopAllWatchers();
            };
        }

        public void NavigateToProject(ProjectModel project)
        {
            var projectPanel = new ProjectPanelControl(this, project);
            MainContent = projectPanel;
            StatusText = $"Project: {project.Name}";
        }

        public void NavigateToDashboard()
        {
            _dashboardControl = new DashboardControl(this);
            _dashboardVM = (DashboardControlVM)_dashboardControl.DataContext;
            MainContent = _dashboardControl;
        }

        public void OpenSettings()
        {
            var settingsWindow = new View.Settings.SettingsWindow();
            settingsWindow.Owner = MainWindow;
            settingsWindow.ShowDialog();
        }

        public void OpenPacks()
        {
            var packsWindow = new View.Settings.PacksWindow();
            packsWindow.Owner = MainWindow;
            packsWindow.ShowDialog();
        }

        public void StopWatcherForProject(int projectId)
        {
            _dashboardVM?.StopWatcher(projectId);
        }

        public void StartWatcherForProject(ProjectModel project)
        {
            _dashboardVM?.StartWatcher(project);
        }

        public void PauseAllWatchers()
        {
            _dashboardVM?.PauseAllWatchers();
        }

        public void ResumeAllWatchers()
        {
            _dashboardVM?.ResumeAllWatchers();
        }

        
        
        
        public void ReindexAllProjects()
        {
            _dashboardVM?.TriggerReindexAll();
        }

        public TrayPipeResponseModel BuildTraySummaryResponse()
        {
            var projects = _dashboardVM?.Projects?.ToList() ?? DatabaseHelper.Read<ProjectModel>();

            return new TrayPipeResponseModel
            {
                Success = true,
                Message = "OK",
                ProjectCount = projects.Count,
                TotalTokensSaved = projects.Sum(p => p.TotalTokensSaved),
                WatchersPaused = projects.Count > 0 && projects.All(p => !p.IsWatcherActive)
            };
        }
    }
}