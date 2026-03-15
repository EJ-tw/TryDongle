namespace TryDongle.Models.Options
{
    public class UsbMonitorOption
    {
        public int IntervalSeconds { get; set; } = 2;
        public int RetryCount { get; set; } = 5;
        public int RetryDelayMilliseconds { get; set; } = 1000;
        public int DebounceMilliseconds { get; set; } = 1500;
    }
}