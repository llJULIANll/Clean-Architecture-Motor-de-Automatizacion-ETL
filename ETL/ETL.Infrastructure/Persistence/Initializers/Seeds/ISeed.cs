namespace ETL.Infrastructure.Persistence.Initializers.Seeds
{
    public interface ISeed
    {
        Task RunAsync(CancellationToken cancellationToken = default);
    }
}
