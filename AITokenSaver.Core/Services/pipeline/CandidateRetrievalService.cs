using AITokenSaver.Core.Database;
using AITokenSaver.Core.Models;
using AITokenSaver.Core.Retrieval;

namespace AITokenSaver.Core.Services.Pipeline
{
    
    
    
    
    
    public static class CandidateRetrievalService
    {
        public static (
            List<SymbolEntry> symbols,
            List<string> paths,
            List<(string Path, double Score, string Reason)> fileRankings,
            RetrievalStrategy strategy
        ) Retrieve(
            IndexDatabase db,
            string query,
            IntentResult intent,
            ProjectMemory memory,
            int budget,
            bool hasForceFile)
        {
            bool modeIsVerify = intent.PrimaryMode == QueryMode.Verify;

            var symbols = SymbolSearchEngine.Search(
                db, query, limit: 30, modeIsVerify: modeIsVerify);

            var paths = SymbolSearchEngine.RankCandidateFiles(
                symbols, query, maxPaths: 5,
                modeIsVerify: modeIsVerify,
                memory: memory);

            var (_, _, byLang) = db.GetStats();
            var dominantLang = byLang.Count > 0
                ? byLang.OrderByDescending(kv => kv.Value).First().Key
                : null;

            var strategy = StrategyResolver.Resolve(
                intent,
                budget: budget,
                candidateFileCount: paths.Count,
                hasForceFile: hasForceFile,
                dominantLanguage: dominantLang);

            var fileRankings = SymbolSearchEngine.RankCandidateFilesWithReasons(
                symbols, query, maxPaths: 5,
                modeIsVerify: modeIsVerify,
                memory: memory);

            
            var rankedPaths = fileRankings.Select(r => r.Path).ToList();

            return (symbols, rankedPaths, fileRankings, strategy);
        }
    }
}