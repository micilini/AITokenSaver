using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;

namespace AITokenSaver.App.ViewModel
{
    public class ExportToAiDialogVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string p) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        private readonly string _projectName;
        private readonly Window _owner;

        public string ProjectName => _projectName;

        

        private bool _exportAsZip = true;
        public bool ExportAsZip
        {
            get => _exportAsZip;
            set
            {
                _exportAsZip = value;
                OnPropertyChanged(nameof(ExportAsZip));
                OnPropertyChanged(nameof(ExportToFolder));
                DestinationPath = "";
            }
        }

        public bool ExportToFolder
        {
            get => !_exportAsZip;
            set => ExportAsZip = !value;
        }

        

        private bool _preserveStructure = true;
        public bool PreserveStructure
        {
            get => _preserveStructure;
            set
            {
                _preserveStructure = value;
                OnPropertyChanged(nameof(PreserveStructure));
                OnPropertyChanged(nameof(FlatStructure));
            }
        }

        public bool FlatStructure
        {
            get => !_preserveStructure;
            set => PreserveStructure = !value;
        }

        

        private string _destinationPath = "";
        public string DestinationPath
        {
            get => _destinationPath;
            set
            {
                _destinationPath = value;
                OnPropertyChanged(nameof(DestinationPath));
                OnPropertyChanged(nameof(IsValid));
            }
        }

        public bool IsValid => !string.IsNullOrWhiteSpace(_destinationPath);

        

        public ICommand BrowseCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand CancelCommand { get; }

        public ExportToAiDialogVM(string projectName, Window owner)
        {
            _projectName = projectName;
            _owner = owner;

            
            try
            {
                var settings = AITokenSaver.App.Services.DatabaseHelper.QuerySingle<AITokenSaver.App.Models.SettingsModel>(
                    "SELECT * FROM Settings WHERE Id = ?", 1);
                if (settings != null)
                {
                    _exportAsZip = settings.ExportPreferZip;
                    _preserveStructure = settings.ExportPreserveStructure;
                    _destinationPath = settings.ExportDefaultPath ?? "";
                }
            }
            catch { }

            BrowseCommand = new RelayCommand(Browse);
            ExportCommand = new ExportRelayCommand(Export, () => IsValid);
            CancelCommand = new RelayCommand(Cancel);
        }

        private void Browse()
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "AITokenSaver", "Exports");

            if (ExportAsZip)
            {
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Export as ZIP",
                    FileName = $"context-{_projectName}-{timestamp}.zip",
                    DefaultExt = ".zip",
                    Filter = "ZIP archive (*.zip)|*.zip",
                    InitialDirectory = Directory.Exists(defaultDir) ? defaultDir : null,
                };
                if (dlg.ShowDialog(_owner) == true)
                    DestinationPath = dlg.FileName;
            }
            else
            {
                var dlg = new System.Windows.Forms.FolderBrowserDialog
                {
                    Description = "Choose export folder",
                    UseDescriptionForTitle = true,
                    ShowNewFolderButton = true,
                    SelectedPath = Directory.Exists(defaultDir) ? defaultDir : "",
                };
                
                var helper = new System.Windows.Interop.WindowInteropHelper(_owner);
                if (dlg.ShowDialog(new Win32Window(helper.Handle)) == System.Windows.Forms.DialogResult.OK)
                    DestinationPath = dlg.SelectedPath;
            }
        }

        private void Export()
        {
            
            try
            {
                var settings = AITokenSaver.App.Services.DatabaseHelper.QuerySingle<AITokenSaver.App.Models.SettingsModel>(
                    "SELECT * FROM Settings WHERE Id = ?", 1);
                if (settings != null)
                {
                    settings.ExportPreferZip = _exportAsZip;
                    settings.ExportPreserveStructure = _preserveStructure;
                    settings.ExportDefaultPath = _destinationPath;
                    AITokenSaver.App.Services.DatabaseHelper.Update(settings);
                }
            }
            catch { }

            _owner.DialogResult = true;
            _owner.Close();
        }

        private void Cancel()
        {
            _owner.DialogResult = false;
            _owner.Close();
        }
    }

    internal class ExportRelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public ExportRelayCommand(Action execute, Func<bool> canExecute)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object parameter) => _canExecute();
        public void Execute(object parameter) => _execute();
    }

    internal class Win32Window : System.Windows.Forms.IWin32Window
    {
        public IntPtr Handle { get; }
        public Win32Window(IntPtr handle) { Handle = handle; }
    }
}