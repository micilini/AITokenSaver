namespace AITokenSaver.Core.Watcher
{
    public class ProjectWatcher : IDisposable
    {
        private FileSystemWatcher? _watcher;
        private Timer? _debounceTimer;
        private readonly string _rootPath;
        private readonly HashSet<string> _extensions;
        private readonly int _debounceMs;
        private readonly HashSet<string> _pendingChanges = new();
        private readonly object _lock = new();

        public event Action<List<string>>? OnFilesChanged;

        public ProjectWatcher(string rootPath, HashSet<string> extensions, int debounceMs = 2000)
        {
            _rootPath = rootPath;
            _extensions = extensions;
            _debounceMs = debounceMs;
        }

        public void Start()
        {
            _watcher = new FileSystemWatcher(_rootPath)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
                
                InternalBufferSize = 65536,
                EnableRaisingEvents = true,
            };

            _watcher.Changed += OnChanged;
            _watcher.Created += OnChanged;
            _watcher.Deleted += OnChanged;
            _watcher.Renamed += OnRenamed;
            _watcher.Error += OnWatcherError;
        }

        public void Stop()
        {
            if (_watcher != null)
            {
                _watcher.Changed -= OnChanged;
                _watcher.Created -= OnChanged;
                _watcher.Deleted -= OnChanged;
                _watcher.Renamed -= OnRenamed;
                _watcher.Error -= OnWatcherError;
                _watcher.Dispose();
                _watcher = null;
            }

            _debounceTimer?.Dispose();
            _debounceTimer = null;
        }

        private void OnChanged(object sender, FileSystemEventArgs e)
        {
            if (!IsRelevantFile(e.FullPath)) return;
            ScheduleDebounce(e.FullPath);
        }

        private void OnRenamed(object sender, RenamedEventArgs e)
        {
            if (IsRelevantFile(e.OldFullPath)) ScheduleDebounce(e.OldFullPath);
            if (IsRelevantFile(e.FullPath)) ScheduleDebounce(e.FullPath);
        }

        private void OnWatcherError(object sender, ErrorEventArgs e)
        {
            
            
            System.Diagnostics.Debug.WriteLine(
                $"[ProjectWatcher] FileSystemWatcher error on '{_rootPath}': {e.GetException()?.Message}. Triggering full rescan.");

            TriggerFullRescan();
        }

        private bool IsRelevantFile(string path)
        {
            var ext = Path.GetExtension(path).ToLowerInvariant();
            return _extensions.Contains(ext);
        }

        private void ScheduleDebounce(string path)
        {
            lock (_lock)
            {
                _pendingChanges.Add(path);
                _debounceTimer?.Dispose();
                _debounceTimer = new Timer(_ => FlushChanges(), null, _debounceMs, Timeout.Infinite);
            }
        }

        private void FlushChanges()
        {
            List<string> changes;
            lock (_lock)
            {
                changes = _pendingChanges.ToList();
                _pendingChanges.Clear();
            }

            if (changes.Count > 0)
                OnFilesChanged?.Invoke(changes);
        }

        
        
        
        
        
        private void TriggerFullRescan()
        {
            lock (_lock)
            {
                _pendingChanges.Clear();
                _debounceTimer?.Dispose();
                _debounceTimer = null;
            }

            
            
            OnFilesChanged?.Invoke(null!);
        }

        public void Dispose()
        {
            Stop();
        }
    }
}