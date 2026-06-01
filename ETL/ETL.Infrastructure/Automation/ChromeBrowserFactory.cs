using OpenQA.Selenium.Chrome;

namespace ETL.Infrastructure.Automation
{
    public class ChromeBrowserFactory : IBrowserFactory
    {
        public IBrowserSession Create(BrowserSettings? settings = null)
        {
            if (settings is null)
            {
                settings = new BrowserSettings();
            }

            var options = new ChromeOptions();

            if (settings.StartMaximized)
            {
                options.AddArgument("--start-maximized");
            }

            if (settings.Headless)
            {
                options.AddArgument("--headless=new");
            }

            if (!string.IsNullOrWhiteSpace(settings.DownloadPath))
            {
                Directory.CreateDirectory(
                    settings.DownloadPath);

                options.AddUserProfilePreference(
                    "download.default_directory",
                    settings.DownloadPath);

                options.AddUserProfilePreference(
                    "download.prompt_for_download",
                    false);

                options.AddUserProfilePreference(
                    "download.directory_upgrade",
                    true);
            }

            var driver = new ChromeDriver(options);
            return new BrowserSession(driver);
        }
    }
}