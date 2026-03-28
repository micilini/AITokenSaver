using System.Windows.Input;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class OpenPacksCommand : ICommand
    {
        public HeaderControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged;

        public OpenPacksCommand(HeaderControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => ViewModel.OpenPacks();
    }
}