using AITokenSaver.Core.Models;

namespace AITokenSaver.Core.Database
{
    
    
    
    
    
    public class ScoredSymbol
    {
        public SymbolEntry Symbol { get; init; } = null!;

        
        public double Score { get; init; }

        
        public double LexicalScore { get; init; }

        
        public double StructuralScore { get; init; }

        
        public double Penalty { get; init; }

        
        public string ScoreReason { get; init; } = "";
    }
}