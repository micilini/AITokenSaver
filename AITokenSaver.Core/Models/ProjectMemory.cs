namespace AITokenSaver.Core.Models
{
    
    
    
    
    
    public class ProjectMemory
    {
        
        
        
        
        public Dictionary<string, int> FileAccessCount { get; set; } = new();

        
        
        
        
        public Dictionary<string, int> ModeUsageCount { get; set; } = new();

        
        
        
        public int PreferredBudget { get; set; } = 8000;

        
        
        
        public int TotalQueries { get; set; }

        
        
        
        public DateTime LastQueryAt { get; set; } = DateTime.UtcNow;

        
        
        
        
        public string? DominantMode =>
            TotalQueries >= 3 && ModeUsageCount.Count > 0
                ? ModeUsageCount.OrderByDescending(kv => kv.Value).First().Key
                : null;

        
        
        
        public List<string> TopFiles =>
            FileAccessCount
                .OrderByDescending(kv => kv.Value)
                .Take(5)
                .Select(kv => kv.Key)
                .ToList();

        
        
        
        public void RecordQuery(List<string> filesIncluded, string mode, int budget)
        {
            TotalQueries++;
            LastQueryAt = DateTime.UtcNow;

            
            foreach (var file in filesIncluded)
                FileAccessCount[file] = FileAccessCount.GetValueOrDefault(file, 0) + 1;

            
            if (!string.IsNullOrEmpty(mode))
                ModeUsageCount[mode] = ModeUsageCount.GetValueOrDefault(mode, 0) + 1;

            
            if (budget > 0)
                PreferredBudget = TotalQueries <= 1
                    ? budget
                    : (int)((PreferredBudget * 0.7) + (budget * 0.3));
        }

        
        
        
        
        public double GetFileBoost(string filePath)
        {
            if (!FileAccessCount.TryGetValue(filePath, out var count))
                return 0.0;

            
            return Math.Min(0.40, Math.Log(count + 1) * 0.15);
        }
    }
}