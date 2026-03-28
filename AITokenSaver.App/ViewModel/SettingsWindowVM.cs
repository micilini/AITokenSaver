using AITokenSaver.App.Models;
using AITokenSaver.App.Services;
using AITokenSaver.Core.Diagnostics;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace AITokenSaver.App.ViewModel
{
    public class SettingsWindowVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string p) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        private Window _window;
        private SettingsModel _settings;

        public ICommand SaveCommand { get; }

        public bool MinimizeToTray
        {
            get => _settings.MinimizeToTray;
            set { _settings.MinimizeToTray = value; OnPropertyChanged(nameof(MinimizeToTray)); }
        }

        public bool StartWithWindows
        {
            get => _settings.StartWithWindows;
            set { _settings.StartWithWindows = value; OnPropertyChanged(nameof(StartWithWindows)); }
        }

        public bool ShowNotificationOnReindex
        {
            get => _settings.ShowNotificationOnReindex;
            set { _settings.ShowNotificationOnReindex = value; OnPropertyChanged(nameof(ShowNotificationOnReindex)); }
        }

        public string IndexExtensions
        {
            get => _settings.IndexExtensions;
            set { _settings.IndexExtensions = value; OnPropertyChanged(nameof(IndexExtensions)); }
        }

        public string IgnoreDirs
        {
            get => _settings.IgnoreDirs;
            set { _settings.IgnoreDirs = value; OnPropertyChanged(nameof(IgnoreDirs)); }
        }

        public int MaxFileSizeKb
        {
            get => _settings.MaxFileSizeKb;
            set { _settings.MaxFileSizeKb = value; OnPropertyChanged(nameof(MaxFileSizeKb)); }
        }

        public int DefaultTokenBudget
        {
            get => _settings.DefaultTokenBudget;
            set { _settings.DefaultTokenBudget = value; OnPropertyChanged(nameof(DefaultTokenBudget)); }
        }

        public double BudgetBufferRatio
        {
            get => _settings.BudgetBufferRatio;
            set { _settings.BudgetBufferRatio = value; OnPropertyChanged(nameof(BudgetBufferRatio)); }
        }

        public SettingsWindowVM(Window window)
        {
            _window = window;
            SaveCommand = new RelayCommand(SaveSettings);

            try
            {
                _settings = DatabaseHelper.QuerySingle<SettingsModel>(
                    "SELECT * FROM Settings WHERE Id = ?", 1) ?? new SettingsModel();
            }
            catch
            {
                _settings = new SettingsModel();
            }
        }

        private void SaveSettings()
        {
            _settings.UpdatedAt = DateTime.UtcNow;
            DatabaseHelper.Update(_settings);

            
            ApplyStartWithWindows(_settings.StartWithWindows);

            MessageBox.Show("Settings saved successfully!",
                "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);
            _window.Close();
        }

        private void ApplyStartWithWindows(bool enable)
        {
            try
            {
                var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                if (key == null) return;

                if (enable)
                {
                    var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                    if (!string.IsNullOrEmpty(exePath))
                        key.SetValue("AITokenSaver", $"\"{exePath}\"");
                }
                else
                {
                    key.DeleteValue("AITokenSaver", false);
                }
                key.Close();
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("SettingsWindowVM.SetAutostart", ex);
            }
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        public event EventHandler CanExecuteChanged;

        public RelayCommand(Action execute) { _execute = execute; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => _execute();
    }
}