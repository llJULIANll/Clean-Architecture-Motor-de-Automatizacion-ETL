namespace ETL.Application.Models.Automation
{
    public record EcdcDownloaderInput
    {
        public string DownloadPath { get; set; } = default!;
    }
}
