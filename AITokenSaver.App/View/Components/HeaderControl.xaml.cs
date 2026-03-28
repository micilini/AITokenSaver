using AITokenSaver.App.ViewModel;
using System.Windows.Controls;

namespace AITokenSaver.App.View.Components
{
    public partial class HeaderControl : UserControl
    {
        public HeaderControl(MainWindowVM mainWindowVM)
        {
            InitializeComponent();
            DataContext = new HeaderControlVM(mainWindowVM);
        }
    }
}