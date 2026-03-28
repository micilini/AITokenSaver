using System.Text.RegularExpressions;
using AITokenSaver.Core.Constants;
using AITokenSaver.Core.Models;

namespace AITokenSaver.Core.Database
{
    
    
    
    
    public static class SymbolSearchEngine
    {
        private static readonly Regex IdentRegex = new(
            @"\b[a-zA-Z_][a-zA-Z0-9_]{2,}\b", RegexOptions.Compiled);

        public static List<SymbolEntry> Search(
            IndexDatabase db,
            string query,
            int limit = 30,
            bool modeIsVerify = false)
        {
            var queryTokens = SymbolScorer.ExtractQueryTokens(query);
            var ftsQuery = BuildFtsQuery(query, queryTokens);

            List<SymbolEntry> candidates;

            if (!string.IsNullOrEmpty(ftsQuery))
            {
                try
                {
                    candidates = db.SearchSymbolsFts(ftsQuery, limit * 3);
                }
                catch
                {
                    candidates = new List<SymbolEntry>();
                }

                if (candidates.Count == 0)
                    candidates = FallbackSearch(db, query, queryTokens, limit);
            }
            else
            {
                candidates = FallbackSearch(db, query, queryTokens, limit);
            }

            if (candidates.Count == 0)
                return new List<SymbolEntry>();

            return candidates
                .Select(s => SymbolScorer.Score(s, queryTokens, query, modeIsVerify))
                .Where(s => s.Score > 0.0)
                .OrderByDescending(s => s.Score)
                .Take(limit)
                .Select(s => s.Symbol)
                .ToList();
        }

        public static List<string> RankCandidateFiles(
            List<SymbolEntry> symbols,
            string query,
            int maxPaths = 5,
            bool modeIsVerify = false,
            ProjectMemory? memory = null)
            => RankCandidateFilesWithReasons(symbols, query, maxPaths, modeIsVerify, memory)
                .Select(r => r.Path)
                .ToList();

        
        
        
        public static List<(string Path, double Score, string Reason)> RankCandidateFilesWithReasons(
            List<SymbolEntry> symbols,
            string query,
            int maxPaths = 5,
            bool modeIsVerify = false,
            ProjectMemory? memory = null)
        {
            if (symbols.Count == 0)
                return new List<(string, double, string)>();

            var queryTokens = SymbolScorer.ExtractQueryTokens(query);
            var fileScores = new Dictionary<string, double>();
            var fileReasons = new Dictionary<string, List<string>>();

            foreach (var symbol in symbols)
            {
                var scored = SymbolScorer.Score(symbol, queryTokens, query, modeIsVerify);
                var path = symbol.Path.Replace("\\", "/");
                var fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

                fileScores[symbol.Path] = fileScores.GetValueOrDefault(symbol.Path, 0.0) + scored.Score;
                fileReasons.TryAdd(symbol.Path, new List<string>());

                
                if (!string.IsNullOrEmpty(scored.ScoreReason))
                    fileReasons[symbol.Path].Add($"symbol '{symbol.Name}': {scored.ScoreReason}");

                
                if (queryTokens.Any(qt => fileName.Contains(qt)))
                {
                    fileScores[symbol.Path] += 0.30;
                    fileReasons[symbol.Path].Add("filename matches query tokens (+0.30)");
                }

                
                var depth = path.Count(c => c == '/');
                if (depth <= 2)
                {
                    fileScores[symbol.Path] += 0.10;
                    fileReasons[symbol.Path].Add("root-level file — likely central (+0.10)");
                }
                else if (depth >= 5)
                {
                    fileScores[symbol.Path] -= 0.05;
                    fileReasons[symbol.Path].Add("deep path — lower priority (-0.05)");
                }

                
                if (memory != null)
                {
                    var memBoost = memory.GetFileBoost(symbol.Path);
                    if (memBoost > 0)
                    {
                        fileScores[symbol.Path] += memBoost;
                        fileReasons[symbol.Path].Add($"frequently accessed in this project (+{memBoost:F2})");
                    }
                }
            }

            return fileScores
                .OrderByDescending(kv => kv.Value)
                .Take(maxPaths)
                .Select(kv =>
                {
                    var reasons = fileReasons.TryGetValue(kv.Key, out var r) && r.Count > 0
                        ? r.First() 
                        : "symbol match";
                    return (kv.Key, kv.Value, reasons);
                })
                .ToList();
        }

        public static string BuildFtsQuery(string query, List<string>? preTokens = null)
        {
            var words = IdentRegex.Matches(query)
                .Select(m => m.Value)
                .ToList();

            var tech = words
                .Where(w => w.Contains('_') ||
                    (w.Length >= 3 && char.IsLower(w[0]) && w.Any(char.IsUpper)))
                .ToList();

            var natural = words
                .Where(w => !AppConstants.StopWords.Contains(w) &&
                            w.Length >= 4 &&
                            !tech.Contains(w))
                .ToList();

            var terms = tech.Select(w => $"\"{w}\"")
                .Concat(natural.Select(w => $"{w}*"))
                .ToList();

            if (terms.Count == 0)
                terms = words.Where(w => w.Length >= 3)
                             .Select(w => $"{w}*")
                             .ToList();

            return terms.Count > 0 ? string.Join(" OR ", terms) : "";
        }

        private static List<SymbolEntry> FallbackSearch(
            IndexDatabase db, string query, List<string> queryTokens, int limit)
        {
            var techWords = IdentRegex.Matches(query)
                .Select(m => m.Value)
                .Where(w => w.Contains('_') || w.Length >= 5)
                .ToList();

            var pattern = techWords.Count > 0
                ? techWords[0]
                : query.Substring(0, Math.Min(30, query.Length));

            return db.SearchSymbolsLike(pattern, limit);
        }
    }
}