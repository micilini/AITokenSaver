using System.Text;
using AITokenSaver.Core.Database;
using AITokenSaver.Core.Models;
using AITokenSaver.Core.Retrieval;

namespace AITokenSaver.Core.Context
{
    
    
    
    
    
    
    
    
    public static class ContentLayerRenderer
    {
        

        
        
        
        public static string RenderQueryUnderstanding(IntentResult intent, RetrievalStrategy strategy)
        {
            var sb = new StringBuilder();
            sb.AppendLine("## Query Understanding");

            var modeName = intent.PrimaryMode.ToString().ToLowerInvariant();
            sb.AppendLine($"mode: {modeName}");

            if (intent.Subtype != QuerySubtype.None)
                sb.AppendLine($"subtype: {FormatSubtype(intent.Subtype)}");

            sb.AppendLine($"profile: {FormatProfile(strategy.Profile)}");
            sb.AppendLine($"confidence: {intent.Confidence:P0}");

            if (intent.Signals.MentionsSymbol && intent.Signals.DetectedSymbol != null)
                sb.AppendLine($"detected-symbol: {intent.Signals.DetectedSymbol}");

            if (intent.Signals.MentionsFile && intent.Signals.DetectedFile != null)
                sb.AppendLine($"detected-file: {intent.Signals.DetectedFile}");

            if (intent.Signals.MentionsError)
                sb.AppendLine("signal: error-or-exception mentioned");

            if (intent.Signals.MentionsStacktrace)
                sb.AppendLine("signal: stacktrace detected");

            
            if (!string.IsNullOrEmpty(intent.ReasonLabel))
                sb.AppendLine($"mode-reason: {intent.ReasonLabel}");

            if (!string.IsNullOrEmpty(strategy.ReasonLabel))
                sb.AppendLine($"profile-reason: {strategy.ReasonLabel}");

            sb.AppendLine($"strategy-confidence: {strategy.ResolutionConfidence:P0}");

            return sb.ToString().TrimEnd();
        }

        

        
        
        
        public static string RenderWorkspaceSnapshot(IndexDatabase db, string rootPath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("## Workspace Snapshot");

            var pm = db.GetAllProjectMap();
            if (pm.Count > 0)
            {
                foreach (var (k, v) in pm)
                    sb.AppendLine($"{k}: {v}");
            }
            else
            {
                sb.AppendLine($"root: {rootPath}");

                try
                {
                    var topDirs = Directory.GetDirectories(rootPath)
                        .Select(d => Path.GetFileName(d))
                        .Where(n => !n.StartsWith('.'))
                        .OrderBy(n => n)
                        .Take(20);
                    sb.AppendLine($"dirs: {string.Join(", ", topDirs)}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[ContentLayerRenderer] Could not list directories in '{rootPath}': {ex.Message}");
                }

                
                var projectFile = FindProjectFile(rootPath);
                if (projectFile != null)
                {
                    sb.AppendLine($"project-file: {Path.GetFileName(projectFile)}");

                    
                    var ext = Path.GetExtension(projectFile).ToLowerInvariant();
                    if (ext != ".sln")
                    {
                        try
                        {
                            var content = File.ReadAllText(projectFile);
                            sb.AppendLine(content.Length > 800 ? content[..800] : content);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine(
                                $"[ContentLayerRenderer] Could not read project file '{projectFile}': {ex.Message}");
                        }
                    }
                }

                
                foreach (var name in new[] { "README.md", "README.rst", "README.txt", "readme.md" })
                {
                    var f = Path.Combine(rootPath, name);
                    if (!File.Exists(f)) continue;
                    try
                    {
                        sb.AppendLine("--- readme (first 12 lines) ---");
                        foreach (var line in File.ReadLines(f).Take(12))
                            sb.AppendLine(line);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine(
                            $"[ContentLayerRenderer] Could not read README at '{f}': {ex.Message}");
                    }
                    break;
                }
            }

            var (files, symbols, byLanguage) = db.GetStats();
            sb.AppendLine($"\nindex: {files} files, {symbols} symbols");
            if (byLanguage.Count > 0)
            {
                var langs = string.Join(", ", byLanguage.Take(6).Select(kv => $"{kv.Key}({kv.Value})"));
                sb.AppendLine($"languages: {langs}");
            }

            return sb.ToString().TrimEnd();
        }

        

        
        
        
        public static string RenderCandidateMap(
            IndexDatabase db,
            List<SymbolEntry> relevantSymbols,
            List<string> relevantPaths,
            int symbolLimit,
            List<(string Path, double Score, string Reason)>? fileRankings = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("## Candidate Map");

            if (relevantPaths.Count > 0)
            {
                sb.AppendLine($"top-files ({relevantPaths.Count}):");
                foreach (var p in relevantPaths)
                {
                    
                    var ranking = fileRankings?.FirstOrDefault(r => r.Path == p);
                    if (ranking.HasValue && ranking.Value.Score > 0)
                        sb.AppendLine($"  {p}  [score={ranking.Value.Score:F2}, why: {ranking.Value.Reason}]");
                    else
                        sb.AppendLine($"  {p}");
                }
                sb.AppendLine();
            }

            var symbolsToShow = relevantSymbols
                .Take(symbolLimit)
                .GroupBy(s => s.Path)
                .ToList();

            if (symbolsToShow.Count == 0 && relevantPaths.Count > 0)
            {
                
                var seenIds = new HashSet<long>();
                foreach (var path in relevantPaths.Take(3))
                {
                    foreach (var sym in db.GetSymbolsForFile(path))
                    {
                        if (seenIds.Add(sym.Id))
                            symbolsToShow = symbolsToShow
                                .Append(new[] { sym }.GroupBy(s => s.Path).First())
                                .ToList();
                    }
                }
            }

            if (symbolsToShow.Count > 0)
            {
                sb.AppendLine("candidate-symbols:");
                string? currentPath = null;
                foreach (var sym in relevantSymbols.Take(symbolLimit))
                {
                    if (sym.Path != currentPath)
                    {
                        currentPath = sym.Path;
                        sb.AppendLine($"\n  --- {currentPath} ---");
                    }
                    sb.AppendLine($"  {FormatSymbolLine(sym)}");
                }
            }

            return sb.ToString().TrimEnd();
        }

        

        
        
        
        public static string RenderDecisiveFile(string filePath, int maxLines, string[]? sourceLines = null)
        {
            sourceLines ??= ReadLines(filePath);
            if (sourceLines == null)
                return $"### {filePath}\n(unreadable)";

            var total = sourceLines.Length;
            var sb = new StringBuilder();
            sb.AppendLine($"### {filePath} ({total} lines)");

            var cap = Math.Min(maxLines, total);
            for (int i = 0; i < cap; i++)
                sb.AppendLine(sourceLines[i]);

            if (total > maxLines)
                sb.AppendLine($"... ({total - maxLines} more lines omitted)");

            return sb.ToString().TrimEnd();
        }

        

        
        
        
        public static string RenderSupportingEvidence(
            string filePath,
            List<SymbolEntry> symbols,
            int maxBodyLines,
            string[]? sourceLines = null)
        {
            sourceLines ??= ReadLines(filePath);
            if (sourceLines == null)
                return $"### {filePath}\n(unreadable)";

            var sb = new StringBuilder();
            sb.AppendLine($"### {filePath} [outline]");

            foreach (var sym in symbols)
            {
                var start = Math.Max(0, sym.StartLine - 1);
                var end = Math.Min(sym.EndLine - 1, sourceLines.Length - 1);
                var bodyEnd = Math.Min(start + maxBodyLines, end);

                sb.AppendLine();
                for (int i = start; i <= bodyEnd; i++)
                    sb.AppendLine(sourceLines[i]);
                if (bodyEnd < end)
                    sb.AppendLine("    ...");
            }

            return sb.ToString().TrimEnd();
        }

        

        
        
        
        public static string RenderCrossFileRelations(
            List<string> expandedPaths,
            List<string> originalPaths,
            Dictionary<string, string>? expansionReasons = null)
        {
            var added = expandedPaths
                .Where(p => !originalPaths.Contains(p))
                .ToList();

            if (added.Count == 0)
                return "";

            var sb = new StringBuilder();
            sb.AppendLine("## Cross-File Relations");
            sb.AppendLine("files added by dependency tracing:");
            foreach (var p in added)
            {
                
                var reason = expansionReasons != null && expansionReasons.TryGetValue(p, out var r)
                    ? $"  [{r}]"
                    : "";
                sb.AppendLine($"  + {p}{reason}");
            }

            return sb.ToString().TrimEnd();
        }

        

        
        
        
        public static string RenderConfidenceNotice(IntentResult intent)
        {
            var sb = new StringBuilder();
            sb.AppendLine("## Confidence Notice");
            sb.AppendLine($"confidence: {intent.Confidence:P0} — query may be ambiguous");
            sb.AppendLine($"reason: {intent.ReasonLabel}");
            sb.AppendLine("suggestion: review the candidate map and adjust mode if needed");
            return sb.ToString().TrimEnd();
        }

        

        
        
        
        public static string RenderBudgetSummary(
            int used, int available,
            List<string> omittedPaths,
            Dictionary<string, string>? omissionReasons = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("## Budget Summary");
            sb.AppendLine($"tokens used: {used} / {available} ({(double)used / available:P0})");

            if (omittedPaths.Count > 0)
            {
                sb.AppendLine($"omitted ({omittedPaths.Count} files):");
                foreach (var p in omittedPaths.Take(10))
                {
                    
                    var reason = omissionReasons != null && omissionReasons.TryGetValue(p, out var r)
                        ? $"  [{r}]"
                        : "  [budget exhausted]";
                    sb.AppendLine($"  - {p}{reason}");
                }
            }

            return sb.ToString().TrimEnd();
        }

        

        public static string[]? ReadLines(string filePath)
        {
            try { return File.ReadAllLines(filePath); }
            catch { return null; }
        }

        private static string FormatSymbolLine(SymbolEntry sym)
        {
            var sb = new StringBuilder();

            
            if (!string.IsNullOrEmpty(sym.Visibility))
                sb.Append($"[{sym.Visibility} {sym.Kind}]");
            else
                sb.Append($"[{sym.Kind}]");

            sb.Append($" {sym.Name}");
            if (!string.IsNullOrEmpty(sym.Params)) sb.Append(sym.Params);
            if (!string.IsNullOrEmpty(sym.ReturnType)) sb.Append($" -> {sym.ReturnType}");

            
            if (!string.IsNullOrEmpty(sym.Container))
                sb.Append($"  in {sym.Container}");

            sb.Append($"  @ {sym.Path}:{sym.StartLine}");

            
            if (!string.IsNullOrEmpty(sym.Namespace))
                sb.Append($"  ({sym.Namespace})");

            return sb.ToString();
        }

        private static string? FindProjectFile(string rootPath)
        {
            foreach (var name in new[] { "pyproject.toml", "package.json", "Cargo.toml", "go.mod", "setup.py" })
            {
                var f = Path.Combine(rootPath, name);
                if (File.Exists(f)) return f;
            }
            try
            {
                return Directory.GetFiles(rootPath, "*.csproj", SearchOption.TopDirectoryOnly).FirstOrDefault()
                    ?? Directory.GetFiles(rootPath, "*.sln", SearchOption.TopDirectoryOnly).FirstOrDefault();
            }
            catch { return null; }
        }

        private static string FormatSubtype(QuerySubtype subtype) => subtype switch
        {
            QuerySubtype.StacktraceIssue => "stacktrace-issue",
            QuerySubtype.MissingSymbol => "missing-symbol",
            QuerySubtype.BrokenFlow => "broken-flow",
            QuerySubtype.ArchitectureRefactor => "architecture-refactor",
            QuerySubtype.NamingCleanup => "naming-cleanup",
            QuerySubtype.DependencyTrace => "dependency-trace",
            QuerySubtype.TestGap => "test-gap",
            QuerySubtype.OnboardingQuestion => "onboarding",
            _ => subtype.ToString().ToLowerInvariant(),
        };

        private static string FormatProfile(RetrievalProfile profile) => profile switch
        {
            RetrievalProfile.QuickAnswer => "quick-answer",
            RetrievalProfile.DeepDebug => "deep-debug",
            RetrievalProfile.SourceFirst => "source-first",
            RetrievalProfile.OverviewFirst => "overview-first",
            RetrievalProfile.ArchitectureInspection => "architecture-inspection",
            RetrievalProfile.TestGenerationPrep => "test-generation-prep",
            RetrievalProfile.NarrowFileFocus => "narrow-file-focus",
            _ => "balanced-exploration",
        };
    }
}