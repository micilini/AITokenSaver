using AITokenSaver.App.View.Main;
using AITokenSaver.App.ViewModel;
using AITokenSaver.Core.Diagnostics;
using System.Windows;

namespace AITokenSaver.App.View.SplashScreen
{
    public partial class SplashScreenWindow : Window
    {
        private readonly SplashScreenWindowVM viewModel;

        public SplashScreenWindow()
        {
            InitializeComponent();
            viewModel = new SplashScreenWindowVM();
            this.DataContext = viewModel;
            viewModel.OnLoadingComplete += OnLoadingComplete;
        }

        private async void Window_ContentRendered(object sender, EventArgs e)
        {
            await viewModel.InitializeAsync();
        }

        private void OnLoadingComplete()
        {
            TrayDebugLog.Write("Splash", "OnLoadingComplete begin");

            Application.Current.Dispatcher.Invoke(() =>
            {
                MainWindow mainWindow = new MainWindow();

                Application.Current.MainWindow = mainWindow;

                TrayDebugLog.Write("Splash", "MainWindow assigned to Application.Current.MainWindow");

                mainWindow.Show();
                Close();

                TrayDebugLog.Write("Splash", "Splash closed and MainWindow shown");
            });

            TrayDebugLog.Write("Splash", "OnLoadingComplete end");
        }
    }
}