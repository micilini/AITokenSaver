namespace AITokenSaver.Core.Constants
{
    public static class AppConstants
    {
        public const string AppName = "AITokenSaver";
        public const string AppVersion = "1.0.0";
        public const string IndexDbFileName = "index.db";

        public static readonly Dictionary<string, string> ExtensionToLanguage = new()
        {
            [".py"] = "Python",
            [".js"] = "JavaScript",
            [".jsx"] = "JavaScript",
            [".ts"] = "TypeScript",
            [".tsx"] = "TSX",
            [".go"] = "Go",
            [".rs"] = "Rust",
            [".java"] = "Java",
            [".c"] = "C",
            [".cpp"] = "Cpp",
            [".cc"] = "Cpp",
            [".cxx"] = "Cpp",
            [".h"] = "C",
            [".hpp"] = "Cpp",
            [".hxx"] = "Cpp",
            [".cs"] = "C_Sharp",
            [".xaml"] = "XAML",
            [".rb"] = "Ruby",
            [".php"] = "PHP",
            [".kt"] = "Kotlin",
            [".kts"] = "Kotlin",
            [".swift"] = "Swift",
            [".dart"] = "Dart",
            [".scala"] = "Scala",
            [".sc"] = "Scala",
            [".ex"] = "Elixir",
            [".exs"] = "Elixir",
            [".erl"] = "Erlang",
            [".hrl"] = "Erlang",
            [".hs"] = "Haskell",
            [".lhs"] = "Haskell",
            [".clj"] = "Clojure",
            [".cljs"] = "Clojure",
            [".cljc"] = "Clojure",
            [".lua"] = "Lua",
            [".pl"] = "Perl",
            [".pm"] = "Perl",
            [".r"] = "R",
            [".R"] = "R",
            [".jl"] = "Julia",
            [".nim"] = "Nim",
            [".zig"] = "Zig",
            [".cr"] = "Crystal",
            [".d"] = "D",
            [".m"] = "ObjectiveC",
            [".mm"] = "ObjectiveC",
            [".ml"] = "OCaml",
            [".mli"] = "OCaml",
            [".fs"] = "FSharp",
            [".fsx"] = "FSharp",
            [".fsi"] = "FSharp",
            [".groovy"] = "Groovy",
            [".gvy"] = "Groovy",
            [".ada"] = "Ada",
            [".adb"] = "Ada",
            [".ads"] = "Ada",
            [".cob"] = "COBOL",
            [".cbl"] = "COBOL",
            [".f90"] = "Fortran",
            [".f95"] = "Fortran",
            [".f03"] = "Fortran",
            [".f08"] = "Fortran",
            [".f"] = "Fortran",
            [".for"] = "Fortran",
            [".pas"] = "Pascal",
            [".pp"] = "Pascal",
            [".dpr"] = "Delphi",
            [".dpk"] = "Delphi",
            [".dfm"] = "Delphi",
            [".vb"] = "VBNet",
            [".vbs"] = "VBScript",
            [".lisp"] = "Lisp",
            [".lsp"] = "Lisp",
            [".cl"] = "Lisp",
            [".scm"] = "Scheme",
            [".ss"] = "Scheme",
            [".rkt"] = "Scheme",
            [".pro"] = "Prolog",
            [".P"] = "Prolog",
            [".st"] = "Smalltalk",
            [".sol"] = "Solidity",
            [".cls"] = "Apex",
            [".trigger"] = "Apex",
            [".abap"] = "ABAP",
            [".as"] = "ActionScript",
            [".asm"] = "Assembly",
            [".s"] = "Assembly",
            [".S"] = "Assembly",
            [".sh"] = "Bash",
            [".bash"] = "Bash",
            [".zsh"] = "ShellScript",
            [".fish"] = "ShellScript",
            [".ps1"] = "PowerShell",
            [".psm1"] = "PowerShell",
            [".psd1"] = "PowerShell",
            [".tcl"] = "TCL",
            [".mat"] = "MATLAB",
            [".html"] = "HTML",
            [".htm"] = "HTML",
            [".css"] = "CSS",
            [".scss"] = "SCSS",
            [".sass"] = "SCSS",
            [".less"] = "LESS",
            [".sql"] = "SQL",
            [".graphql"] = "GraphQL",
            [".gql"] = "GraphQL",
            [".pug"] = "Pug",
            [".jade"] = "Pug",
            [".qml"] = "QML",
            [".svg"] = "SVG",
            [".xml"] = "XML",
            [".xsl"] = "XML",
            [".xslt"] = "XML",
            [".tex"] = "LaTeX",
            [".latex"] = "LaTeX",
            [".md"] = "Markdown",
            [".markdown"] = "Markdown",
            [".adoc"] = "Markdown",
            [".rst"] = "Markdown",
            [".json"] = "JSON",
            [".jsonc"] = "JSON",
            [".yaml"] = "YAML",
            [".yml"] = "YAML",
            [".toml"] = "TOML",
            [".ini"] = "INI",
            [".cfg"] = "INI",
            [".cypher"] = "Cypher",
            [".cql"] = "Cypher",
            [".sparql"] = "SPARQL",
            [".rq"] = "SPARQL",
            [".xq"] = "XQuery",
            [".xquery"] = "XQuery",
            [".bf"] = "Brainfuck",
            [".lol"] = "LOLCODE",
        };

        public static readonly HashSet<string> DefaultIndexExtensions = new()
        {
            ".py", ".js", ".jsx", ".ts", ".tsx",
            ".go", ".rs", ".java", ".c", ".cpp", ".cc", ".cxx", ".h", ".hpp", ".hxx",
            ".cs", ".xaml",

            ".rb", ".php", ".kt", ".kts", ".swift",
            ".dart", ".scala", ".sc",
            ".ex", ".exs", ".erl", ".hrl",
            ".hs", ".lhs", ".clj", ".cljs", ".cljc",
            ".lua", ".pl", ".pm", ".r", ".R", ".jl",
            ".nim", ".zig", ".cr", ".d",
            ".m", ".mm", ".ml", ".mli",
            ".fs", ".fsx", ".fsi", ".groovy", ".gvy",
            ".ada", ".adb", ".ads",
            ".cob", ".cbl",
            ".f90", ".f95", ".f03", ".f08", ".f", ".for",
            ".pas", ".pp", ".dpr", ".dpk",
            ".vb", ".vbs",
            ".lisp", ".lsp", ".cl", ".scm", ".ss", ".rkt",
            ".pro", ".st", ".sol",
            ".cls", ".trigger", ".abap",
            ".as", ".asm", ".s", ".S",
            ".sh", ".bash", ".zsh", ".fish",
            ".ps1", ".psm1", ".psd1",
            ".tcl", ".mat",

            ".html", ".htm", ".css", ".scss", ".sass", ".less",
            ".sql", ".graphql", ".gql",
            ".pug", ".jade", ".qml", ".svg",
            ".xml", ".xsl", ".xslt",
            ".tex", ".latex",
            ".md", ".markdown",

            ".json", ".jsonc", ".yaml", ".yml", ".toml", ".ini", ".cfg",

            ".cypher", ".cql", ".sparql", ".rq", ".xq", ".xquery",

            ".bf", ".lol",
        };

        public static readonly HashSet<string> DefaultIgnoreDirs = new()
        {
            
            ".git", ".ctx", "__pycache__", "node_modules",
            ".venv", "venv", "env", "dist", "build",
            ".tox", ".mypy_cache", ".pytest_cache",
            
            "bin", "obj", "packages", ".vs", ".idea",
            "TestResults", ".nuget", "publish", "artifacts",
            "AppPackages", "BundleArtifacts", "_ReSharper",
        };

        public const int DefaultTokenBudget = 8000;
        public const double DefaultBufferRatio = 0.12;
        public const int DefaultMaxFileSizeKb = 512;
        public const int DefaultWatcherDebounceMs = 2000;

        public const bool EnableTrayDebugLog = false;

        
        
        

        
        public static readonly string[] QueryModes =
        {
            "understand",    
            "troubleshoot",  
            "modify",        
            "verify",        
            "locate",        
        };

        
        public static readonly Dictionary<string, string> ModeToLegacyTask = new()
        {
            ["understand"] = "explain",
            ["troubleshoot"] = "bugfix",
            ["modify"] = "refactor",
            ["verify"] = "generate_test",
            ["locate"] = "navigate",
            ["auto-detect"] = "auto-detect",
        };

        
        public static readonly Dictionary<string, string> LegacyTaskToMode = new()
        {
            ["explain"] = "understand",
            ["bugfix"] = "troubleshoot",
            ["refactor"] = "modify",
            ["generate_test"] = "verify",
            ["navigate"] = "locate",
        };

        
        public static readonly string[] ContextLayerNames =
        {
            "workspace-map",   
            "symbol-index",    
            "skeleton",        
            "full-source",     
        };

        public static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "in", "on", "at", "to", "for", "of", "and", "or",
            "is", "are", "was", "be", "been", "have", "has", "do", "does", "did",
            "will", "would", "could", "should", "may", "might", "not", "no",
            "fix", "bug", "error", "issue", "problem", "why", "how", "what",
            "where", "when", "find", "show", "list", "get", "set", "add",
            "create", "update", "delete", "return", "returns", "returning",
            "file", "files", "function", "method", "module", "code",
            "write", "read", "make", "this", "that", "with", "from",
            "test", "tests"
        };

        public static readonly string[] ProjectMarkerFiles = new[]
        {
            "pyproject.toml", "package.json", "Cargo.toml", "go.mod",
            "setup.py", "*.csproj", "*.sln", "pom.xml", "build.gradle"
        };
    }
}