using SQLite;

namespace AITokenSaver.App.Models
{
    [Table("QueryHistory")]
    public class QueryHistoryModel
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string Query { get; set; } = string.Empty;
        public string TaskType { get; set; } = string.Empty;           
        public int TokensWithout { get; set; }
        public int TokensWith { get; set; }
        public double SavingsPercent { get; set; }
        public double SearchTimeMs { get; set; }
        public string BackupFilePath { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}