using System.Text.RegularExpressions;
using AITokenSaver.Core.Models;

namespace AITokenSaver.Core.Database
{
    
    
    
    
    
    
    
    
    
    
    public static class SymbolScorer
    {
        
        private static readonly Regex CamelSplitter = new(
            @"(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])|(?=[0-9])|(?<=[0-9])",
            RegexOptions.Compiled);

        private static readonly Regex SnakeSplitter = new(@"[_\-]", RegexOptions.Compiled);

        private static readonly HashSet<string> GeneratedPathMarkers = new(StringComparer.OrdinalIgnoreCase)
        {
            "migrations", "generated", "scaffolded", "designer",
            "assemblyinfo", "globalusings", "obj/", "bin/",
            ".g.cs", ".designer.cs",
        };

        private static readonly HashSet<string> VendorPathMarkers = new(StringComparer.OrdinalIgnoreCase)
        {
            "node_modules", "vendor", "third_party", "thirdparty",
            "packages/", "wwwroot/lib",
        };

        private static readonly HashSet<string> TestPathMarkers = new(StringComparer.OrdinalIgnoreCase)
        {
            "tests/", "/test_", "test_", "/tests/", ".tests/",
            "spec/", "/spec_", "_spec.", ".spec.",
            "test.cs", "tests.cs",
        };

        
        private static readonly Dictionary<string, double> KindWeight = new(StringComparer.OrdinalIgnoreCase)
        {
            ["class"] = 1.00,
            ["interface"] = 0.95,
            ["enum"] = 0.80,
            ["function"] = 0.85,
            ["method"] = 0.80,
            ["property"] = 0.65,
            ["field"] = 0.50,
            ["constant"] = 0.55,
            ["variable"] = 0.40,
        };

        
        private static Dictionary<string, double> _packKindWeights = new(StringComparer.OrdinalIgnoreCase);
        private static HashSet<string> _packTestMarkers = new(StringComparer.OrdinalIgnoreCase);
        private static HashSet<string> _packVendorMarkers = new(StringComparer.OrdinalIgnoreCase);
        private static Packs.PackVisibilityRules? _packVisibilityRules;
        private static readonly object _packScoringLock = new();

        
        
        
        
        public static void MergePackScoring(List<Packs.PackDefinition> packs)
        {
            lock (_packScoringLock)
            {
                var kindWeights = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                var testMarkers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var vendorMarkers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                Packs.PackVisibilityRules? visRules = null;

                foreach (var pack in packs)
                {
                    if (pack.Scoring == null) continue;

                    
                    foreach (var (kind, weight) in pack.Scoring.KindWeights)
                        if (!KindWeight.ContainsKey(kind))
                            kindWeights[kind] = weight;

                    foreach (var marker in pack.TestPathMarkers)
                        testMarkers.Add(marker);

                    foreach (var marker in pack.VendorPathMarkers)
                        vendorMarkers.Add(marker);

                    
                    if (pack.Scoring.VisibilityRules != null)
                        visRules = pack.Scoring.VisibilityRules;
                }

                _packKindWeights = kindWeights;
                _packTestMarkers = testMarkers;
                _packVendorMarkers = vendorMarkers;
                _packVisibilityRules = visRules;
            }
        }

        
        
        
        
        
        
        
        public static ScoredSymbol Score(
            SymbolEntry symbol,
            List<string> queryTokens,
            string queryRaw,
            bool modeIsVerify = false)
        {
            var lexical = ComputeLexicalScore(symbol, queryTokens, queryRaw);
            var structural = ComputeStructuralScore(symbol);
            var penalty = ComputePenalty(symbol, modeIsVerify);

            var reasons = new List<string>();
            if (lexical > 0.5) reasons.Add($"lex={lexical:F2}");
            if (structural > 0) reasons.Add($"struct={structural:F2}");
            if (penalty > 0) reasons.Add($"pen=-{penalty:F2}");

            return new ScoredSymbol
            {
                Symbol = symbol,
                LexicalScore = lexical,
                StructuralScore = structural,
                Penalty = penalty,
                Score = lexical + structural - penalty,
                ScoreReason = string.Join(", ", reasons),
            };
        }

        
        
        

        private static double ComputeLexicalScore(SymbolEntry symbol, List<string> queryTokens, string queryRaw)
        {
            if (queryTokens.Count == 0) return 0.0;

            var nameLower = symbol.Name.ToLowerInvariant();
            var nameTokens = TokenizeIdentifier(symbol.Name);
            var pathLower = symbol.Path.ToLowerInvariant().Replace("\\", "/");

            double score = 0.0;

            
            if (nameLower == queryRaw.Trim().ToLowerInvariant())
                score += 1.5;

            foreach (var qt in queryTokens)
            {
                
                if (nameLower == qt)
                    score += 1.0;
                
                else if (nameLower.StartsWith(qt))
                    score += 0.75;
                
                else if (nameLower.Contains(qt))
                    score += 0.45;

                
                if (nameTokens.Contains(qt))
                    score += 0.60;

                
                if (pathLower.Contains(qt))
                    score += 0.20;

                
                if (!string.IsNullOrEmpty(symbol.Docstring) &&
                    symbol.Docstring.ToLowerInvariant().Contains(qt))
                    score += 0.15;
            }

            
            if (queryTokens.Count >= 2 && queryTokens.All(qt => nameTokens.Contains(qt)))
                score += 0.40;

            
            return score / Math.Max(1, queryTokens.Count);
        }

        
        
        

        private static double ComputeStructuralScore(SymbolEntry symbol)
        {
            double score = 0.0;

            
            if (symbol.StructuralWeight > 0.0)
            {
                score += symbol.StructuralWeight * 0.35;
            }
            else
            {
                
                double kindW = KindWeight.TryGetValue(symbol.Kind, out var kw)
                    ? kw
                    : _packKindWeights.TryGetValue(symbol.Kind, out var pkw) ? pkw : 0.50;
                score += kindW * 0.30;
                if (!symbol.Name.StartsWith("_") && !symbol.Name.StartsWith("m_"))
                    score += 0.10;
            }

            
            if (symbol.Visibility == "public")
                score += 0.12;
            else if (symbol.Visibility is "private" or "protected")
                score -= 0.05;
            else if (!symbol.Name.StartsWith("_"))
                score += 0.06; 

            
            if (_packVisibilityRules != null && string.IsNullOrEmpty(symbol.Visibility))
            {
                if (char.IsUpper(symbol.Name[0]) && _packVisibilityRules.StartsUppercase != null)
                    score += _packVisibilityRules.StartsUppercase.Boost;
                else if (char.IsLower(symbol.Name[0]) && _packVisibilityRules.StartsLowercase != null)
                    score -= _packVisibilityRules.StartsLowercase.Penalty;
            }

            
            if (symbol.IsTestSymbol)
                score -= 0.20;

            
            if (symbol.StartLine <= 30)
                score += 0.08;
            else if (symbol.StartLine <= 80)
                score += 0.04;

            
            if (!string.IsNullOrEmpty(symbol.Docstring))
                score += 0.10;

            
            if (symbol.Language is "C_Sharp" or "TypeScript")
                score += 0.05;

            return score;
        }

        
        
        

        private static double ComputePenalty(SymbolEntry symbol, bool modeIsVerify)
        {
            var pathNorm = symbol.Path.ToLowerInvariant().Replace("\\", "/");
            double penalty = 0.0;

            
            if (GeneratedPathMarkers.Any(m => pathNorm.Contains(m)))
                penalty += 0.80;

            
            if (VendorPathMarkers.Any(m => pathNorm.Contains(m)) ||
                _packVendorMarkers.Any(m => pathNorm.Contains(m)))
                penalty += 0.90;

            
            if (!modeIsVerify && (
                TestPathMarkers.Any(m => pathNorm.Contains(m)) ||
                _packTestMarkers.Any(m => pathNorm.Contains(m))))
                penalty += 0.60;

            
            if (symbol.Name.StartsWith("__") || symbol.Name.StartsWith("_m"))
                penalty += 0.15;

            
            if (symbol.Name.Length <= 1 || symbol.Name.All(char.IsDigit))
                penalty += 0.50;

            return penalty;
        }

        
        
        

        
        
        
        
        
        public static HashSet<string> TokenizeIdentifier(string name)
        {
            var afterCamel = CamelSplitter.Replace(name, " ");
            var afterSnake = SnakeSplitter.Replace(afterCamel, " ");
            return afterSnake
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.ToLowerInvariant())
                .Where(t => t.Length >= 2)
                .ToHashSet();
        }

        
        
        
        public static List<string> ExtractQueryTokens(string query)
        {
            return Regex.Matches(query.ToLowerInvariant(), @"\b[a-z][a-z0-9]{2,}\b")
                .Select(m => m.Value)
                .Where(t => t.Length >= 3)
                .Distinct()
                .ToList();
        }
    }
}