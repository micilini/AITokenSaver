using SQLite;

namespace AITokenSaver.App.Models
{
    [Table("Settings")]
    public class SettingsModel
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public int DefaultTokenBudget { get; set; } = 8000;
        public double BudgetBufferRatio { get; set; } = 0.12;
        public bool MinimizeToTray { get; set; } = true;
        public bool StartWithWindows { get; set; } = false;
        public bool ShowNotificationOnReindex { get; set; } = true;
        public int WatcherDebounceMs { get; set; } = 2000;
        public int MaxFileSizeKb { get; set; } = 512;
        public string IgnoreDirs { get; set; } = ".git,node_modules,.venv,dist,bin,obj,packages";
        public string IndexExtensions { get; set; } = ".cs,.py,.js,.ts,.tsx,.go,.rs,.java,.c,.cpp,.rb,.php";
        public string OutputFormat { get; set; } = "Markdown";
        public string Theme { get; set; } = "Light";
        public bool ExportPreferZip { get; set; } = true;
        public bool ExportPreserveStructure { get; set; } = true;
        public string ExportDefaultPath { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}