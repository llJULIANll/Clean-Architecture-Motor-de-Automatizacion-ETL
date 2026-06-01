namespace ETL.Infrastructure.Automation
{
    public class BrowserSettings
    {
        public bool Headless { get; set; }
        public bool StartMaximized { get; set; } = true;
        public string? DownloadPath { get; set; }
    }
}
