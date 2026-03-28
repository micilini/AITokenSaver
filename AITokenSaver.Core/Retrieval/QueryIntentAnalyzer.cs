namespace AITokenSaver.Core.Retrieval
{
    
    
    
    
    
    
    
    
    
    public static class QueryIntentAnalyzer
    {
        
        
        
        
        public static IntentResult Analyze(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new IntentResult
                {
                    PrimaryMode = QueryMode.Understand,
                    Subtype = QuerySubtype.None,
                    Confidence = 0.0,
                    ModeConfidence = 0.0,
                    SubtypeConfidence = 0.0,
                    Signals = new QuerySignals(),
                    SuggestsManualReview = true,
                    ReasonLabel = "empty query",
                };
            }

            var signals = QuerySignalExtractor.Extract(query);

            var (mode, modeConf, subtype, subtypeConf, reason) =
                IntentDecisionEngine.Decide(query, signals);

            
            double signalBoost = 0.0;
            if (signals.MentionsSymbol) signalBoost += 0.04;
            if (signals.MentionsFile) signalBoost += 0.04;
            if (signals.MentionsError) signalBoost += 0.05;
            if (!signals.IsAmbiguous) signalBoost += 0.03;

            double overallConfidence = Math.Min(1.0, modeConf + signalBoost);

            
            
            
            
            bool suggestsReview =
                signals.IsAmbiguous ||
                overallConfidence < 0.40 ||
                (signals.IsShortQuery && !signals.MentionsSymbol && !signals.MentionsFile);

            return new IntentResult
            {
                PrimaryMode = mode,
                Subtype = subtype,
                Confidence = overallConfidence,
                ModeConfidence = modeConf,
                SubtypeConfidence = subtypeConf,
                Signals = signals,
                SuggestsManualReview = suggestsReview,
                ReasonLabel = reason,
            };
        }
    }
}