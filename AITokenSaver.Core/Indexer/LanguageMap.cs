using TreeSitter;

namespace AITokenSaver.Core.Indexer
{
    public static class LanguageMap
    {
        private static readonly Dictionary<string, Language?> _languageCache = new();
        private static readonly object _lock = new();

        
        private static Dictionary<string, string> _packExtensions = new(StringComparer.OrdinalIgnoreCase);

        public static string? GetLanguageName(string filePath)
        {
            var ext = Path.GetExtension(filePath).ToLowerInvariant();

            
            if (Constants.AppConstants.ExtensionToLanguage.TryGetValue(ext, out var lang))
                return lang;

            
            return _packExtensions.TryGetValue(ext, out var packLang) ? packLang : null;
        }

        
        
        
        
        public static void MergePackExtensions(List<Packs.PackDefinition> packs)
        {
            var merged = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var pack in packs)
                foreach (var (ext, lang) in pack.ExtensionMap)
                    
                    if (!Constants.AppConstants.ExtensionToLanguage.ContainsKey(ext))
                        merged[ext] = lang;

            _packExtensions = merged;
        }

        public static Language? GetLanguage(string languageName)
        {
            lock (_lock)
            {
                if (_languageCache.TryGetValue(languageName, out var cached))
                    return cached;

                try
                {
                    var language = new Language(languageName);
                    _languageCache[languageName] = language;
                    return language;
                }
                catch
                {
                    _languageCache[languageName] = null;
                    return null;
                }
            }
        }

        public static (TreeSitter.Tree? tree, byte[] source, string? langName) ParseFile(string filePath)
        {
            var langName = GetLanguageName(filePath);
            if (langName == null)
                return (null, Array.Empty<byte>(), null);

            byte[] source;
            try
            {
                source = File.ReadAllBytes(filePath);
            }
            catch (IOException)
            {
                return (null, Array.Empty<byte>(), langName);
            }

            var language = GetLanguage(langName);
            if (language == null)
                return (null, source, langName);

            try
            {
                using var parser = new Parser(language);
                var sourceText = System.Text.Encoding.UTF8.GetString(source);
                var tree = parser.Parse(sourceText);
                return (tree, source, langName);
            }
            catch
            {
                return (null, source, langName);
            }
        }
    }
}