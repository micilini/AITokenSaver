namespace AITokenSaver.Core.Retrieval
{
    
    
    
    
    
    
    
    
    
    public static class StrategyResolver
    {
        
        
        
        
        
        
        
        
        
        public static RetrievalStrategy Resolve(
            IntentResult intent,
            int budget = 8000,
            int candidateFileCount = 0,
            bool hasForceFile = false,
            string? dominantLanguage = null)
        {
            
            var (profile, profileConfidence, reason) = SelectProfile(intent, candidateFileCount, hasForceFile);

            
            
            bool budgetIsTight = budget < 4000;
            bool budgetIsGenerous = budget >= 12000;

            
            return profile switch
            {
                RetrievalProfile.QuickAnswer => new RetrievalStrategy
                {
                    Profile = profile,
                    UseWorkspaceMap = true,
                    UseSymbolIndex = true,
                    UseSkeleton = false,
                    UseFullSource = false,
                    SymbolIndexLimit = budgetIsTight ? 30 : 60,
                    SkeletonMaxFiles = 0,
                    SkeletonBodyLines = 0,
                    FullSourceMaxFiles = 0,
                    FullSourceMaxLines = 0,
                    ExpandCrossFile = false,
                    PrioritizeSrcOverTests = false,
                    ResolutionConfidence = profileConfidence,
                    ReasonLabel = reason,
                },

                RetrievalProfile.DeepDebug => new RetrievalStrategy
                {
                    Profile = profile,
                    UseWorkspaceMap = false,
                    UseSymbolIndex = true,
                    UseSkeleton = true,
                    UseFullSource = true,
                    SymbolIndexLimit = budgetIsTight ? 40 : 60,
                    SkeletonMaxFiles = budgetIsTight ? 2 : 4,
                    SkeletonBodyLines = 15,
                    FullSourceMaxFiles = budgetIsGenerous ? 4 : (budgetIsTight ? 1 : 3),
                    FullSourceMaxLines = budgetIsGenerous ? 400 : 250,
                    ExpandCrossFile = true,
                    PrioritizeSrcOverTests = false,
                    ResolutionConfidence = profileConfidence,
                    ReasonLabel = reason,
                },

                RetrievalProfile.SourceFirst => new RetrievalStrategy
                {
                    Profile = profile,
                    UseWorkspaceMap = false,
                    UseSymbolIndex = true,
                    UseSkeleton = false,
                    UseFullSource = true,
                    SymbolIndexLimit = budgetIsTight ? 30 : 50,
                    SkeletonMaxFiles = 0,
                    SkeletonBodyLines = 0,
                    FullSourceMaxFiles = budgetIsGenerous ? 5 : (budgetIsTight ? 1 : 2),
                    FullSourceMaxLines = budgetIsGenerous ? 500 : 300,
                    ExpandCrossFile = false,
                    PrioritizeSrcOverTests = false,
                    ResolutionConfidence = profileConfidence,
                    ReasonLabel = reason,
                },

                RetrievalProfile.OverviewFirst => new RetrievalStrategy
                {
                    Profile = profile,
                    UseWorkspaceMap = true,
                    UseSymbolIndex = true,
                    UseSkeleton = true,
                    UseFullSource = false,
                    SymbolIndexLimit = budgetIsTight ? 50 : 80,
                    SkeletonMaxFiles = budgetIsTight ? 2 : 4,
                    SkeletonBodyLines = budgetIsGenerous ? 12 : 8,
                    FullSourceMaxFiles = 0,
                    FullSourceMaxLines = 0,
                    ExpandCrossFile = false,
                    PrioritizeSrcOverTests = false,
                    ResolutionConfidence = profileConfidence,
                    ReasonLabel = reason,
                },

                RetrievalProfile.ArchitectureInspection => new RetrievalStrategy
                {
                    Profile = profile,
                    UseWorkspaceMap = false,
                    UseSymbolIndex = true,
                    UseSkeleton = true,
                    UseFullSource = true,
                    SymbolIndexLimit = budgetIsTight ? 60 : 80,
                    SkeletonMaxFiles = budgetIsTight ? 2 : 3,
                    SkeletonBodyLines = 12,
                    FullSourceMaxFiles = budgetIsGenerous ? 3 : 1,
                    FullSourceMaxLines = budgetIsGenerous ? 350 : 200,
                    ExpandCrossFile = true,
                    PrioritizeSrcOverTests = false,
                    ResolutionConfidence = profileConfidence,
                    ReasonLabel = reason,
                },

                RetrievalProfile.TestGenerationPrep => new RetrievalStrategy
                {
                    Profile = profile,
                    UseWorkspaceMap = false,
                    UseSymbolIndex = true,
                    UseSkeleton = false,
                    UseFullSource = true,
                    SymbolIndexLimit = budgetIsTight ? 30 : 50,
                    SkeletonMaxFiles = 0,
                    SkeletonBodyLines = 0,
                    FullSourceMaxFiles = budgetIsGenerous ? 4 : (budgetIsTight ? 1 : 2),
                    FullSourceMaxLines = budgetIsGenerous ? 400 : 200,
                    ExpandCrossFile = false,
                    PrioritizeSrcOverTests = true,
                    ResolutionConfidence = profileConfidence,
                    ReasonLabel = reason,
                },

                RetrievalProfile.NarrowFileFocus => new RetrievalStrategy
                {
                    Profile = profile,
                    UseWorkspaceMap = false,
                    UseSymbolIndex = true,
                    UseSkeleton = false,
                    UseFullSource = true,
                    SymbolIndexLimit = budgetIsTight ? 20 : 40,
                    SkeletonMaxFiles = 0,
                    SkeletonBodyLines = 0,
                    FullSourceMaxFiles = 1,
                    FullSourceMaxLines = budgetIsGenerous ? 600 : 350,
                    ExpandCrossFile = false,
                    PrioritizeSrcOverTests = false,
                    ResolutionConfidence = profileConfidence,
                    ReasonLabel = reason,
                },

                
                _ => new RetrievalStrategy
                {
                    Profile = RetrievalProfile.BalancedExploration,
                    UseWorkspaceMap = true,
                    UseSymbolIndex = true,
                    UseSkeleton = true,
                    UseFullSource = false,
                    SymbolIndexLimit = budgetIsTight ? 40 : 60,
                    SkeletonMaxFiles = budgetIsTight ? 2 : 3,
                    SkeletonBodyLines = budgetIsGenerous ? 10 : 8,
                    FullSourceMaxFiles = 0,
                    FullSourceMaxLines = 0,
                    ExpandCrossFile = false,
                    PrioritizeSrcOverTests = false,
                    ResolutionConfidence = profileConfidence,
                    ReasonLabel = reason,
                },
            };
        }

        
        
        

        private static (RetrievalProfile profile, double confidence, string reason)
            SelectProfile(IntentResult intent, int candidateFileCount, bool hasForceFile)
        {
            var mode = intent.PrimaryMode;
            var subtype = intent.Subtype;
            var signals = intent.Signals;

            
            if (hasForceFile)
                return (RetrievalProfile.NarrowFileFocus, 0.95,
                    "user specified a file explicitly — narrow focus applied");

            
            if (subtype == QuerySubtype.StacktraceIssue || subtype == QuerySubtype.MissingSymbol)
                return (RetrievalProfile.DeepDebug, 0.92,
                    "stacktrace or null reference detected — deep debug mode");

            
            if (subtype == QuerySubtype.OnboardingQuestion)
                return (RetrievalProfile.OverviewFirst, 0.88,
                    "onboarding or first-contact question — overview first");

            
            if (subtype == QuerySubtype.ArchitectureRefactor ||
                (mode == QueryMode.Modify && intent.ModeConfidence >= 0.85))
                return (RetrievalProfile.ArchitectureInspection, 0.85,
                    "architectural modification detected — wide inspection mode");

            
            if (mode == QueryMode.Verify)
                return (RetrievalProfile.TestGenerationPrep, 0.88,
                    "test generation or verification intent");

            
            if (mode == QueryMode.Troubleshoot)
                return (RetrievalProfile.DeepDebug, 0.78,
                    "troubleshoot intent without stacktrace — deep debug mode");

            
            if (mode == QueryMode.Summarize || mode == QueryMode.PrepareForAI)
                return (RetrievalProfile.OverviewFirst, 0.82,
                    "summary or broad context preparation requested");

            
            if (signals.MentionsFile)
                return (RetrievalProfile.SourceFirst, 0.80,
                    "file path detected in query — source-first mode");

            
            if (mode == QueryMode.Locate || (signals.IsShortQuery && signals.MentionsSymbol))
                return (RetrievalProfile.QuickAnswer, 0.78,
                    "locate intent or short symbol query — quick answer mode");

            
            if (intent.Confidence < 0.45)
                return (RetrievalProfile.BalancedExploration, 0.50,
                    "low intent confidence — balanced exploration as safe default");

            
            return (RetrievalProfile.BalancedExploration, 0.65,
                "understand or general query — balanced exploration");
        }
    }
}