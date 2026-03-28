using System.Windows.Input;
using System.Windows.Navigation;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class ReindexProjectCommand : ICommand
    {
        public ProjectPanelControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public ReindexProjectCommand(ProjectPanelControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => !ViewModel.IsReindexing && !ViewModel.IsGenerating;
        public void Execute(object parameter) => ViewModel.ReindexProject();
    }
}