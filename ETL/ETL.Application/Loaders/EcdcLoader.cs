using ETL.Application.Interfaces.Providers;
using ETL.Domain.Entities;

namespace ETL.Application.Loaders
{
    public class EcdcLoader
    {
        private readonly IRawCovidCaseProvider _rawCovidCaseProvider;

        public EcdcLoader(IRawCovidCaseProvider rawCovidCaseProvider)
        {
            _rawCovidCaseProvider = rawCovidCaseProvider;
        }

        public async Task SaveBatchAsync(IReadOnlyCollection<RawCovidCase> batch,
            CancellationToken cancellationToken = default)
        {
            await _rawCovidCaseProvider.SaveBatchAsync(batch, cancellationToken);
        }

        public async Task DeleteDuplicatesForBatch(Guid processedFileId,
          CancellationToken cancellationToken = default)
        {
            await _rawCovidCaseProvider.DeleteDuplicatesForBatch(processedFileId, cancellationToken);
        }

        public async Task UpdatePandemicTimelineForBatch(Guid processedFileId,
          CancellationToken cancellationToken = default)
        {
            await _rawCovidCaseProvider.UpdatePandemicTimelineForBatch(processedFileId, cancellationToken);
        }

        public async Task MergeCovidCasesForBatch(Guid processedFileId,
          CancellationToken cancellationToken = default)
        {
            await _rawCovidCaseProvider.MergeCovidCasesForBatch(processedFileId, cancellationToken);
        }

        public async Task DeleteStagingForBatch(Guid processedFileId,
          CancellationToken cancellationToken = default)
        {
            await _rawCovidCaseProvider.DeleteStagingForBatch(processedFileId, cancellationToken);
        }
    }
}
