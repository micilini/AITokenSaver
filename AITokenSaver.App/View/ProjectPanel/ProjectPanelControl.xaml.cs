using AITokenSaver.App.Models;
using AITokenSaver.App.ViewModel;
using AITokenSaver.Core.Models;
using System.Windows.Controls;
using System.Windows.Input;

namespace AITokenSaver.App.View.ProjectPanel
{
    public partial class ProjectPanelControl : UserControl
    {
        public ProjectPanelControl(MainWindowVM mainWindowVM, ProjectModel project)
        {
            InitializeComponent();
            DataContext = new ProjectPanelControlVM(mainWindowVM, project);
        }

        private void SymbolsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is not ProjectPanelControlVM vm)
                return;

            if (sender is not DataGrid dataGrid)
                return;

            if (dataGrid.SelectedItem is not SymbolEntry selectedSymbol)
                return;

            vm.OpenSymbolInExplorer(selectedSymbol);
        }

        private void StatsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is not ProjectPanelControlVM vm)
                return;

            if (sender is not DataGrid dataGrid)
                return;

            if (dataGrid.SelectedItem is not QueryHistoryModel selectedHistory)
                return;

            vm.OpenQueryBackupInExplorer(selectedHistory);
        }
    }
}