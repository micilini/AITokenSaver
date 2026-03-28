using AITokenSaver.App.ViewModel;
using System.Windows;

namespace AITokenSaver.App.View.Settings
{
    public partial class SettingsWindow : Window
    {
        public SettingsWindow()
        {
            InitializeComponent();
            DataContext = new SettingsWindowVM(this);
        }
    }
}