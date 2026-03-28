using System.Text.RegularExpressions;

namespace AITokenSaver.Core.Packs
{
    
    
    
    public class PackManifest
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Version { get; set; } = "";
        public string Author { get; set; } = "";
        public string Description { get; set; } = "";
        public string MinAppVersion { get; set; } = "1.0.0";
        public List<string> Languages { get; set; } = new();
        public PackProvides Provides { get; set; } = new();
    }

    public class PackProvides
    {
        public bool Extractors { get; set; }
        public bool IntentRules { get; set; }
        public bool Scoring { get; set; }
    }

    
    
    
    public class PackDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Version { get; set; } = "";
        public string Author { get; set; } = "";
        public string FolderPath { get; set; } = "";
        public List<string> Languages { get; set; } = new();
        public bool IsEnabled { get; set; } = true;

        
        public Dictionary<string, List<CompiledExtractionPattern>> ExtractionPatterns { get; set; } = new();

        
        public List<CompiledIntentRule> IntentRules { get; set; } = new();

        
        public PackScoringConfig? Scoring { get; set; }

        
        public Dictionary<string, string> ExtensionMap { get; set; } = new();

        
        public List<string> TestPathMarkers { get; set; } = new();

        
        public List<string> VendorPathMarkers { get; set; } = new();

        
        public Dictionary<string, string> FileRoles { get; set; } = new();
    }

    
    public class CompiledExtractionPattern
    {
        public Regex Pattern { get; set; } = null!;
        public string Kind { get; set; } = "";
        public string? NameOverride { get; set; }
        public string Description { get; set; } = "";

        
        public int NameCaptureGroup { get; set; } = 1;
    }

    
    public class CompiledIntentRule
    {
        public Regex Pattern { get; set; } = null!;
        public string Mode { get; set; } = "";
        public double Weight { get; set; }
        public string Reason { get; set; } = "";
    }

    
    public class PackScoringConfig
    {
        public string Language { get; set; } = "";
        public Dictionary<string, double> KindWeights { get; set; } = new();
        public PackVisibilityRules? VisibilityRules { get; set; }
        public Dictionary<string, double> PathPenalties { get; set; } = new();
    }

    public class PackVisibilityRules
    {
        public PackVisibilityRule? StartsUppercase { get; set; }
        public PackVisibilityRule? StartsLowercase { get; set; }
    }

    public class PackVisibilityRule
    {
        public double Boost { get; set; }
        public double Penalty { get; set; }
        public string Reason { get; set; } = "";
    }

    
    
    
    
    public class PackValidationResult
    {
        public bool IsValid => Errors.Count == 0;
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();

        public string Summary =>
            IsValid
                ? Warnings.Count > 0
                    ? $"Pack is valid with {Warnings.Count} warning(s):\n" + string.Join("\n", Warnings)
                    : "Pack is valid."
                : $"Pack rejected — {Errors.Count} error(s):\n" + string.Join("\n", Errors.Select(e => $"• {e}"));
    }
}