using System.Runtime.InteropServices;

namespace TryDongle.Services
{
    public enum UsbChangeType
    {
        Inserted,
        Removed
    }

    public interface IUsbWatcher
    {
        void Start(Action<UsbChangeType> onUsbChanged);
    }

    public class DummyUsbWatcher(ILogger<DummyUsbWatcher> logger) : IUsbWatcher
    {
        public void Start(Action<UsbChangeType> _)
        {
            logger.LogInformation("Dummy USB Watcher started. No actual USB monitoring will occur.");
        }
    }

    public class LinuxUsbWatcher(ILogger<LinuxUsbWatcher> logger) : IUsbWatcher
    {
        private readonly List<FileSystemWatcher> _watchers = [];

        public void Start(Action<UsbChangeType> onUsbChanged)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) return;

            var watchPath = Directory.Exists("/dev/bus/usb")
                ? "/dev/bus/usb"
                : "/dev";

            if (!Directory.Exists(watchPath))
            {
                logger.LogWarning("Linux USB 監聽器未啟動：找不到可監聽路徑 {Path}。", watchPath);
                return;
            }

            var watcher = new FileSystemWatcher(watchPath)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName,
                EnableRaisingEvents = true
            };

            FileSystemEventHandler onCreated = (s, e) =>
            {
                if (!IsRelevantUsbEventPath(e.FullPath))
                {
                    return;
                }

                logger.LogInformation("偵測到 USB 插入：{Path}", e.FullPath);
                onUsbChanged(UsbChangeType.Inserted);
            };

            FileSystemEventHandler onDeleted = (s, e) =>
            {
                if (!IsRelevantUsbEventPath(e.FullPath))
                {
                    return;
                }

                logger.LogInformation("偵測到 USB 移除：{Path}", e.FullPath);
                onUsbChanged(UsbChangeType.Removed);
            };

            RenamedEventHandler onRenamed = (s, e) =>
            {
                if (!IsRelevantUsbEventPath(e.FullPath) && !IsRelevantUsbEventPath(e.OldFullPath))
                {
                    return;
                }

                logger.LogInformation("偵測到 USB 節點重新命名：{OldPath} -> {NewPath}", e.OldFullPath, e.FullPath);
                onUsbChanged(UsbChangeType.Inserted);
            };

            watcher.Created += onCreated;
            watcher.Deleted += onDeleted;
            watcher.Renamed += onRenamed;

            _watchers.Add(watcher);
            logger.LogInformation("Linux USB 監聽器已啟動 (監控 {Path})", watchPath);
        }

        private static bool IsRelevantUsbEventPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            var fileName = Path.GetFileName(path);
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return false;
            }

            if (fileName.All(char.IsDigit))
            {
                return true;
            }

            return fileName.StartsWith("hidraw", StringComparison.OrdinalIgnoreCase)
                || fileName.StartsWith("hasp", StringComparison.OrdinalIgnoreCase);
        }
    }
}