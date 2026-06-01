using ETL.Application.Interfaces.Cache;
using ETL.Application.Interfaces.Providers;
using Microsoft.Extensions.Caching.Memory;

namespace ETL.Infrastructure.Cache
{
    public class CountryCache : ICountryCache
    {
        private readonly IMemoryCache _cache;
        private readonly ICountryProvider _countryProvider;
        public CountryCache(IMemoryCache cache,
            ICountryProvider countryProvider)
        {
            _cache = cache;
            _countryProvider = countryProvider;
        }

        public async Task<Dictionary<string, int>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return (await _cache.GetOrCreateAsync(
                CacheKeys.Countries,
                async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(5);

                    var countries = await _countryProvider.GetAllAsync(CancellationToken.None);

                    if (countries.Count == 0)
                    {
                        throw new InvalidOperationException("No countries configured");
                    }

                    return countries.ToDictionary(
                        x => x.CanonicalName,
                        x => x.Id);
                }))!;
        }
    }
}
