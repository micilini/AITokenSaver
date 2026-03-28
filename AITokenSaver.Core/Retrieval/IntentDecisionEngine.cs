using System.Text.RegularExpressions;

namespace AITokenSaver.Core.Retrieval
{
    
    
    
    
    
    public static class IntentDecisionEngine
    {
        
        
        private static readonly List<(Regex Pattern, QueryMode Mode, double Weight, string Reason)> ModeRules = new()
        {
            
            (new Regex(@"\b(where is|where are|find|locate|navigate to|go to|which file|defined in|declared in)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.Locate, 0.85, "query asks where something is located"),

            
            (new Regex(@"\b(bug|crash|fail(s|ing|ed)?|broken|exception|error|not working|throws?|wrong output|unexpected|returns null|null ref)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.Troubleshoot, 0.90, "query describes a defect or unexpected behavior"),

            
            (new Regex(@"\b(why (does|is|isn'?t|are|aren'?t)|what causes?|how (come|is it that))\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.Troubleshoot, 0.75, "query asks why something is happening"),

            
            (new Regex(@"\b(refactor|rename|extract (method|class|interface)|move|restructure|reorganize|simplify|clean up|improve|split)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.Modify, 0.90, "query requests a structural change"),

            
            (new Regex(@"\b(test(s|ing|ed)?|spec(s)?|coverage|assert|unittest|xunit|nunit|jest|should (return|throw|call))\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.Verify, 0.85, "query is related to testing or verification"),

            
            (new Regex(@"\b(write|generate|create|add)\b.{0,25}\b(test(s)?|spec(s)?)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.Verify, 0.95, "query explicitly requests test generation"),

            
            (new Regex(@"\b(explain|what does|how does|describe|understand|what is|meaning of|overview of|walk me through)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.Understand, 0.88, "query asks for an explanation"),

            
            (new Regex(@"\b(compar(e|ing|ison)|difference between|vs\.?|versus|which is better|pros and cons)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.Compare, 0.88, "query requests a comparison"),

            
            (new Regex(@"\b(summar(y|ize|izing)|overview of (the )?(project|codebase|module|file)|what does (this|the) (project|module|file) do)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.Summarize, 0.88, "query requests a summary"),

            
            (new Regex(@"\b(context for|prepare (context|prompt)|send to (ai|claude|gpt|llm)|full context|entire (file|codebase))\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QueryMode.PrepareForAI, 0.90, "query explicitly requests context preparation"),
        };

        
        private static readonly List<(Regex Pattern, QuerySubtype Subtype, double Weight)> SubtypeRules = new()
        {
            (new Regex(@"(at\s+[\w\.]+\(|Exception.*:\s|\-\-\- End of|line \d+\s+in)", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QuerySubtype.StacktraceIssue, 0.92),

            (new Regex(@"\b(NullReference|null ref|returns null|null pointer|cannot be null|object reference)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QuerySubtype.MissingSymbol, 0.85),

            (new Regex(@"\b(loop|infinite|recursion|deadlock|race condition|wrong order|flow|pipeline|sequence)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QuerySubtype.BrokenFlow, 0.78),

            (new Regex(@"\b(architecture|layers?|separation of concerns|dependency injection|SOLID|design pattern|restructure (the )?(whole|entire|all))\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QuerySubtype.ArchitectureRefactor, 0.82),

            (new Regex(@"\b(rename|naming|convention|camelCase|PascalCase|snake_case|abbreviat|too (short|long|generic))\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QuerySubtype.NamingCleanup, 0.80),

            (new Regex(@"\b(import|dependency|depend(s|ency) on|inject(ed|ion)?|inherit(s|ed|ance)?|implement(s|ed)?|where (does|is) .+ come from)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QuerySubtype.DependencyTrace, 0.78),

            (new Regex(@"\b(missing test|no test|uncovered|not tested|edge case|test (for|the case|when))\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QuerySubtype.TestGap, 0.82),

            (new Regex(@"\b(new to|just (joined|started)|getting started|onboard|first time|unfamiliar|how (does|do) (I|we) (use|work with|start))\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                QuerySubtype.OnboardingQuestion, 0.85),
        };

        
        
        private static List<(Regex Pattern, QueryMode Mode, double Weight, string Reason)> _packModeRules = new();
        private static readonly object _packRuleLock = new();

        
        
        
        
        public static void MergePackRules(List<Packs.PackDefinition> packs)
        {
            lock (_packRuleLock)
            {
                var rules = new List<(Regex, QueryMode, double, string)>();

                foreach (var pack in packs)
                {
                    foreach (var rule in pack.IntentRules)
                    {
                        if (!Enum.TryParse<QueryMode>(rule.Mode, ignoreCase: true, out var mode))
                            continue;

                        
                        rules.Add((rule.Pattern, mode, Math.Min(0.80, rule.Weight), rule.Reason));
                    }
                }

                _packModeRules = rules;
            }
        }

        public static (QueryMode mode, double modeConfidence, QuerySubtype subtype, double subtypeConfidence, string reason)
            Decide(string query, QuerySignals signals)
        {
            
            var modeScores = new Dictionary<QueryMode, double>();

            foreach (var (pattern, mode, weight, _) in ModeRules)
            {
                if (pattern.IsMatch(query))
                    modeScores[mode] = Math.Max(modeScores.GetValueOrDefault(mode, 0.0), weight);
            }

            
            foreach (var (pattern, mode, weight, _) in _packModeRules)
            {
                if (pattern.IsMatch(query))
                    modeScores[mode] = Math.Max(modeScores.GetValueOrDefault(mode, 0.0), weight);
            }

            
            if (signals.MentionsError || signals.MentionsStacktrace)
                modeScores[QueryMode.Troubleshoot] =
                    Math.Max(modeScores.GetValueOrDefault(QueryMode.Troubleshoot, 0.0), 0.70);

            if (signals.IsShortQuery && signals.MentionsSymbol && modeScores.Count == 0)
                modeScores[QueryMode.Locate] = 0.60;

            
            QueryMode bestMode = QueryMode.Understand;
            double bestModeScore = 0.0;
            string bestReason = "no strong signal found, defaulting to understand";

            foreach (var (pattern, mode, weight, reason) in ModeRules)
            {
                if (modeScores.TryGetValue(mode, out var score) && score > bestModeScore)
                {
                    bestModeScore = score;
                    bestMode = mode;
                    bestReason = reason;
                }
            }

            if (bestModeScore < 0.1)
            {
                bestMode = QueryMode.Understand;
                bestModeScore = 0.30;
            }

            
            QuerySubtype bestSubtype = QuerySubtype.None;
            double bestSubtypeScore = 0.0;

            foreach (var (pattern, subtype, weight) in SubtypeRules)
            {
                if (pattern.IsMatch(query) && weight > bestSubtypeScore)
                {
                    bestSubtypeScore = weight;
                    bestSubtype = subtype;
                }
            }

            return (bestMode, bestModeScore, bestSubtype, bestSubtypeScore, bestReason);
        }
    }
}