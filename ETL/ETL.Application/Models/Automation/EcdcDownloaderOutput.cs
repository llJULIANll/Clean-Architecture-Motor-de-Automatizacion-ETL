namespace ETL.Application.Models.Automation
{
    public record EcdcDownloaderOutput
    {
        public string FileName { get; set; } = default!;
        public string FileHash { get; set; } = default!;
        public string FilePath { get; set; } = default!;
    }
}
