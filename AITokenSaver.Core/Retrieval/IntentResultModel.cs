namespace AITokenSaver.Core.Retrieval
{
    
    
    
    public enum QueryMode
    {
        Understand,     
        Troubleshoot,   
        Modify,         
        Verify,         
        Locate,         
        Compare,        
        Summarize,      
        PrepareForAI,   
    }

    
    
    
    public enum QuerySubtype
    {
        None,
        StacktraceIssue,        
        MissingSymbol,          
        BrokenFlow,             
        ArchitectureRefactor,   
        NamingCleanup,          
        DependencyTrace,        
        TestGap,                
        OnboardingQuestion,     
    }

    
    
    
    public class QuerySignals
    {
        public bool MentionsSymbol { get; init; }
        public bool MentionsFile { get; init; }
        public bool MentionsError { get; init; }
        public bool MentionsLanguage { get; init; }
        public bool MentionsStacktrace { get; init; }
        public bool IsShortQuery { get; init; }       
        public bool IsLongQuery { get; init; }        
        public bool IsAmbiguous { get; init; }        
        public bool AsksForAction { get; init; }      
        public bool AsksForExplanation { get; init; } 
        public string? DetectedSymbol { get; init; }  
        public string? DetectedFile { get; init; }    
        public string? DetectedLanguage { get; init; }
    }

    
    
    
    public class IntentResult
    {
        
        public QueryMode PrimaryMode { get; init; }

        
        public QuerySubtype Subtype { get; init; }

        
        public double Confidence { get; init; }

        
        public double ModeConfidence { get; init; }

        
        public double SubtypeConfidence { get; init; }

        
        public QuerySignals Signals { get; init; } = new();

        
        
        
        
        public bool SuggestsManualReview { get; init; }

        
        
        
        public string ReasonLabel { get; init; } = "";

        
        
        
        
        public string ToLegacyTask() => PrimaryMode switch
        {
            QueryMode.Understand => "explain",
            QueryMode.Troubleshoot => "bugfix",
            QueryMode.Modify => "refactor",
            QueryMode.Verify => "generate_test",
            QueryMode.Locate => "navigate",
            QueryMode.Compare => "explain",
            QueryMode.Summarize => "explain",
            QueryMode.PrepareForAI => "explain",
            _ => "explain",
        };
    }
}