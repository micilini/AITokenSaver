using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace AITokenSaver.Core.Packs
{
    
    
    
    
    public static class PackLoader
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true,
        };

        private const int MaxPatterns = 200;
        private const int RegexTimeoutMs = 2000;

        
        
        
        
        public static PackDefinition? Load(string packFolderPath)
        {
            try
            {
                var manifestPath = Path.Combine(packFolderPath, "manifest.json");
                if (!File.Exists(manifestPath))
                    return null;

                var manifest = JsonSerializer.Deserialize<PackManifest>(
                    File.ReadAllText(manifestPath), JsonOpts);

                if (manifest == null ||
                    string.IsNullOrWhiteSpace(manifest.Id) ||
                    string.IsNullOrWhiteSpace(manifest.Name))
                    return null;

                var def = new PackDefinition
                {
                    Id = manifest.Id.Trim(),
                    Name = manifest.Name.Trim(),
                    Version = manifest.Version.Trim(),
                    Author = manifest.Author.Trim(),
                    FolderPath = packFolderPath,
                    Languages = manifest.Languages ?? new(),
                    IsEnabled = true,
                };

                
                LoadExtractors(def, packFolderPath);

                
                if (manifest.Provides?.Scoring == true)
                    LoadScoring(def, packFolderPath);

                
                if (manifest.Provides?.IntentRules == true)
                    LoadIntentRules(def, packFolderPath);

                return def;
            }
            catch
            {
                return null;
            }
        }

        

        private static void LoadExtractors(PackDefinition def, string folderPath)
        {
            var extractorsDir = Path.Combine(folderPath, "extractors");
            if (!Directory.Exists(extractorsDir)) return;

            foreach (var jsonFile in Directory.GetFiles(extractorsDir, "*.json"))
            {
                try { LoadExtractorFile(def, jsonFile); }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[PackLoader] Skipping malformed extractor file '{jsonFile}': {ex.Message}");
                }
            }
        }

        private static void LoadExtractorFile(PackDefinition def, string jsonPath)
        {
            var root = JsonNode.Parse(File.ReadAllText(jsonPath));
            if (root == null) return;

            var lang = root["language"]?.GetValue<string>()?.Trim();
            if (string.IsNullOrWhiteSpace(lang)) return;

            
            var extensions = root["extensions"]?.AsArray();
            if (extensions != null)
            {
                foreach (var ext in extensions)
                {
                    var extStr = ext?.GetValue<string>()?.Trim().ToLowerInvariant();
                    if (!string.IsNullOrEmpty(extStr))
                        def.ExtensionMap[extStr] = lang;
                }
            }

            
            var patterns = root["patterns"]?.AsArray();
            if (patterns == null) return;

            if (!def.ExtractionPatterns.ContainsKey(lang))
                def.ExtractionPatterns[lang] = new();

            int count = 0;
            foreach (var p in patterns)
            {
                if (count >= MaxPatterns) break;
                var compiled = TryCompileExtractionPattern(p);
                if (compiled != null)
                {
                    def.ExtractionPatterns[lang].Add(compiled);
                    count++;
                }
            }

            
            var testMarkers = root["test_markers"]?.AsArray();
            if (testMarkers != null)
                foreach (var m in testMarkers)
                {
                    var s = m?.GetValue<string>();
                    if (!string.IsNullOrEmpty(s)) def.TestPathMarkers.Add(s);
                }

            var ignorePatterns = root["ignore_patterns"]?.AsArray();
            if (ignorePatterns != null)
                foreach (var m in ignorePatterns)
                {
                    var s = m?.GetValue<string>();
                    if (!string.IsNullOrEmpty(s)) def.VendorPathMarkers.Add(s);
                }

            
            var fileRoles = root["file_roles"]?.AsObject();
            if (fileRoles != null)
                foreach (var role in fileRoles)
                {
                    var suffixes = role.Value?.AsArray();
                    if (suffixes == null) continue;
                    foreach (var suffix in suffixes)
                    {
                        var s = suffix?.GetValue<string>();
                        if (!string.IsNullOrEmpty(s))
                            def.FileRoles[s] = role.Key;
                    }
                }
        }

        private static CompiledExtractionPattern? TryCompileExtractionPattern(JsonNode? node)
        {
            if (node == null) return null;

            var patternStr = node["pattern"]?.GetValue<string>();
            var kind = node["kind"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(patternStr) || string.IsNullOrWhiteSpace(kind))
                return null;

            try
            {
                var regex = new Regex(
                    patternStr,
                    RegexOptions.Compiled | RegexOptions.Multiline,
                    TimeSpan.FromMilliseconds(RegexTimeoutMs));

                
                int nameGroup = 1;
                var captures = node["captures"]?.AsObject();
                if (captures != null)
                    foreach (var c in captures)
                        if (c.Value?.GetValue<string>() == "name" &&
                            int.TryParse(c.Key, out var g))
                        { nameGroup = g; break; }

                return new CompiledExtractionPattern
                {
                    Pattern = regex,
                    Kind = kind,
                    NameOverride = node["name_override"]?.GetValue<string>(),
                    Description = node["description"]?.GetValue<string>() ?? "",
                    NameCaptureGroup = nameGroup,
                };
            }
            catch
            {
                return null; 
            }
        }

        

        private static void LoadScoring(PackDefinition def, string folderPath)
        {
            var scoringDir = Path.Combine(folderPath, "scoring");
            if (!Directory.Exists(scoringDir)) return;

            foreach (var jsonFile in Directory.GetFiles(scoringDir, "*.json"))
            {
                try
                {
                    var config = JsonSerializer.Deserialize<PackScoringConfig>(
                        File.ReadAllText(jsonFile), JsonOpts);
                    if (config != null)
                        def.Scoring = config;
                }
                catch { }
            }
        }

        

        private static void LoadIntentRules(PackDefinition def, string folderPath)
        {
            var intentDir = Path.Combine(folderPath, "intent-rules");
            if (!Directory.Exists(intentDir)) return;

            foreach (var jsonFile in Directory.GetFiles(intentDir, "*.json"))
            {
                try { LoadIntentRuleFile(def, jsonFile); }
                catch { }
            }
        }

        private static void LoadIntentRuleFile(PackDefinition def, string jsonPath)
        {
            var root = JsonNode.Parse(File.ReadAllText(jsonPath));
            var rules = root?["additional_rules"]?.AsArray();
            if (rules == null) return;

            foreach (var r in rules)
            {
                var patternStr = r?["pattern"]?.GetValue<string>();
                var modeStr = r?["mode"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(patternStr) || string.IsNullOrWhiteSpace(modeStr))
                    continue;

                
                var weight = Math.Min(0.80,
                    r?["weight"]?.GetValue<double>() ?? 0.60);

                try
                {
                    var regex = new Regex(
                        patternStr,
                        RegexOptions.Compiled | RegexOptions.IgnoreCase,
                        TimeSpan.FromMilliseconds(RegexTimeoutMs));

                    def.IntentRules.Add(new CompiledIntentRule
                    {
                        Pattern = regex,
                        Mode = modeStr,
                        Weight = weight,
                        Reason = r?["reason"]?.GetValue<string>() ?? $"pack rule: {modeStr}",
                    });
                }
                catch { }
            }
        }
    }
}