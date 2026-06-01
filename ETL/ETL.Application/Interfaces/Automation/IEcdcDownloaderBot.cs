using ETL.Application.Models.Automation;

namespace ETL.Application.Interfaces.Automation
{
    public interface IEcdcDownloaderBot : IBot<EcdcDownloaderOutput, EcdcDownloaderInput>
    {
    }
}
