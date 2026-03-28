using AITokenSaver.Core.Models;

namespace AITokenSaver.App.Services
{
    public class WatcherNotificationService
    {
        private readonly object _lock = new();

        private readonly HashSet<int> _projectIds = new();
        private DateTime? _firstEventUtc;
        private DateTime _lastEventUtc;
        private int _totalChangedFiles;
        private DateTime _lastNotificationUtc = DateTime.MinValue;

        private static readonly TimeSpan QuietWindow = TimeSpan.FromSeconds(8);
        private static readonly TimeSpan CooldownWindow = TimeSpan.FromSeconds(20);

        public void RegisterProjectActivity(int projectId, int changedFilesCount)
        {
            lock (_lock)
            {
                var now = DateTime.UtcNow;

                if (_firstEventUtc == null)
                    _firstEventUtc = now;

                _lastEventUtc = now;
                _projectIds.Add(projectId);
                _totalChangedFiles += Math.Max(1, changedFilesCount);
            }
        }

        public TrayPipeResponseModel TryDequeuePendingNotification()
        {
            lock (_lock)
            {
                if (_firstEventUtc == null || _projectIds.Count == 0)
                {
                    return new TrayPipeResponseModel
                    {
                        Success = true,
                        Message = "No pending notification.",
                        HasPendingNotification = false
                    };
                }

                var now = DateTime.UtcNow;

                if (now - _lastEventUtc < QuietWindow)
                {
                    return new TrayPipeResponseModel
                    {
                        Success = true,
                        Message = "Waiting for quiet window.",
                        HasPendingNotification = false
                    };
                }

                if (_lastNotificationUtc != DateTime.MinValue &&
                    now - _lastNotificationUtc < CooldownWindow)
                {
                    return new TrayPipeResponseModel
                    {
                        Success = true,
                        Message = "Notification cooldown active.",
                        HasPendingNotification = false
                    };
                }

                var projectCount = _projectIds.Count;
                var changedFiles = _totalChangedFiles;

                _projectIds.Clear();
                _firstEventUtc = null;
                _lastEventUtc = DateTime.MinValue;
                _totalChangedFiles = 0;
                _lastNotificationUtc = now;

                return new TrayPipeResponseModel
                {
                    Success = true,
                    Message = "Pending notification dequeued.",
                    HasPendingNotification = true,
                    NotificationTitle = projectCount > 1
                        ? "Background indexing updated"
                        : "Project activity detected",
                    NotificationBody = projectCount > 1
                        ? "Multiple file changes were detected, and your indexes were refreshed quietly in the background."
                        : changedFiles > 1
                            ? "A few file changes were detected, and your index was refreshed quietly in the background."
                            : "A new file change was detected, and your index was refreshed quietly in the background."
                };
            }
        }
    }
}