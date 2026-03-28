using AITokenSaver.Core.Retrieval;

namespace AITokenSaver.Core.Services
{
    
    
    
    
    
    
    public class QueryPreviewResult
    {
        

        
        public string DetectedMode { get; init; } = "";

        
        public string DetectedSubtype { get; init; } = "";

        
        public string ResolvedProfile { get; init; } = "";

        
        public int ConfidencePercent { get; init; }

        
        public string ReasonLabel { get; init; } = "";

        
        public bool IsAmbiguous { get; init; }

        

        
        public List<string> CandidateFiles { get; init; } = new();

        
        public List<string> ExpandedFiles { get; init; } = new();

        
        public List<(string Name, string Kind, string Path)> TopSymbols { get; init; } = new();

        

        
        public int EstimatedTokens { get; init; }

        
        public int BudgetTotal { get; init; }

        
        public int EstimatedBudgetPercent => BudgetTotal > 0
            ? Math.Min(100, (int)((double)EstimatedTokens / BudgetTotal * 100))
            : 0;

        

        
        public List<string> Recommendations { get; init; } = new();

        

        
        public bool IsReady { get; init; }

        
        public bool NotIndexed { get; init; }
    }
}