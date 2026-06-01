namespace ETL.Infrastructure.Persistence.Initializers
{
    public interface IInitializer
    {
        Task InitializeAsync(CancellationToken cancellationToken = default);
    }
}
