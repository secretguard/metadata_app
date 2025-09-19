namespace MetadataApp.Models
{
    public class CompareViewModel
    {
        public MetadataResult? Original { get; set; }
        public MetadataResult? Cleaned { get; set; }
        public string? CleanedBase64 { get; set; }
        public string? FileName { get; set; }
        public string? CleanedHash { get; set; }
    }
}
