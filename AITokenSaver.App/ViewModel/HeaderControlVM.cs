using AITokenSaver.App.ViewModel.Commands;
using System.ComponentModel;

namespace AITokenSaver.App.ViewModel
{
    public class HeaderControlVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string p) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        private MainWindowVM _mainWindowVM;

        public OpenSettingsCommand OpenSettingsCommand { get; set; }
        public OpenPacksCommand OpenPacksCommand { get; set; }

        private bool _isBreadcrumbVisible = false;
        public bool IsBreadcrumbVisible
        {
            get => _isBreadcrumbVisible;
            set { _isBreadcrumbVisible = value; OnPropertyChanged(nameof(IsBreadcrumbVisible)); }
        }

        private string _breadcrumbText = "";
        public string BreadcrumbText
        {
            get => _breadcrumbText;
            set { _breadcrumbText = value; OnPropertyChanged(nameof(BreadcrumbText)); }
        }

        public HeaderControlVM(MainWindowVM mainWindowVM)
        {
            _mainWindowVM = mainWindowVM;
            OpenSettingsCommand = new OpenSettingsCommand(this);
            OpenPacksCommand = new OpenPacksCommand(this);
        }

        public void OpenSettings() => _mainWindowVM.OpenSettings();
        public void OpenPacks() => _mainWindowVM.OpenPacks();

        public void SetBreadcrumb(string text)
        {
            BreadcrumbText = text;
            IsBreadcrumbVisible = !string.IsNullOrEmpty(text);
        }
    }
}