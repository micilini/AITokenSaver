using SQLite;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace AITokenSaver.App.Models
{
    [Table("Projects")]
    public class ProjectModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set { if (_name == value) return; _name = value; OnPropertyChanged(nameof(Name)); }
        }

        
        public string FolderPath { get; set; } = string.Empty;

        private string _languages = string.Empty;
        public string Languages
        {
            get => _languages;
            set { if (_languages == value) return; _languages = value; OnPropertyChanged(nameof(Languages)); }
        }

        private int _totalFiles = 0;
        public int TotalFiles
        {
            get => _totalFiles;
            set { if (_totalFiles == value) return; _totalFiles = value; OnPropertyChanged(nameof(TotalFiles)); }
        }

        private int _totalSymbols = 0;
        public int TotalSymbols
        {
            get => _totalSymbols;
            set
            {
                if (_totalSymbols == value) return;
                _totalSymbols = value;
                OnPropertyChanged(nameof(TotalSymbols));
                OnPropertyChanged(nameof(IsLargeProject));
                OnPropertyChanged(nameof(LargeProjectWarningVisibility));
            }
        }

        private long _totalTokensSaved = 0;
        public long TotalTokensSaved
        {
            get => _totalTokensSaved;
            set { if (_totalTokensSaved == value) return; _totalTokensSaved = value; OnPropertyChanged(nameof(TotalTokensSaved)); }
        }

        private int _totalQueries = 0;
        public int TotalQueries
        {
            get => _totalQueries;
            set { if (_totalQueries == value) return; _totalQueries = value; OnPropertyChanged(nameof(TotalQueries)); }
        }

        private double _averageSavingsPercent = 0;
        public double AverageSavingsPercent
        {
            get => _averageSavingsPercent;
            set { if (_averageSavingsPercent == value) return; _averageSavingsPercent = value; OnPropertyChanged(nameof(AverageSavingsPercent)); }
        }

        private bool _isWatcherActive = true;
        public bool IsWatcherActive
        {
            get => _isWatcherActive;
            set
            {
                if (_isWatcherActive == value) return;
                _isWatcherActive = value;
                OnPropertyChanged(nameof(IsWatcherActive));
                OnPropertyChanged(nameof(StatusColor));
            }
        }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        private string _status = "none";
        public string Status
        {
            get => _status;
            set
            {
                if (_status == value) return;
                _status = value;
                OnPropertyChanged(nameof(Status));
                OnPropertyChanged(nameof(StatusColor));
            }
        }

        private DateTime? _lastIndexedAt;
        public DateTime? LastIndexedAt
        {
            get => _lastIndexedAt;
            set
            {
                _lastIndexedAt = value;
                OnPropertyChanged(nameof(LastIndexedAt));
                OnPropertyChanged(nameof(LastIndexedText));
            }
        }

        [SQLite.Ignore]
        public string LastIndexedText
        {
            get
            {
                if (_lastIndexedAt == null) return "Not indexed";
                var diff = DateTime.Now - _lastIndexedAt.Value;
                if (diff.TotalMinutes < 1) return "Indexed just now";
                if (diff.TotalMinutes < 60) return $"Indexed {(int)diff.TotalMinutes}m ago";
                if (diff.TotalHours < 24) return $"Indexed {(int)diff.TotalHours}h ago";
                return $"Indexed {(int)diff.TotalDays}d ago";
            }
        }

        [SQLite.Ignore]
        public SolidColorBrush StatusColor
        {
            get
            {
                if (!_isWatcherActive)
                    return new SolidColorBrush(Color.FromRgb(149, 165, 166));

                return _status switch
                {
                    "indexed" => new SolidColorBrush(Color.FromRgb(46, 204, 113)),
                    "indexing" => new SolidColorBrush(Color.FromRgb(241, 196, 15)),
                    _ => new SolidColorBrush(Color.FromRgb(149, 165, 166)),
                };
            }
        }
        public void NotifyLastIndexedTextChanged() =>
            OnPropertyChanged(nameof(LastIndexedText));

        [SQLite.Ignore]
        public bool IsLargeProject => _totalSymbols >= 2000;

        [SQLite.Ignore]
        public Visibility LargeProjectWarningVisibility =>
            IsLargeProject ? Visibility.Visible : Visibility.Collapsed;

        public void ForceNotifyAll()
        {
            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(Languages));
            OnPropertyChanged(nameof(TotalFiles));
            OnPropertyChanged(nameof(TotalSymbols));
            OnPropertyChanged(nameof(TotalTokensSaved));
            OnPropertyChanged(nameof(TotalQueries));
            OnPropertyChanged(nameof(AverageSavingsPercent));
            OnPropertyChanged(nameof(IsWatcherActive));
            OnPropertyChanged(nameof(Status));
            OnPropertyChanged(nameof(StatusColor));
            OnPropertyChanged(nameof(LastIndexedAt));
            OnPropertyChanged(nameof(LastIndexedText));
            OnPropertyChanged(nameof(IsLargeProject));
            OnPropertyChanged(nameof(LargeProjectWarningVisibility));
        }
    }
}