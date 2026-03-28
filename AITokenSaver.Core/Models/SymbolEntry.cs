namespace AITokenSaver.Core.Models
{
    public class SymbolEntry
    {
        
        public long Id { get; set; }
        public long FileId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public string? Params { get; set; }
        public string? ReturnType { get; set; }
        public string? Docstring { get; set; }
        public int StartLine { get; set; }
        public int EndLine { get; set; }
        public string Language { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;

        

        
        
        
        
        public string? Visibility { get; set; }

        
        
        
        
        public string? Container { get; set; }

        
        
        
        
        public string? Namespace { get; set; }

        
        
        
        
        public int BlockSize => EndLine > StartLine ? EndLine - StartLine + 1 : 1;

        
        
        
        
        public bool IsTestSymbol { get; set; }

        
        
        
        
        
        public double StructuralWeight { get; set; }
    }
}