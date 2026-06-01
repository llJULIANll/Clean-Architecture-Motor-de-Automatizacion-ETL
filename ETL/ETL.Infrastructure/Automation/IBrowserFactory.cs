namespace ETL.Infrastructure.Automation
{
    public interface IBrowserFactory
    {
        IBrowserSession Create(BrowserSettings? settings = null);
    }
}
