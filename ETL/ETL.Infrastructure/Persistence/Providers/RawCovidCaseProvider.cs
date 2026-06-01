using EFCore.BulkExtensions;
using ETL.Application.Interfaces.Providers;
using ETL.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ETL.Infrastructure.Persistence.Providers
{
    public class RawCovidCaseProvider : IRawCovidCaseProvider
    {
        private readonly TransactionProvider _transactionProvider;

        public RawCovidCaseProvider(TransactionProvider transactionProvider)
        {
            _transactionProvider = transactionProvider;
        }

        public async Task SaveBatchAsync(IReadOnlyCollection<RawCovidCase> batch,
            CancellationToken cancellationToken = default)
        {
            await _transactionProvider.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    var options = new BulkConfig
                    {
                        BatchSize = batch.Count,
                        PreserveInsertOrder = false,
                        SetOutputIdentity = false,
                        UseOptionLoopJoin = false,
                    };

                    await context.BulkInsertAsync(
                        batch,
                        options,
                        cancellationToken: cancellationToken);

                },
                cancellationToken: cancellationToken);
        }

        public async Task DeleteDuplicatesForBatch(Guid processedFileId, CancellationToken cancellationToken = default)
        {
            await _transactionProvider.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    await context.Database.ExecuteSqlInterpolatedAsync(
                        $"EXEC sp_DeleteDuplicateRawCovidCases {processedFileId}",
                        cancellationToken);
                },
                cancellationToken: cancellationToken);
        }

        public async Task UpdatePandemicTimelineForBatch(
            Guid processedFileId,
            CancellationToken cancellationToken = default)
        {
            await _transactionProvider.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    await context.Database.ExecuteSqlInterpolatedAsync(
                        $"EXEC sp_UpdatePandemicTimelineForBatch {processedFileId}",
                        cancellationToken);
                },
                cancellationToken: cancellationToken);
        }

        public async Task DeleteStagingForBatch(Guid processedFileId, CancellationToken cancellationToken = default)
        {
            await _transactionProvider.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    await context.Database.ExecuteSqlInterpolatedAsync(
                        $"EXEC sp_DeleteStagingRawCovidCasesByFileId {processedFileId}",
                        cancellationToken);
                },
                cancellationToken: cancellationToken);
        }

        public async Task MergeCovidCasesForBatch(Guid processedFileId, CancellationToken cancellationToken = default)
        {
            await _transactionProvider.ExecuteAsync(
                 async (context, cancellationToken) =>
                 {
                     await context.Database.ExecuteSqlInterpolatedAsync(
                         $"EXEC sp_MergeCovidCasesBatch {processedFileId}",
                         cancellationToken);
                 },
                 cancellationToken: cancellationToken);
        }
    }
}
