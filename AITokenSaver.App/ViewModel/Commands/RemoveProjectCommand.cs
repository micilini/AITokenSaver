using System.Windows.Input;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class RemoveProjectCommand : ICommand
    {
        public ProjectPanelControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public RemoveProjectCommand(ProjectPanelControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => !ViewModel.IsReindexing && !ViewModel.IsGenerating;
        public void Execute(object parameter) => ViewModel.RemoveProject();
    }
}