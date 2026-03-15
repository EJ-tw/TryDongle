using Aladdin.HASP;

namespace TryDongle.Services
{
    public interface ILicenseService
    {
        /// <summary>
        /// 登入授權
        /// </summary>
        /// <returns>如果登入成功，返回 true；否則返回 false。</returns>
        bool Login();
        /// <summary>
        /// 檢查授權狀態
        /// </summary>
        /// <returns>如果授權有效，返回 true；否則返回 false。</returns>
        bool IsLicenseValid();
        /// <summary>
        /// 登出授權，釋放資源
        /// </summary>
        void Logout();
    }

    public class LicenseService : ILicenseService, IDisposable
    {
        private readonly byte[] _probeBuffer = new byte[16];
        private readonly object _sessionLock = new();
        private readonly string _vendorCode;
        private readonly ILicenseStatusStore _statusStore;
        private readonly ILogger<LicenseService> _logger;
        private Hasp? _hasp;

        public LicenseService(
            ILicenseStatusStore statusStore,
            IConfiguration configuration, 
            ILogger<LicenseService> logger)
        {
            _statusStore = statusStore;
            _vendorCode = configuration["License:VendorCode"] ?? throw new InvalidOperationException("VendorCode is not configured.");
            _logger = logger;
            Login();
        }

        // <inheritdoc />
        public bool Login()
        {
            lock (_sessionLock)
            {
                return EnsureLoggedIn();
            }
        }

        // <inheritdoc />
        public bool IsLicenseValid()
        {
            lock (_sessionLock)
            {
                if (!EnsureLoggedIn())
                {
                    return false;
                }

                if (VerifyLicense())
                {
                    return true;
                }

                LogoutInternal();
                if (!EnsureLoggedIn())
                {
                    return false;
                }

                return VerifyLicense();
            }
        }

        // <inheritdoc />
        public void Logout()
        {
            lock (_sessionLock)
            {
                LogoutInternal();
            }
        }

        public void Dispose()
        {
            Logout();
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 確保已登入且 HASP 物件有效。如果當前物件無效或未登入，嘗試重新登入。
        /// </summary>
        /// <returns>
        /// 登入結果 <br/>
        /// true: 登入成功 <br/>
        /// false: 登入失敗 <br/> 
        /// </returns>
        private bool EnsureLoggedIn()
        {
            if (_hasp is not null)
            {
                if (_hasp.IsValid() && _hasp.IsLoggedIn())
                {
                    return true;
                }

                _logger.LogInformation("Hasp 物件無效或未登入，嘗試重新登入 ...");
                LogoutInternal();
            }

            var hasp = new Hasp(HaspFeature.FromFeature(7));
            var loginStatus = hasp.Login(_vendorCode);
            if (loginStatus != HaspStatus.StatusOk)
            {
                _logger.LogWarning("Dongle Login 失敗。HaspStatus: {HaspStatus}", loginStatus);
                hasp.Dispose();
                _hasp = null;
                return false;
            }

            _hasp = hasp;
            return true;
        }

        /// <summary>
        /// 檢測授權 (使用Encrypt方法)
        /// </summary>
        /// <returns>
        /// 授權檢查結果 </br>
        /// true: 授權有效 </br>
        /// false: 授權無效 </br>
        /// </returns>
        private bool VerifyLicense()
        {
            if (_hasp is null)
            {
                return false;
            }

            if (!_hasp.IsValid() || !_hasp.IsLoggedIn())
            {
                _logger.LogWarning("Hasp 物件無效或未登入");
                return false;
            }

            var encrypted = (byte[])_probeBuffer.Clone();
            var encryptStatus = _hasp.Encrypt(encrypted);
            if (encryptStatus != HaspStatus.StatusOk)
            {
                _logger.LogWarning("Dongle Encrypt 失敗。HaspStatus: {HaspStatus}", encryptStatus);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 登出並釋放 HASP 物件資源。
        /// </summary>
        private void LogoutInternal()
        {
            if (_hasp is null)
            {
                return;
            }

            try
            {
                var logoutStatus = _hasp.Logout();
                if (logoutStatus != HaspStatus.StatusOk)
                {
                    _logger.LogWarning("Dongle Logout 失敗。HaspStatus: {HaspStatus}", logoutStatus);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while logging out HASP session.");
            }
            finally
            {
                _hasp?.Dispose();
                _hasp = null;
            }
        }
    }
}