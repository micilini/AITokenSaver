# Creating Language Packs for AITokenSaver

Language Packs (`.atspack` files) let you extend AITokenSaver's intelligence for any programming language or framework — without modifying the app or waiting for an update.

A pack can contribute three things:
- **Extraction patterns** — teach the indexer to recognize new symbol types
- **Intent rules** — teach the query analyzer to detect language-specific query patterns
- **Scoring weights** — adjust how symbols are ranked for a specific language

---

## What a `.atspack` file is

A `.atspack` is a ZIP file with a different extension. You create a folder with a specific structure, write your JSON files, then compress it and rename the `.zip` to `.atspack`.

---

## Pack structure

```
your-pack-name/
├── manifest.json           ← required — pack metadata and feature declarations
├── extractors/             ← required if provides.extractors is true
│   └── language.json       ← one or more extractor files
├── scoring/                ← required if provides.scoring is true
│   └── language-scoring.json
├── intent-rules/           ← required if provides.intent_rules is true
│   └── language-intents.json
└── README.md               ← optional but recommended
```

---

## `manifest.json`

Every pack must have a `manifest.json` at the root of the archive.

```json
{
  "name": "Golang Pro Pack",
  "id": "golang-pro",
  "version": "1.0.0",
  "author": "Your Name",
  "description": "Enhanced symbol extraction for Go projects.",
  "min_app_version": "1.0.0",
  "languages": ["Go"],
  "provides": {
    "extractors": true,
    "intent_rules": true,
    "scoring": true
  }
}
```

| Field | Required | Description |
|-------|----------|-------------|
| `id` | ✅ | Unique identifier. Use lowercase with hyphens. Must be stable across versions. |
| `name` | ✅ | Human-readable display name |
| `version` | ✅ | Semantic version string (`major.minor.patch`) |
| `author` | — | Your name or GitHub handle |
| `description` | — | Brief description of what the pack adds |
| `min_app_version` | — | Minimum AITokenSaver version required |
| `languages` | — | Array of language names this pack targets |
| `provides.extractors` | ✅* | Set to `true` if the pack includes an `extractors/` folder |
| `provides.intent_rules` | ✅* | Set to `true` if the pack includes an `intent-rules/` folder |
| `provides.scoring` | ✅* | Set to `true` if the pack includes a `scoring/` folder |

\* At least one of the three `provides` fields must be `true`, or the pack will be rejected.

---

## Extractor files (`extractors/`)

Extractor files teach the indexer how to find symbols in source files. Each file in the `extractors/` folder covers one language.

```json
{
  "language": "Go",
  "extensions": [".go"],
  "patterns": [
    {
      "pattern": "^func\\s+(\\w+)\\s*\\(([^)]*)\\)(?:\\s*\\(?([^)]*)\\)?)?",
      "kind": "function",
      "captures": {
        "1": "name",
        "2": "params",
        "3": "return_type"
      },
      "description": "Go top-level function"
    }
  ],
  "test_markers": ["_test.go", "Test", "Benchmark"],
  "ignore_patterns": ["vendor/", "testdata/"],
  "file_roles": {
    "handler": ["_handler.go", "_handlers.go"],
    "service": ["_service.go", "_svc.go"]
  }
}
```

### `language`

The language name string. Must match what AITokenSaver calls this language internally. Built-in language names are: `C_Sharp`, `Python`, `JavaScript`, `TypeScript`, `TSX`, `Go`, `Rust`, `Java`, `Kotlin`, `Swift`, `C`, `Cpp`, `Ruby`, `PHP`, `XAML`.

For new languages not in the built-in list, use any consistent name and pair it with `extensions`.

### `extensions`

Array of file extensions (lowercase, with leading dot) to associate with this language. Only works for extensions not already mapped in the built-in list — built-ins always take priority.

### `patterns`

Array of extraction pattern objects. Each pattern is a regex that runs against each source file line-by-line (multiline mode).

| Field | Required | Description |
|-------|----------|-------------|
| `pattern` | ✅ | A valid .NET regex string. Use `\\` to escape backslashes inside JSON. |
| `kind` | ✅ | Symbol kind string. Common values: `function`, `method`, `class`, `struct`, `interface`, `enum`, `constant`, `property`, `variable` |
| `captures` | — | Maps capture group numbers to semantic roles. The group mapped to `"name"` is used as the symbol name. |
| `name_override` | — | If present, always uses this string as the symbol name (ignores captures). Useful for `init`, `main`, etc. |
| `description` | — | Human-readable explanation. Not used by the engine, but useful for debugging. |

**Capture group numbering starts at 1.** Group 0 is the full match.

#### Limits
- Maximum 200 patterns per extractor file
- Patterns with invalid regex are silently skipped (a warning is shown on import)
- Each regex is compiled with a 2,000 ms timeout to prevent ReDoS

### `test_markers`

Array of strings. If any marker appears as a substring of a file's path, the file is marked as a test file and its symbols receive a scoring penalty. Common values: `_test.go`, `/tests/`, `Test`, `Benchmark`, `spec.`.

### `ignore_patterns`

Array of path substrings. Files whose path contains any of these strings are excluded from indexing entirely. Common values: `vendor/`, `testdata/`, `node_modules/`, `.generated.`.

### `file_roles`

A map from role name to an array of filename suffixes. Used by the evidence graph and ranking to understand the semantic role of a file.

Common roles: `handler`, `middleware`, `model`, `repository`, `service`, `router`, `controller`, `test`, `migration`.

---

## Scoring files (`scoring/`)

Scoring files adjust how the ranking engine weights symbols for a specific language.

```json
{
  "language": "Go",
  "kind_weights": {
    "struct":    1.00,
    "interface": 0.95,
    "method":    0.85,
    "function":  0.85,
    "constant":  0.55
  },
  "visibility_rules": {
    "starts_uppercase": {
      "boost":  0.12,
      "reason": "exported symbol in Go — uppercase = public"
    },
    "starts_lowercase": {
      "penalty": 0.05,
      "reason": "unexported symbol in Go"
    }
  },
  "path_penalties": {
    "vendor/":   0.90,
    "testdata/": 0.80,
    "_test.go":  0.60
  }
}
```

### `kind_weights`

Base score multiplier per symbol kind. Values range from 0.0 to 1.0 (or slightly above for exceptional kinds). The built-in defaults are:

| Kind | Default weight |
|------|---------------|
| `class` | 1.00 |
| `interface` | 0.95 |
| `struct` | 0.90 |
| `method` | 0.80 |
| `function` | 0.80 |
| `property` | 0.65 |
| `enum` | 0.70 |
| `constant` | 0.50 |
| `variable` | 0.40 |

Your pack can override these for its specific language.

### `visibility_rules`

Two optional rules based on the first character of the symbol name:

- `starts_uppercase` — applied when the symbol name starts with an uppercase letter (public in Go, PascalCase in C#)
- `starts_lowercase` — applied when the symbol name starts with a lowercase letter (private/unexported)

Each rule accepts a `boost` (positive delta) or `penalty` (positive value subtracted from score), plus a `reason` string.

### `path_penalties`

Map from path substring to penalty multiplier. If a file's path contains the substring, its score is multiplied by `(1 - penalty)`. A penalty of `0.60` reduces the score by 60%.

---

## Intent rule files (`intent-rules/`)

Intent rules teach the query analyzer to detect language-specific patterns in what the user types and route them to the correct mode.

```json
{
  "language": "Go",
  "additional_rules": [
    {
      "pattern": "\\b(goroutine|channel|deadlock|data\\s+race|sync\\.Mutex)\\b",
      "mode": "troubleshoot",
      "weight": 0.80,
      "reason": "Go concurrency issue detected"
    },
    {
      "pattern": "\\b(http\\.Handler|gin\\.|echo\\.|fiber\\.|ServeHTTP)\\b",
      "mode": "understand",
      "weight": 0.70,
      "reason": "Go HTTP framework pattern"
    }
  ]
}
```

### `additional_rules`

Array of rule objects. Each rule is a regex tested against the full query string (case-insensitive).

| Field | Required | Description |
|-------|----------|-------------|
| `pattern` | ✅ | .NET regex string tested against the query |
| `mode` | ✅ | Target mode: `understand`, `troubleshoot`, `modify`, `verify`, or `locate` |
| `weight` | — | Confidence contribution (0.0–1.0). Pack rules are capped at 0.80 so they cannot override built-in high-confidence rules. Default: 0.60 |
| `reason` | — | Human-readable explanation shown in the query preview panel |

**Tips for writing good intent rules:**
- Use `\\b` word boundaries to avoid false positives on substring matches
- Target specific, unambiguous patterns — avoid generic words that appear in any context
- Keep weights moderate (0.60–0.75) unless the pattern is very specific
- Use `reason` — it shows up in the preview panel and helps users understand why a mode was chosen

---

## Building a pack with PowerShell

The repository includes a ready-to-use build script at the root: [`build-golang-pack.ps1`](build-golang-pack.ps1). It creates a complete Golang pack from scratch and packages it as a `.atspack` file. Use it as a starting point for your own pack.

To run it:

```powershell
# From the repository root (or any folder where you want the pack created)
.\build-golang-pack.ps1
```

The script creates the folder structure, writes all JSON files, and produces `golang-pro.atspack` ready to import.

**To adapt it for your language:**

1. Copy the script and rename it (e.g. `build-rust-pack.ps1`)
2. Change `$PackName` to your pack ID
3. Update `manifest.json` with your language and metadata
4. Replace the JSON in `extractors/`, `scoring/` and `intent-rules/` with your patterns
5. Run the script

---

## Validation rules

When you import a pack, AITokenSaver runs a full validation before accepting it. These are the rules:

**Errors (block import)**
- Pack larger than 5 MB
- File is not a valid ZIP
- Contains `.exe`, `.dll`, `.bat`, `.ps1`, `.sh`, `.cmd`, `.com` or `.msi` files
- `manifest.json` is missing
- `manifest.json` is not valid JSON
- `manifest.json` is missing `id`, `name` or `version`
- All three `provides` fields are `false`
- A declared folder (`extractors/`, `scoring/`, `intent-rules/`) is empty or missing when `provides.*` is `true`
- An extractor file has no valid patterns after validation
- A scoring file is missing the `language` field

**Warnings (shown but do not block import)**
- `manifest.json` has no `description`
- `manifest.json` has no `languages` array
- Pack requires a higher app version than installed
- Some patterns in an extractor file have invalid regex (they are skipped)
- `kind_weights` is present but empty in a scoring file

---

## Testing your pack

Before publishing:

1. Build your pack with the PowerShell script (or manually zip the folder)
2. Import it in AITokenSaver via **Settings → Language Packs → Import Pack**
3. Fix any validation errors or warnings shown in the import dialog
4. Add a project in the language your pack targets
5. Index it and check the symbol list — verify your patterns are matching the right symbols
6. Run a few queries and check the query preview — verify your intent rules are triggering correctly
7. Re-index after disabling the pack and compare results — your pack should improve recall

---

## Publishing your pack

1. Host the `.atspack` file on GitHub (in a release or directly in the repo)
2. Open a PR to [awesome-atspacks](https://github.com/your-username/awesome-atspacks) to list it in the community registry
3. Include a `README.md` inside the pack that describes what it adds and how to use it

---

## Complete example

The Golang pack produced by `build-golang-pack.ps1` is a complete, validated example covering all three pack features. Study it alongside this guide to understand how all the pieces fit together.

For any questions or feedback, open an issue on the main repository.