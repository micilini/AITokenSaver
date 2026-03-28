using System.Windows.Input;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class BackToDashboardCommand : ICommand
    {
        public ProjectPanelControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged;

        public BackToDashboardCommand(ProjectPanelControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => ViewModel.BackToDashboard();
    }
}