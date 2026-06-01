namespace ETL.Application.Interfaces.Providers
{
    public interface IProcessFileProvider
    {
        Task<bool> ExistsCompletedByHashAsync(string fileHash,
            CancellationToken cancellationToken = default);

        Task<Guid> CreateAsync(
            Guid processExecutionId,
            string fileName,
            string fileHash,
            CancellationToken cancellationToken = default);

        Task<Guid?> GetByExecutionIdAsync(
            Guid processExecutionId,
            CancellationToken cancellationToken = default);

        Task DeleteAndRawDataAsync(
            Guid processedExecutionId,
            CancellationToken cancellationToken = default);

        Task UpdateAsync(
            Guid id,
            int totalRecords,
            CancellationToken cancellationToken = default);
    }
}
