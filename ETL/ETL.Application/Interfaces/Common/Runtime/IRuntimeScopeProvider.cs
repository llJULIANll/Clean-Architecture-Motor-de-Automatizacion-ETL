namespace ETL.Application.Interfaces.Common.Runtime
{
    public interface IRuntimeScopeProvider
    {
        IRuntimeScope CreateScope(string name);
    }
}
