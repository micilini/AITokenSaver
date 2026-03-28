using AITokenSaver.App.Models;
using System.Windows.Input;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class IndexNowCommand : ICommand
    {
        public DashboardControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged;

        public IndexNowCommand(DashboardControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter)
        {
            if (parameter is ProjectModel project)
            {
                ViewModel.IndexProjectAsync(project);
            }
        }
    }
}