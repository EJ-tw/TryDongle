namespace TryDongle.Services
{
    public interface IUnlockedService
    {
        string GetData();
    }
    public class UnlockedService : IUnlockedService
    {
        public string GetData()
        {
            return "Hello from UnlockedService!";
        }
    }
}