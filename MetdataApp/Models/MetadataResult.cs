namespace MetadataApp.Models
{
    public class MetadataResult
    {
        public Dictionary<string, string> Metadata { get; set; } = new();
        public string FileHash { get; set; } = string.Empty;  // ✅ default to avoid warnings
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
    }
}
