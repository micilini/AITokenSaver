namespace AITokenSaver.Core.Retrieval
{
    
    
    
    
    
    
    
    
    public enum RetrievalProfile
    {
        QuickAnswer,            
        DeepDebug,              
        SourceFirst,            
        OverviewFirst,          
        ArchitectureInspection, 
        TestGenerationPrep,     
        NarrowFileFocus,        
        BalancedExploration,    
    }

    
    
    
    public class RetrievalStrategy
    {
        
        public RetrievalProfile Profile { get; init; }

        
        
        public bool UseWorkspaceMap { get; init; }

        
        public bool UseSymbolIndex { get; init; }

        
        public bool UseSkeleton { get; init; }

        
        public bool UseFullSource { get; init; }

        
        
        public int SymbolIndexLimit { get; init; }

        
        public int SkeletonMaxFiles { get; init; }

        
        public int SkeletonBodyLines { get; init; }

        
        public int FullSourceMaxFiles { get; init; }

        
        public int FullSourceMaxLines { get; init; }

        
        
        public bool ExpandCrossFile { get; init; }

        
        public bool PrioritizeSrcOverTests { get; init; }

        
        
        public double ResolutionConfidence { get; init; }

        
        public string ReasonLabel { get; init; } = "";

        
        
        
        
        public string ToLegacyTask() => Profile switch
        {
            RetrievalProfile.DeepDebug => "bugfix",
            RetrievalProfile.ArchitectureInspection => "refactor",
            RetrievalProfile.TestGenerationPrep => "generate_test",
            RetrievalProfile.QuickAnswer => "navigate",
            RetrievalProfile.NarrowFileFocus => "navigate",
            _ => "explain",
        };
    }
}