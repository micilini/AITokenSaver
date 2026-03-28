using AITokenSaver.App.Services;
using System.ComponentModel;

namespace AITokenSaver.App.ViewModel
{
    public class SplashScreenWindowVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public event Action OnLoadingComplete;

        private int _progressValue;
        public int ProgressValue
        {
            get => _progressValue;
            set { _progressValue = value; OnPropertyChanged(nameof(ProgressValue)); }
        }

        private string _loadingMessage = "Initializing engine...";
        public string LoadingMessage
        {
            get => _loadingMessage;
            set { _loadingMessage = value; OnPropertyChanged(nameof(LoadingMessage)); }
        }

        public async Task InitializeAsync()
        {
            await Task.Run(() =>
            {
                LoadingMessage = "Initializing engine...";
                Thread.Sleep(600);

                LoadingMessage = "Setting up database...";
                StartupAppConfiguration startupConfig = new StartupAppConfiguration();
                startupConfig.CheckAndCreateDatabase();
                Thread.Sleep(400);

                LoadingMessage = "Loading parsers...";
                Thread.Sleep(500);

                LoadingMessage = "Checking projects...";
                Thread.Sleep(400);

                LoadingMessage = "Ready!";
                for (int i = 0; i <= 100; i++)
                {
                    ProgressValue = i;
                    Thread.Sleep(12);
                }
            });

            OnLoadingComplete?.Invoke();
        }
    }
}