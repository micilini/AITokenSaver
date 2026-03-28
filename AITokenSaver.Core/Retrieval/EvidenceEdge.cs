namespace AITokenSaver.Core.Retrieval
{
    
    
    
    
    
    public enum EdgeKind
    {
        
        DirectImport,

        
        NominalReference,

        
        InheritanceOrImplementation,

        
        SemanticCooccurrence,

        
        ModuleProximity,
    }

    
    
    
    
    public class EvidenceEdge
    {
        
        public string SourcePath { get; init; } = "";

        
        public string TargetPath { get; init; } = "";

        
        public EdgeKind Kind { get; init; }

        
        
        
        
        public double Weight { get; init; }

        
        public string Reason { get; init; } = "";

        
        public static double DefaultWeight(EdgeKind kind) => kind switch
        {
            EdgeKind.DirectImport => 0.90,
            EdgeKind.InheritanceOrImplementation => 0.85,
            EdgeKind.NominalReference => 0.70,
            EdgeKind.SemanticCooccurrence => 0.45,
            EdgeKind.ModuleProximity => 0.30,
            _ => 0.20,
        };
    }
}