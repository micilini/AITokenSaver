using AITokenSaver.App.Models;
using AITokenSaver.App.Services;
using AITokenSaver.App.View.ProjectPanel;
using AITokenSaver.App.ViewModel.Commands;
using AITokenSaver.Core.Constants;
using AITokenSaver.Core.Diagnostics;
using AITokenSaver.Core.Services;
using AITokenSaver.Core.Watcher;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace AITokenSaver.App.ViewModel
{
    public class DashboardControlVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string p) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        private MainWindowVM _mainWindowVM;

        public AddProjectCommand AddProjectCommand { get; set; }

        private string _projectCount = "0";
        public string ProjectCount
        {
            get => _projectCount;
            set { _projectCount = value; OnPropertyChanged(nameof(ProjectCount)); }
        }

        private string _totalTokensSaved = "0";
        public string TotalTokensSaved
        {
            get => _totalTokensSaved;
            set { _totalTokensSaved = value; OnPropertyChanged(nameof(TotalTokensSaved)); }
        }

        private string _averageSavings = "0%";
        public string AverageSavings
        {
            get => _averageSavings;
            set { _averageSavings = value; OnPropertyChanged(nameof(AverageSavings)); }
        }

        public ObservableCollection<ProjectModel> Projects { get; set; }

        private readonly Dictionary<int, ProjectWatcher> _watchers = new();
        private readonly object _indexLock = new();
        private DispatcherTimer _refreshTimer;

        public DashboardControlVM(MainWindowVM mainWindowVM)
        {
            _mainWindowVM = mainWindowVM;
            AddProjectCommand = new AddProjectCommand(this);

            LoadProjectsFromDatabase();
            StartWatchersForActiveProjects();

            _refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30)
            };
            _refreshTimer.Tick += (s, e) => RefreshAllProjectTimestamps();
            _refreshTimer.Start();
        }

        private void LoadProjectsFromDatabase()
        {
            var dbProjects = DatabaseHelper.Read<ProjectModel>();
            Projects = new ObservableCollection<ProjectModel>(dbProjects);
            PurgeOrphanedProjects();
            RecalculateMetrics();
        }

        private void RecalculateMetrics()
        {
            ProjectCount = Projects.Count.ToString();

            long totalSaved = 0;
            double totalPercent = 0;
            int projectsWithData = 0;

            foreach (var p in Projects)
            {
                totalSaved += p.TotalTokensSaved;
                if (p.AverageSavingsPercent > 0)
                {
                    totalPercent += p.AverageSavingsPercent;
                    projectsWithData++;
                }
            }

            TotalTokensSaved = totalSaved.ToString("N0");
            AverageSavings = projectsWithData > 0
                ? $"{(totalPercent / projectsWithData):N0}%"
                : "0%";

            if (Projects.Count > 0 && Projects.All(p => !p.IsWatcherActive))
                _mainWindowVM.StatusText = "All watchers paused";
            else
                _mainWindowVM.StatusText = $"{Projects.Count} projects monitored";
        }

        private void RefreshAllProjectTimestamps()
        {
            foreach (var project in Projects)
                project.NotifyLastIndexedTextChanged();
        }

        public void AddProject()
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog();
            dialog.Description = "Select a project folder to index";
            dialog.UseDescriptionForTitle = true;

            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;

            string selectedPath = dialog.SelectedPath;
            string folderName = Path.GetFileName(selectedPath);

            foreach (var existing in Projects)
            {
                if (string.Equals(existing.FolderPath, selectedPath, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show($"The project '{folderName}' is already added.",
                        "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }

            var project = new ProjectModel
            {
                Name = folderName,
                FolderPath = selectedPath,
                Languages = "Detecting...",
                Status = "none",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            DatabaseHelper.Insert(project);

            var allProjects = DatabaseHelper.Read<ProjectModel>();
            var savedProject = allProjects.LastOrDefault(p => p.FolderPath == selectedPath);

            if (savedProject != null)
            {
                Projects.Add(savedProject);
                RecalculateMetrics();
                IndexProjectAsync(savedProject);
            }
        }

        public async void IndexProjectAsync(ProjectModel project)
        {
            project.Status = "indexing";
            project.UpdatedAt = DateTime.UtcNow;
            RefreshProjectInList(project);

            var dbPath = GetIndexDbPath(project.Id);

            try
            {
                int filesResult = 0, symbolsResult = 0;
                string languagesResult = "";

                await Task.Run(() =>
                {
                    lock (_indexLock)
                    {
                        var settings = LoadUserSettings();
                        var extensions = ParseExtensions(settings.IndexExtensions);
                        var ignoreDirs = ParseIgnoreDirs(settings.IgnoreDirs);

                        var activePacks = ((App)System.Windows.Application.Current).PackManager.LoadActivePacks();
                        using var orchestrator = new IndexingOrchestrator(project.FolderPath, dbPath, activePacks);
                        var (files, symbols, elapsed) = orchestrator.IndexProject(
                            extensions: extensions,
                            ignoreDirs: ignoreDirs,
                            maxFileSizeKb: settings.MaxFileSizeKb);
                        var (totalFiles, totalSymbols, byLanguage) = orchestrator.GetStats();

                        filesResult = totalFiles;
                        symbolsResult = totalSymbols;
                        languagesResult = string.Join(", ", byLanguage.Keys.Take(3));
                    }
                });

                project.TotalFiles = filesResult;
                project.TotalSymbols = symbolsResult;
                project.Languages = string.IsNullOrEmpty(languagesResult) ? "No code files" : languagesResult;
                project.Status = "indexed";
                project.LastIndexedAt = DateTime.Now;
                project.UpdatedAt = DateTime.UtcNow;

                DatabaseHelper.Update(project);

                RefreshProjectInList(project);
                RecalculateMetrics();

                StartWatcher(project);

                
                Application.Current.Dispatcher.Invoke(() =>
                {
                    if (_mainWindowVM.MainContent is ProjectPanelControl panel
                        && panel.DataContext is ProjectPanelControlVM vm)
                    {
                        vm.RefreshActiveTab();
                    }
                });
            }
            catch (Exception ex)
            {
                project.Status = "none";
                RefreshProjectInList(project);

                MessageBox.Show($"Error indexing {project.Name}: {ex.Message}",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        
        
        
        
        
        private void PurgeOrphanedProjects()
        {
            var orphans = Projects
                .Where(p => !Directory.Exists(p.FolderPath))
                .ToList();

            if (orphans.Count == 0) return;

            foreach (var project in orphans)
            {
                try
                {
                    
                    StopWatcher(project.Id);

                    
                    var indexDir = Path.GetDirectoryName(GetIndexDbPath(project.Id));
                    if (indexDir != null && Directory.Exists(indexDir))
                    {
                        try { Directory.Delete(indexDir, true); }
                        catch { }
                    }

                    
                    DatabaseHelper.Delete(project);

                    
                    Projects.Remove(project);
                }
                catch { }
            }
        }

        public async void RemoveProject(ProjectModel project)
        {
            var result = MessageBox.Show(
                $"Remove '{project.Name}' from AITokenSaver?\n\nThis will delete the index but NOT your project files.",
                "AITokenSaver — Confirm removal",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            StopWatcher(project.Id);

            await Task.Delay(300);

            var indexDir = Path.GetDirectoryName(GetIndexDbPath(project.Id));
            if (indexDir != null && Directory.Exists(indexDir))
            {
                try { Directory.Delete(indexDir, true); }
                catch { }
            }

            DatabaseHelper.Delete(project);

            Projects.Remove(project);
            RecalculateMetrics();
        }

        private void StartWatchersForActiveProjects()
        {
            foreach (var project in Projects)
            {
                if (project.Status == "indexed" && project.IsWatcherActive
                    && Directory.Exists(project.FolderPath))
                {
                    StartWatcher(project);
                }
            }
        }

        public void StartWatcher(ProjectModel project)
        {
            StopWatcher(project.Id);

            if (!Directory.Exists(project.FolderPath))
                return;

            var settings = LoadUserSettings();
            var extensions = ParseExtensions(settings.IndexExtensions);

            var watcher = new ProjectWatcher(
                project.FolderPath,
                extensions,
                settings.WatcherDebounceMs);

            watcher.OnFilesChanged += (changedFiles) =>
            {
                _ = Task.Run(() =>
                {
                    lock (_indexLock)
                    {
                        try
                        {
                            var dbPath = GetIndexDbPath(project.Id);
                            var activePacks = ((App)System.Windows.Application.Current).PackManager.LoadActivePacks();
                            var watcherSettings = LoadUserSettings();
                            using var orchestrator = new IndexingOrchestrator(project.FolderPath, dbPath, activePacks);
                            var (files, symbols, elapsed) = orchestrator.IndexProject(
                                extensions: ParseExtensions(watcherSettings.IndexExtensions),
                                ignoreDirs: ParseIgnoreDirs(watcherSettings.IgnoreDirs),
                                maxFileSizeKb: watcherSettings.MaxFileSizeKb);
                            var (totalFiles, totalSymbols, byLanguage) = orchestrator.GetStats();

                            var changedFilesCount = changedFiles?.Count ?? 0;
                            var shouldNotify = AreReindexNotificationsEnabled();

                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                project.TotalFiles = totalFiles;
                                project.TotalSymbols = totalSymbols;
                                project.LastIndexedAt = DateTime.Now;
                                project.UpdatedAt = DateTime.UtcNow;
                                DatabaseHelper.Update(project);
                                RefreshProjectInList(project);

                                if (shouldNotify)
                                {
                                    ((App)Application.Current)
                                        .WatcherNotificationService
                                        .RegisterProjectActivity(project.Id, changedFilesCount);
                                }
                            });
                        }
                        catch
                        {
                        }
                    }
                });
            };

            watcher.Start();
            _watchers[project.Id] = watcher;
        }

        private bool AreReindexNotificationsEnabled()
        {
            try
            {
                var settings = DatabaseHelper.QuerySingle<SettingsModel>(
                    "SELECT * FROM Settings WHERE Id = ?", 1);

                return settings?.ShowNotificationOnReindex ?? true;
            }
            catch
            {
                return true;
            }
        }

        public void StopWatcher(int projectId)
        {
            if (_watchers.TryGetValue(projectId, out var watcher))
            {
                watcher.Dispose();
                _watchers.Remove(projectId);
            }
        }

        public int GetProjectCount()
        {
            return Projects?.Count ?? 0;
        }

        public long GetTotalTokensSaved()
        {
            return Projects?.Sum(p => p.TotalTokensSaved) ?? 0;
        }

        public bool AreAllWatchersPaused()
        {
            if (Projects == null || Projects.Count == 0)
                return false;

            return Projects.All(p => !p.IsWatcherActive);
        }

        
        
        
        public void TriggerReindexAll()
        {
            var projects = DatabaseHelper.Read<ProjectModel>()
                .Where(p => p.Status == "indexed")
                .ToList();

            foreach (var project in projects)
                IndexProjectAsync(project);
        }

        public void PauseAllWatchers()
        {
            foreach (var watcher in _watchers.Values)
                watcher.Dispose();

            _watchers.Clear();

            var affectedProjects = Projects.ToList();

            foreach (var project in affectedProjects)
            {
                if (!project.IsWatcherActive)
                    continue;

                project.IsWatcherActive = false;
                project.UpdatedAt = DateTime.UtcNow;
                DatabaseHelper.Update(project);
                RefreshProjectInList(project);
            }

            RecalculateMetrics();
        }

        public void ResumeAllWatchers()
        {
            var affectedProjects = Projects.ToList();

            foreach (var project in affectedProjects)
            {
                if (project.Status == "indexed" && !project.IsWatcherActive
                    && Directory.Exists(project.FolderPath))
                {
                    project.IsWatcherActive = true;
                    project.UpdatedAt = DateTime.UtcNow;
                    DatabaseHelper.Update(project);
                    RefreshProjectInList(project);

                    IndexProjectAsync(project);
                }
            }

            RecalculateMetrics();
        }

        public void StopAllWatchers()
        {
            _refreshTimer?.Stop();
            foreach (var watcher in _watchers.Values)
                watcher.Dispose();
            _watchers.Clear();
        }

        private void RefreshProjectInList(ProjectModel project)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var existing = Projects.FirstOrDefault(p => p.Id == project.Id);
                if (existing == null) return;

                if (ReferenceEquals(existing, project))
                {
                    existing.ForceNotifyAll();
                    return;
                }

                existing.Status = project.Status;
                existing.LastIndexedAt = project.LastIndexedAt;
                existing.TotalFiles = project.TotalFiles;
                existing.TotalSymbols = project.TotalSymbols;
                existing.TotalQueries = project.TotalQueries;
                existing.TotalTokensSaved = project.TotalTokensSaved;
                existing.Languages = project.Languages;
                existing.IsWatcherActive = project.IsWatcherActive;
                existing.UpdatedAt = project.UpdatedAt;
            });
        }


        private static Models.SettingsModel LoadUserSettings()
        {
            try
            {
                return Services.DatabaseHelper.QuerySingle<Models.SettingsModel>(
                    "SELECT * FROM Settings WHERE Id = ?", 1)
                    ?? new Models.SettingsModel();
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("DashboardControlVM.LoadUserSettings", ex);
                return new Models.SettingsModel();
            }
        }

        
        
        
        private static HashSet<string> ParseExtensions(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return AppConstants.DefaultIndexExtensions;

            return raw.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Trim().ToLowerInvariant())
                .Where(e => e.StartsWith('.'))
                .ToHashSet();
        }

        
        
        
        private static HashSet<string> ParseIgnoreDirs(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return AppConstants.DefaultIgnoreDirs;

            return raw.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(d => d.Trim())
                .Where(d => !string.IsNullOrEmpty(d))
                .ToHashSet();
        }

        private string GetIndexDbPath(int projectId)
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AITokenSaver", "Indexes", projectId.ToString(), "index.db");
        }
    }
}