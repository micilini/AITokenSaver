namespace AITokenSaver.Core.Context
{
    
    
    
    
    
    
    
    public enum ContextBlockKind
    {
        
        
        
        
        QueryUnderstanding,

        
        
        
        
        WorkspaceSnapshot,

        
        
        
        
        CandidateMap,

        
        
        
        
        DecisiveFiles,

        
        
        
        
        SupportingEvidence,

        
        
        
        
        CrossFileRelations,

        
        
        
        
        ConfidenceNotice,

        
        
        
        BudgetSummary,
    }

    
    
    
    public class ContextBlock
    {
        public ContextBlockKind Kind { get; init; }
        public string Content { get; init; } = "";
        public int TokenCost { get; init; }
        public string? SourcePath { get; init; }
    }
}