# build-golang-pack.ps1
# Cria o golang-pro-pack e empacota como golang-pro.atspack

$PackName    = "golang-pro"
$PackFolder  = Join-Path $PSScriptRoot $PackName
$OutputFile  = Join-Path $PSScriptRoot "golang-pro.atspack"

# ── Cria estrutura de pastas ──────────────────────────────────────────────────
Write-Host "Creating pack folder structure..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $PackFolder                    | Out-Null
New-Item -ItemType Directory -Force -Path "$PackFolder\extractors"       | Out-Null
New-Item -ItemType Directory -Force -Path "$PackFolder\scoring"          | Out-Null
New-Item -ItemType Directory -Force -Path "$PackFolder\intent-rules"     | Out-Null

# ── manifest.json ─────────────────────────────────────────────────────────────
Write-Host "Writing manifest.json..." -ForegroundColor Cyan
@'
{
  "name": "Golang Pro Pack",
  "id": "golang-pro",
  "version": "1.0.0",
  "author": "AITokenSaver Community",
  "description": "Enhanced symbol extraction for Go projects: receivers, init functions, anonymous funcs, goroutines. Adds intent rules for concurrency issues and HTTP frameworks.",
  "min_app_version": "1.0.0",
  "languages": ["Go"],
  "provides": {
    "extractors": true,
    "intent_rules": true,
    "scoring": true
  }
}
'@ | Set-Content -Encoding UTF8 "$PackFolder\manifest.json"

# ── extractors/golang.json ────────────────────────────────────────────────────
Write-Host "Writing extractors/golang.json..." -ForegroundColor Cyan
@'
{
  "language": "Go",
  "extensions": [".go"],
  "patterns": [
    {
      "pattern": "^func\\s+\\((\\w+)\\s+\\*?(\\w+)\\)\\s+(\\w+)\\s*\\(([^)]*)\\)(?:\\s*\\(?([^)]*)\\)?)?",
      "kind": "method",
      "captures": {
        "2": "receiver_type",
        "3": "name",
        "4": "params",
        "5": "return_type"
      },
      "description": "Go method with receiver — func (r *ReceiverType) MethodName(params) returnType"
    },
    {
      "pattern": "^func\\s+(\\w+)\\s*\\(([^)]*)\\)(?:\\s*\\(?([^)]*)\\)?)?",
      "kind": "function",
      "captures": {
        "1": "name",
        "2": "params",
        "3": "return_type"
      },
      "description": "Go top-level function — func FunctionName(params) returnType"
    },
    {
      "pattern": "^type\\s+(\\w+)\\s+struct\\s*\\{",
      "kind": "struct",
      "captures": { "1": "name" },
      "description": "Go struct definition"
    },
    {
      "pattern": "^type\\s+(\\w+)\\s+interface\\s*\\{",
      "kind": "interface",
      "captures": { "1": "name" },
      "description": "Go interface definition"
    },
    {
      "pattern": "^func\\s+init\\s*\\(\\s*\\)",
      "kind": "function",
      "name_override": "init",
      "description": "Go init function — runs automatically before main"
    },
    {
      "pattern": "^func\\s+main\\s*\\(\\s*\\)",
      "kind": "function",
      "name_override": "main",
      "description": "Go main entry point"
    },
    {
      "pattern": "^var\\s+(\\w+)\\s*=\\s*func\\s*\\(",
      "kind": "function",
      "captures": { "1": "name" },
      "description": "Go anonymous function assigned to variable"
    },
    {
      "pattern": "^type\\s+(\\w+)\\s+(?:int|int8|int16|int32|int64|uint|float32|float64|string)$",
      "kind": "enum",
      "captures": { "1": "name" },
      "description": "Go type alias for primitive — often used as enum base"
    },
    {
      "pattern": "^\\s*const\\s+(\\w+)(?:\\s+\\w+)?\\s*=",
      "kind": "constant",
      "captures": { "1": "name" },
      "description": "Go constant declaration"
    }
  ],
  "test_markers": ["_test.go", "Test", "Benchmark", "Example"],
  "ignore_patterns": ["vendor/", "testdata/"],
  "file_roles": {
    "handler":    ["_handler.go", "_handlers.go", "_controller.go"],
    "middleware": ["middleware.go", "_middleware.go"],
    "model":      ["_model.go", "_models.go", "_entity.go"],
    "repository": ["_repo.go", "_repository.go", "_store.go"],
    "service":    ["_service.go", "_svc.go"],
    "router":     ["router.go", "routes.go", "_router.go"]
  }
}
'@ | Set-Content -Encoding UTF8 "$PackFolder\extractors\golang.json"

# ── scoring/golang-scoring.json ───────────────────────────────────────────────
Write-Host "Writing scoring/golang-scoring.json..." -ForegroundColor Cyan
@'
{
  "language": "Go",
  "kind_weights": {
    "struct":    1.00,
    "interface": 0.95,
    "method":    0.85,
    "function":  0.85,
    "enum":      0.75,
    "constant":  0.55
  },
  "visibility_rules": {
    "starts_uppercase": {
      "boost":  0.12,
      "reason": "exported symbol in Go — uppercase = public"
    },
    "starts_lowercase": {
      "penalty": 0.05,
      "reason":  "unexported symbol in Go — lowercase = package-private"
    }
  },
  "path_penalties": {
    "vendor/":   0.90,
    "testdata/": 0.80,
    "_test.go":  0.60
  },
  "test_path_markers": ["_test.go", "/testdata/"],
  "vendor_path_markers": ["vendor/", "/vendor/"]
}
'@ | Set-Content -Encoding UTF8 "$PackFolder\scoring\golang-scoring.json"

# ── intent-rules/golang-intents.json ─────────────────────────────────────────
Write-Host "Writing intent-rules/golang-intents.json..." -ForegroundColor Cyan
@'
{
  "language": "Go",
  "additional_rules": [
    {
      "pattern": "\\b(goroutine|channel|select\\s+case|sync\\.Mutex|sync\\.WaitGroup|deadlock|race\\s+condition|data\\s+race|go\\s+func)\\b",
      "mode": "troubleshoot",
      "weight": 0.80,
      "reason": "Go concurrency issue detected (goroutine/channel/mutex)"
    },
    {
      "pattern": "\\b(panic|recover|runtime\\.Error|index\\s+out\\s+of\\s+range|nil\\s+pointer\\s+dereference)\\b",
      "mode": "troubleshoot",
      "weight": 0.80,
      "reason": "Go runtime error detected (panic/nil/bounds)"
    },
    {
      "pattern": "\\b(http\\.Handler|http\\.HandlerFunc|gin\\.|echo\\.|fiber\\.|mux\\.|chi\\.|router|middleware|ServeHTTP)\\b",
      "mode": "understand",
      "weight": 0.70,
      "reason": "Go HTTP/web framework pattern detected"
    },
    {
      "pattern": "\\b(context\\.Context|context\\.WithCancel|context\\.WithTimeout|ctx\\.)\\b",
      "mode": "understand",
      "weight": 0.65,
      "reason": "Go context pattern — often relates to request lifecycle or cancellation"
    },
    {
      "pattern": "\\b(go test|testing\\.T|testing\\.B|t\\.Run|t\\.Fatal|t\\.Error|assert\\.|require\\.)\\b",
      "mode": "verify",
      "weight": 0.80,
      "reason": "Go test pattern detected"
    },
    {
      "pattern": "\\b(interface\\{\\}|any|type\\s+assertion|\\.(\\w+)\\s*=|embed\\s+struct)\\b",
      "mode": "understand",
      "weight": 0.60,
      "reason": "Go type system pattern detected"
    }
  ]
}
'@ | Set-Content -Encoding UTF8 "$PackFolder\intent-rules\golang-intents.json"

# ── README.md ─────────────────────────────────────────────────────────────────
Write-Host "Writing README.md..." -ForegroundColor Cyan
@'
# Golang Pro Pack for AITokenSaver

Enhanced intelligence for Go projects.

## What this pack adds

### Symbol extraction
- Methods with receivers: `func (r *Receiver) MethodName()`
- Init and main functions
- Anonymous functions assigned to variables
- Type aliases and constants

### Intent detection
- Goroutine/channel/mutex issues → troubleshoot mode
- Panic/nil pointer/bounds errors → troubleshoot mode  
- HTTP handlers and middleware → understand mode
- Context patterns → understand mode
- Test patterns → verify mode

### Scoring adjustments
- Exported symbols (uppercase) → +0.12 boost
- Unexported symbols (lowercase) → -0.05 penalty
- Vendor paths → -0.90 penalty
- Test files → -0.60 penalty

## Installation

1. Download `golang-pro.atspack`
2. Open AITokenSaver Settings
3. Go to Language Packs section
4. Click "Import Pack"
5. Select the `.atspack` file
6. Re-index your Go project

## Version history

- **1.0.0** — initial release
'@ | Set-Content -Encoding UTF8 "$PackFolder\README.md"

# ── Empacota como .atspack (ZIP renomeado) ───────────────────────────────────
Write-Host "Packaging as $OutputFile..." -ForegroundColor Cyan

if (Test-Path $OutputFile) { Remove-Item $OutputFile -Force }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($PackFolder, $OutputFile)

Write-Host ""
Write-Host "Done!" -ForegroundColor Green
Write-Host "Pack folder : $PackFolder"
Write-Host "Pack file   : $OutputFile"
Write-Host ""
Write-Host "Structure created:" -ForegroundColor Yellow
Get-ChildItem $PackFolder -Recurse | ForEach-Object {
    $indent = "  " * ($_.FullName.Split("\").Count - $PackFolder.Split("\").Count)
    Write-Host "$indent$($_.Name)"
}