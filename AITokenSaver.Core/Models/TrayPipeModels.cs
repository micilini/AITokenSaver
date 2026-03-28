namespace AITokenSaver.Core.Models
{
    public class TrayPipeRequestModel
    {
        public string Command { get; set; } = string.Empty;
        
        public string? Parameter { get; set; }
    }

    public class TrayPipeResponseModel
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;

        
        public int ProjectCount { get; set; }
        public long TotalTokensSaved { get; set; }
        public bool WatchersPaused { get; set; }

        
        public bool HasPendingNotification { get; set; }
        public string NotificationTitle { get; set; } = string.Empty;
        public string NotificationBody { get; set; } = string.Empty;

        
        public string DominantMode { get; set; } = string.Empty;
        public int ChangedFilesCount { get; set; }
        public string ActiveProjectName { get; set; } = string.Empty;
    }
}