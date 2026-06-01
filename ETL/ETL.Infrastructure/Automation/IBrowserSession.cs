using OpenQA.Selenium;

namespace ETL.Infrastructure.Automation
{
    public interface IBrowserSession : IDisposable
    {
        IWebDriver Driver { get; }
    }
}