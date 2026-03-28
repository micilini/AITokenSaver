using SQLite;

namespace AITokenSaver.App.Models
{
    [Table("Symbols")]
    public class SymbolModel
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public int FileId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;               
        public string Params { get; set; } = string.Empty;
        public string ReturnType { get; set; } = string.Empty;
        public string Docstring { get; set; } = string.Empty;
        public int StartLine { get; set; }
        public int EndLine { get; set; }
        public string Language { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
    }
}