using System.Windows.Input;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class ExportToAiCommand : ICommand
    {
        public ProjectPanelControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public ExportToAiCommand(ProjectPanelControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => !ViewModel.IsExporting && !ViewModel.IsGenerating && !ViewModel.IsReindexing;
        public void Execute(object parameter) => ViewModel.ExportToAi();
    }
}