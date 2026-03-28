namespace AITokenSaver.Core.Context
{
    public class ContextResult
    {
        public string ContextText { get; set; } = "";
        public string Task { get; set; } = "";
        public int TokensUsed { get; set; }
        public int Budget { get; set; }
        public double Utilization { get; set; }
        public List<string> PathsIncluded { get; set; } = new();

        
        
        
        
        
        public List<string> DecisionLog { get; set; } = new();
    }
}