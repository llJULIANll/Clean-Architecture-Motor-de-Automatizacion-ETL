using ETL.Infrastructure.Persistence.Initializers;

namespace ETL.Infrastructure.Persistence
{
    public class AppBootstrapper
    {
        private readonly IEnumerable<IInitializer> _initializers;

        public AppBootstrapper(IEnumerable<IInitializer> initializers)
        {
            _initializers = initializers;
        }

        public async Task StartUp(CancellationToken cancellationToken = default)
        {
            foreach (var initializer in _initializers)
            {
                await initializer.InitializeAsync(cancellationToken);
            }
        }
    }
}
