using AITokenSaver.Core.Diagnostics;
using AITokenSaver.Core.Packs;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace AITokenSaver.App.ViewModel
{
    public class InstalledPackVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string p) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Version { get; set; } = "";
        public string Author { get; set; } = "";
        public string Languages { get; set; } = "";
        public string Provides { get; set; } = "";

        private bool _isEnabled;
        public bool IsEnabled
        {
            get => _isEnabled;
            set { _isEnabled = value; OnPropertyChanged(nameof(IsEnabled)); OnPropertyChanged(nameof(StatusLabel)); OnPropertyChanged(nameof(ToggleLabel)); }
        }

        public string StatusLabel => IsEnabled ? "Active" : "Disabled";
        public string ToggleLabel => IsEnabled ? "Disable" : "Enable";
    }

    public class PacksWindowVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string p) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        private readonly Window _window;
        private readonly PackManager _packManager;

        public ObservableCollection<InstalledPackVM> InstalledPacks { get; } = new();

        public ICommand ImportPackCommand { get; }
        public ICommand TogglePackCommand { get; }
        public ICommand RemovePackCommand { get; }
        public ICommand CloseCommand { get; }

        private string _statusMessage = "";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(nameof(StatusMessage)); OnPropertyChanged(nameof(HasStatusMessage)); }
        }

        public bool HasStatusMessage => !string.IsNullOrEmpty(_statusMessage);
        public bool HasPacks => InstalledPacks.Count > 0;
        public bool HasNoPacks => InstalledPacks.Count == 0;

        private bool _isImporting = false;
        private string? _lastImportedPackId;
        public bool IsImporting
        {
            get => _isImporting;
            set { _isImporting = value; OnPropertyChanged(nameof(IsImporting)); }
        }

        public PacksWindowVM(Window window)
        {
            _window = window;
            _packManager = ((App)Application.Current).PackManager;

            ImportPackCommand = new RelayCommand(ImportPack);
            TogglePackCommand = new RelayCommandParam(TogglePack);
            RemovePackCommand = new RelayCommandParam(RemovePack);
            CloseCommand = new RelayCommand(() => _window.Close());

            LoadPacks();
        }

        private void LoadPacks()
        {
            InstalledPacks.Clear();
            foreach (var (pack, enabled) in _packManager.ListPacks())
            {
                var provides = new List<string>();
                if (pack.ExtractionPatterns.Count > 0) provides.Add("extractors");
                if (pack.IntentRules.Count > 0) provides.Add("intent rules");
                if (pack.Scoring != null) provides.Add("scoring");

                InstalledPacks.Add(new InstalledPackVM
                {
                    Id = pack.Id,
                    Name = pack.Name,
                    Version = pack.Version,
                    Author = string.IsNullOrEmpty(pack.Author) ? "Unknown" : pack.Author,
                    Languages = pack.Languages.Count > 0
                        ? string.Join(", ", pack.Languages)
                        : "—",
                    Provides = provides.Count > 0
                        ? string.Join(", ", provides)
                        : "—",
                    IsEnabled = enabled,
                });
            }

            OnPropertyChanged(nameof(HasPacks));
            OnPropertyChanged(nameof(HasNoPacks));
        }

        private void ImportPack()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Import Language Pack",
                Filter = "AITokenSaver Pack (*.atspack)|*.atspack|All Files (*.*)|*.*",
                CheckFileExists = true,
            };

            if (dialog.ShowDialog(_window) != true) return;

            IsImporting = true;
            StatusMessage = "Validating and importing pack...";

            try
            {
                var (success, message, importedPackId) = _packManager.ImportPack(dialog.FileName);
                _lastImportedPackId = importedPackId;

                if (success)
                {
                    LoadPacks();

                    var result = MessageBox.Show(
                        $"{message}\n\nWould you like to re-index your projects now to activate the new pack?",
                        "Pack Imported", MessageBoxButton.YesNo, MessageBoxImage.Information);

                    if (result == MessageBoxResult.Yes)
                    {
                        
                        InvalidateAndReindex(_packManager.GetAffectedLanguages(
                            _lastImportedPackId ?? ""));
                        _window.Close();
                    }
                    else
                    {
                        StatusMessage = message;
                    }
                }
                else
                {
                    StatusMessage = "";
                    MessageBox.Show(
                        message,
                        "Pack Import Failed",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = "";
                MessageBox.Show(
                    $"Unexpected error during import:\n{ex.Message}",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsImporting = false;
            }
        }

        private void TogglePack(object? parameter)
        {
            if (parameter is not string packId) return;
            var item = InstalledPacks.FirstOrDefault(p => p.Id == packId);
            if (item == null) return;

            var languages = _packManager.GetAffectedLanguages(packId);

            if (item.IsEnabled)
                _packManager.DisablePack(packId);
            else
                _packManager.EnablePack(packId);

            item.IsEnabled = !item.IsEnabled;

            
            InvalidateAndReindex(languages);

            StatusMessage = item.IsEnabled
                ? $"Pack '{item.Name}' enabled — re-indexing affected projects..."
                : $"Pack '{item.Name}' disabled — re-indexing affected projects...";
        }

        private void RemovePack(object? parameter)
        {
            if (parameter is not string packId) return;
            var item = InstalledPacks.FirstOrDefault(p => p.Id == packId);
            if (item == null) return;

            var confirm = MessageBox.Show(
                $"Remove '{item.Name}'?\n\nThis will delete the pack and its data. Re-indexing will be needed.",
                "Remove Pack", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            
            var languages = _packManager.GetAffectedLanguages(packId);

            var (success, message) = _packManager.RemovePack(packId);
            if (success)
            {
                
                InvalidateAndReindex(languages);
                _window.Close();
            }
            else
            {
                MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        
        
        
        
        private void InvalidateAndReindex(List<string> languages)
        {
            if (languages.Count == 0) return;

            
            var projects = Services.DatabaseHelper.Read<Models.ProjectModel>()
                .Where(p => p.Status == "indexed")
                .ToList();

            foreach (var project in projects)
            {
                try
                {
                    var dbPath = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "AITokenSaver", "Indexes", project.Id.ToString(), "index.db");

                    if (!System.IO.File.Exists(dbPath)) continue;

                    using var db = new AITokenSaver.Core.Database.IndexDatabase(dbPath);
                    db.InvalidateHashesForLanguages(languages);
                }
                catch (Exception ex)
                {
                    TrayDebugLog.WriteException("PacksWindowVM.InvalidateHashes", ex);
                }
            }

            
            System.Windows.Application.Current.Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.ApplicationIdle,
                new Action(() =>
                {
                    try
                    {
                        ((App)System.Windows.Application.Current)
                            .MainWindowViewModel?.ReindexAllProjects();
                    }
                    catch (Exception ex)
                    {
                        TrayDebugLog.WriteException("PacksWindowVM.ReindexAll", ex);
                    }
                }));
        }

        private void TriggerReindexAll()
        {
            try
            {
                var app = (App)Application.Current;
                app.MainWindowViewModel?.ReindexAllProjects();
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("PacksWindowVM.TriggerReindexAll", ex);
            }
        }
    }

    
    public class RelayCommandParam : ICommand
    {
        private readonly Action<object?> _execute;
        public event EventHandler CanExecuteChanged;

        public RelayCommandParam(Action<object?> execute) { _execute = execute; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => _execute(parameter);
    }
}