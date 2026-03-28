using System.Windows.Input;
using System.Windows.Navigation;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class OpenProjectCommand : ICommand
    {
        public DashboardControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged;

        public OpenProjectCommand(DashboardControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter)
        {

        }
    }
}