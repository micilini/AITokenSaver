using AITokenSaver.Core.Database;
using AITokenSaver.Core.Models;

namespace AITokenSaver.Core.Retrieval
{
    
    
    
    
    public static class DependencyTracer
    {
        public static List<string> ExpandWithGraph(
            IndexDatabase db,
            string rootPath,
            List<string> candidatePaths,
            List<SymbolEntry> candidateSymbols,
            int maxExpand = 3,
            bool includeHubs = false)
        {
            if (candidatePaths.Count == 0)
                return candidatePaths;

            var graph = EvidenceGraph.Build(db, rootPath, candidatePaths, candidateSymbols);

            var expansions = graph.GetExpansionCandidates(candidatePaths, maxExpand: maxExpand);

            var result = new List<string>(candidatePaths);
            var seen = new HashSet<string>(candidatePaths);

            foreach (var path in expansions)
            {
                if (seen.Add(path))
                    result.Add(path);
            }

            if (includeHubs && result.Count < candidatePaths.Count + maxExpand)
            {
                foreach (var hub in graph.GetHubFiles(topN: 2))
                {
                    if (seen.Add(hub))
                    {
                        result.Add(hub);
                        if (result.Count >= candidatePaths.Count + maxExpand) break;
                    }
                }
            }

            return result;
        }
    }
}