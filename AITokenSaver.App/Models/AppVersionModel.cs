using SQLite;

namespace AITokenSaver.App.Models
{
    [Table("AppVersion")]
    public class AppVersionModel
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string Version { get; set; } = "1.0.0";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}