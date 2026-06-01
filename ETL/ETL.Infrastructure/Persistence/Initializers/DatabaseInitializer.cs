using ETL.Infrastructure.Persistence.Initializers.Seeds;

namespace ETL.Infrastructure.Persistence.Initializers
{
    public class DatabaseInitializer : IInitializer
    {
        private readonly IEnumerable<ISeed> _seeds;

        public DatabaseInitializer(IEnumerable<ISeed> seeds)
        {
            _seeds = seeds;
        }

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            foreach (var seed in _seeds)
            {
                await seed.RunAsync(cancellationToken);
            }
        }
    }
}
