using Microsoft.Extensions.Options;
using TryDongle.Models.Options;

namespace TryDongle.Services
{
    public class LicenseHeartbeatService(
        ILicenseService licenseService,
        ILicenseStatusStore statusStore,
        IOptions<LicenseHeartbeatOptions> options,
        IUsbWatcher usbWatcher,
        IUsbEventHandler usbEventHandler,
        ILogger<LicenseHeartbeatService> logger) : BackgroundService
    {
        private readonly LicenseHeartbeatOptions _options = options.Value;
        private readonly ILicenseService _licenseService = licenseService;
        private readonly ILicenseStatusStore _statusStore = statusStore;
        private readonly IUsbWatcher _usbWatcher = usbWatcher;
        private readonly IUsbEventHandler _usbEventHandler = usbEventHandler;
        private readonly ILogger<LicenseHeartbeatService> _logger = logger;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await RefreshStatusStore(stoppingToken);

            _usbWatcher.Start(changeType =>
            {
                _ = _usbEventHandler.HandleAsync(changeType, stoppingToken);
            });

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, _options.IntervalSeconds)));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RefreshStatusStore(stoppingToken);
            }
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            try
            {
                _licenseService.Logout();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to logout HASP session during service shutdown.");
            }

            return base.StopAsync(cancellationToken);
        }

        private Task RefreshStatusStore(CancellationToken stoppingToken)
        {
            if (stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning("License heartbeat service is stopping.");
                return Task.CompletedTask;
            }

            try
            {
                var isValid = _licenseService.IsLicenseValid();
                _statusStore.Update(isValid, DateTime.UtcNow);
                _logger.LogDebug("狀態更新： {Status}.", isValid ? "valid" : "invalid");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "License heartbeat check failed.");
                _statusStore.Update(false, DateTime.UtcNow);
            }

            return Task.CompletedTask;
        }
    }
}