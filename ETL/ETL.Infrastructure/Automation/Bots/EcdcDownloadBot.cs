using ETL.Application.Interfaces.Automation;
using ETL.Application.Models.Automation;
using ETL.Infrastructure.Automation;
using ETL.Infrastructure.Common.Hashing;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace ETL.Infrastructure.Automation.Bots
{
    public class EcdcDownloadBot : IEcdcDownloaderBot
    {
        private readonly IBrowserFactory _browserFactory;

        private const string _ecdcSite = "https://www.ecdc.europa.eu/en/publications-data/download-todays-data-geographic-distribution-covid-19-cases-worldwide";

        public EcdcDownloadBot(
            IBrowserFactory browserFactory)
        {
            _browserFactory = browserFactory;
        }

        public async Task<EcdcDownloaderOutput> ExecuteAsync(EcdcDownloaderInput input,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using (var browserSession = _browserFactory.Create(new BrowserSettings
            {
                DownloadPath = input.DownloadPath
            }))
            {
                var driver = browserSession.Driver;

                cancellationToken.ThrowIfCancellationRequested();

                var wait = new WebDriverWait(
                    driver,
                    TimeSpan.FromSeconds(30));

                driver.Navigate().GoToUrl(_ecdcSite);

                var downloadLink = wait.Until(d =>
                {
                    var elements = d.FindElements(
                        By.CssSelector("a.btn-link.btn"));

                    return elements.FirstOrDefault(e =>
                        e.Displayed &&
                        e.Enabled);
                });

                cancellationToken.ThrowIfCancellationRequested();

                ((IJavaScriptExecutor)driver)
                    .ExecuteScript(
                        "arguments[0].scrollIntoView({block: 'center'});",
                        downloadLink);

                ((IJavaScriptExecutor)driver)
                    .ExecuteScript(
                        "arguments[0].click();",
                        downloadLink);

                cancellationToken.ThrowIfCancellationRequested();

                var downloadedFile = wait.Until(_ =>
                {
                    var files = Directory.GetFiles(input.DownloadPath, "*.xlsx");

                    var isDownloading = Directory
                        .GetFiles(input.DownloadPath)
                        .Any(f => f.EndsWith(".crdownload"));

                    if (isDownloading)
                        return null;

                    return files
                        .OrderByDescending(File.GetCreationTimeUtc)
                        .FirstOrDefault();
                });

                if (downloadedFile is null)
                    throw new ArgumentNullException("File wasn't downloaded");

                var fileInfo = new FileInfo(downloadedFile);

                return new EcdcDownloaderOutput
                {
                    FileName = fileInfo.Name,
                    FileHash = Hasher.CreateFileHash(fileInfo),
                    FilePath = fileInfo.FullName
                };
            }
        }
    }
}