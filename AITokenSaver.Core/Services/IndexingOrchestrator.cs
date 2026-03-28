using System.Diagnostics;
using AITokenSaver.Core.Context;
using AITokenSaver.Core.Database;
using AITokenSaver.Core.Indexer;
using AITokenSaver.Core.Models;
using AITokenSaver.Core.Retrieval;
using AITokenSaver.Core.Services.Pipeline;

namespace AITokenSaver.Core.Services
{
        
    public class IndexingOrchestrator : IDisposable
    {
        private IndexDatabase? _db;
        private readonly string _rootPath;
        private readonly string _dbPath;

        
        private List<AITokenSaver.Core.Packs.PackDefinition> _activePacks = new();

        public IndexingOrchestrator(string rootPath, string dbPath,
            List<AITokenSaver.Core.Packs.PackDefinition>? activePacks = null)
        {
            _rootPath = rootPath;
            _dbPath = dbPath;
            _activePacks = activePacks ?? new();
        }

        private IndexDatabase GetDb()
        {
            _db ??= new IndexDatabase(_dbPath);
            return _db;
        }

        

        public (int files, int symbols, TimeSpan elapsed) IndexProject(
            HashSet<string>? extensions = null,
            HashSet<string>? ignoreDirs = null,
            int maxFileSizeKb = 512,
            IProgress<string>? progress = null)
        {
            extensions ??= Constants.AppConstants.DefaultIndexExtensions;
            ignoreDirs ??= Constants.AppConstants.DefaultIgnoreDirs;

            var sw = Stopwatch.StartNew();
            var db = GetDb();
            int filesProcessed = 0, symbolsExtracted = 0;

            
            
            
            Indexer.RegexExtractor.MergePackPatterns(_activePacks);
            Indexer.LanguageMap.MergePackExtensions(_activePacks);
            Retrieval.IntentDecisionEngine.MergePackRules(_activePacks);
            Database.SymbolScorer.MergePackScoring(_activePacks);

            var allFiles = FileWalker.Walk(_rootPath, extensions, ignoreDirs, maxFileSizeKb).ToList();
            progress?.Report($"Found {allFiles.Count} files to scan...");

            foreach (var fullPath in allFiles)
            {
                var relativePath = Path.GetRelativePath(_rootPath, fullPath).Replace("\\", "/");

                var newHash = FileHasher.HashFile(fullPath);
                var existingHash = db.GetFileHash(relativePath);
                if (existingHash == newHash) continue;

                var langName = LanguageMap.GetLanguageName(fullPath);
                var fileSize = new FileInfo(fullPath).Length;
                var fileId = db.UpsertFile(relativePath, newHash, langName, fileSize);

                var symbols = new List<SymbolEntry>();

                if (langName != null)
                {
                    if (TreeSitterExtractor.SupportsLanguage(langName))
                    {
                        var (tree, source, _) = LanguageMap.ParseFile(fullPath);
                        if (tree != null)
                        {
                            symbols = TreeSitterExtractor.Extract(relativePath, tree, source, langName);
                            tree.Dispose();
                        }
                    }

                    if (symbols.Count == 0)
                    {
                        var sourceBytes = File.ReadAllBytes(fullPath);
                        symbols = RegexExtractor.Extract(relativePath, sourceBytes, langName);
                    }
                }

                foreach (var s in symbols) s.FileId = fileId;
                if (symbols.Count > 0) db.InsertSymbolsBatch(symbols);

                filesProcessed++;
                symbolsExtracted += symbols.Count;
                progress?.Report($"Indexed {relativePath} ({symbols.Count} symbols)");
            }


            var maxBytes = maxFileSizeKb * 1024L;
            foreach (var p in db.ListIndexedPaths())
            {
                var fullPath = Path.Combine(_rootPath, p);
                if (!File.Exists(fullPath))
                {
                    db.DeleteFile(p);
                    continue;
                }

                try
                {
                    var ext = Path.GetExtension(fullPath).ToLowerInvariant();
                    var fileSize = new FileInfo(fullPath).Length;

                    if (!extensions.Contains(ext) || fileSize > maxBytes)
                        db.DeleteFile(p);
                }
                catch { }
            }

            sw.Stop();
            return (filesProcessed, symbolsExtracted, sw.Elapsed);
        }

        

        public ContextResult GenerateContext(
            string query,
            string? taskOverride = null,
            int budget = 8000,
            double bufferRatio = 0.12,
            string? forceFilePath = null)
        {
            var db = GetDb();

            
            var intent = QueryAnalysisService.Analyze(query, taskOverride);

            
            var memory = db.ReadMemory();
            var (symbols, paths, fileRankings, strategy) = CandidateRetrievalService.Retrieve(
                db, query, intent, memory, budget,
                hasForceFile: !string.IsNullOrEmpty(forceFilePath));

            
            var (expandedPaths, originalPaths) = RelationshipExpansionService.Expand(
                db, _rootPath, paths, symbols, strategy, forceFilePath);

            
            return ContextCompositionService.Compose(
                db, _rootPath, intent, strategy,
                query, symbols, expandedPaths, originalPaths,
                memory, budget, bufferRatio, fileRankings);
        }

        

        public QueryPreviewResult PreviewQuery(
            string query,
            string? modeOverride = null,
            int budget = 8000,
            string? forceFilePath = null)
        {
            if (string.IsNullOrWhiteSpace(query))
                return new QueryPreviewResult { IsReady = false };

            try
            {
                var db = GetDb();

                
                var intent = QueryAnalysisService.Analyze(query, modeOverride);

                
                var memory = db.ReadMemory();
                var (symbols, candidatePaths, _, strategy) = CandidateRetrievalService.Retrieve(
                    db, query, intent, memory, budget,
                    hasForceFile: !string.IsNullOrEmpty(forceFilePath));

                
                var (expandedPaths, _) = RelationshipExpansionService.Expand(
                    db, _rootPath, candidatePaths, symbols, strategy, forceFilePath);

                var addedByExpansion = expandedPaths
                    .Where(p => !candidatePaths.Contains(p))
                    .ToList();

                
                int estimatedTokens = EstimateContextTokens(expandedPaths, strategy);

                var recommendations = BuildRecommendations(
                    intent, strategy, symbols, expandedPaths, memory);

                var topSymbols = symbols
                    .Take(6)
                    .Select(s => (s.Name, s.Kind, s.Path))
                    .ToList();

                return new QueryPreviewResult
                {
                    DetectedMode = intent.PrimaryMode.ToString().ToLowerInvariant(),
                    DetectedSubtype = intent.Subtype != QuerySubtype.None
                                            ? FormatSubtype(intent.Subtype) : "",
                    ResolvedProfile = FormatProfile(strategy.Profile),
                    ConfidencePercent = (int)(intent.Confidence * 100),
                    ReasonLabel = intent.ReasonLabel,
                    IsAmbiguous = intent.SuggestsManualReview,
                    CandidateFiles = candidatePaths,
                    ExpandedFiles = addedByExpansion,
                    TopSymbols = topSymbols,
                    EstimatedTokens = estimatedTokens,
                    BudgetTotal = budget,
                    Recommendations = recommendations,
                    IsReady = true,
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[IndexingOrchestrator] PreviewQuery failed: {ex.Message}");
                return new QueryPreviewResult { IsReady = false };
            }
        }

        

        public (int files, int symbols, Dictionary<string, int> byLanguage) GetStats()
            => GetDb().GetStats();

        public int EstimateTotalProjectTokens(
            HashSet<string>? extensions = null,
            HashSet<string>? ignoreDirs = null)
        {
            extensions ??= Constants.AppConstants.DefaultIndexExtensions;
            ignoreDirs ??= Constants.AppConstants.DefaultIgnoreDirs;

            long totalChars = 0;
            foreach (var file in FileWalker.Walk(_rootPath, extensions, ignoreDirs))
            {
                try { totalChars += new FileInfo(file).Length; }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[IndexingOrchestrator] Could not read file size for '{file}': {ex.Message}");
                }
            }
            return (int)(totalChars / 4);
        }

        public void Dispose() => _db?.Dispose();

        

        private int EstimateContextTokens(List<string> paths, RetrievalStrategy strategy)
        {
            int estimate = 120;
            if (strategy.UseWorkspaceMap) estimate += 300;
            estimate += Math.Min(strategy.SymbolIndexLimit, 40) * 20;

            int fullSourceCount = Math.Min(paths.Count, strategy.FullSourceMaxFiles);
            for (int i = 0; i < fullSourceCount; i++)
            {
                var fullPath = Path.Combine(_rootPath, paths[i]);
                if (!File.Exists(fullPath)) continue;
                try
                {
                    var capped = Math.Min(File.ReadLines(fullPath).Count(), strategy.FullSourceMaxLines);
                    estimate += capped * 12;
                }
                catch { estimate += 500; }
            }

            int skeletonCount = Math.Min(paths.Count - fullSourceCount, strategy.SkeletonMaxFiles);
            estimate += skeletonCount * strategy.SkeletonBodyLines * 12;
            return estimate;
        }

        private static List<string> BuildRecommendations(
            IntentResult intent,
            RetrievalStrategy strategy,
            List<SymbolEntry> symbols,
            List<string> paths,
            ProjectMemory? memory = null)
        {
            var recs = new List<string>();

            if (memory != null && memory.TotalQueries >= 3)
            {
                var dominant = memory.DominantMode;
                if (dominant != null && dominant != intent.PrimaryMode.ToString().ToLowerInvariant())
                    recs.Add($"?? You usually use '{dominant}' mode in this project");

                var topFile = memory.TopFiles.FirstOrDefault();
                if (topFile != null && !paths.Contains(topFile))
                    recs.Add($"?? Frequently accessed: {Path.GetFileName(topFile)}");
            }

            if (intent.SuggestsManualReview)
                recs.Add("⚠ Query is ambiguous — consider selecting a mode manually");

            if (intent.Subtype == QuerySubtype.StacktraceIssue && !intent.Signals.MentionsFile)
                recs.Add("💡 Paste the full stacktrace for more precise file targeting");

            if (paths.Count >= 4 && !intent.Signals.MentionsFile)
                recs.Add("💡 Use 'Force file' to focus on a specific file");

            if (paths.Any(p => p.ToLower().Contains("test")) && intent.PrimaryMode != QueryMode.Verify)
                recs.Add("✓ Test files found — switch to 'verify' mode if generating tests");

            if (intent.Signals.IsShortQuery && !intent.Signals.MentionsSymbol)
                recs.Add("💡 Add a class or method name to improve targeting");

            if (strategy.ExpandCrossFile && paths.Count >= 3)
                recs.Add("→ Cross-file dependency tracing active — related files included");

            if (strategy.ExpandCrossFile && paths.Count >= 4)
                recs.Add("💡 Use 'Force file' to narrow focus to a single file");

            if (intent.Confidence >= 0.85 && !intent.SuggestsManualReview)
                recs.Add("✓ High confidence — context is ready to generate");

            return recs;
        }

        private static string FormatSubtype(QuerySubtype s) => s switch
        {
            QuerySubtype.StacktraceIssue => "stacktrace-issue",
            QuerySubtype.MissingSymbol => "missing-symbol",
            QuerySubtype.BrokenFlow => "broken-flow",
            QuerySubtype.ArchitectureRefactor => "architecture-refactor",
            QuerySubtype.NamingCleanup => "naming-cleanup",
            QuerySubtype.DependencyTrace => "dependency-trace",
            QuerySubtype.TestGap => "test-gap",
            QuerySubtype.OnboardingQuestion => "onboarding",
            _ => "",
        };

        private static string FormatProfile(RetrievalProfile p) => p switch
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