using AITokenSaver.Core.Database;
using AITokenSaver.Core.Models;
using AITokenSaver.Core.Retrieval;

namespace AITokenSaver.Core.Services.Pipeline
{
    
    
    
    
    
    public static class RelationshipExpansionService
    {
        
        
        
        
        
        public static (List<string> expandedPaths, List<string> originalPaths) Expand(
            IndexDatabase db,
            string rootPath,
            List<string> candidatePaths,
            List<SymbolEntry> candidateSymbols,
            RetrievalStrategy strategy,
            string? forceFilePath = null)
        {
            var paths = new List<string>(candidatePaths);

            if (!string.IsNullOrEmpty(forceFilePath) && !paths.Contains(forceFilePath))
                paths.Insert(0, forceFilePath);

            var originalPaths = new List<string>(paths);

            if (!strategy.ExpandCrossFile || paths.Count == 0)
                return (paths, originalPaths);

            var expanded = DependencyTracer.ExpandWithGraph(
                db, rootPath, paths, candidateSymbols,
                maxExpand: 3,
                includeHubs: strategy.Profile == RetrievalProfile.ArchitectureInspection);

            return (expanded, originalPaths);
        }
    }
}