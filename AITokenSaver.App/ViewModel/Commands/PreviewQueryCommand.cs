using System.Windows.Input;

namespace AITokenSaver.App.ViewModel.Commands
{
    public class PreviewQueryCommand : ICommand
    {
        public ProjectPanelControlVM ViewModel { get; set; }
        public event EventHandler CanExecuteChanged;

        public PreviewQueryCommand(ProjectPanelControlVM vm) { ViewModel = vm; }
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => ViewModel.RunPreview();
    }
}