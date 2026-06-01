using OpenQA.Selenium;

namespace ETL.Infrastructure.Automation
{
    public class BrowserSession : IBrowserSession
    {
        public IWebDriver Driver { get; }

        public BrowserSession(IWebDriver driver)
        {
            Driver = driver;
        }

        public void Dispose()
        {
            Driver.Quit();
        }
    }
}
