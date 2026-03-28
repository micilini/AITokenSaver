namespace AITokenSaver.Core.Models
{
    public class ExportManifest
    {
        public string GeneratedBy { get; set; } = "AITokenSaver v1.0.0";
        public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
        public string ProjectName { get; set; } = "";
        public string Query { get; set; } = "";
        public string Mode { get; set; } = "";
        public int TokenBudget { get; set; }
        public int TokensUsed { get; set; }
        public List<string> FilesIncluded { get; set; } = new();
        public string StructureMode { get; set; } = "preserved";
        public string Instructions { get; set; } =
            "This package was exported by AITokenSaver. Start by reading `context.md` — " +
            "it contains the optimized context for your query. The source files included are " +
            "only the ones deemed relevant by the retrieval engine. The `manifest.json` " +
            "describes the export metadata.";
    }
}