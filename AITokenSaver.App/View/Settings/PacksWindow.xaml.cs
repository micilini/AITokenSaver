using AITokenSaver.App.ViewModel;
using System.Windows;

namespace AITokenSaver.App.View.Settings
{
    public partial class PacksWindow : Window
    {
        public PacksWindow()
        {
            InitializeComponent();
            DataContext = new PacksWindowVM(this);
        }
    }
}