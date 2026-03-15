using Microsoft.Extensions.Options;
using TryDongle.Models.Options;

namespace TryDongle.Services
{
    public interface IUsbEventHandler
    {
        Task HandleAsync(UsbChangeType changeType, CancellationToken cancellationToken);
    }

    public class UsbEventHandler(
        ILicenseService licenseService,
        ILicenseStatusStore licenseStatusStore,
        IOptions<UsbMonitorOption> usbMonitorOptions,
        ILogger<UsbEventHandler> logger) : IUsbEventHandler
    {
        private readonly ILicenseService _licenseService = licenseService;
        private readonly ILicenseStatusStore _licenseStatusStore = licenseStatusStore;
        private readonly UsbMonitorOption _usbMonitorOptions = usbMonitorOptions.Value;
        private readonly ILogger<UsbEventHandler> _logger = logger;

        private readonly SemaphoreSlim _usbEventLock = new(1, 1);
        private DateTime _lastUsbEventAtUtc = DateTime.MinValue;
        private UsbChangeType? _lastUsbEventType;

        public async Task HandleAsync(UsbChangeType changeType, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            try
            {
                await _usbEventLock.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                var now = DateTime.UtcNow;
                var debounceWindow = Math.Max(0, _usbMonitorOptions.DebounceMilliseconds);
                if (_lastUsbEventType == changeType &&
                    (now - _lastUsbEventAtUtc).TotalMilliseconds < debounceWindow)
                {
                    _logger.LogDebug("略過重複 USB 事件：{ChangeType}", changeType);
                    return;
                }

                _lastUsbEventType = changeType;
                _lastUsbEventAtUtc = now;

                if (changeType == UsbChangeType.Removed)
                {
                    RefreshStoreStatus();
                    return;
                }

                var retryCount = Math.Max(1, _usbMonitorOptions.RetryCount);
                var retryDelayMilliseconds = Math.Max(1, _usbMonitorOptions.RetryDelayMilliseconds);

                for (var attempt = 1; attempt <= retryCount; attempt++)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return;
                    }

                    var isValid = RefreshStoreStatus();

                    _logger.LogInformation("USB 插入後重新檢查授權狀態 (嘗試 {Attempt}/{RetryCount}: {IsValid})", attempt, retryCount, isValid);
                    if (isValid)
                    {
                        return;
                    }

                    if (attempt < retryCount)
                    {
                        await Task.Delay(retryDelayMilliseconds, cancellationToken);
                    }
                }
            }
            finally
            {
                _usbEventLock.Release();
            }
        }

        private bool RefreshStoreStatus()
        {
            bool isValid = _licenseService.IsLicenseValid();
            _licenseStatusStore.Update(isValid, DateTime.UtcNow);
            _logger.LogDebug("狀態更新： {Status}.", isValid ? "valid" : "invalid");
            return isValid;
        }
    }
}
