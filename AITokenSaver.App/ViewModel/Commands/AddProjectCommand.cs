using System.Windows.Input;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class AddProjectCommand : ICommand
    {
        public DashboardControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged;

        public AddProjectCommand(DashboardControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => ViewModel.AddProject();
    }
}