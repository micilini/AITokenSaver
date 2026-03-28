using AITokenSaver.App.Models;
using AITokenSaver.App.Services;
using AITokenSaver.App.ViewModel.Commands;
using AITokenSaver.Core.Database;
using AITokenSaver.Core.Diagnostics;
using AITokenSaver.Core.Models;
using AITokenSaver.Core.Services;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace AITokenSaver.App.ViewModel
{
    public class ProjectPanelControlVM : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string p) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        private MainWindowVM _mainWindowVM;
        private ProjectModel _project;
        private App CurrentApp => (App)Application.Current;

        public BackToDashboardCommand BackToDashboardCommand { get; set; }
        public GenerateContextCommand GenerateContextCommand { get; set; }
        public CopyToClipboardCommand CopyToClipboardCommand { get; set; }
        public SaveAsMarkdownCommand SaveAsMarkdownCommand { get; set; }
        public ExportToAiCommand ExportToAiCommand { get; set; }
        public ReindexProjectCommand ReindexProjectCommand { get; set; }
        public RemoveProjectCommand RemoveProjectCommand { get; set; }
        public NavigateTabCommand NavigateTabCommand { get; set; }
        public PreviewQueryCommand PreviewQueryCommand { get; set; }

        public string ProjectName => _project.Name;

        private string _queryText = "";
        public string QueryText
        {
            get => _queryText;
            set
            {
                _queryText = value;
                OnPropertyChanged(nameof(QueryText));
                
                TriggerPreviewDebounced();
            }
        }

        public string SelectedMode { get; set; } = "auto-detect";

        public List<string> ModeOptions { get; } = new()
        {
            "auto-detect",
            "understand",
            "troubleshoot",
            "modify",
            "verify",
            "locate",
        };

        public string TokenBudget { get; set; } = "8000";
        public string ForceFilePath { get; set; } = "";

        private string _generatedContext = "(Click 'Generate' to create optimized context for your AI assistant)";
        public string GeneratedContext
        {
            get => _generatedContext;
            set { _generatedContext = value; OnPropertyChanged(nameof(GeneratedContext)); }
        }

        private string _tokensWithout = "—";
        public string TokensWithout
        {
            get => _tokensWithout;
            set { _tokensWithout = value; OnPropertyChanged(nameof(TokensWithout)); }
        }

        private string _tokensWith = "—";
        public string TokensWith
        {
            get => _tokensWith;
            set { _tokensWith = value; OnPropertyChanged(nameof(TokensWith)); }
        }

        private string _savingsPercent = "—";
        public string SavingsPercent
        {
            get => _savingsPercent;
            set { _savingsPercent = value; OnPropertyChanged(nameof(SavingsPercent)); }
        }

        private string _searchTime = "—";
        public string SearchTime
        {
            get => _searchTime;
            set { _searchTime = value; OnPropertyChanged(nameof(SearchTime)); }
        }

        private AITokenSaver.Core.Context.ContextResult? _lastContextResult;

        private bool _isGenerating = false;
        public bool IsGenerating
        {
            get => _isGenerating;
            set { _isGenerating = value; OnPropertyChanged(nameof(IsGenerating)); }
        }

        private bool _isExporting = false;
        public bool IsExporting
        {
            get => _isExporting;
            set { _isExporting = value; OnPropertyChanged(nameof(IsExporting)); }
        }

        private bool _isReindexing = false;
        public bool IsReindexing
        {
            get => _isReindexing;
            set { _isReindexing = value; OnPropertyChanged(nameof(IsReindexing)); }
        }

        private bool _isPreviewVisible = false;
        public bool IsPreviewVisible
        {
            get => _isPreviewVisible;
            set { _isPreviewVisible = value; OnPropertyChanged(nameof(IsPreviewVisible)); }
        }

        private string _previewMode = "";
        public string PreviewMode
        {
            get => _previewMode;
            set { _previewMode = value; OnPropertyChanged(nameof(PreviewMode)); }
        }

        private string _previewProfile = "";
        public string PreviewProfile
        {
            get => _previewProfile;
            set { _previewProfile = value; OnPropertyChanged(nameof(PreviewProfile)); }
        }

        private string _previewConfidence = "";
        public string PreviewConfidence
        {
            get => _previewConfidence;
            set { _previewConfidence = value; OnPropertyChanged(nameof(PreviewConfidence)); }
        }

        private string _previewSubtype = "";
        public string PreviewSubtype
        {
            get => _previewSubtype;
            set
            {
                _previewSubtype = value;
                OnPropertyChanged(nameof(PreviewSubtype));
                OnPropertyChanged(nameof(PreviewHasSubtype));
            }
        }

        private string _previewCandidateFiles = "";
        public string PreviewCandidateFiles
        {
            get => _previewCandidateFiles;
            set { _previewCandidateFiles = value; OnPropertyChanged(nameof(PreviewCandidateFiles)); }
        }

        private string _previewTopSymbols = "";
        public string PreviewTopSymbols
        {
            get => _previewTopSymbols;
            set { _previewTopSymbols = value; OnPropertyChanged(nameof(PreviewTopSymbols)); }
        }

        private string _previewEstimatedTokens = "";
        public string PreviewEstimatedTokens
        {
            get => _previewEstimatedTokens;
            set { _previewEstimatedTokens = value; OnPropertyChanged(nameof(PreviewEstimatedTokens)); }
        }

        private string _previewRecommendations = "";
        public string PreviewRecommendations
        {
            get => _previewRecommendations;
            set
            {
                _previewRecommendations = value;
                OnPropertyChanged(nameof(PreviewRecommendations));
                OnPropertyChanged(nameof(PreviewHasRecommendations));
            }
        }

        private bool _previewIsAmbiguous = false;
        public bool PreviewIsAmbiguous
        {
            get => _previewIsAmbiguous;
            set { _previewIsAmbiguous = value; OnPropertyChanged(nameof(PreviewIsAmbiguous)); }
        }

        public bool PreviewHasSubtype => !string.IsNullOrEmpty(_previewSubtype);
        public bool PreviewHasRecommendations => !string.IsNullOrEmpty(_previewRecommendations);

        
        private CancellationTokenSource? _previewDebounce;

        private bool _isContextTabVisible = true;
        public bool IsContextTabVisible
        {
            get => _isContextTabVisible;
            set { _isContextTabVisible = value; OnPropertyChanged(nameof(IsContextTabVisible)); }
        }

        private bool _isSymbolsTabVisible = false;
        public bool IsSymbolsTabVisible
        {
            get => _isSymbolsTabVisible;
            set { _isSymbolsTabVisible = value; OnPropertyChanged(nameof(IsSymbolsTabVisible)); }
        }

        private bool _isStatsTabVisible = false;
        public bool IsStatsTabVisible
        {
            get => _isStatsTabVisible;
            set { _isStatsTabVisible = value; OnPropertyChanged(nameof(IsStatsTabVisible)); }
        }

        public Brush ContextTabColor => IsContextTabVisible
            ? new SolidColorBrush(Color.FromRgb(37, 99, 235))
            : new SolidColorBrush(Color.FromRgb(102, 112, 133));
        public Brush ContextTabBorder => IsContextTabVisible
            ? new SolidColorBrush(Color.FromRgb(37, 99, 235))
            : Brushes.Transparent;
        public Brush SymbolsTabColor => IsSymbolsTabVisible
            ? new SolidColorBrush(Color.FromRgb(37, 99, 235))
            : new SolidColorBrush(Color.FromRgb(102, 112, 133));
        public Brush StatsTabColor => IsStatsTabVisible
            ? new SolidColorBrush(Color.FromRgb(37, 99, 235))
            : new SolidColorBrush(Color.FromRgb(102, 112, 133));

        private List<AITokenSaver.Core.Models.SymbolEntry> _allSymbols = new();

        private string _symbolsSummary = "Loading...";
        public string SymbolsSummary
        {
            get => _symbolsSummary;
            set { _symbolsSummary = value; OnPropertyChanged(nameof(SymbolsSummary)); }
        }

        private string _symbolFilter = "";
        public string SymbolFilter
        {
            get => _symbolFilter;
            set
            {
                _symbolFilter = value;
                OnPropertyChanged(nameof(SymbolFilter));
                OnPropertyChanged(nameof(FilteredSymbols));
            }
        }

        public List<AITokenSaver.Core.Models.SymbolEntry> FilteredSymbols
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_symbolFilter))
                    return _allSymbols;
                var filter = _symbolFilter.ToLowerInvariant();
                return _allSymbols.Where(s =>
                    s.Name.ToLowerInvariant().Contains(filter) ||
                    s.Kind.ToLowerInvariant().Contains(filter) ||
                    s.Path.ToLowerInvariant().Contains(filter)
                ).ToList();
            }
        }

        private string _statsTotalFiles = "0";
        public string StatsTotalFiles
        {
            get => _statsTotalFiles;
            set { _statsTotalFiles = value; OnPropertyChanged(nameof(StatsTotalFiles)); }
        }

        private string _statsTotalSymbols = "0";
        public string StatsTotalSymbols
        {
            get => _statsTotalSymbols;
            set { _statsTotalSymbols = value; OnPropertyChanged(nameof(StatsTotalSymbols)); }
        }

        private string _statsTotalQueries = "0";
        public string StatsTotalQueries
        {
            get => _statsTotalQueries;
            set { _statsTotalQueries = value; OnPropertyChanged(nameof(StatsTotalQueries)); }
        }

        private string _statsTotalTokensSaved = "0";
        public string StatsTotalTokensSaved
        {
            get => _statsTotalTokensSaved;
            set { _statsTotalTokensSaved = value; OnPropertyChanged(nameof(StatsTotalTokensSaved)); }
        }

        private List<QueryHistoryModel> _queryHistoryList = new();
        public List<QueryHistoryModel> QueryHistoryList
        {
            get => _queryHistoryList;
            set { _queryHistoryList = value; OnPropertyChanged(nameof(QueryHistoryList)); }
        }

        

        private string _insightDominantMode = "—";
        public string InsightDominantMode
        {
            get => _insightDominantMode;
            set { _insightDominantMode = value; OnPropertyChanged(nameof(InsightDominantMode)); }
        }

        private string _insightTopFile = "—";
        public string InsightTopFile
        {
            get => _insightTopFile;
            set { _insightTopFile = value; OnPropertyChanged(nameof(InsightTopFile)); }
        }

        private string _insightMemoryQueries = "—";
        public string InsightMemoryQueries
        {
            get => _insightMemoryQueries;
            set { _insightMemoryQueries = value; OnPropertyChanged(nameof(InsightMemoryQueries)); }
        }

        private string _insightSuggestion = "";
        public string InsightSuggestion
        {
            get => _insightSuggestion;
            set { _insightSuggestion = value; OnPropertyChanged(nameof(InsightSuggestion)); }
        }

        public bool InsightHasSuggestion => !string.IsNullOrEmpty(_insightSuggestion);

        public ProjectPanelControlVM(MainWindowVM mainWindowVM, ProjectModel project)
        {
            _mainWindowVM = mainWindowVM;
            _project = project;

            BackToDashboardCommand = new BackToDashboardCommand(this);
            GenerateContextCommand = new GenerateContextCommand(this);
            CopyToClipboardCommand = new CopyToClipboardCommand(this);
            SaveAsMarkdownCommand = new SaveAsMarkdownCommand(this);
            ExportToAiCommand = new ExportToAiCommand(this);
            ReindexProjectCommand = new ReindexProjectCommand(this);
            RemoveProjectCommand = new RemoveProjectCommand(this);
            NavigateTabCommand = new NavigateTabCommand(this);
            PreviewQueryCommand = new PreviewQueryCommand(this);

            ReloadBudgetFromSettings();
        }

        private void ReloadBudgetFromSettings()
        {
            try
            {
                var settings = DatabaseHelper.QuerySingle<SettingsModel>("SELECT * FROM Settings WHERE Id = ?", 1);
                if (settings != null)
                {
                    var newBudget = settings.DefaultTokenBudget.ToString();
                    if (TokenBudget != newBudget)
                    {
                        TokenBudget = newBudget;
                        OnPropertyChanged(nameof(TokenBudget));
                    }
                }
            }
            catch { }
        }

        public void BackToDashboard() => _mainWindowVM.NavigateToDashboard();



        private void TriggerPreviewDebounced()
        {
            _previewDebounce?.Cancel();
            _previewDebounce = new CancellationTokenSource();
            var token = _previewDebounce.Token;

            Task.Delay(600, token).ContinueWith(async t =>
            {
                if (!t.IsCanceled)
                    await RunPreviewAsync();
            }, token);
        }

        public void RunPreview() => _ = RunPreviewAsync();

        public async Task RunPreviewAsync()
        {
            ReloadBudgetFromSettings();

            if (string.IsNullOrWhiteSpace(QueryText) || _project.Status != "indexed")
            {
                IsPreviewVisible = false;
                return;
            }

            try
            {
                var dbPath = GetIndexDbPath(_project.Id);
                var query = QueryText;
                var mode = SelectedMode;
                var budget = int.TryParse(TokenBudget, out var b) ? b : 8000;
                var forceFile = string.IsNullOrWhiteSpace(ForceFilePath) ? null : ForceFilePath;
                var activePacks = ((App)Application.Current).PackManager.LoadActivePacks();

                var preview = await Task.Run(() =>
                {
                    using var orchestrator = new IndexingOrchestrator(_project.FolderPath, dbPath, activePacks);
                    return orchestrator.PreviewQuery(query, modeOverride: mode, budget: budget, forceFilePath: forceFile);
                });

                if (!preview.IsReady)
                {
                    IsPreviewVisible = false;
                    return;
                }

                PreviewMode = preview.DetectedMode;
                PreviewProfile = preview.ResolvedProfile;
                PreviewConfidence = $"{preview.ConfidencePercent}%";
                PreviewSubtype = preview.DetectedSubtype;
                PreviewIsAmbiguous = preview.IsAmbiguous;

                var fileLines = preview.CandidateFiles
                    .Select(f => $"  {Path.GetFileName(f)}  ({f})")
                    .ToList();
                if (preview.ExpandedFiles.Count > 0)
                {
                    fileLines.Add("  — added by dependency tracing:");
                    fileLines.AddRange(preview.ExpandedFiles
                        .Select(f => $"  + {Path.GetFileName(f)}  ({f})"));
                }
                PreviewCandidateFiles = fileLines.Count > 0
                    ? string.Join("\n", fileLines)
                    : "(no candidates found)";

                PreviewTopSymbols = preview.TopSymbols.Count > 0
                    ? string.Join("\n", preview.TopSymbols
                        .Select(s => $"  [{s.Kind}] {s.Name}  @ {s.Path}"))
                    : "(none)";

                PreviewEstimatedTokens =
                    $"~{preview.EstimatedTokens:N0} / {preview.BudgetTotal:N0} tokens  ({preview.EstimatedBudgetPercent}%)";

                PreviewRecommendations = preview.Recommendations.Count > 0
                    ? string.Join("\n", preview.Recommendations)
                    : "";

                IsPreviewVisible = true;
            }
            catch
            {
                IsPreviewVisible = false;
            }
        }

        public void RefreshActiveTab()
        {
            if (IsSymbolsTabVisible)
                LoadSymbols();
            else if (IsStatsTabVisible)
                LoadStats();
        }

        public void SwitchTab(string tab)
        {
            IsContextTabVisible = tab == "Context";
            IsSymbolsTabVisible = tab == "Symbols";
            IsStatsTabVisible = tab == "Stats";
            OnPropertyChanged(nameof(ContextTabColor));
            OnPropertyChanged(nameof(ContextTabBorder));
            OnPropertyChanged(nameof(SymbolsTabColor));
            OnPropertyChanged(nameof(StatsTabColor));

            if (tab == "Symbols")
                LoadSymbols();
            else if (tab == "Stats")
                LoadStats();
        }

        private void LoadSymbols()
        {
            var dbPath = GetIndexDbPath(_project.Id);
            if (!File.Exists(dbPath))
            {
                SymbolsSummary = "Project not indexed yet.";
                _allSymbols = new();
                OnPropertyChanged(nameof(FilteredSymbols));
                return;
            }

            try
            {
                using var db = new AITokenSaver.Core.Database.IndexDatabase(dbPath);
                _allSymbols = db.GetAllSymbols(limit: 2000);

                var (_, totalSymbolsInDb, _) = db.GetStats();

                var kinds = _allSymbols.GroupBy(s => s.Kind)
                    .Select(g => $"{g.Count()} {g.Key}s")
                    .ToList();

                if (totalSymbolsInDb > _allSymbols.Count)
                    SymbolsSummary = $"Showing {_allSymbols.Count:N0} of {totalSymbolsInDb:N0} symbols (limited for performance) — {string.Join(", ", kinds)}";
                else
                    SymbolsSummary = $"{_allSymbols.Count:N0} symbols total — {string.Join(", ", kinds)}";

                OnPropertyChanged(nameof(FilteredSymbols));
            }
            catch (Exception ex)
            {
                SymbolsSummary = $"Error loading symbols: {ex.Message}";
            }
        }

        private void LoadStats()
        {
            StatsTotalFiles = _project.TotalFiles.ToString("N0");
            StatsTotalSymbols = _project.TotalSymbols.ToString("N0");
            StatsTotalQueries = _project.TotalQueries.ToString("N0");
            StatsTotalTokensSaved = _project.TotalTokensSaved.ToString("N0");

            try
            {
                var allHistory = DatabaseHelper.Read<QueryHistoryModel>();
                QueryHistoryList = allHistory
                    .Where(h => h.ProjectId == _project.Id)
                    .OrderByDescending(h => h.CreatedAt)
                    .ToList();
            }
            catch
            {
                QueryHistoryList = new();
            }

            
            try
            {
                var dbPath = GetIndexDbPath(_project.Id);
                if (System.IO.File.Exists(dbPath))
                {
                    using var db = new AITokenSaver.Core.Database.IndexDatabase(dbPath);
                    var memory = db.ReadMemory();

                    InsightDominantMode = memory.DominantMode ?? "not enough data yet";
                    InsightTopFile = memory.TopFiles.Count > 0
                        ? System.IO.Path.GetFileName(memory.TopFiles[0])
                        : "none yet";
                    InsightMemoryQueries = $"{memory.TotalQueries} queries tracked";


                    if (memory.TotalQueries >= 5 && memory.DominantMode != null)
                        InsightSuggestion = $"💡 Consider setting '{memory.DominantMode}' as your default mode for this project";
                    else if (memory.TotalQueries > 0 && memory.TotalQueries < 3)
                        InsightSuggestion = "💡 Run 3+ queries to unlock personalized insights";
                    else
                        InsightSuggestion = "";

                    OnPropertyChanged(nameof(InsightHasSuggestion));
                }
            }
            catch
            {
                InsightDominantMode = "—";
                InsightTopFile = "—";
                InsightMemoryQueries = "—";
                InsightSuggestion = "";
            }
        }

        public async void GenerateContext()
        {
            ReloadBudgetFromSettings();

            if (string.IsNullOrWhiteSpace(QueryText))
            {
                MessageBox.Show("Please enter a query first.",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (_project.Status != "indexed")
            {
                MessageBox.Show("This project has not been indexed yet. Please index it first.",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsGenerating = true;
            GeneratedContext = "Generating context...";

            var dbPath = GetIndexDbPath(_project.Id);
            var sw = Stopwatch.StartNew();

            try
            {
                string contextText = "";
                int tokensUsed = 0;
                int totalProjectTokens = 0;

                await Task.Run(() =>
                {
                    var activePacks = ((App)Application.Current).PackManager.LoadActivePacks();
                    using var orchestrator = new IndexingOrchestrator(_project.FolderPath, dbPath, activePacks);

                    var result = orchestrator.GenerateContext(
                        QueryText,
                        taskOverride: SelectedMode,
                        budget: int.TryParse(TokenBudget, out var b) ? b : 8000,
                        forceFilePath: string.IsNullOrWhiteSpace(ForceFilePath) ? null : ForceFilePath);

                    contextText = result.ContextText;
                    tokensUsed = result.TokensUsed;
                    _lastContextResult = result;

                    totalProjectTokens = orchestrator.EstimateTotalProjectTokens();
                });

                sw.Stop();

                GeneratedContext = contextText;
                TokensWithout = totalProjectTokens.ToString("N0");
                TokensWith = tokensUsed.ToString("N0");

                double savingsPct = totalProjectTokens > 0
                    ? (1.0 - (double)tokensUsed / totalProjectTokens) * 100
                    : 0;
                SavingsPercent = $"{savingsPct:N0}%";
                SearchTime = $"{sw.ElapsedMilliseconds}ms";

                var backupFilePath = CreateContextBackupFile(contextText);

                var historyEntry = new QueryHistoryModel
                {
                    ProjectId = _project.Id,
                    ProjectName = _project.Name,
                    Query = QueryText,
                    TaskType = SelectedMode,
                    TokensWithout = totalProjectTokens,
                    TokensWith = tokensUsed,
                    SavingsPercent = savingsPct,
                    SearchTimeMs = sw.ElapsedMilliseconds,
                    BackupFilePath = backupFilePath,
                    CreatedAt = DateTime.UtcNow,
                };
                DatabaseHelper.Insert(historyEntry);

                _project.TotalQueries++;
                _project.TotalTokensSaved += (totalProjectTokens - tokensUsed);
                _project.AverageSavingsPercent = savingsPct;
                _project.UpdatedAt = DateTime.UtcNow;
                DatabaseHelper.Update(_project);

                LoadStats();
            }
            catch (Exception ex)
            {
                GeneratedContext = $"Error generating context:\n{ex.Message}";
                TokensWithout = "—";
                TokensWith = "—";
                SavingsPercent = "—";
                SearchTime = "—";
            }
            finally
            {
                IsGenerating = false;
            }
        }

        public void CopyToClipboard()
        {
            if (string.IsNullOrWhiteSpace(GeneratedContext) || GeneratedContext.StartsWith("(Click"))
            {
                MessageBox.Show("No context to copy. Generate context first.",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            Clipboard.SetText(GeneratedContext);
            MessageBox.Show("Context copied to clipboard!",
                "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public void SaveAsMarkdown()
        {
            if (string.IsNullOrWhiteSpace(GeneratedContext) || GeneratedContext.StartsWith("(Click"))
            {
                MessageBox.Show("No context to save. Generate context first.",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"context-{_project.Name}-{DateTime.Now:yyyyMMdd-HHmmss}",
                DefaultExt = ".md",
                Filter = "Markdown files (*.md)|*.md|Text files (*.txt)|*.txt"
            };
            if (dialog.ShowDialog() == true)
            {
                File.WriteAllText(dialog.FileName, GeneratedContext);
                MessageBox.Show($"Saved to {dialog.FileName}",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        public async void ExportToAi()
        {
            if (_lastContextResult == null || string.IsNullOrWhiteSpace(_lastContextResult.ContextText))
            {
                MessageBox.Show(
                    "Generate context first before exporting.",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

                var dialog = new AITokenSaver.App.View.Dialogs.ExportToAiDialog(_project.Name);
            if (dialog.ShowDialog() != true) return;

            var options = new AITokenSaver.Core.Models.ExportOptions
            {
                ContextMarkdown = _lastContextResult.ContextText,
                Query = QueryText,
                Mode = SelectedMode,
                TokenBudget = int.TryParse(TokenBudget, out var b) ? b : 8000,
                TokensUsed = _lastContextResult.TokensUsed,
                ProjectName = _project.Name,
                ProjectRootPath = _project.FolderPath,
                PathsIncluded = _lastContextResult.PathsIncluded ?? new List<string>(),
                ExportAsZip = dialog.ViewModel.ExportAsZip,
                DestinationPath = dialog.ViewModel.DestinationPath,
                PreserveStructure = dialog.ViewModel.PreserveStructure,
            };

            IsExporting = true;
            try
            {
                AITokenSaver.Core.Services.ExportResult result = null;
                await Task.Run(() => result = AITokenSaver.Core.Services.ExportToAiService.Export(options));

                if (result.Success)
                {
                    var skipMsg = result.FilesSkipped > 0
                        ? $"\n({result.FilesSkipped} files skipped — no longer found on disk)"
                        : "";

                    MessageBox.Show(
                        $"Exported {result.FilesExported} files to:\n{result.OutputPath}{skipMsg}",
                        "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);

                    var explorerArgs = options.ExportAsZip
                        ? $"/select,\"{result.OutputPath}\""
                        : $"\"{result.OutputPath}\"";

                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = explorerArgs,
                        UseShellExecute = true
                    });
                }
                else
                {
                    MessageBox.Show(
                        $"Export failed:\n{result.ErrorMessage}",
                        "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unexpected error during export:\n{ex.Message}",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsExporting = false;
            }
        }

        public void OpenSymbolInExplorer(SymbolEntry symbol)
        {
            if (symbol == null || string.IsNullOrWhiteSpace(symbol.Path))
            {
                MessageBox.Show("Invalid symbol path.",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var resolvedFilePath = ResolveProjectFilePath(symbol.Path);

            if (!File.Exists(resolvedFilePath))
            {
                MessageBox.Show($"The file was not found:\n{resolvedFilePath}",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            OpenFileWithDefaultProgram(resolvedFilePath);
        }

        public void OpenQueryBackupInExplorer(QueryHistoryModel history)
        {
            if (history == null || string.IsNullOrWhiteSpace(history.BackupFilePath))
            {
                MessageBox.Show("This query does not have a backup file associated with it.",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!File.Exists(history.BackupFilePath))
            {
                MessageBox.Show($"The backup file was not found:\n{history.BackupFilePath}",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            OpenExplorerAndSelectFile(history.BackupFilePath);
        }

        private string CreateContextBackupFile(string contextText)
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var projectFolderName = SanitizePathSegment(_project.Name);
            var backupFolderPath = Path.Combine(CurrentApp.BackupsRootPath, projectFolderName, timestamp);

            if (!Directory.Exists(backupFolderPath))
            {
                Directory.CreateDirectory(backupFolderPath);
            }

            var querySegment = string.IsNullOrWhiteSpace(QueryText)
                ? "query"
                : QueryText.Trim();

            if (querySegment.Length > 60)
            {
                querySegment = querySegment.Substring(0, 60);
            }

            querySegment = SanitizePathSegment(querySegment);

            var fileName = $"context-{querySegment}.md";
            var backupFilePath = Path.Combine(backupFolderPath, fileName);

            File.WriteAllText(backupFilePath, contextText);

            return backupFilePath;
        }

        private void OpenExplorerAndSelectFile(string filePath)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{filePath}\"",
                UseShellExecute = true
            });
        }

        private void OpenFileWithDefaultProgram(string filePath)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = filePath,
                UseShellExecute = true
            });
        }

        private string ResolveProjectFilePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            var normalizedPath = path
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar);

            if (Path.IsPathRooted(normalizedPath))
                return Path.GetFullPath(normalizedPath);

            return Path.GetFullPath(Path.Combine(_project.FolderPath, normalizedPath));
        }

        private string SanitizePathSegment(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "item";

            foreach (var invalidChar in Path.GetInvalidFileNameChars())
            {
                value = value.Replace(invalidChar, '-');
            }

            return value.Trim().Trim('.');
        }

        public async void ReindexProject()
        {
            if (_isReindexing) return;
            IsReindexing = true;
            try
            {
                if (!Directory.Exists(_project.FolderPath))
                {
                    MessageBox.Show($"The folder '{_project.FolderPath}' no longer exists.",
                        "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                GeneratedContext = "Re-indexing project...";

                var dbPath = GetIndexDbPath(_project.Id);

                try
                {
                    _mainWindowVM.StopWatcherForProject(_project.Id);

                await Task.Delay(500);

                if (File.Exists(dbPath))
                {
                    try { File.Delete(dbPath); }
                    catch {  }
                }

                int filesResult = 0, symbolsResult = 0;
                string languagesResult = "";

                    await Task.Run(() =>
                    {
                        SettingsModel settings;
                        try
                        {
                            settings = DatabaseHelper.QuerySingle<SettingsModel>(
                                "SELECT * FROM Settings WHERE Id = ?", 1)
                                ?? new SettingsModel();
                        }
                        catch
                        {
                            settings = new SettingsModel();
                        }

                        var extensions = settings.IndexExtensions
                            .Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(e => e.Trim().ToLowerInvariant())
                            .Where(e => e.StartsWith('.'))
                            .ToHashSet();

                        var ignoreDirs = settings.IgnoreDirs
                            .Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(d => d.Trim())
                            .Where(d => !string.IsNullOrEmpty(d))
                            .ToHashSet();

                        var activePacks = ((App)Application.Current).PackManager.LoadActivePacks();
                        using var orchestrator = new IndexingOrchestrator(_project.FolderPath, dbPath, activePacks);
                        var (files, symbols, elapsed) = orchestrator.IndexProject(
                            extensions: extensions,
                            ignoreDirs: ignoreDirs,
                            maxFileSizeKb: settings.MaxFileSizeKb);
                        var (totalFiles, totalSymbols, byLanguage) = orchestrator.GetStats();

                        filesResult = totalFiles;
                        symbolsResult = totalSymbols;
                        languagesResult = string.Join(", ", byLanguage.Keys.Take(3));
                    });

                    _project.TotalFiles = filesResult;
                _project.TotalSymbols = symbolsResult;
                _project.Languages = string.IsNullOrEmpty(languagesResult) ? "No code files" : languagesResult;
                _project.Status = "indexed";
                _project.LastIndexedAt = DateTime.Now;
                _project.UpdatedAt = DateTime.UtcNow;
                DatabaseHelper.Update(_project);

                _mainWindowVM.StartWatcherForProject(_project);

                GeneratedContext = $"Re-indexing complete!\n\n{filesResult} files indexed, {symbolsResult} symbols extracted.\nLanguages: {languagesResult}\n\nYou can now generate context.";

                
                if (IsSymbolsTabVisible)
                    LoadSymbols();
                else if (IsStatsTabVisible)
                    LoadStats();

                MessageBox.Show($"Re-indexed {_project.Name}: {filesResult} files, {symbolsResult} symbols.",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Information);
            }
                catch (Exception ex)
                {
                    GeneratedContext = $"Error re-indexing:\n{ex.Message}";
                    MessageBox.Show($"Error: {ex.Message}",
                        "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception outerEx)
            {
                TrayDebugLog.WriteException("ProjectPanelControlVM.ReindexProject", outerEx);
                MessageBox.Show($"Unexpected error during re-index:\n{outerEx.Message}",
                    "AITokenSaver", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsReindexing = false;
            }
        }

        public void RemoveProject()
        {
            var result = MessageBox.Show(
                $"Remove '{_project.Name}' from AITokenSaver?\n\nThis will delete the index but NOT your project files.",
                "AITokenSaver — Confirm removal",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            var indexDir = Path.GetDirectoryName(GetIndexDbPath(_project.Id));
            if (indexDir != null && Directory.Exists(indexDir))
            {
                try { Directory.Delete(indexDir, true); }
                catch { }
            }

            DatabaseHelper.Delete(_project);

            BackToDashboard();
        }

        private string GetIndexDbPath(int projectId)
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AITokenSaver", "Indexes", projectId.ToString(), "index.db");
        }
    }
}