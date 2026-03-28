using System.Text.RegularExpressions;

namespace AITokenSaver.Core.Retrieval
{
    
    
    
    
    public static class QuerySignalExtractor
    {
        
        private static readonly Regex SymbolPattern = new(
            @"\b([A-Z][a-zA-Z0-9]{2,}(?:\.[A-Z][a-zA-Z0-9]*)*|[a-z][a-zA-Z0-9]*(?:_[a-zA-Z0-9]+){1,}|[a-z][a-zA-Z0-9]{2,}[A-Z][a-zA-Z0-9]*)\b",
            RegexOptions.Compiled);

        
        private static readonly Regex FilePattern = new(
            @"\b[\w\-./\\]+\.(?:cs|py|ts|tsx|js|jsx|go|rs|java|cpp|c|h|kt|swift|rb|php)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        
        private static readonly Regex ErrorPattern = new(
            @"\b(NullReferenceException|NullPointerException|IndexOutOfRange|StackOverflow|" +
            @"KeyNotFoundException|ArgumentException|InvalidOperation|TypeError|ValueError|" +
            @"AttributeError|error|exception|crash|fail|broken|traceback|stacktrace|" +
            @"System\..*Exception|at\s+\w+.*line\s+\d+)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        
        private static readonly Regex StacktracePattern = new(
            @"(at\s+[\w\.]+\(.*\)\s+in|line\s+\d+|\s+---\s+End of|Exception.*:\s*\n)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        
        private static readonly Regex LanguagePattern = new(
            @"\b(C#|csharp|Python|JavaScript|TypeScript|Go|Rust|Java|Kotlin|Swift|Ruby|PHP|WPF|XAML|SQL)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        
        private static readonly Regex ActionVerbPattern = new(
            @"\b(fix|write|add|create|generate|build|implement|refactor|rename|move|" +
            @"extract|remove|delete|update|change|replace|convert|migrate|optimize)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        
        private static readonly Regex ExplanationVerbPattern = new(
            @"\b(explain|understand|what|why|how|describe|show|tell|mean|overview|" +
            @"difference|compare|summarize|works?|does|is|are)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static QuerySignals Extract(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return new QuerySignals();

            var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var wordCount = words.Length;

            var symbolMatch = SymbolPattern.Match(query);
            var fileMatch = FilePattern.Match(query);
            var langMatch = LanguagePattern.Match(query);

            bool mentionsError = ErrorPattern.IsMatch(query);
            bool mentionsStacktrace = StacktracePattern.IsMatch(query);
            bool asksForAction = ActionVerbPattern.IsMatch(query);
            bool asksForExplanation = ExplanationVerbPattern.IsMatch(query);

            
            bool isAmbiguous = asksForAction && asksForExplanation && wordCount < 15;

            return new QuerySignals
            {
                MentionsSymbol = symbolMatch.Success,
                MentionsFile = fileMatch.Success,
                MentionsError = mentionsError,
                MentionsLanguage = langMatch.Success,
                MentionsStacktrace = mentionsStacktrace,
                IsShortQuery = wordCount < 6,
                IsLongQuery = wordCount > 20,
                IsAmbiguous = isAmbiguous,
                AsksForAction = asksForAction,
                AsksForExplanation = asksForExplanation,
                DetectedSymbol = symbolMatch.Success ? symbolMatch.Value : null,
                DetectedFile = fileMatch.Success ? fileMatch.Value : null,
                DetectedLanguage = langMatch.Success ? langMatch.Value : null,
            };
        }
    }
}