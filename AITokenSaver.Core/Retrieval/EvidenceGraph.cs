using System.Text.RegularExpressions;
using AITokenSaver.Core.Database;
using AITokenSaver.Core.Models;

namespace AITokenSaver.Core.Retrieval
{
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    public class EvidenceGraph
    {
        private readonly List<EvidenceEdge> _edges = new();

        
        private static readonly Regex CSharpUsing = new(
            @"^\s*using\s+([\w\.]+)\s*;", RegexOptions.Multiline | RegexOptions.Compiled);

        private static readonly Regex CSharpInherits = new(
            @"class\s+\w+\s*(?:<[^>]+>)?\s*:\s*([\w,\s<>]+)\s*(?:\{|$|where)",
            RegexOptions.Compiled);

        private static readonly Regex PythonImport = new(
            @"^\s*(?:from|import)\s+([\w\.]+)", RegexOptions.Multiline | RegexOptions.Compiled);

        private static readonly Regex JsImport = new(
            @"(?:from|require)\s*\(?\s*['""](\./[^'""]+)['""]",
            RegexOptions.Compiled);

        private static readonly Regex JsExtends = new(
            @"(?:extends|implements)\s+([\w]+)", RegexOptions.Compiled);

        
        
        

        
        
        
        
        public static EvidenceGraph Build(
            IndexDatabase db,
            string rootPath,
            List<string> candidatePaths,
            List<SymbolEntry> candidateSymbols)
        {
            var graph = new EvidenceGraph();
            var indexed = new HashSet<string>(db.ListIndexedPaths());

            
            var candidateTokenSets = candidateSymbols
                .GroupBy(s => s.Path)
                .ToDictionary(
                    g => g.Key,
                    g => g.SelectMany(s => SymbolScorer.TokenizeIdentifier(s.Name)).ToHashSet()
                );

            
            
            var compiledSymbolPatterns = candidateSymbols
                .Where(s => s.Name.Length >= 4)
                .Select(s => (
                    sym: s,
                    regex: new Regex(
                        $@"\b{Regex.Escape(s.Name)}\b",
                        RegexOptions.Compiled,
                        TimeSpan.FromMilliseconds(500))
                ))
                .ToList();

            
            foreach (var candidatePath in candidatePaths)
            {
                var fullPath = Path.IsPathRooted(candidatePath)
                    ? candidatePath
                    : Path.Combine(rootPath, candidatePath);

                if (!File.Exists(fullPath)) continue;

                string content;
                try { content = File.ReadAllText(fullPath); }
                catch { continue; }

                var ext = Path.GetExtension(candidatePath).ToLowerInvariant();

                
                foreach (var targetPath in DetectImports(content, candidatePath, ext, indexed, rootPath))
                {
                    if (targetPath != candidatePath)
                        graph.AddEdge(candidatePath, targetPath, EdgeKind.DirectImport,
                            $"{candidatePath} imports {targetPath}");
                }

                
                foreach (var targetPath in DetectInheritance(content, ext, indexed, db))
                {
                    if (targetPath != candidatePath)
                        graph.AddEdge(candidatePath, targetPath, EdgeKind.InheritanceOrImplementation,
                            $"{candidatePath} inherits/implements from {targetPath}");
                }

                
                
                
                
                foreach (var (sym, symRegex) in compiledSymbolPatterns)
                {
                    if (sym.Path == candidatePath) continue;

                    
                    if (!content.Contains(sym.Name, StringComparison.Ordinal)) continue;

                    if (symRegex.IsMatch(content))
                    {
                        graph.AddEdge(candidatePath, sym.Path, EdgeKind.NominalReference,
                            $"{candidatePath} references symbol {sym.Name} from {sym.Path}");
                    }
                }

                
                var candidateDir = Path.GetDirectoryName(candidatePath)?.Replace("\\", "/") ?? "";
                foreach (var other in indexed.Where(p => p != candidatePath))
                {
                    var otherDir = Path.GetDirectoryName(other)?.Replace("\\", "/") ?? "";
                    if (!string.IsNullOrEmpty(candidateDir) && candidateDir == otherDir)
                    {
                        graph.AddEdge(candidatePath, other, EdgeKind.ModuleProximity,
                            $"same module: {candidateDir}");
                    }
                }
            }

            
            
            var paths = candidatePaths.ToList();
            for (int i = 0; i < paths.Count; i++)
            {
                for (int j = i + 1; j < paths.Count; j++)
                {
                    if (!candidateTokenSets.TryGetValue(paths[i], out var tokensA)) continue;
                    if (!candidateTokenSets.TryGetValue(paths[j], out var tokensB)) continue;

                    var shared = tokensA.Intersect(tokensB).Where(t => t.Length >= 4).ToList();
                    if (shared.Count >= 2)
                    {
                        graph.AddEdge(paths[i], paths[j], EdgeKind.SemanticCooccurrence,
                            $"shared tokens: {string.Join(", ", shared.Take(3))}");
                        graph.AddEdge(paths[j], paths[i], EdgeKind.SemanticCooccurrence,
                            $"shared tokens: {string.Join(", ", shared.Take(3))}");
                    }
                }
            }

            return graph;
        }

        
        
        

        
        
        
        
        
        public List<string> GetExpansionCandidates(
            List<string> currentPaths,
            int maxExpand = 3,
            double minWeight = 0.30)
        {
            var currentSet = new HashSet<string>(currentPaths);
            var scores = new Dictionary<string, double>();

            foreach (var edge in _edges)
            {
                
                if (!currentSet.Contains(edge.SourcePath)) continue;
                
                if (currentSet.Contains(edge.TargetPath)) continue;

                scores[edge.TargetPath] = scores.GetValueOrDefault(edge.TargetPath, 0.0)
                    + edge.Weight;
            }

            return scores
                .Where(kv => kv.Value >= minWeight)
                .OrderByDescending(kv => kv.Value)
                .Take(maxExpand)
                .Select(kv => kv.Key)
                .ToList();
        }

        
        
        
        
        public List<string> GetHubFiles(int topN = 3)
        {
            return _edges
                .GroupBy(e => e.TargetPath)
                .Select(g => new
                {
                    Path = g.Key,
                    Score = g.Sum(e => e.Weight),
                    EdgeCount = g.Count()
                })
                .Where(x => x.EdgeCount >= 2)
                .OrderByDescending(x => x.Score)
                .Take(topN)
                .Select(x => x.Path)
                .ToList();
        }

        
        
        

        private void AddEdge(string source, string target, EdgeKind kind, string reason)
        {
            
            if (_edges.Any(e => e.SourcePath == source && e.TargetPath == target && e.Kind == kind))
                return;

            _edges.Add(new EvidenceEdge
            {
                SourcePath = source,
                TargetPath = target,
                Kind = kind,
                Weight = EvidenceEdge.DefaultWeight(kind),
                Reason = reason,
            });
        }

        private static IEnumerable<string> DetectImports(
            string content, string filePath, string ext,
            HashSet<string> indexed, string rootPath)
        {
            var found = new List<string>();
            var fileDir = Path.GetDirectoryName(filePath)?.Replace("\\", "/") ?? "";

            if (ext == ".cs")
            {
                foreach (Match m in CSharpUsing.Matches(content))
                {
                    var ns = m.Groups[1].Value.Replace(".", "/");
                    foreach (var candidate in new[]
                        { $"{ns}.cs", $"src/{ns}.cs", $"{ns}/index.cs" })
                    {
                        if (indexed.Contains(candidate)) { found.Add(candidate); break; }
                    }
                }
            }
            else if (ext == ".py")
            {
                foreach (Match m in PythonImport.Matches(content))
                {
                    var modPath = m.Groups[1].Value.Replace(".", "/");
                    foreach (var candidate in new[]
                        { $"src/{modPath}.py", $"{modPath}.py", $"src/{modPath}/__init__.py" })
                    {
                        if (indexed.Contains(candidate)) { found.Add(candidate); break; }
                    }
                }
            }
            else if (ext is ".ts" or ".tsx" or ".js" or ".jsx")
            {
                foreach (Match m in JsImport.Matches(content))
                {
                    var clean = m.Groups[1].Value.TrimStart('.', '/');
                    foreach (var jsExt in new[] { ".ts", ".tsx", ".js", ".jsx" })
                    {
                        var candidate = $"{fileDir}/{clean}{jsExt}".TrimStart('/');
                        if (indexed.Contains(candidate)) { found.Add(candidate); break; }
                    }
                }
            }

            return found.Distinct();
        }

        private static IEnumerable<string> DetectInheritance(
            string content, string ext,
            HashSet<string> indexed, IndexDatabase db)
        {
            var found = new List<string>();

            IEnumerable<string> baseNames = ext == ".cs"
                ? CSharpInherits.Matches(content)
                    .SelectMany(m => m.Groups[1].Value
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim().Split('<')[0].Trim()))
                : ext is ".ts" or ".tsx" or ".js" or ".jsx"
                    ? JsExtends.Matches(content).Select(m => m.Groups[1].Value)
                    : Enumerable.Empty<string>();

            foreach (var baseName in baseNames.Where(n => n.Length >= 3))
            {
                
                var matches = db.SearchSymbolsLike(baseName, 5)
                    .Where(s => s.Kind is "class" or "interface" && s.Name == baseName)
                    .Select(s => s.Path)
                    .Distinct();

                found.AddRange(matches);
            }

            return found.Distinct();
        }
    }
}