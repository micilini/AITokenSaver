using AITokenSaver.Core.Context;
using AITokenSaver.Core.Database;
using AITokenSaver.Core.Models;
using AITokenSaver.Core.Retrieval;

namespace AITokenSaver.Core.Services.Pipeline
{
    
    
    
    
    
    public static class ContextCompositionService
    {
        public static ContextResult Compose(
            IndexDatabase db,
            string rootPath,
            IntentResult intent,
            RetrievalStrategy strategy,
            string query,
            List<SymbolEntry> relevantSymbols,
            List<string> relevantPaths,
            List<string> originalPaths,
            ProjectMemory memory,
            int budget,
            double bufferRatio,
            List<(string Path, double Score, string Reason)>? fileRankings = null)
        {
            var result = WorkspaceContextBuilder.Build(
                db, rootPath,
                intent, strategy,
                query,
                relevantSymbols,
                relevantPaths,
                originalPaths,
                budget, bufferRatio,
                fileRankings);

            
            memory.RecordQuery(
                filesIncluded: result.PathsIncluded,
                mode: intent.PrimaryMode.ToString().ToLowerInvariant(),
                budget: budget);
            db.SaveMemory(memory);

            return result;
        }
    }
}