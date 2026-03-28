using System.Text;
using AITokenSaver.Core.Database;
using AITokenSaver.Core.Models;
using AITokenSaver.Core.Retrieval;

namespace AITokenSaver.Core.Context
{
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    
    public static class WorkspaceContextBuilder
    {
        public static ContextResult Build(
            IndexDatabase db,
            string rootPath,
            IntentResult intent,
            RetrievalStrategy strategy,
            string query,
            List<SymbolEntry> relevantSymbols,
            List<string> relevantPaths,
            List<string> originalPaths,
            int budget = 8000,
            double bufferRatio = 0.12,
            List<(string Path, double Score, string Reason)>? fileRankings = null)
        {
            var budget_ = new BudgetLedger(budget, bufferRatio);
            var blocks = new List<ContextBlock>();
            var usedPaths = new List<string>();
            var omittedPaths = new List<string>();
            var decisionLog = new List<string>();

            
            var omissionReasons = new Dictionary<string, string>();
            var expansionReasons = new Dictionary<string, string>();

            
            foreach (var p in relevantPaths.Where(p => !originalPaths.Contains(p)))
                expansionReasons[p] = "dependency tracing";

            
            var quText = ContentLayerRenderer.RenderQueryUnderstanding(intent, strategy);
            if (budget_.TryConsume(quText))
                blocks.Add(new ContextBlock
                {
                    Kind = ContextBlockKind.QueryUnderstanding,
                    Content = quText,
                    TokenCost = TokenBudget.CountTokens(quText),
                });

            
            if (strategy.UseWorkspaceMap)
            {
                var snapText = ContentLayerRenderer.RenderWorkspaceSnapshot(db, rootPath);
                if (budget_.TryConsume(snapText))
                    blocks.Add(new ContextBlock
                    {
                        Kind = ContextBlockKind.WorkspaceSnapshot,
                        Content = snapText,
                        TokenCost = TokenBudget.CountTokens(snapText),
                    });
            }

            
            if (strategy.UseSymbolIndex)
            {
                
                var prioritized = BuildPrioritizedSymbols(db, relevantPaths, relevantSymbols, strategy);
                var mapText = ContentLayerRenderer.RenderCandidateMap(
                    db, prioritized, relevantPaths, strategy.SymbolIndexLimit,
                    fileRankings);

                if (budget_.TryConsume(mapText))
                    blocks.Add(new ContextBlock
                    {
                        Kind = ContextBlockKind.CandidateMap,
                        Content = mapText,
                        TokenCost = TokenBudget.CountTokens(mapText),
                    });
            }

            
            if (strategy.UseFullSource && relevantPaths.Count > 0)
            {
                var decisiveSection = new StringBuilder();
                decisiveSection.AppendLine("## Decisive Files");
                int fileCount = 0;

                foreach (var pStr in relevantPaths)
                {
                    if (budget_.IsExhausted)
                    {
                        omittedPaths.Add(pStr);
                        omissionReasons[pStr] = "budget exhausted";
                        continue;
                    }
                    if (fileCount >= strategy.FullSourceMaxFiles)
                    {
                        omittedPaths.Add(pStr);
                        omissionReasons[pStr] = $"full-source limit reached ({strategy.FullSourceMaxFiles} files max)";
                        continue;
                    }

                    var fullPath = ResolveFullPath(pStr, rootPath);
                    if (!File.Exists(fullPath)) continue;

                    var srcLines = ContentLayerRenderer.ReadLines(fullPath);
                    if (srcLines == null) continue;

                    var fileBlock = ContentLayerRenderer.RenderDecisiveFile(
                        pStr, strategy.FullSourceMaxLines, srcLines);

                    if (budget_.TryConsume(fileBlock))
                    {
                        decisiveSection.AppendLine(fileBlock);
                        decisiveSection.AppendLine();
                        usedPaths.Add(pStr);
                        fileCount++;
                    }
                    else
                    {
                        
                        var charsLeft = budget_.RemainingTokens * 4;
                        var approxLines = Math.Max(20, charsLeft / 80);
                        var truncated = ContentLayerRenderer.RenderDecisiveFile(
                            pStr, approxLines, srcLines);

                        if (budget_.TryConsume(truncated))
                        {
                            decisiveSection.AppendLine(truncated);
                            decisiveSection.AppendLine();
                            usedPaths.Add(pStr);
                            fileCount++;
                        }
                        else
                        {
                            omittedPaths.Add(pStr);
                        }
                    }
                }

                if (fileCount > 0)
                    blocks.Add(new ContextBlock
                    {
                        Kind = ContextBlockKind.DecisiveFiles,
                        Content = decisiveSection.ToString().TrimEnd(),
                        TokenCost = TokenBudget.CountTokens(decisiveSection.ToString()),
                    });
            }

            
            if (strategy.UseSkeleton && relevantPaths.Count > 0)
            {
                var supportSection = new StringBuilder();
                supportSection.AppendLine("## Supporting Evidence");
                int skeletonCount = 0;

                
                var remainingPaths = relevantPaths
                    .Where(p => !usedPaths.Contains(p))
                    .ToList();

                foreach (var pStr in remainingPaths)
                {
                    if (budget_.IsExhausted)
                    {
                        omittedPaths.Add(pStr);
                        omissionReasons[pStr] = "budget exhausted";
                        continue;
                    }
                    if (skeletonCount >= strategy.SkeletonMaxFiles)
                    {
                        omittedPaths.Add(pStr);
                        omissionReasons[pStr] = $"skeleton limit reached ({strategy.SkeletonMaxFiles} files max)";
                        continue;
                    }

                    var fullPath = ResolveFullPath(pStr, rootPath);
                    if (!File.Exists(fullPath)) continue;

                    var srcLines = ContentLayerRenderer.ReadLines(fullPath);
                    if (srcLines == null) continue;

                    var fileSyms = db.GetSymbolsForFile(pStr);
                    if (fileSyms.Count == 0) continue;

                    var skelBlock = ContentLayerRenderer.RenderSupportingEvidence(
                        pStr, fileSyms, strategy.SkeletonBodyLines, srcLines);

                    if (budget_.TryConsume(skelBlock))
                    {
                        supportSection.AppendLine(skelBlock);
                        supportSection.AppendLine();
                        usedPaths.Add(pStr);
                        skeletonCount++;
                    }
                    else
                    {
                        omittedPaths.Add(pStr);
                    }
                }

                if (skeletonCount > 0)
                    blocks.Add(new ContextBlock
                    {
                        Kind = ContextBlockKind.SupportingEvidence,
                        Content = supportSection.ToString().TrimEnd(),
                        TokenCost = TokenBudget.CountTokens(supportSection.ToString()),
                    });
            }

            
            if (strategy.ExpandCrossFile)
            {
                var relText = ContentLayerRenderer.RenderCrossFileRelations(
                    relevantPaths, originalPaths, expansionReasons);
                if (!string.IsNullOrEmpty(relText) && budget_.TryConsume(relText))
                    blocks.Add(new ContextBlock
                    {
                        Kind = ContextBlockKind.CrossFileRelations,
                        Content = relText,
                        TokenCost = TokenBudget.CountTokens(relText),
                    });
            }

            
            if (intent.SuggestsManualReview)
            {
                var noticeText = ContentLayerRenderer.RenderConfidenceNotice(intent);
                if (budget_.TryConsume(noticeText))
                    blocks.Add(new ContextBlock
                    {
                        Kind = ContextBlockKind.ConfidenceNotice,
                        Content = noticeText,
                        TokenCost = TokenBudget.CountTokens(noticeText),
                    });
            }

            
            var summaryText = ContentLayerRenderer.RenderBudgetSummary(
                budget_.UsedTokens, budget_.AvailableTokens, omittedPaths, omissionReasons);

            
            if (budget_.TryConsume(summaryText))
                blocks.Add(new ContextBlock
                {
                    Kind = ContextBlockKind.BudgetSummary,
                    Content = summaryText,
                    TokenCost = TokenBudget.CountTokens(summaryText),
                });

            
            var modeLabel = intent.PrimaryMode.ToString().ToLowerInvariant();
            var header = $"# AITokenSaver — mode={modeLabel} | query={query[..Math.Min(80, query.Length)]}\n";

            var fullText = header + "\n" + string.Join("\n\n", blocks.Select(b => b.Content));

            
            decisionLog.Add($"mode detected: {intent.PrimaryMode.ToString().ToLowerInvariant()} (confidence {intent.Confidence:P0})");
            decisionLog.Add($"profile resolved: {strategy.Profile} — {strategy.ReasonLabel}");
            if (usedPaths.Count > 0)
                decisionLog.Add($"files included: {usedPaths.Count} ({string.Join(", ", usedPaths.Select(Path.GetFileName))})");
            if (omittedPaths.Count > 0)
                decisionLog.Add($"files omitted: {omittedPaths.Count} — top reason: {omissionReasons.Values.GroupBy(v => v).OrderByDescending(g => g.Count()).First().Key}");
            if (expansionReasons.Count > 0)
                decisionLog.Add($"files added by dependency tracing: {expansionReasons.Count}");

            
            
            var allIncludedPaths = usedPaths
                .Concat(relevantPaths)
                .Distinct()
                .ToList();

            return new ContextResult
            {
                ContextText = fullText,
                Task = intent.ToLegacyTask(),
                TokensUsed = budget_.UsedTokens,
                Budget = budget_.AvailableTokens,
                Utilization = budget_.Utilization,
                PathsIncluded = allIncludedPaths,
                DecisionLog = decisionLog,
            };
        }

        
        
        

        private static List<SymbolEntry> BuildPrioritizedSymbols(
            IndexDatabase db,
            List<string> relevantPaths,
            List<SymbolEntry> relevantSymbols,
            RetrievalStrategy strategy)
        {
            var prioritized = new List<SymbolEntry>();
            var seenIds = new HashSet<long>();

            
            foreach (var pStr in relevantPaths.Take(strategy.SkeletonMaxFiles + 2))
            {
                foreach (var sym in db.GetSymbolsForFile(pStr))
                {
                    if (seenIds.Add(sym.Id))
                        prioritized.Add(sym);
                }
            }

            
            foreach (var sym in relevantSymbols)
            {
                if (seenIds.Add(sym.Id))
                {
                    prioritized.Add(sym);
                    if (prioritized.Count >= strategy.SymbolIndexLimit) break;
                }
            }

            return prioritized;
        }

        private static string ResolveFullPath(string relativePath, string rootPath)
            => Path.IsPathRooted(relativePath)
                ? relativePath
                : Path.Combine(rootPath, relativePath);
    }

    
    
    
    
    internal class BudgetLedger
    {
        public int AvailableTokens { get; }
        public int UsedTokens { get; private set; }
        public int RemainingTokens => AvailableTokens - UsedTokens;
        public bool IsExhausted => UsedTokens >= AvailableTokens;
        public double Utilization => AvailableTokens > 0 ? (double)UsedTokens / AvailableTokens : 0.0;

        public BudgetLedger(int total, double bufferRatio = 0.12)
        {
            AvailableTokens = (int)(total * (1.0 - bufferRatio));
            UsedTokens = 0;
        }

        public bool TryConsume(string text)
        {
            var cost = TokenBudget.CountTokens(text);
            if (UsedTokens + cost > AvailableTokens) return false;
            UsedTokens += cost;
            return true;
        }
    }
}