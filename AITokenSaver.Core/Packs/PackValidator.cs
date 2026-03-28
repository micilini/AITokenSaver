using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace AITokenSaver.Core.Packs
{
    
    
    
    
    
    
    
    
    
    
    
    public static class PackValidator
    {
        private static readonly string[] ForbiddenExtensions =
            { ".exe", ".dll", ".bat", ".ps1", ".sh", ".cmd", ".com", ".msi" };

        private const long MaxPackSizeBytes = 5 * 1024 * 1024; 
        private const int RegexTimeoutMs = 2000;
        private const int MaxPatterns = 200;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true,
        };

        
        
        
        
        
        private static string DetectRootPrefix(ZipArchive zip)
        {
            
            if (zip.GetEntry("manifest.json") != null)
                return string.Empty;

            
            foreach (var entry in zip.Entries)
            {
                if (entry.Name.Equals("manifest.json", StringComparison.OrdinalIgnoreCase))
                {
                    var normalized = NormalizePath(entry.FullName);
                    return normalized[..^"manifest.json".Length];
                }
            }

            return string.Empty;
        }

        

        public static PackValidationResult Validate(string atspacPath)
        {
            var result = new PackValidationResult();

            
            if (!File.Exists(atspacPath))
            {
                result.Errors.Add("File not found.");
                return result;
            }

            var fileInfo = new FileInfo(atspacPath);
            if (fileInfo.Length > MaxPackSizeBytes)
            {
                result.Errors.Add($"Pack size ({fileInfo.Length / 1024 / 1024:F1} MB) exceeds the 5 MB limit.");
                return result;
            }

            ZipArchive zip;
            try
            {
                zip = ZipFile.OpenRead(atspacPath);
            }
            catch
            {
                result.Errors.Add("File is not a valid ZIP/atspack — it may be corrupted.");
                return result;
            }

            using (zip)
            {
                
                var rootPrefix = DetectRootPrefix(zip);

                ValidateSecurity(zip, result);
                if (!result.IsValid) return result;

                var manifest = ValidateManifest(zip, rootPrefix, result);
                if (!result.IsValid) return result;

                ValidateStructure(zip, rootPrefix, manifest!, result);
                if (!result.IsValid) return result;

                ValidateContent(zip, rootPrefix, manifest!, result);
            }

            return result;
        }

        

        private static void ValidateSecurity(ZipArchive zip, PackValidationResult result)
        {
            foreach (var entry in zip.Entries)
            {
                var ext = Path.GetExtension(entry.Name).ToLowerInvariant();
                if (ForbiddenExtensions.Contains(ext))
                {
                    result.Errors.Add(
                        $"Forbidden file type detected: '{entry.FullName}'. " +
                        "Packs may only contain .json and .md files.");
                }
            }
        }

        

        private static PackManifest? ValidateManifest(ZipArchive zip, string rootPrefix, PackValidationResult result)
        {
            var entry = zip.GetEntry($"{rootPrefix}manifest.json");
            if (entry == null)
            {
                result.Errors.Add(
                    "manifest.json not found at the root of the pack. " +
                    "Every pack must have a manifest.json at its root.");
                return null;
            }

            string json;
            try
            {
                using var stream = entry.Open();
                using var reader = new StreamReader(stream);
                json = reader.ReadToEnd();
            }
            catch
            {
                result.Errors.Add("manifest.json could not be read — the file may be corrupted.");
                return null;
            }

            PackManifest? manifest;
            try
            {
                manifest = JsonSerializer.Deserialize<PackManifest>(json, JsonOpts);
            }
            catch
            {
                result.Errors.Add("manifest.json is not valid JSON. Check for syntax errors.");
                return null;
            }

            if (manifest == null)
            {
                result.Errors.Add("manifest.json parsed as empty. It must be a valid JSON object.");
                return null;
            }

            
            if (string.IsNullOrWhiteSpace(manifest.Id))
                result.Errors.Add("manifest.json is missing required field: 'id'.");

            if (string.IsNullOrWhiteSpace(manifest.Name))
                result.Errors.Add("manifest.json is missing required field: 'name'.");

            if (string.IsNullOrWhiteSpace(manifest.Version))
                result.Errors.Add("manifest.json is missing required field: 'version'.");

            if (!result.IsValid) return null;

            
            if (string.IsNullOrWhiteSpace(manifest.Description))
                result.Warnings.Add("manifest.json has no 'description' — consider adding one.");

            if (manifest.Languages == null || manifest.Languages.Count == 0)
                result.Warnings.Add("manifest.json has no 'languages' declared — consider listing the languages this pack covers.");

            
            if (!string.IsNullOrWhiteSpace(manifest.MinAppVersion) &&
                manifest.MinAppVersion != "1.0.0")
            {
                if (TryParseVersion(manifest.MinAppVersion, out var required) &&
                    TryParseVersion(Constants.AppConstants.AppVersion, out var current) &&
                    required > current)
                {
                    result.Warnings.Add(
                        $"This pack requires app version {manifest.MinAppVersion} " +
                        $"(current: {Constants.AppConstants.AppVersion}). " +
                        "Some features may not work as expected.");
                }
            }

            
            if (!manifest.Provides.Extractors &&
                !manifest.Provides.IntentRules &&
                !manifest.Provides.Scoring)
            {
                result.Errors.Add(
                    "manifest.json 'provides' block has no features enabled " +
                    "(extractors, intent_rules, and scoring are all false). " +
                    "This pack would do nothing.");
            }

            return result.IsValid ? manifest : null;
        }

        

        private static void ValidateStructure(ZipArchive zip, string rootPrefix, PackManifest manifest, PackValidationResult result)
        {
            if (manifest.Provides.Extractors)
            {
                var extractorFiles = zip.Entries
                    .Where(e => NormalizePath(e.FullName).StartsWith($"{rootPrefix}extractors/", StringComparison.OrdinalIgnoreCase) &&
                                e.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (extractorFiles.Count == 0)
                    result.Errors.Add(
                        "manifest.json declares 'extractors: true' but the extractors/ folder " +
                        "is empty or missing. Add at least one .json file to extractors/.");
            }

            if (manifest.Provides.IntentRules)
            {
                var intentFiles = zip.Entries
                    .Where(e => NormalizePath(e.FullName).StartsWith($"{rootPrefix}intent-rules/", StringComparison.OrdinalIgnoreCase) &&
                                e.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (intentFiles.Count == 0)
                    result.Errors.Add(
                        "manifest.json declares 'intent_rules: true' but the intent-rules/ folder " +
                        "is empty or missing. Add at least one .json file to intent-rules/.");
            }

            if (manifest.Provides.Scoring)
            {
                var scoringFiles = zip.Entries
                    .Where(e => NormalizePath(e.FullName).StartsWith($"{rootPrefix}scoring/", StringComparison.OrdinalIgnoreCase) &&
                                e.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (scoringFiles.Count == 0)
                    result.Errors.Add(
                        "manifest.json declares 'scoring: true' but the scoring/ folder " +
                        "is empty or missing. Add at least one .json file to scoring/.");
            }
        }

        

        private static void ValidateContent(ZipArchive zip, string rootPrefix, PackManifest manifest, PackValidationResult result)
        {
            if (manifest.Provides.Extractors)
                ValidateExtractorFiles(zip, rootPrefix, result);

            if (manifest.Provides.IntentRules)
                ValidateIntentFiles(zip, rootPrefix, result);

            if (manifest.Provides.Scoring)
                ValidateScoringFiles(zip, rootPrefix, result);
        }

        private static void ValidateExtractorFiles(ZipArchive zip, string rootPrefix, PackValidationResult result)
        {
            var files = zip.Entries
                .Where(e => NormalizePath(e.FullName).StartsWith($"{rootPrefix}extractors/", StringComparison.OrdinalIgnoreCase) &&
                            e.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase));

            foreach (var entry in files)
            {
                JsonNode? root;
                try
                {
                    using var stream = entry.Open();
                    root = JsonNode.Parse(stream);
                }
                catch
                {
                    result.Errors.Add($"extractors/{entry.Name}: file is not valid JSON.");
                    continue;
                }

                
                var lang = root?["language"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(lang))
                {
                    result.Errors.Add(
                        $"extractors/{entry.Name}: missing required field 'language'. " +
                        "Example: \"language\": \"Go\"");
                    continue;
                }

                
                var patterns = root?["patterns"]?.AsArray();
                if (patterns == null || patterns.Count == 0)
                {
                    result.Errors.Add(
                        $"extractors/{entry.Name}: 'patterns' array is empty or missing. " +
                        "Add at least one extraction pattern.");
                    continue;
                }

                
                int validCount = 0;
                int invalidCount = 0;

                foreach (var p in patterns)
                {
                    var patternStr = p?["pattern"]?.GetValue<string>();
                    var kind = p?["kind"]?.GetValue<string>();

                    if (string.IsNullOrWhiteSpace(patternStr))
                    { invalidCount++; continue; }

                    if (string.IsNullOrWhiteSpace(kind))
                    { invalidCount++; continue; }

                    try
                    {
                        _ = new Regex(patternStr,
                            RegexOptions.None,
                            TimeSpan.FromMilliseconds(RegexTimeoutMs));
                        validCount++;
                    }
                    catch
                    {
                        invalidCount++;
                        result.Warnings.Add(
                            $"extractors/{entry.Name}: pattern '{TruncateForDisplay(patternStr)}' " +
                            "has an invalid regex and will be skipped.");
                    }
                }

                if (validCount == 0)
                    result.Errors.Add(
                        $"extractors/{entry.Name}: no valid patterns found — " +
                        $"all {invalidCount} pattern(s) have errors. Fix the regex or the 'kind' fields.");

                if (invalidCount > 0 && validCount > 0)
                    result.Warnings.Add(
                        $"extractors/{entry.Name}: {invalidCount} of {validCount + invalidCount} " +
                        "pattern(s) are invalid and will be skipped.");

                if (patterns.Count > MaxPatterns)
                    result.Warnings.Add(
                        $"extractors/{entry.Name}: contains {patterns.Count} patterns — " +
                        $"only the first {MaxPatterns} will be loaded.");
            }
        }

        private static void ValidateIntentFiles(ZipArchive zip, string rootPrefix, PackValidationResult result)
        {
            var files = zip.Entries
                .Where(e => NormalizePath(e.FullName).StartsWith($"{rootPrefix}intent-rules/", StringComparison.OrdinalIgnoreCase) &&
                            e.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase));

            foreach (var entry in files)
            {
                JsonNode? root;
                try
                {
                    using var stream = entry.Open();
                    root = JsonNode.Parse(stream);
                }
                catch
                {
                    result.Errors.Add($"intent-rules/{entry.Name}: file is not valid JSON.");
                    continue;
                }

                var rules = root?["additional_rules"]?.AsArray();
                if (rules == null || rules.Count == 0)
                {
                    result.Errors.Add(
                        $"intent-rules/{entry.Name}: 'additional_rules' array is empty or missing.");
                    continue;
                }

                int validCount = 0;
                foreach (var r in rules)
                {
                    var patternStr = r?["pattern"]?.GetValue<string>();
                    var mode = r?["mode"]?.GetValue<string>();

                    if (string.IsNullOrWhiteSpace(patternStr) || string.IsNullOrWhiteSpace(mode))
                    {
                        result.Warnings.Add(
                            $"intent-rules/{entry.Name}: a rule is missing 'pattern' or 'mode' and will be skipped.");
                        continue;
                    }

                    try
                    {
                        _ = new Regex(patternStr,
                            RegexOptions.None,
                            TimeSpan.FromMilliseconds(RegexTimeoutMs));
                        validCount++;
                    }
                    catch
                    {
                        result.Warnings.Add(
                            $"intent-rules/{entry.Name}: rule with pattern '{TruncateForDisplay(patternStr)}' " +
                            "has an invalid regex and will be skipped.");
                    }
                }

                if (validCount == 0)
                    result.Errors.Add(
                        $"intent-rules/{entry.Name}: no valid rules found after validation.");
            }
        }

        private static void ValidateScoringFiles(ZipArchive zip, string rootPrefix, PackValidationResult result)
        {
            var files = zip.Entries
                .Where(e => NormalizePath(e.FullName).StartsWith($"{rootPrefix}scoring/", StringComparison.OrdinalIgnoreCase) &&
                            e.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase));

            foreach (var entry in files)
            {
                JsonNode? root;
                try
                {
                    using var stream = entry.Open();
                    root = JsonNode.Parse(stream);
                }
                catch
                {
                    result.Errors.Add($"scoring/{entry.Name}: file is not valid JSON.");
                    continue;
                }

                var lang = root?["language"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(lang))
                    result.Errors.Add(
                        $"scoring/{entry.Name}: missing required field 'language'. " +
                        "Example: \"language\": \"Go\"");

                
                var kindWeights = root?["kind_weights"]?.AsObject();
                if (kindWeights != null && kindWeights.Count == 0)
                    result.Warnings.Add(
                        $"scoring/{entry.Name}: 'kind_weights' is present but empty.");
            }
        }

        

        private static bool TryParseVersion(string version, out Version parsed)
        {
            
            var parts = version.Split('.');
            var normalized = parts.Length switch
            {
                1 => $"{parts[0]}.0.0",
                2 => $"{parts[0]}.{parts[1]}.0",
                _ => version,
            };
            return Version.TryParse(normalized, out parsed!);
        }

        private static string TruncateForDisplay(string s)
            => s.Length <= 50 ? s : s[..47] + "...";

        
        
        
        
        private static string NormalizePath(string entryFullName)
            => entryFullName.Replace('\\', '/');
    }
}