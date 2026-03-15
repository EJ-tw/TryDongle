namespace TryDongle.Models.Options
{
    public class LicenseGateOptions
    {
        public bool Enabled { get; set; } = true;
        public List<string> ProtectedPathPrefixes { get; set; } = ["/Locked"];
    }
}