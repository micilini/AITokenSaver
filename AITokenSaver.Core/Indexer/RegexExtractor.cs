using System.Text.RegularExpressions;

namespace AITokenSaver.Core.Indexer
{
    public static class RegexExtractor
    {
        private static readonly Dictionary<string, List<(Regex pattern, string kind)>> Patterns = new()
        {
            ["Python"] = new()
            {
                (new Regex(@"^(?:async\s+)?def\s+(\w+)\s*(\([^)]*\))", RegexOptions.Compiled), "function"),
                (new Regex(@"^class\s+(\w+)", RegexOptions.Compiled), "class"),
            },
            ["JavaScript"] = new()
            {
                (new Regex(@"^(?:export\s+)?(?:async\s+)?function\s+(\w+)\s*(\([^)]*\))", RegexOptions.Compiled), "function"),
                (new Regex(@"^(?:export\s+)?class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s{2,4}(?:async\s+)?(\w+)\s*\([^)]*\)\s*\{", RegexOptions.Compiled), "method"),
            },
            ["TypeScript"] = new()
            {
                (new Regex(@"^(?:export\s+)?(?:async\s+)?function\s+(\w+)\s*(\([^)]*\))", RegexOptions.Compiled), "function"),
                (new Regex(@"^(?:export\s+)?(?:abstract\s+)?class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^(?:export\s+)?interface\s+(\w+)", RegexOptions.Compiled), "interface"),
            },
            ["Go"] = new()
            {
                (new Regex(@"^func\s+(?:\(\w+\s+\*?\w+\)\s+)?(\w+)\s*(\([^)]*\))", RegexOptions.Compiled), "function"),
                (new Regex(@"^type\s+(\w+)\s+struct", RegexOptions.Compiled), "struct"),
                (new Regex(@"^type\s+(\w+)\s+interface", RegexOptions.Compiled), "interface"),
            },
            ["Rust"] = new()
            {
                (new Regex(@"^(?:pub\s+)?(?:async\s+)?fn\s+(\w+)\s*(\([^)]*\))", RegexOptions.Compiled), "function"),
                (new Regex(@"^(?:pub\s+)?struct\s+(\w+)", RegexOptions.Compiled), "struct"),
                (new Regex(@"^(?:pub\s+)?(?:trait|impl)\s+(\w+)", RegexOptions.Compiled), "class"),
            },
            ["Java"] = new()
            {
                (new Regex(@"(?:public|private|protected|static|\s)+[\w<>\[\]]+\s+(\w+)\s*\(", RegexOptions.Compiled), "function"),
                (new Regex(@"^(?:public\s+)?(?:abstract\s+)?class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^(?:public\s+)?interface\s+(\w+)", RegexOptions.Compiled), "interface"),
            },
            ["C"] = new()
            {
                (new Regex(@"^[\w\s\*]+\s+(\w+)\s*\(", RegexOptions.Compiled), "function"),
            },
            ["Cpp"] = new()
            {
                (new Regex(@"^(?:[\w:&\*<>]+\s+)+(\w+)\s*\(", RegexOptions.Compiled), "function"),
                (new Regex(@"^(?:class|struct)\s+(\w+)", RegexOptions.Compiled), "class"),
            },
            ["C_Sharp"] = new()
            {
                
                (new Regex(@"(?:public|private|protected|internal|static|async|override|virtual|abstract|\s)+[\w<>\[\]?]+\s+(\w+)\s*\(", RegexOptions.Compiled), "function"),
                
                (new Regex(@"^(?:\s*)(?:public|internal|private|protected)?\s*(?:static|abstract|sealed|partial)?\s*(?:class|record)\s+(\w+)", RegexOptions.Compiled), "class"),
                
                (new Regex(@"^(?:\s*)(?:public|internal)?\s*interface\s+(\w+)", RegexOptions.Compiled), "interface"),
                
                (new Regex(@"^(?:\s*)(?:public|internal)?\s*(?:readonly\s+)?struct\s+(\w+)", RegexOptions.Compiled), "struct"),
                
                (new Regex(@"^(?:\s*)(?:public|internal|private|protected)?\s*enum\s+(\w+)", RegexOptions.Compiled), "enum"),
                
                (new Regex(@"^(?:\s*)(?:public|internal|private|protected)?\s*delegate\s+[\w<>\[\]?]+\s+(\w+)\s*\(", RegexOptions.Compiled), "delegate"),
                
                (new Regex(@"^\s*(?:public|internal)\s+(?:static\s+)?(?:readonly\s+)?[\w<>\[\]?]+\s+(\w+)\s*(?:\{|=>)", RegexOptions.Compiled), "property"),
                
                (new Regex(@"^\s*(?:public|internal|protected)\s+(?:static\s+)?event\s+[\w<>]+\s+(\w+)", RegexOptions.Compiled), "event"),
            },
            ["XAML"] = new()
            {

                (new Regex(@"x:Class=""([\w\.]+)""", RegexOptions.Compiled), "view"),

                (new Regex(@"x:Name=""(\w+)""", RegexOptions.Compiled), "element"),

                (new Regex(@"Command=""[^""]*Binding\s+(\w+)[^""]*""", RegexOptions.Compiled), "command-binding"),

                (new Regex(@"DataContext=""[^""]*(\w+ViewModel|VM)[^""]*""", RegexOptions.Compiled), "viewmodel-binding"),
            },

            ["PHP"] = new()
            {
                (new Regex(@"^\s*(?:public|protected|private)?\s*(?:static\s+)?function\s+(\w+)\s*\(([^)]*)\)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:abstract\s+|final\s+)?class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*interface\s+(\w+)", RegexOptions.Compiled), "interface"),
                (new Regex(@"^\s*trait\s+(\w+)", RegexOptions.Compiled), "trait"),
                (new Regex(@"^\s*enum\s+(\w+)", RegexOptions.Compiled), "enum"),
            },
            ["Ruby"] = new()
            {
                (new Regex(@"^\s*def\s+(?:self\.)?(\w+[!?=]?)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*module\s+(\w+)", RegexOptions.Compiled), "module"),
            },
            ["Kotlin"] = new()
            {
                (new Regex(@"^\s*(?:(?:public|private|protected|internal)\s+)?(?:suspend\s+)?fun\s+(\w+)\s*\(([^)]*)\)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:(?:open|abstract|sealed|data|inner)\s+)*class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*(?:fun\s+)?interface\s+(\w+)", RegexOptions.Compiled), "interface"),
                (new Regex(@"^\s*object\s+(\w+)", RegexOptions.Compiled), "object"),
                (new Regex(@"^\s*enum\s+class\s+(\w+)", RegexOptions.Compiled), "enum"),
            },
            ["Swift"] = new()
            {
                (new Regex(@"^\s*(?:(?:public|private|internal|open|fileprivate)\s+)?func\s+(\w+)\s*\(([^)]*)\)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:(?:final|open)\s+)?class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*struct\s+(\w+)", RegexOptions.Compiled), "struct"),
                (new Regex(@"^\s*protocol\s+(\w+)", RegexOptions.Compiled), "interface"),
                (new Regex(@"^\s*enum\s+(\w+)", RegexOptions.Compiled), "enum"),
            },
            ["Dart"] = new()
            {
                (new Regex(@"^\s*(?:Future\S*\s+|void\s+|[\w<>]+\s+)?(\w+)\s*\(([^)]*)\)\s*(?:async\s*)?\{", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:abstract\s+)?class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*mixin\s+(\w+)", RegexOptions.Compiled), "mixin"),
                (new Regex(@"^\s*enum\s+(\w+)", RegexOptions.Compiled), "enum"),
                (new Regex(@"^\s*extension\s+(\w+)", RegexOptions.Compiled), "extension"),
            },
            ["Scala"] = new()
            {
                (new Regex(@"^\s*def\s+(\w+)\s*[\(\[:]", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:(?:abstract|sealed|final|case)\s+)*class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*object\s+(\w+)", RegexOptions.Compiled), "object"),
                (new Regex(@"^\s*trait\s+(\w+)", RegexOptions.Compiled), "trait"),
            },
            ["Elixir"] = new()
            {
                (new Regex(@"^\s*(?:def|defp)\s+(\w+)\s*[\(,]?", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*defmodule\s+([\w\.]+)", RegexOptions.Compiled), "module"),
                (new Regex(@"^\s*defmacro\s+(\w+)", RegexOptions.Compiled), "macro"),
                (new Regex(@"^\s*defprotocol\s+([\w\.]+)", RegexOptions.Compiled), "protocol"),
            },
            ["Erlang"] = new()
            {
                (new Regex(@"^(\w+)\s*\(([^)]*)\)\s*->", RegexOptions.Compiled), "function"),
                (new Regex(@"^-module\((\w+)\)", RegexOptions.Compiled), "module"),
                (new Regex(@"^-record\((\w+)", RegexOptions.Compiled), "record"),
            },
            ["Haskell"] = new()
            {
                (new Regex(@"^(\w+)\s*::\s*(.+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:data|newtype)\s+(\w+)", RegexOptions.Compiled), "type"),
                (new Regex(@"^\s*class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*type\s+(\w+)", RegexOptions.Compiled), "type-alias"),
            },
            ["Clojure"] = new()
            {
                (new Regex(@"^\s*\(defn-?\s+(\S+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*\(defmacro\s+(\S+)", RegexOptions.Compiled), "macro"),
                (new Regex(@"^\s*\(defprotocol\s+(\S+)", RegexOptions.Compiled), "protocol"),
                (new Regex(@"^\s*\(defrecord\s+(\S+)", RegexOptions.Compiled), "record"),
                (new Regex(@"^\s*\(ns\s+(\S+)", RegexOptions.Compiled), "namespace"),
            },
            ["Lua"] = new()
            {
                (new Regex(@"^\s*(?:local\s+)?function\s+([\w\.:\-]+)\s*\(([^)]*)\)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:local\s+)?(\w+)\s*=\s*function\s*\(", RegexOptions.Compiled), "function"),
            },
            ["Perl"] = new()
            {
                (new Regex(@"^\s*sub\s+(\w+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*package\s+([\w:]+)", RegexOptions.Compiled), "package"),
            },
            ["R"] = new()
            {
                (new Regex(@"^\s*(\w+)\s*<-\s*function\s*\(", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*setClass\(\s*""(\w+)""", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*setGeneric\(\s*""(\w+)""", RegexOptions.Compiled), "generic"),
            },
            ["Julia"] = new()
            {
                (new Regex(@"^\s*function\s+(\w+)\s*[\(\{]", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:mutable\s+)?struct\s+(\w+)", RegexOptions.Compiled), "struct"),
                (new Regex(@"^\s*(?:abstract\s+)?type\s+(\w+)", RegexOptions.Compiled), "type"),
                (new Regex(@"^\s*module\s+(\w+)", RegexOptions.Compiled), "module"),
                (new Regex(@"^\s*macro\s+(\w+)", RegexOptions.Compiled), "macro"),
            },
            ["Nim"] = new()
            {
                (new Regex(@"^\s*proc\s+(\w+)\s*[\(\*]", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*func\s+(\w+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*type\s+(\w+)", RegexOptions.Compiled), "type"),
                (new Regex(@"^\s*macro\s+(\w+)", RegexOptions.Compiled), "macro"),
                (new Regex(@"^\s*template\s+(\w+)", RegexOptions.Compiled), "template"),
            },
            ["Zig"] = new()
            {
                (new Regex(@"^\s*(?:pub\s+)?fn\s+(\w+)\s*\(", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:pub\s+)?const\s+(\w+)\s*=\s*(?:struct|enum|union)", RegexOptions.Compiled), "type"),
            },
            ["Crystal"] = new()
            {
                (new Regex(@"^\s*def\s+(?:self\.)?(\w+[!?]?)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*module\s+(\w+)", RegexOptions.Compiled), "module"),
                (new Regex(@"^\s*struct\s+(\w+)", RegexOptions.Compiled), "struct"),
                (new Regex(@"^\s*enum\s+(\w+)", RegexOptions.Compiled), "enum"),
            },
            ["D"] = new()
            {
                (new Regex(@"^\s*(?:[\w\s]+\s+)?(\w+)\s*\(([^)]*)\)\s*\{", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*struct\s+(\w+)", RegexOptions.Compiled), "struct"),
                (new Regex(@"^\s*interface\s+(\w+)", RegexOptions.Compiled), "interface"),
            },
            ["ObjectiveC"] = new()
            {
                (new Regex(@"^\s*[-+]\s*\([^)]+\)\s*(\w+)", RegexOptions.Compiled), "method"),
                (new Regex(@"^\s*@interface\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*@protocol\s+(\w+)", RegexOptions.Compiled), "protocol"),
                (new Regex(@"^\s*@implementation\s+(\w+)", RegexOptions.Compiled), "implementation"),
            },
            ["OCaml"] = new()
            {
                (new Regex(@"^\s*let\s+(?:rec\s+)?(\w+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*type\s+(\w+)", RegexOptions.Compiled), "type"),
                (new Regex(@"^\s*module\s+(\w+)", RegexOptions.Compiled), "module"),
                (new Regex(@"^\s*class\s+(\w+)", RegexOptions.Compiled), "class"),
            },
            ["FSharp"] = new()
            {
                (new Regex(@"^\s*let\s+(?:rec\s+)?(?:inline\s+)?(\w+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*type\s+(\w+)", RegexOptions.Compiled), "type"),
                (new Regex(@"^\s*module\s+(\w+)", RegexOptions.Compiled), "module"),
            },
            ["Groovy"] = new()
            {
                (new Regex(@"^\s*(?:(?:def|void|[\w<>]+)\s+)?(\w+)\s*\(([^)]*)\)\s*\{", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*interface\s+(\w+)", RegexOptions.Compiled), "interface"),
                (new Regex(@"^\s*trait\s+(\w+)", RegexOptions.Compiled), "trait"),
                (new Regex(@"^\s*enum\s+(\w+)", RegexOptions.Compiled), "enum"),
            },
            ["Ada"] = new()
            {
                (new Regex(@"^\s*(?:procedure|function)\s+(\w+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*package\s+(?:body\s+)?(\w+)", RegexOptions.Compiled), "package"),
                (new Regex(@"^\s*type\s+(\w+)\s+is", RegexOptions.Compiled), "type"),
                (new Regex(@"^\s*task\s+(?:body\s+)?(\w+)", RegexOptions.Compiled), "task"),
            },
            ["COBOL"] = new()
            {
                (new Regex(@"^\s*(\w[\w-]*)\s+SECTION\.", RegexOptions.Compiled | RegexOptions.IgnoreCase), "section"),
                (new Regex(@"^\s*(\w[\w-]*)\.\s*$", RegexOptions.Compiled), "paragraph"),
                (new Regex(@"^\s*PROGRAM-ID\.\s+(\w[\w-]*)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "program"),
            },
            ["Fortran"] = new()
            {
                (new Regex(@"^\s*(?:(?:integer|real|double\s+precision|character|logical|complex|type\([^)]+\))\s+)?function\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "function"),
                (new Regex(@"^\s*subroutine\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "subroutine"),
                (new Regex(@"^\s*module\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "module"),
                (new Regex(@"^\s*program\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "program"),
                (new Regex(@"^\s*type\s*(?:::)?\s*(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "type"),
            },
            ["Pascal"] = new()
            {
                (new Regex(@"^\s*(?:procedure|function)\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "function"),
                (new Regex(@"^\s*type\s+(\w+)\s*=\s*(?:class|record|interface)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "class"),
                (new Regex(@"^\s*unit\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "unit"),
            },
            ["Delphi"] = new()
            {
                (new Regex(@"^\s*(?:procedure|function)\s+(?:\w+\.)?(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "function"),
                (new Regex(@"^\s*(\w+)\s*=\s*class", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*(\w+)\s*=\s*interface", RegexOptions.Compiled), "interface"),
                (new Regex(@"^\s*(\w+)\s*=\s*record", RegexOptions.Compiled), "record"),
                (new Regex(@"^\s*unit\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "unit"),
            },
            ["VBNet"] = new()
            {
                (new Regex(@"^\s*(?:Public|Private|Protected|Friend)?\s*(?:Shared\s+)?(?:Sub|Function)\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "function"),
                (new Regex(@"^\s*(?:Public|Private)?\s*(?:MustInherit|NotInheritable)?\s*Class\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "class"),
                (new Regex(@"^\s*Interface\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "interface"),
                (new Regex(@"^\s*(?:Public\s+)?Enum\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "enum"),
                (new Regex(@"^\s*Module\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "module"),
                (new Regex(@"^\s*Structure\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "struct"),
            },
            ["VBScript"] = new()
            {
                (new Regex(@"^\s*(?:Public\s+|Private\s+)?(?:Sub|Function)\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "function"),
                (new Regex(@"^\s*Class\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "class"),
            },
            ["Lisp"] = new()
            {
                (new Regex(@"^\s*\(defun\s+(\S+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*\(defmacro\s+(\S+)", RegexOptions.Compiled), "macro"),
                (new Regex(@"^\s*\(defclass\s+(\S+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*\(defgeneric\s+(\S+)", RegexOptions.Compiled), "generic"),
            },
            ["Scheme"] = new()
            {
                (new Regex(@"^\s*\(define\s+\((\S+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*\(define\s+(\S+)", RegexOptions.Compiled), "variable"),
                (new Regex(@"^\s*\(define-syntax\s+(\S+)", RegexOptions.Compiled), "macro"),
            },
            ["Prolog"] = new()
            {
                (new Regex(@"^(\w+)\s*\(([^)]*)\)\s*:-", RegexOptions.Compiled), "predicate"),
                (new Regex(@"^(\w+)\s*\(([^)]*)\)\.", RegexOptions.Compiled), "fact"),
            },
            ["Smalltalk"] = new()
            {
                (new Regex(@"^\s*(\w+)\s+>>\s*(\w+)", RegexOptions.Compiled), "method"),
                (new Regex(@"^\s*(\w+)\s+subclass:\s*#(\w+)", RegexOptions.Compiled), "class"),
            },
            ["Solidity"] = new()
            {
                (new Regex(@"^\s*function\s+(\w+)\s*\(([^)]*)\)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*contract\s+(\w+)", RegexOptions.Compiled), "contract"),
                (new Regex(@"^\s*interface\s+(\w+)", RegexOptions.Compiled), "interface"),
                (new Regex(@"^\s*library\s+(\w+)", RegexOptions.Compiled), "library"),
                (new Regex(@"^\s*struct\s+(\w+)", RegexOptions.Compiled), "struct"),
                (new Regex(@"^\s*event\s+(\w+)", RegexOptions.Compiled), "event"),
                (new Regex(@"^\s*modifier\s+(\w+)", RegexOptions.Compiled), "modifier"),
                (new Regex(@"^\s*enum\s+(\w+)", RegexOptions.Compiled), "enum"),
            },
            ["Apex"] = new()
            {
                (new Regex(@"^\s*(?:(?:public|private|protected|global)\s+)?(?:static\s+)?[\w<>]+\s+(\w+)\s*\(", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:(?:public|private|global)\s+)?(?:virtual\s+|abstract\s+)?class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*(?:public\s+)?interface\s+(\w+)", RegexOptions.Compiled), "interface"),
                (new Regex(@"^\s*trigger\s+(\w+)", RegexOptions.Compiled), "trigger"),
            },
            ["ABAP"] = new()
            {
                (new Regex(@"^\s*(?:CLASS-)?METHODS?\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "method"),
                (new Regex(@"^\s*FORM\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "form"),
                (new Regex(@"^\s*CLASS\s+(\w+)\s+DEFINITION", RegexOptions.Compiled | RegexOptions.IgnoreCase), "class"),
                (new Regex(@"^\s*FUNCTION\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "function"),
                (new Regex(@"^\s*REPORT\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "report"),
            },
            ["ActionScript"] = new()
            {
                (new Regex(@"^\s*(?:public|private|protected)?\s*(?:static\s+)?function\s+(\w+)\s*\(", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:public\s+)?class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*(?:public\s+)?interface\s+(\w+)", RegexOptions.Compiled), "interface"),
            },
            ["Assembly"] = new()
            {
                (new Regex(@"^\s*(\w+)\s*:", RegexOptions.Compiled), "label"),
                (new Regex(@"^\s*(?:global|GLOBAL|\.globl)\s+(\w+)", RegexOptions.Compiled), "global"),
                (new Regex(@"^\s*(?:section|SECTION|\.section)\s+(\.\w+)", RegexOptions.Compiled), "section"),
            },
            ["Bash"] = new()
            {
                (new Regex(@"^\s*(?:function\s+)?(\w+)\s*\(\)\s*\{", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*function\s+(\w+)", RegexOptions.Compiled), "function"),
            },
            ["ShellScript"] = new()
            {
                (new Regex(@"^\s*(?:function\s+)?(\w+)\s*\(\)\s*\{", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*function\s+(\w+)", RegexOptions.Compiled), "function"),
            },
            ["PowerShell"] = new()
            {
                (new Regex(@"^\s*function\s+([\w-]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "function"),
                (new Regex(@"^\s*filter\s+([\w-]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "filter"),
                (new Regex(@"^\s*class\s+(\w+)", RegexOptions.Compiled), "class"),
                (new Regex(@"^\s*enum\s+(\w+)", RegexOptions.Compiled), "enum"),
            },
            ["TCL"] = new()
            {
                (new Regex(@"^\s*proc\s+(\w+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(?:oo::class\s+create|itcl::class)\s+(\w+)", RegexOptions.Compiled), "class"),
            },
            ["MATLAB"] = new()
            {
                (new Regex(@"^\s*function\s+(?:\[?[\w,\s]+\]?\s*=\s*)?(\w+)\s*\(", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*classdef\s+(\w+)", RegexOptions.Compiled), "class"),
            },

            ["HTML"] = new()
            {
                (new Regex(@"<(?:div|section|article|main|header|footer|nav|aside)\s+(?:[^>]*\s)?id=""(\w+)""", RegexOptions.Compiled), "element"),
                (new Regex(@"<template\s+(?:[^>]*\s)?id=""(\w+)""", RegexOptions.Compiled), "template"),
                (new Regex(@"<form\s+(?:[^>]*\s)?id=""(\w+)""", RegexOptions.Compiled), "form"),
            },
            ["CSS"] = new()
            {
                (new Regex(@"^\.(\w[\w-]*)\s*\{", RegexOptions.Compiled), "class"),
                (new Regex(@"^#(\w[\w-]*)\s*\{", RegexOptions.Compiled), "id"),
                (new Regex(@"^@keyframes\s+(\w[\w-]*)", RegexOptions.Compiled), "keyframes"),
                (new Regex(@"^@mixin\s+(\w[\w-]*)", RegexOptions.Compiled), "mixin"),
            },
            ["SCSS"] = new()
            {
                (new Regex(@"^\.(\w[\w-]*)\s*\{", RegexOptions.Compiled), "class"),
                (new Regex(@"^#(\w[\w-]*)\s*\{", RegexOptions.Compiled), "id"),
                (new Regex(@"^@mixin\s+(\w[\w-]*)", RegexOptions.Compiled), "mixin"),
                (new Regex(@"^\$(\w[\w-]*)\s*:", RegexOptions.Compiled), "variable"),
                (new Regex(@"^%(\w[\w-]*)\s*\{", RegexOptions.Compiled), "placeholder"),
            },
            ["LESS"] = new()
            {
                (new Regex(@"^\.(\w[\w-]*)\s*[\({]", RegexOptions.Compiled), "mixin"),
                (new Regex(@"^@(\w[\w-]*)\s*:", RegexOptions.Compiled), "variable"),
            },
            ["SQL"] = new()
            {
                (new Regex(@"^\s*CREATE\s+(?:OR\s+REPLACE\s+)?(?:FUNCTION|PROCEDURE)\s+(?:[\w\.]+\.)?(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "function"),
                (new Regex(@"^\s*CREATE\s+(?:OR\s+REPLACE\s+)?(?:TEMP\s+|TEMPORARY\s+)?(?:TABLE)\s+(?:IF\s+NOT\s+EXISTS\s+)?(?:[\w\.]+\.)?(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "table"),
                (new Regex(@"^\s*CREATE\s+(?:OR\s+REPLACE\s+)?VIEW\s+(?:[\w\.]+\.)?(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "view"),
                (new Regex(@"^\s*CREATE\s+(?:OR\s+REPLACE\s+)?TRIGGER\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "trigger"),
                (new Regex(@"^\s*CREATE\s+(?:UNIQUE\s+)?INDEX\s+(?:IF\s+NOT\s+EXISTS\s+)?(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "index"),
            },
            ["GraphQL"] = new()
            {
                (new Regex(@"^\s*type\s+(\w+)", RegexOptions.Compiled), "type"),
                (new Regex(@"^\s*input\s+(\w+)", RegexOptions.Compiled), "input"),
                (new Regex(@"^\s*interface\s+(\w+)", RegexOptions.Compiled), "interface"),
                (new Regex(@"^\s*enum\s+(\w+)", RegexOptions.Compiled), "enum"),
                (new Regex(@"^\s*(?:query|mutation|subscription)\s+(\w+)", RegexOptions.Compiled), "operation"),
                (new Regex(@"^\s*fragment\s+(\w+)", RegexOptions.Compiled), "fragment"),
                (new Regex(@"^\s*scalar\s+(\w+)", RegexOptions.Compiled), "scalar"),
                (new Regex(@"^\s*union\s+(\w+)", RegexOptions.Compiled), "union"),
            },
            ["Pug"] = new()
            {
                (new Regex(@"^\s*mixin\s+(\w+)", RegexOptions.Compiled), "mixin"),
                (new Regex(@"^\s*block\s+(\w+)", RegexOptions.Compiled), "block"),
            },
            ["QML"] = new()
            {
                (new Regex(@"^\s*function\s+(\w+)\s*\(", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*(\w+)\s*\{", RegexOptions.Compiled), "component"),
                (new Regex(@"^\s*signal\s+(\w+)", RegexOptions.Compiled), "signal"),
                (new Regex(@"^\s*property\s+\w+\s+(\w+)", RegexOptions.Compiled), "property"),
            },
            ["SVG"] = new()
            {
                (new Regex(@"<(?:g|symbol|defs)\s+(?:[^>]*\s)?id=""(\w+)""", RegexOptions.Compiled), "element"),
            },
            ["XML"] = new()
            {
                (new Regex(@"<(\w+)\s+(?:[^>]*\s)?(?:id|name)=""([^""]+)""", RegexOptions.Compiled), "element"),
            },
            ["LaTeX"] = new()
            {
                (new Regex(@"\\(?:section|chapter|subsection|subsubsection)\{([^}]+)\}", RegexOptions.Compiled), "section"),
                (new Regex(@"\\(?:newcommand|renewcommand)\{\\(\w+)\}", RegexOptions.Compiled), "command"),
                (new Regex(@"\\(?:begin)\{(theorem|lemma|definition|proof|equation)\}", RegexOptions.Compiled), "environment"),
                (new Regex(@"\\label\{([^}]+)\}", RegexOptions.Compiled), "label"),
            },
            ["Markdown"] = new()
            {
                (new Regex(@"^(#{1,6})\s+(.+)", RegexOptions.Compiled), "heading"),
            },

            ["JSON"] = new()
            {
                (new Regex(@"^\s*""(\w+)""\s*:", RegexOptions.Compiled), "key"),
            },
            ["YAML"] = new()
            {
                (new Regex(@"^(\w[\w-]*)\s*:", RegexOptions.Compiled), "key"),
            },
            ["TOML"] = new()
            {
                (new Regex(@"^\[([^\]]+)\]", RegexOptions.Compiled), "section"),
                (new Regex(@"^(\w[\w-]*)\s*=", RegexOptions.Compiled), "key"),
            },
            ["INI"] = new()
            {
                (new Regex(@"^\[([^\]]+)\]", RegexOptions.Compiled), "section"),
                (new Regex(@"^(\w[\w-]*)\s*=", RegexOptions.Compiled), "key"),
            },

            ["Cypher"] = new()
            {
                (new Regex(@"^\s*CREATE\s+\(:(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "node"),
                (new Regex(@"^\s*CREATE\s+INDEX\s+(?:FOR\s+)?(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "index"),
            },
            ["SPARQL"] = new()
            {
                (new Regex(@"^\s*(?:SELECT|CONSTRUCT|ASK|DESCRIBE)\s+", RegexOptions.Compiled | RegexOptions.IgnoreCase), "query"),
                (new Regex(@"^\s*PREFIX\s+(\w+):", RegexOptions.Compiled | RegexOptions.IgnoreCase), "prefix"),
            },
            ["XQuery"] = new()
            {
                (new Regex(@"^\s*declare\s+function\s+([\w:]+)\s*\(", RegexOptions.Compiled | RegexOptions.IgnoreCase), "function"),
                (new Regex(@"^\s*declare\s+variable\s+\$(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "variable"),
                (new Regex(@"^\s*module\s+namespace\s+(\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase), "module"),
            },

            ["Brainfuck"] = new()
            {
                (new Regex(@"(\[[\+\-\>\<\.]+\])", RegexOptions.Compiled), "loop"),
            },
            ["LOLCODE"] = new()
            {
                (new Regex(@"^\s*HOW\s+IZ\s+I\s+(\w+)", RegexOptions.Compiled), "function"),
                (new Regex(@"^\s*HAI\b", RegexOptions.Compiled), "program"),
            },
    };

        
        private static readonly Regex VisibilityPattern = new(
            @"\b(public|private|protected|internal)\b", RegexOptions.Compiled);

        
        private static readonly Regex CSharpNamespace = new(
            @"^\s*namespace\s+([\w\.]+)", RegexOptions.Compiled);

        
        private static readonly Regex CSharpClassOpen = new(
            @"^\s*(?:public|internal|private|protected)?\s*(?:static|abstract|sealed|partial)?\s*(?:class|struct|interface|record)\s+(\w+)",
            RegexOptions.Compiled);

        private static readonly HashSet<string> TestMarkers = new(StringComparer.OrdinalIgnoreCase)
        {
            "Test", "Tests", "Spec", "Specs", "Fixture", "Should", "Given", "When", "Then"
        };

        
        
        private static Dictionary<string, List<(Regex pattern, string kind, int nameGroup, string? nameOverride)>> _packPatterns = new();
        private static Dictionary<string, string> _packFileRoles = new();
        private static readonly object _packMergeLock = new();

        
        
        
        
        
        public static void MergePackPatterns(List<Packs.PackDefinition> packs)
        {
            lock (_packMergeLock)
            {
                var newPatterns = new Dictionary<string, List<(Regex, string, int, string?)>>();
                var newRoles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                foreach (var pack in packs)
                {
                    foreach (var (lang, compiled) in pack.ExtractionPatterns)
                    {
                        if (!newPatterns.ContainsKey(lang))
                            newPatterns[lang] = new();

                        foreach (var cp in compiled)
                            newPatterns[lang].Add((cp.Pattern, cp.Kind, cp.NameCaptureGroup, cp.NameOverride));
                    }

                    foreach (var (suffix, role) in pack.FileRoles)
                        newRoles[suffix] = role;
                }

                _packPatterns = newPatterns;
                _packFileRoles = newRoles;
            }
        }

        public static List<Models.SymbolEntry> Extract(string filePath, byte[] source, string languageName)
        {
            Patterns.TryGetValue(languageName, out var langPatterns);
            if (langPatterns == null && !_packPatterns.ContainsKey(languageName))
                return new List<Models.SymbolEntry>();

            var results = new List<Models.SymbolEntry>();
            var lines = System.Text.Encoding.UTF8.GetString(source).Split('\n');

            string? currentNamespace = null;
            string? currentContainer = null;
            bool isTestFile = IsTestFilePath(filePath);
            string fileRole = DetectFileRole(filePath);

            for (int lineNo = 0; lineNo < lines.Length; lineNo++)
            {
                var line = lines[lineNo];

                
                if (languageName == "C_Sharp")
                {
                    var nsMatch = CSharpNamespace.Match(line);
                    if (nsMatch.Success)
                        currentNamespace = nsMatch.Groups[1].Value;

                    var classMatch = CSharpClassOpen.Match(line);
                    if (classMatch.Success)
                        currentContainer = classMatch.Groups[1].Value;
                }

                bool lineMatched = false;

                
                if (_packPatterns.TryGetValue(languageName, out var packLangPatterns))
                {
                    foreach (var (pattern, kind, nameGroup, nameOverride) in packLangPatterns)
                    {
                        var match = pattern.Match(line);
                        if (!match.Success) continue;

                        
                        
                        var name = !string.IsNullOrEmpty(nameOverride)
                            ? nameOverride
                            : nameGroup < match.Groups.Count
                                ? match.Groups[nameGroup].Value
                                : match.Groups[1].Value;

                        if (string.IsNullOrWhiteSpace(name)) continue;

                        var paramText = match.Groups.Count > 2 ? match.Groups[2].Value : null;

                        string? visibility = null;
                        var visMatch = VisibilityPattern.Match(line);
                        if (visMatch.Success) visibility = visMatch.Value;

                        string? container = (kind is "function" or "method") ? currentContainer : null;

                        bool isTest = isTestFile || TestMarkers.Any(m =>
                            name.Contains(m, StringComparison.OrdinalIgnoreCase));

                        double weight = ComputeStructuralWeight(kind, visibility, name, isTest);

                        results.Add(new Models.SymbolEntry
                        {
                            Name = name,
                            Kind = kind,
                            Params = string.IsNullOrEmpty(paramText) ? null : paramText,
                            ReturnType = null,
                            Docstring = null,
                            StartLine = lineNo + 1,
                            EndLine = lineNo + 1,
                            Language = languageName,
                            Path = filePath,
                            Visibility = visibility,
                            Container = container,
                            Namespace = currentNamespace != null
                                ? $"{currentNamespace} [{fileRole}]"
                                : fileRole != "source" ? $"[{fileRole}]" : null,
                            IsTestSymbol = isTest,
                            StructuralWeight = weight,
                        });

                        lineMatched = true;
                        break;
                    }
                }

                if (lineMatched) continue;

                if (langPatterns == null) continue;
                foreach (var (pattern, kind) in langPatterns)
                {
                    var match = pattern.Match(line);
                    if (!match.Success) continue;

                    var name = match.Groups[1].Value;
                    var paramText = match.Groups.Count > 2 ? match.Groups[2].Value : null;

                    string? visibility = null;
                    var visMatch = VisibilityPattern.Match(line);
                    if (visMatch.Success) visibility = visMatch.Value;

                    string? container = (kind is "function" or "method") ? currentContainer : null;

                    bool isTest = isTestFile || TestMarkers.Any(m =>
                        name.Contains(m, StringComparison.OrdinalIgnoreCase));

                    double weight = ComputeStructuralWeight(kind, visibility, name, isTest);

                    results.Add(new Models.SymbolEntry
                    {
                        Name = name,
                        Kind = kind,
                        Params = string.IsNullOrEmpty(paramText) ? null : paramText,
                        ReturnType = null,
                        Docstring = null,
                        StartLine = lineNo + 1,
                        EndLine = lineNo + 1,
                        Language = languageName,
                        Path = filePath,
                        Visibility = visibility,
                        Container = container,
                        Namespace = currentNamespace != null
                            ? $"{currentNamespace} [{fileRole}]"
                            : fileRole != "source" ? $"[{fileRole}]" : null,
                        IsTestSymbol = isTest,
                        StructuralWeight = weight,
                    });
                    break;
                }
            }

            return results;
        }

        
        
        
        
        private static string DetectFileRole(string filePath)
        {
            var name = Path.GetFileNameWithoutExtension(filePath).ToLowerInvariant();
            var path = filePath.Replace("\\", "/").ToLowerInvariant();
            var ext = Path.GetExtension(filePath).ToLowerInvariant();

            if (ext == ".xaml") return "view";

            if (name.EndsWith("viewmodel") || name.EndsWith("vm")) return "viewmodel";
            if (name.EndsWith("view") || name.EndsWith("window") ||
                name.EndsWith("control") || name.EndsWith("page")) return "view";
            if (name.EndsWith("service") || name.EndsWith("manager")) return "service";
            if (name.EndsWith("repository") || name.EndsWith("repo")) return "repository";
            if (name.EndsWith("controller")) return "controller";
            if (name.EndsWith("model") || name.EndsWith("entity") ||
                name.EndsWith("dto")) return "model";
            if (name.EndsWith("command")) return "command";
            if (name.EndsWith("converter")) return "converter";
            if (name.EndsWith("helper") || name.EndsWith("util") ||
                name.EndsWith("utilities") || name.EndsWith("utils")) return "helper";
            if (name.EndsWith("test") || name.EndsWith("tests") ||
                name.EndsWith("spec") || name.EndsWith("specs")) return "test";
            if (name.EndsWith("interface") || name.StartsWith("i") &&
                char.IsUpper(filePath[Math.Max(0,
                    filePath.LastIndexOfAny(new[] { '/', '\\' }) + 1) + 1])) return "interface";

            if (path.Contains("/viewmodel") || path.Contains("/viewmodels")) return "viewmodel";
            if (path.Contains("/view/") || path.Contains("/views/")) return "view";
            if (path.Contains("/service") || path.Contains("/services")) return "service";
            if (path.Contains("/model") || path.Contains("/models")) return "model";
            if (path.Contains("/command") || path.Contains("/commands")) return "command";
            if (path.Contains("/converter") || path.Contains("/converters")) return "converter";
            if (path.Contains("/helper") || path.Contains("/helpers")) return "helper";
            if (path.Contains("/test") || path.Contains("/spec")) return "test";

            
            foreach (var (suffix, role) in _packFileRoles)
                if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ||
                    path.Contains(suffix, StringComparison.OrdinalIgnoreCase))
                    return role;

            return "source";
        }

        private static bool IsTestFilePath(string path)
        {
            var p = path.Replace("\\", "/").ToLowerInvariant();
            return p.Contains("/test") || p.Contains("test/") || p.Contains("spec/")
                || p.EndsWith("test.cs") || p.EndsWith("tests.cs") || p.Contains(".tests/");
        }

        private static double ComputeStructuralWeight(
            string kind, string? visibility, string name, bool isTest)
        {
            double w = kind switch
            {
                "class" => 1.00,
                "interface" => 0.95,
                "struct" => 0.85,
                "function" => 0.80,
                "method" => 0.75,
                "property" => 0.60,
                _ => 0.50,
            };

            if (visibility == "public") w += 0.10;
            else if (visibility is "private" or "protected") w -= 0.10;

            if (name.StartsWith("_")) w -= 0.10;
            if (isTest) w -= 0.25;

            return Math.Max(0.0, Math.Min(1.0, w));
        }
    }
}