namespace TryDongle.Models.Options
{
    public class LicenseHeartbeatOptions
    {
        public int IntervalSeconds { get; set; } = 5;
        public int MaxStatusAgeSeconds { get; set; } = 15;
    }
}