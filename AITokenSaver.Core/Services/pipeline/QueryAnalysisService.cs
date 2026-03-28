using AITokenSaver.Core.Retrieval;

namespace AITokenSaver.Core.Services.Pipeline
{
    
    
    
    
    
    public static class QueryAnalysisService
    {
        public static IntentResult Analyze(string query, string? modeOverride = null)
        {
            var intentResult = QueryIntentAnalyzer.Analyze(query);

            if (string.IsNullOrEmpty(modeOverride) || modeOverride == "auto-detect")
                return intentResult;

            var overrideMode = modeOverride switch
            {
                "understand" => QueryMode.Understand,
                "troubleshoot" => QueryMode.Troubleshoot,
                "modify" => QueryMode.Modify,
                "verify" => QueryMode.Verify,
                "locate" => QueryMode.Locate,
                _ => intentResult.PrimaryMode,
            };

            return new IntentResult
            {
                PrimaryMode = overrideMode,
                Subtype = intentResult.Subtype,
                Confidence = 1.0,
                ModeConfidence = 1.0,
                SubtypeConfidence = intentResult.SubtypeConfidence,
                Signals = intentResult.Signals,
                SuggestsManualReview = false,
                ReasonLabel = $"manual override: {modeOverride}",
            };
        }
    }
}