using System.Windows.Input;
using System.Windows.Navigation;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class OpenSettingsCommand : ICommand
    {
        public HeaderControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged;

        public OpenSettingsCommand(HeaderControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => ViewModel.OpenSettings();
    }
}