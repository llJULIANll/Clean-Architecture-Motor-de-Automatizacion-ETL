using ETL.Domain.Entities;

namespace ETL.Application.Interfaces.Providers
{
    public interface IRawCovidCaseProvider
    {
        Task SaveBatchAsync(IReadOnlyCollection<RawCovidCase> batch,
            CancellationToken cancellationToken = default);

        Task DeleteDuplicatesForBatch(Guid processedFileId,
            CancellationToken cancellationToken = default);

        Task UpdatePandemicTimelineForBatch(Guid processedFileId,
            CancellationToken cancellationToken = default);

        Task MergeCovidCasesForBatch(Guid processedFileId,
            CancellationToken cancellationToken = default);

        Task DeleteStagingForBatch(Guid processedFileId,
            CancellationToken cancellationToken = default);
    }
}