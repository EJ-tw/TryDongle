namespace TryDongle.Services
{
    public interface ILockedService
    {
        string GetData();
    }
    public class LockedService : ILockedService
    {
        public string GetData()
        {
            return "Hello from LockedService!";
        }
    }
}