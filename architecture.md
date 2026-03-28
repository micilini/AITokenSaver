# AITokenSaver — Architecture

> A technical reference for contributors and curious developers. Describes the three-project structure, the core engine pipeline, the data layer, and the inter-process communication model.

---

## Overview

AITokenSaver is split into three .NET projects with strict dependency rules:

```
AITokenSaver.App  ──────────────────────────────────────────┐
(WPF, net8.0-windows)                                        │
   │ depends on                                              │
   └──▶  AITokenSaver.Core  ◀──────────────────────────────┘
         (class library, net8.0)                             │
            │ no UI dependency                               │
                                                             │
AITokenSaver.Tray  ──────────────────────────────────────────┘
(WPF tray process, net8.0-windows)
   │ depends on
   └──▶  AITokenSaver.Core
```

**`AITokenSaver.Core`** contains zero UI dependencies. All intelligence — indexing, query analysis, ranking, context assembly — lives here and can be tested independently.

**`AITokenSaver.App`** is the WPF desktop application. It hosts the MVVM layer, the named pipe server, the FileSystemWatcher integration, and the user-facing views.

**`AITokenSaver.Tray`** is a separate process that runs as a system tray icon. It communicates with the App process exclusively through a named pipe, with ACL restricted to the current Windows user.

---

## The indexing pipeline

When a project is indexed (on add, on re-index, or triggered by the file watcher), the following sequence runs inside `IndexingOrchestrator`:

```
FileWalker.Walk()
    │  discovers relevant files based on extensions + ignore dirs
    ▼
FileHasher.HashFile()  (SHA-256)
    │  compares with stored hash — skips unchanged files
    ▼
LanguageMap.ParseFile()
    │  calls TreeSitter for Python/JS/TS/TSX
    │  falls back to RegexExtractor for all other languages
    ▼
IndexDatabase.UpsertFile() + InsertSymbolsBatch()
    │  stores file metadata and extracted symbols in SQLite (FTS5)
    ▼
IndexDatabase.DeleteFile() for removed files
```

The index lives in `%LocalAppData%\AITokenSaver\Indexes\{projectId}\index.db` — one SQLite database per project. The main app database (`ats-data.db`) contains only project metadata and settings; it never stores source code.

### Symbol extraction

Two extraction strategies are used in order:

1. **TreeSitter** (`TreeSitterExtractor.cs`) — grammar-based, accurate, handles nesting. Active for Python, JavaScript, TypeScript and TSX. Requires the `TreeSitter.DotNet` native library.
2. **Regex extractor** (`RegexExtractor.cs`) — pattern-based fallback for all other languages and for when TreeSitter fails. Patterns are built-in for C#, Go, Rust, Java, Kotlin, Swift, C/C++, Ruby and PHP. Language Packs can add or override patterns here.

If TreeSitter cannot load its native grammar (e.g. blocked by Smart App Control), the engine silently falls back to the regex extractor. No error is shown to the user.

### File watcher

`ProjectWatcher` wraps `FileSystemWatcher` with:
- An internal buffer of 64 KB (default is 8 KB — too small for `git checkout` or `npm install`)
- A debounce timer (configurable, default 2,000 ms) that batches rapid changes into a single re-index trigger
- An `Error` event handler that triggers a full project re-scan when the buffer overflows

---

## The context generation pipeline

Context generation is split into four independent services, coordinated by `IndexingOrchestrator.GenerateContext()`:

### 1. Query analysis (`QueryAnalysisService`)

Calls `QueryIntentAnalyzer` → `QuerySignalExtractor` → `IntentDecisionEngine`.

Produces an `IntentResult` containing:
- **Primary mode** — one of: `understand`, `troubleshoot`, `modify`, `verify`, `locate`
- **Subtype** — e.g. `StacktraceIssue`, `MissingSymbol`, `ArchitectureRefactor`, `TestGap`
- **Signals** — boolean flags: `MentionsFile`, `MentionsSymbol`, `MentionsError`, `IsShortQuery`, `IsAmbiguous`
- **Confidence** — 0.0–1.0 float
- **Reason label** — human-readable explanation of why this mode was chosen

Language Packs can contribute additional intent rules that are merged into the decision engine at indexing time via `IntentDecisionEngine.MergePackRules()`.

### 2. Candidate retrieval (`CandidateRetrievalService`)

Resolves a `RetrievalStrategy` from the intent result via `StrategyResolver`. The strategy carries parameters like `FullSourceMaxFiles`, `SkeletonMaxFiles`, `SymbolIndexLimit`, `UseWorkspaceMap`, and `ExpandCrossFile`.

Then runs the retrieval in three layers:
1. **FTS search** (`FtsSearchEngine`) — full-text search across the symbol index
2. **Semantic scoring** (`SymbolScorer`) — scores each candidate symbol with a weighted formula combining kind weight, visibility, structural weight, test/vendor penalties, and path-based adjustments
3. **File-level ranking** — aggregates symbol scores to file scores, applies recency and path signals

### 3. Relationship expansion (`RelationshipExpansionService`)

Builds an `EvidenceGraph` from the candidate set and expands it by detecting:
- **DirectImport** — `using` / `import` / `require` edges between files
- **InheritanceOrImplementation** — `: BaseClass` / `extends` / `implements` edges
- **NominalReference** — a symbol from file A appears in the body of file B (uses `Contains` pre-filter + compiled regex per symbol)
- **SemanticCooccurrence** — two files share 2+ tokenized identifier fragments
- **ModuleProximity** — files in the same directory

The graph's `GetExpansionCandidates()` returns the highest-weight files to add to the context beyond the initial retrieval set.

### 4. Context composition (`ContextCompositionService`)

Assembles the final context string from three rendering layers via `ContentLayerRenderer`:
- **Workspace map** — project root structure, project file, README summary
- **Symbol index** — the ranked symbol list with kind, name, params, return type, docstring and location
- **File blocks** — either full source (for the top N files) or skeleton view (truncated body per symbol) depending on the strategy and remaining token budget

All of this respects the `TokenBudget`, which uses a conservative buffer ratio (default 12%) to avoid hitting the model's hard limit.

`ProjectMemory` is read at the start of each generation and written at the end, accumulating query mode frequencies, top files, and total query count per project.

---

## The pre-query preview

`IndexingOrchestrator.PreviewQuery()` runs steps 1–3 of the pipeline (query analysis, retrieval, expansion) without executing step 4 (composition). It returns a `QueryPreviewResult` with enough information for the UI to show:

- Detected mode and subtype
- Confidence percentage and reason label
- Candidate and expanded file lists
- Top symbols
- Estimated token count
- Smart recommendations

The preview is triggered with a 600 ms debounce as the user types in the query field. It is intentionally cheap — it never reads file contents (except for rough token estimation).

---

## The data layer

### App database (`ats-data.db`)

A SQLite database encrypted with SQLCipher. The encryption key is a 32-byte random secret protected by Windows DPAPI (`ProtectedData.Protect / Unprotect`) and stored in `%LocalAppData%\AITokenSaver\dt-app.ats`. Only the same Windows user account can decrypt it.

Managed by `DatabaseHelper` (via `sqlite-net-pcl`) and `DatabaseConnectionManager`. Contains:

| Table | Contents |
|-------|----------|
| `Projects` | Name, folder path, stats, status, watcher state |
| `Settings` | User preferences (token budget, extensions, debounce, etc.) |
| `QueryHistory` | Per-project query log with token savings |
| `AppVersion` | Schema version tracking |

### Index databases (`Indexes/{projectId}/index.db`)

One per project. Plain SQLite (no encryption — these contain only symbol metadata, not source code). Managed by `IndexDatabase` (via `Microsoft.Data.Sqlite`). Contains:

| Table | Contents |
|-------|----------|
| `files` | Path, SHA-256 hash, language, size, indexed_at |
| `symbols` | Name, kind, params, return_type, docstring, start/end line, path, visibility, container, namespace, is_test, structural_weight |
| `symbols_fts` | FTS5 virtual table over symbols (content-rowid) |
| `project_memory` | JSON blob with accumulated query memory |
| `project_map` | Key-value store for workspace metadata |

---

## Inter-process communication

The App and Tray processes communicate through a Windows named pipe (`AITokenSaver.TrayPipe`). The pipe is created with a `PipeSecurity` ACL that restricts access to the SID of the current Windows user — no other process on the machine can connect.

The protocol uses a simple 4-byte length-prefixed framing:
```
[4 bytes: payload length (int32, little-endian)] [N bytes: UTF-8 JSON payload]
```

Maximum payload size is 64 KB. Larger frames are rejected with an `InvalidDataException`.

Commands the Tray can send to the App:

| Command | Effect |
|---------|--------|
| `get-dashboard-summary` | Returns project count, total tokens saved, watcher pause state |
| `get-pending-notification` | Dequeues one pending watcher notification |
| `open-dashboard` | Brings the main window to foreground |
| `pause-all-watchers` | Pauses all active file watchers |
| `resume-all-watchers` | Resumes all paused watchers |
| `reindex-all` | Triggers re-indexation of all indexed projects |
| `quit-app` | Initiates graceful app shutdown |

---

## Security model

| Concern | Mitigation |
|---------|-----------|
| Database encryption key exposure | Key is generated with `RandomNumberGenerator`, protected with DPAPI — only readable by the same Windows user |
| Pipe hijacking | `PipeSecurity` ACL limits connections to current user's SID |
| DoS via oversized pipe frames | 64 KB payload limit enforced before allocation |
| Malicious Language Packs | Packs may only contain `.json` and `.md` files — `.exe`, `.dll`, `.ps1` and other executables are rejected by `PackValidator` |
| Pack regex ReDoS | All pack regexes are compiled with a 2,000 ms timeout |
| Pack size | Maximum 5 MB per `.atspack` file |

---

## Language Pack system

Language Packs are loaded by `PackLoader` and managed by `PackManager`. On startup (and after any pack change), the active packs are merged into four extension points:

```
PackManager.LoadActivePacks()
    │
    ├── RegexExtractor.MergePackPatterns()     ← adds extraction patterns
    ├── LanguageMap.MergePackExtensions()      ← adds file extension mappings
    ├── IntentDecisionEngine.MergePackRules()  ← adds intent classification rules
    └── SymbolScorer.MergePackScoring()        ← overrides kind weights and penalties
```

Built-in definitions always take priority. Packs only add on top — they cannot override the built-in extension-to-language mappings or remove built-in patterns.

When a pack is installed or removed, `IndexDatabase.InvalidateHashesForLanguages()` clears the hashes for all affected languages, forcing a full re-extraction on the next index run.

---

## Threading model

| Component | Thread |
|-----------|--------|
| WPF UI | UI thread (STA) |
| Indexing (`IndexProjectAsync`) | `Task.Run` (thread pool) |
| Context generation (`GenerateContext`) | `Task.Run` (thread pool) |
| File watcher callbacks | Thread pool (marshalled to UI via `Dispatcher.Invoke`) |
| Named pipe server loop | `Task.Run` (thread pool) |
| Dashboard refresh timer | `DispatcherTimer` (UI thread, 30 s interval) |

All long-running operations are off the UI thread. State changes to `ObservableCollection<ProjectModel>` are always dispatched back to the UI thread via `Dispatcher.Invoke`.

---

## Key design decisions

**Why two databases?** The app database uses SQLCipher for user data privacy. The index databases use plain SQLite because they contain only symbol metadata (names, paths, line numbers) — not source code. Plain SQLite is faster and simpler, and there is no meaningful privacy concern with symbol names.

**Why a separate tray process?** The tray must remain alive when the main window is minimized or closed to tray. A separate process is more reliable than managing a hidden WPF window and ensures the tray responds even if the main app is busy indexing.

**Why not use INPC on all properties originally?** The `ProjectModel` started as a simple SQLite-mapped POCO. `INotifyPropertyChanged` was added during the pre-release audit to enable live dashboard updates without the flickering Remove+Insert pattern that was causing visual artifacts on a 30-second timer.

**Why TreeSitter as a fallback strategy?** TreeSitter provides grammar-level accuracy but requires a native library that may be blocked by Windows Smart App Control on first run. The regex extractor covers all languages adequately — TreeSitter is an enhancement, not a hard dependency.