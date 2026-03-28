using System.Text;
using TreeSitter;

namespace AITokenSaver.Core.Indexer
{
    public static class TreeSitterExtractor
    {
        private static readonly Dictionary<string, string> LanguageQueries = new()
        {
            ["Python"] = @"
                (function_definition name: (identifier) @fn_name) @function
                (class_definition name: (identifier) @cls_name) @class",

            ["JavaScript"] = @"
                (function_declaration name: (identifier) @fn_name) @function
                (class_declaration name: (identifier) @cls_name) @class
                (method_definition name: (property_identifier) @mtd_name) @method",

            ["TypeScript"] = @"
                (function_declaration name: (identifier) @fn_name) @function
                (class_declaration name: (identifier) @cls_name) @class
                (method_definition name: (property_identifier) @mtd_name) @method",

            ["TSX"] = @"
                (function_declaration name: (identifier) @fn_name) @function
                (class_declaration name: (identifier) @cls_name) @class
                (method_definition name: (property_identifier) @mtd_name) @method",
        };

        private static readonly HashSet<string> NodeCaptures = new()
        {
            "function", "class", "method"
        };

        private static readonly HashSet<string> NameCaptures = new()
        {
            "fn_name", "cls_name", "mtd_name"
        };

        public static bool SupportsLanguage(string languageName)
        {
            return LanguageQueries.ContainsKey(languageName);
        }

        public static List<Models.SymbolEntry> Extract(
            string filePath,
            Tree tree,
            byte[] source,
            string languageName)
        {
            if (!LanguageQueries.TryGetValue(languageName, out var querySource))
                return new List<Models.SymbolEntry>();

            var language = LanguageMap.GetLanguage(languageName);
            if (language == null)
                return new List<Models.SymbolEntry>();

            var results = new List<Models.SymbolEntry>();
            var seenStarts = new HashSet<int>();
            var pendingNodes = new Dictionary<int, (Node node, string kind)>();
            var pendingNames = new Dictionary<int, string>();

            try
            {
                using var query = new Query(language, querySource);

                foreach (var capture in query.Execute(tree.RootNode).Captures)
                {
                    var node = capture.Node;
                    var captureName = capture.Name;
                    int startLine = (int)node.StartPosition.Row + 1;

                    if (NodeCaptures.Contains(captureName))
                    {
                        if (!seenStarts.Contains(startLine))
                            pendingNodes[startLine] = (node, captureName);
                    }
                    else if (NameCaptures.Contains(captureName))
                    {
                        var parentLine = (int)node.Parent.StartPosition.Row + 1;
                        pendingNames[parentLine] = node.Text ?? "";
                    }
                }

                foreach (var (startLine, (node, kind)) in pendingNodes)
                {
                    if (seenStarts.Contains(startLine))
                        continue;
                    seenStarts.Add(startLine);

                    if (!pendingNames.TryGetValue(startLine, out var name))
                        continue;
                    if (string.IsNullOrEmpty(name))
                        continue;

                    string mappedKind = kind switch
                    {
                        "function" => "function",
                        "class" => "class",
                        "method" => "method",
                        _ => "function"
                    };

                    bool isTest = filePath.Replace("\\", "/").ToLowerInvariant()
                        .Contains("test") || name.EndsWith("Test") || name.EndsWith("Spec");

                    double weight = mappedKind switch
                    {
                        "class" => isTest ? 0.60 : 1.00,
                        "method" => isTest ? 0.45 : 0.75,
                        "function" => isTest ? 0.50 : 0.80,
                        _ => 0.50,
                    };

                    results.Add(new Models.SymbolEntry
                    {
                        Name = name,
                        Kind = mappedKind,
                        Params = null,
                        ReturnType = null,
                        Docstring = null,
                        StartLine = startLine,
                        EndLine = (int)node.EndPosition.Row + 1,
                        Language = languageName,
                        Path = filePath,
                        Visibility = null,  
                        Container = null,  
                        Namespace = null,  
                        IsTestSymbol = isTest,
                        StructuralWeight = weight,
                    });
                }
            }
            catch
            {
            }

            return results;
        }
    }
}