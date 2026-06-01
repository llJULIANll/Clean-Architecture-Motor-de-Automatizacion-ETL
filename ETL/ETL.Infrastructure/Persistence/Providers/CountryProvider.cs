using ETL.Application.Interfaces.Providers;
using ETL.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ETL.Infrastructure.Persistence.Providers
{
    public class CountryProvider : ICountryProvider
    {
        private readonly TransactionProvider _transaction;

        public CountryProvider(TransactionProvider transaction)
        {
            _transaction = transaction;
        }

        public async Task<List<Country>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    return await context.Countries
                        .AsNoTracking()
                        .Where(x => x.IsActive)
                        .ToListAsync(cancellationToken);
                }, cancellationToken: cancellationToken);
        }
    }
}
