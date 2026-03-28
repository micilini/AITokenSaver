<div align="center">

<img src="AITokenSaver.App/Assets/Images/logo-ats.png" alt="AITokenSaver Logo" width="120"/>

# AITokenSaver

**A Windows-native desktop assistant that builds precise AI context from your codebase — so you stop pasting entire files and start sending exactly what the AI needs.**

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/platform-Windows-0078D4?style=flat-square&logo=windows)](https://www.microsoft.com/windows)
[![WPF](https://img.shields.io/badge/UI-WPF-68217A?style=flat-square)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![License](https://img.shields.io/badge/license-MIT-green?style=flat-square)](LICENSE)
[![Version](https://img.shields.io/badge/version-1.0.0-blue?style=flat-square)](https://github.com/micilini/AITokenSaver/releases)

</div>

---

## What is AITokenSaver?

When you ask an AI assistant to help with your code, you typically paste a bunch of files and hope for the best. This wastes tokens, confuses the model with irrelevant content, and caps how much actual code you can include.

**AITokenSaver solves this.** It indexes your project locally, understands the intent behind your query, and builds a focused context block with only the files, symbols and structures that matter — ready to paste directly into ChatGPT, Claude, Copilot, or any other AI tool.

No cloud. No subscriptions. No data leaving your machine.

Windows 10/11 64 Bits? Download it here: https://github.com/micilini/AITokenSaver/releases/download/1.0.0/AITokenSaver-1.0.0-Installer-x64.zip

---

<p align="center">
  <img src="images/home.png" alt="Home Screen" width="620" />
  <br/><em>Home — Blocks and Cards from AITokenSaver</em>
</p>

<p align="center">
  <img src="images/project.png" alt="Arcade Game Day" width="620" />
  <br/><em>Project Generation — Project Example From AITokenSaver</em>
</p>

<p align="center">
  <img src="images/project-symbols.png" alt="Arcade Game Day" width="620" />
  <br/><em>Project Symbols — Symbols Extracted with AITokenSaver</em>
</p>

<p align="center">
  <img src="images/project-stats.png" alt="Arcade Game Day" width="620" />
  <br/><em>Project Stats — Stats from generations wuth AITokenSaver</em>
</p>


---

## How it works

```
Your project folder
        │
        ▼
  [File Watcher]  ──── detects changes automatically
        │
        ▼
  [Indexer + TreeSitter]  ──── extracts symbols, functions, classes
        │
        ▼
  [Query Understanding]  ──── detects intent, confidence, subtypes
        │
        ▼
  [Candidate Ranking]  ──── scores files and symbols by relevance
        │
        ▼
  [Evidence Graph]  ──── expands to related files via imports/inheritance
        │
        ▼
  [Context Builder]  ──── assembles the final block within your token budget
        │
        ▼
     Clipboard  ──── paste directly into your AI tool
```

The pipeline runs entirely on your machine. Your source code never leaves.

---

## Key features

**Pre-query intelligence** — before you click Generate, a live preview shows which files and symbols will be included, the detected intent, confidence score, estimated token count and smart recommendations. No surprises.

**File watcher** — the index stays current automatically. Save a file, and AITokenSaver re-indexes it in the background without you doing anything.

**Token budget control** — set a hard limit (default 8,000 tokens). The engine fits the most relevant content within that budget, prioritizing full source for critical files and skeleton views for supporting ones.

**Project memory** — AITokenSaver learns from your query history per project. It tracks which files you access most, what mode you use most often, and uses that to improve ranking over time.

**Language Packs** — extend support for any language or framework by importing a `.atspack` file. Packs add custom symbol patterns, intent rules and scoring weights without requiring an app update. See [Language Packs](#language-packs).

**System tray integration** — the app lives in your tray, not your taskbar. Pause watchers, trigger re-index, or open the dashboard from the tray menu without interrupting your workflow.

**Export to AI** — export your generated context as a ZIP package containing the context markdown, relevant source files (with original structure preserved), and a manifest — ready to upload to any AI that supports file attachments.

**Query modes** — six modes guide the context strategy:
| Mode | Use when |
|------|----------|
| `auto-detect` | Let the engine decide (recommended) |
| `understand` | Exploring how something works |
| `troubleshoot` | Debugging errors or unexpected behavior |
| `modify` | Changing or refactoring existing code |
| `verify` | Writing tests or checking correctness |
| `locate` | Finding where something is defined |

---

## Requirements

- Windows 10 or later (x64)
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)

---

## First run — Windows SmartScreen warning

Since AITokenSaver is not yet published on the Microsoft Store and does not have an EV code signing certificate, Windows SmartScreen will show a blue warning screen the first time you run it. **This happens with any independently distributed application** — it does not mean the software is unsafe.

You need to do this **twice**: once for the main application (`AITokenSaver.exe`) and once for the system tray process (`AITokenSaverTray.exe`). If you skip the tray, background features like file watching and tray notifications will not work.

**To allow both executables:**

1. When the blue SmartScreen screen appears, click **"More info"** (the link below the warning text)
2. Click **"Run anyway"**
3. Repeat the same process when the Tray executable is launched for the first time

> **Note:** This is a one-time step per executable. After you allow it once, Windows will not ask again. When AITokenSaver is published on the Microsoft Store in the future, this step will no longer be necessary.

> **TreeSitter and Windows Smart App Control**
>
> AITokenSaver uses [TreeSitter.DotNet](https://github.com/tree-sitter/tree-sitter) for high-accuracy symbol extraction on Python, JavaScript, TypeScript and TSX files. This native library may also be flagged by **Windows Smart App Control** on first run.
>
> **To allow it:**
>
> 1. When the SmartScreen warning appears, click **"More info"**
> 2. Click **"Run anyway"**
>
> If you are running the app from Visual Studio and TreeSitter throws on startup:
>
> 1. Right-click the `TreeSitter.DotNet` native DLL in your output folder
> 2. Select **Properties**
> 3. At the bottom of the General tab, check **"Unblock"** and click OK
>
> The app degrades gracefully: if TreeSitter cannot load for a language, it falls back to the built-in regex extractor automatically.

---

## Installation

### Option 1 — Download the release

1. Go to [Releases](https://github.com/micilini/AITokenSaver/releases)
2. Download `AITokenSaver-1.0.0.zip`
3. Extract to a folder of your choice
4. Run `AITokenSaver.exe`
5. Follow the [SmartScreen instructions](#first-run--windows-smartscreen-warning) on first launch

### Option 2 — Build from source

```bash
git clone https://github.com/micilini/AITokenSaver.git
cd AITokenSaver
dotnet build -c Release
```

Then run `AITokenSaver.App` from Visual Studio or directly from `bin/Release/net8.0-windows/`.

---

## Getting started

**1. Add a project**

Click **Add Project** on the dashboard and select your project root folder. AITokenSaver will index it immediately — this takes a few seconds for most projects.

**2. Type your query**

Open the project and type what you are trying to do. The preview panel updates as you type, showing which files and symbols will be included.

**3. Generate context**

Click **Generate**. The engine builds the context block and displays it. Click **Copy to Clipboard** and paste directly into your AI tool.

**4. That's it.** The file watcher keeps the index fresh automatically.

---

## Language support

**Built-in (TreeSitter — high accuracy)**

| Language | Extensions |
|----------|-----------|
| Python | `.py` |
| JavaScript | `.js`, `.jsx` |
| TypeScript | `.ts`, `.tsx` |

**Built-in (Regex extractor)**

| Language | Extensions |
|----------|-----------|
| C# | `.cs`, `.xaml` |
| Go | `.go` |
| Rust | `.rs` |
| Java | `.java` |
| Kotlin | `.kt` |
| Swift | `.swift` |
| C / C++ | `.c`, `.cpp`, `.h` |
| Ruby | `.rb` |
| PHP | `.php` |

**Extensible via Language Packs** — add any other language or improve the defaults for the ones above. See [Language Packs](#language-packs).

---

## Language Packs

Language Packs let you extend AITokenSaver's intelligence for any language or framework — without updating the app. A pack is a `.atspack` file (a renamed ZIP) containing JSON definitions for symbol extraction patterns, intent rules and scoring weights.

### Installing a pack

1. Download a `.atspack` file (community packs are listed in [awesome-atspacks](https://github.com/micilini/awesome-atspacks))
2. In AITokenSaver, open **Settings → Language Packs**
3. Click **Import Pack** and select the file
4. Re-index your project

### Creating a pack

See the full guide: **[How to create packs.md](How%20to%20create%20packs.md)**

The repository also includes a ready-to-use PowerShell script that creates and packages a complete Golang pack as a working reference: [`build-golang-pack.ps1`](build-golang-pack.ps1).

---

## Configuration

Open **Settings** from the main window to configure:

| Setting | Default | Description |
|---------|---------|-------------|
| Default Token Budget | 8,000 | Maximum tokens per context block |
| Max File Size | 512 KB | Files larger than this are skipped |
| Index Extensions | `.cs,.py,.js,...` | File types to index |
| Ignore Directories | `node_modules,bin,...` | Folders to skip during indexing |
| Watcher Debounce | 2,000 ms | Delay before re-indexing after a file change |
| Start with Windows | Off | Launch AITokenSaver at Windows startup |
| Show Reindex Notifications | On | Tray notifications when watcher re-indexes |

---

## Project structure

```
AITokenSaver/
├── AITokenSaver.App/          # WPF desktop application
│   ├── Models/                # App-layer data models
│   ├── Services/              # Database, pipe server, watcher notification
│   ├── View/                  # XAML views (Dashboard, ProjectPanel, Settings)
│   └── ViewModel/             # MVVM view models and commands
│
├── AITokenSaver.Core/         # Engine — no UI dependencies
│   ├── Constants/             # App-wide constants and defaults
│   ├── Context/               # Context assembly and rendering
│   ├── Database/              # SQLite index database and FTS
│   ├── Diagnostics/           # Debug logging
│   ├── Indexer/               # File walker, language map, symbol extractors
│   ├── Packs/                 # Language pack loading and validation
│   ├── Retrieval/             # Query analysis, ranking, evidence graph
│   ├── Services/              # Indexing orchestrator and pipeline services
│   └── Watcher/               # FileSystemWatcher wrapper
│
└── AITokenSaver.Tray/         # System tray companion process
    ├── Services/              # Named pipe client
    └── View/                  # Tray icon and context menu
```

For a deeper technical breakdown, see **[ARCHITECTURE.md](architecture.md)**.

---

## Data and privacy

Everything runs locally.

- The project index is stored in `%LocalAppData%\AITokenSaver\Indexes\`
- App settings and project metadata are stored in `%LocalAppData%\AITokenSaver\ats-data.db` (SQLite, encrypted with DPAPI)
- Context backups are saved to `%UserProfile%\Documents\AITokenSaver\Backups\`
- Debug logs (disabled by default) go to `%LocalAppData%\AITokenSaver\Logs\`

No telemetry. No analytics. No network requests. Your source code never leaves your machine.

---

## Roadmap

Features planned for upcoming releases:

**v1.1 — Navigation & Visibility**
- Pagination on the Symbols and Stats tabs for projects with large indexes
- New **Files** tab inside each project showing a tree view of all indexed files with language, symbol count, and last-indexed timestamp
- Log viewer with per-project query history, token savings breakdown, and export to CSV

**v1.2 — AI Integration & Automation**
- Local MCP (Model Context Protocol) server so AI coding assistants like Claude Code, Cursor, and Continue.dev can query the index automatically — no manual copy-paste
- Configurable project memory with explicit rules and notes (convention tracking, key-file annotations)
- `watch`-style background mode that auto-re-indexes silently when files change, even when the main window is closed

**v1.3 — Intelligence & Polish**
- Cross-file relationship viewer showing import/inheritance graphs between indexed files
- Per-query token economy dashboard with cumulative savings over time
- Multi-project search — query across all indexed projects at once
- Workspace Map export as Markdown for quick project overviews

---

## Contributing

Pull requests are welcome. For major changes, please open an issue first to discuss what you would like to change.

If you want to contribute a Language Pack, see [How to create packs.md](How%20to%20create%20packs.md) and open a PR to the [awesome-atspacks](https://github.com/micilini/awesome-atspacks) repository.

---

## License

[MIT](LICENSE)

---

<div align="center">
Made for developers who want their AI tools to actually understand their project.
</div>
