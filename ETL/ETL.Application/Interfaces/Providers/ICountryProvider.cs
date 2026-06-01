using ETL.Domain.Entities;

namespace ETL.Application.Interfaces.Providers
{
    public interface ICountryProvider
    {
        Task<List<Country>> GetAllAsync(CancellationToken cancellationToken = default);
    }
}
