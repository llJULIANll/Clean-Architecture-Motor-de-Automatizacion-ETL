using ETL.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ETL.Infrastructure.Persistence.Initializers.Seeds
{
    public class CountrySeed : ISeed
    {
        private readonly AppDbContext _context;

        public CountrySeed(AppDbContext context)
        {
            _context = context;
        }

        public async Task RunAsync(CancellationToken cancellationToken = default)
        {
            if (await _context.Countries.AnyAsync(cancellationToken))
            {
                return;
            }

            var countries = new List<Country>
            {
                new()
                {
                    Code = "DE",
                    Name = "Alemania",
                    CanonicalName = "germany"
                },

                new()
                {
                    Code = "BR",
                    Name = "Brasil",
                    CanonicalName = "brazil"
                },

                new()
                {
                    Code = "CA",
                    Name = "Canadá",
                    CanonicalName = "canada"
                },

                new()
                {
                    Code = "CN",
                    Name = "China",
                    CanonicalName = "china"
                },

                new()
                {
                    Code = "KR",
                    Name = "Corea del Sur",
                    CanonicalName = "southkorea"
                },

                new()
                {
                    Code = "ES",
                    Name = "España",
                    CanonicalName = "spain"
                },

                new()
                {
                    Code = "US",
                    Name = "Estados Unidos",
                    CanonicalName = "unitedstatesofamerica"
                },

                new()
                {
                    Code = "FR",
                    Name = "Francia",
                    CanonicalName = "france"
                },

                new()
                {
                    Code = "IT",
                    Name = "Italia",
                    CanonicalName = "italy"
                },

                new()
                {
                    Code = "JP",
                    Name = "Japón",
                    CanonicalName = "japan"
                },

                new()
                {
                    Code = "MX",
                    Name = "México",
                    CanonicalName = "mexico"
                }
            };

            await _context.Countries.AddRangeAsync(countries, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
