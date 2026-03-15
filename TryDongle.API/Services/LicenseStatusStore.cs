namespace TryDongle.Services
{
    public interface ILicenseStatusStore
    {
        /// <summary>
        /// 取得授權狀態快照
        /// </summary>
        /// <returns>授權狀態快照</returns>
        LicenseStatusSnapshot GetSnapshot();
        /// <summary>
        /// 更新授權狀態快照
        /// </summary>
        /// <param name="isValid">授權是否有效</param>
        /// <param name="checkedAtUtc">檢查時間 (UTC)</param>
        void Update(bool isValid, DateTime checkedAtUtc);
    }

    public sealed record LicenseStatusSnapshot(bool IsValid, DateTime? LastCheckedAtUtc);

    public class LicenseStatusStore : ILicenseStatusStore
    {
        private readonly object _syncRoot = new();
        private bool _isValid;
        private DateTime? _lastCheckedAtUtc;

        // <inheritdoc />
        public LicenseStatusSnapshot GetSnapshot()
        {
            lock (_syncRoot)
            {
                return new LicenseStatusSnapshot(_isValid, _lastCheckedAtUtc);
            }
        }

        // <inheritdoc />
        public void Update(bool isValid, DateTime checkedAtUtc)
        {
            lock (_syncRoot)
            {
                _isValid = isValid;
                _lastCheckedAtUtc = checkedAtUtc;
            }
        }
    }
}