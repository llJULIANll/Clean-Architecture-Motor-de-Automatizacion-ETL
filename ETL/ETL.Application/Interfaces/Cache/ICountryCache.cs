namespace ETL.Application.Interfaces.Cache
{
    public interface ICountryCache
    {
        Task<Dictionary<string, int>> GetAllAsync(CancellationToken cancellationToken = default);
    }
}
