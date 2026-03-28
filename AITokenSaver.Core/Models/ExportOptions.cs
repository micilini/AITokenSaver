namespace AITokenSaver.Core.Models
{
    public class ExportOptions
    {
        public string ContextMarkdown { get; set; } = "";
        public string Query { get; set; } = "";
        public string Mode { get; set; } = "";
        public int TokenBudget { get; set; }
        public int TokensUsed { get; set; }
        public string ProjectName { get; set; } = "";
        public string ProjectRootPath { get; set; } = "";
        public List<string> PathsIncluded { get; set; } = new();
        public bool ExportAsZip { get; set; } = true;
        public string DestinationPath { get; set; } = "";
        public bool PreserveStructure { get; set; } = true;
    }
}