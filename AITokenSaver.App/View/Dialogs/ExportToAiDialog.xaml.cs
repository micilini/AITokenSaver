using AITokenSaver.App.ViewModel;
using System.Windows;

namespace AITokenSaver.App.View.Dialogs
{
    public partial class ExportToAiDialog : Window
    {
        public ExportToAiDialogVM ViewModel { get; }

        public ExportToAiDialog(string projectName)
        {
            InitializeComponent();
            ViewModel = new ExportToAiDialogVM(projectName, this);
            DataContext = ViewModel;
            Owner = Application.Current.MainWindow;
        }
    }
}