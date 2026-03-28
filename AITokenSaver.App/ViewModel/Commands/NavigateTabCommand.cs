using System.Windows.Input;
using System.Windows.Navigation;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class NavigateTabCommand : ICommand
    {
        public ProjectPanelControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged;

        public NavigateTabCommand(ProjectPanelControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter)
        {
            ViewModel.SwitchTab(parameter?.ToString() ?? "Context");
        }
    }
}