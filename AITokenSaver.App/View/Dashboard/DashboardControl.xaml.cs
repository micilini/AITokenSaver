using AITokenSaver.App.Models;
using AITokenSaver.App.ViewModel;
using System.Windows.Controls;
using System.Windows.Input;

namespace AITokenSaver.App.View.Dashboard
{
    public partial class DashboardControl : UserControl
    {
        private MainWindowVM _mainWindowVM;

        public DashboardControl(MainWindowVM mainWindowVM)
        {
            InitializeComponent();
            _mainWindowVM = mainWindowVM;
            DataContext = new DashboardControlVM(mainWindowVM);
        }

        private void ProjectCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is ProjectModel project)
            {
                if (project.Status == "indexing")
                {
                    System.Windows.MessageBox.Show(
                        "Please wait while the indexing process is still running.\nThis may take a few minutes for large projects.",
                        "AITokenSaver",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information);
                    return;
                }

                _mainWindowVM.NavigateToProject(project);
            }
        }
    }
}