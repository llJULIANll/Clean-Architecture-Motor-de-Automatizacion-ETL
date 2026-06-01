using ETL.Application.Common.Runtime;
using ETL.Infrastructure.Persistence;
using ETL.Infrastructure.Persistence.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ETL.Infrastructure.Common.Runtime
{
    public class ProcessExecutionProvider
    {
        private readonly TransactionProvider _transaction;

        public ProcessExecutionProvider(TransactionProvider transaction)
        {
            _transaction = transaction;
        }

        public async Task<bool> TryAcquireProcessExecutionAsync(
            Guid executionId,
            string key,
            ProcessExecutionType type,
            TimeSpan zombieThreshold,
            CancellationToken cancellationToken)
        {
            var utcNow = DateTime.UtcNow;
            var zombieDate = utcNow - zombieThreshold;

            try
            {
                await _transaction.ExecuteAsync(
                    async (context, cancellationToken) =>
                    {
                        await context.Set<ProcessExecution>()
                            .Where(x =>
                                x.Key == key
                                && x.Status == ProcessExecutionStatus.Running.ToString()
                                && x.HeartbeatAt != null && x.HeartbeatAt < zombieDate
                                && ((type.IsProcessing() && (
                                        x.Type == ProcessExecutionType.Execute.ToString() ||
                                        x.Type == ProcessExecutionType.Recovery.ToString())) ||
                                    (type.IsCleanup()
                                        && x.Type == ProcessExecutionType.Cleanup.ToString())))
                            .ExecuteUpdateAsync(setters => setters
                                .SetProperty(x => x.Status, ProcessExecutionStatus.Failed.ToString())
                                .SetProperty(x => x.CompletedAt, utcNow)
                                .SetProperty(x => x.HeartbeatAt, (DateTime?) null)
                                .SetProperty(x => x.ErrorType, "Zombie")
                                .SetProperty(x => x.ErrorMessage, "Heartbeat timeout exceeded"), cancellationToken);

                        context.Set<ProcessExecution>().Add(new ProcessExecution
                        {
                            Id = executionId,
                            Key = key,
                            Type = type.ToString(),
                            Status = ProcessExecutionStatus.Running.ToString(),
                            StartedAt = utcNow,
                            HeartbeatAt = utcNow
                        });
                    },
                    mode: TransactionMode.Required,
                    cancellationToken: cancellationToken);

                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && 
                (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                return false;
            }
        }

        public async Task CompleteProcessingExecutionAsync(
            Guid executionId,
            string key,
            CancellationToken cancellationToken)
        {
            var utcNow = DateTime.UtcNow;

            await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    await context.Set<ProcessExecution>()
                        .Where(x => 
                            x.Id == executionId && 
                            x.Status == ProcessExecutionStatus.Running.ToString())
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.Status, ProcessExecutionStatus.Completed.ToString())
                            .SetProperty(x => x.CompletedAt, utcNow)
                            .SetProperty(x => x.HeartbeatAt, (DateTime?) null), cancellationToken);

                    await context.Set<ProcessExecution>()
                        .Where(x => 
                            x.Key == key && 
                            x.Status == ProcessExecutionStatus.Failed.ToString() && 
                            (x.Type == ProcessExecutionType.Execute.ToString() || x.Type == ProcessExecutionType.Recovery.ToString()) &&
                            x.RecoveredByExecutionId == null 
                            && x.Id != executionId)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.RecoveredByExecutionId, executionId), cancellationToken);
                },
                mode: TransactionMode.Required,
                cancellationToken: cancellationToken);
        }

        public async Task CompleteCleanupExecutionAsync(
            Guid cleanupExecutionId,
            Guid targetExecutionId,
            CancellationToken cancellationToken)
        {
            var utcNow = DateTime.UtcNow;

            await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    await context.Set<ProcessExecution>()
                        .Where(x => 
                            x.Id == cleanupExecutionId && 
                            x.Status == ProcessExecutionStatus.Running.ToString())
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.Status, ProcessExecutionStatus.Completed.ToString())
                            .SetProperty(x => x.CompletedAt, utcNow)
                            .SetProperty(x => x.HeartbeatAt, (DateTime?) null), cancellationToken);

                    await context.Set<ProcessExecution>()
                        .Where(x => 
                            x.Id == targetExecutionId && 
                            x.Status == ProcessExecutionStatus.Failed.ToString() &&
                            x.CleanedByExecutionId == null)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.CleanedByExecutionId, cleanupExecutionId), cancellationToken);
                },
                mode: TransactionMode.Required,
                cancellationToken: cancellationToken);
        }

        public async Task FailProcessExecutionAsync(
            Guid executionId,
            string errorType,
            string errorMessage,
            CancellationToken cancellationToken)
        {
            var utcNow = DateTime.UtcNow;

            await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    await context.Set<ProcessExecution>()
                        .Where(x => 
                            x.Id == executionId && 
                            x.Status == ProcessExecutionStatus.Running.ToString())
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.Status, ProcessExecutionStatus.Failed.ToString())
                            .SetProperty(x => x.CompletedAt, utcNow)
                            .SetProperty(x => x.HeartbeatAt, (DateTime?)null)
                            .SetProperty(x => x.ErrorType, errorType)
                            .SetProperty(x => x.ErrorMessage, errorMessage), cancellationToken);
                },
                cancellationToken: cancellationToken);
        }

        public async Task<IReadOnlyList<ProcessExecution>> GetPendingCleanupExecutionsAsync(
            string key,
            int batchSize,
            DateTime cutoff,
            CancellationToken cancellationToken)
        {
            return await _transaction.ExecuteAsync<IReadOnlyList<ProcessExecution>>(
                async (context, cancellationToken) =>
                {
                    return await context.Set<ProcessExecution>()
                        .Where(x => 
                            x.Key == key &&
                            x.Status == ProcessExecutionStatus.Failed.ToString() && 
                            (x.Type == ProcessExecutionType.Execute.ToString() || x.Type == ProcessExecutionType.Recovery.ToString()) && 
                            x.CleanedByExecutionId == null &&
                            x.StartedAt >= cutoff)
                        .OrderBy(x => x.StartedAt)
                        .Take(batchSize)
                        .ToListAsync(cancellationToken);
                },
                cancellationToken: cancellationToken);
        }

        public async Task<bool> HasPendingRecoveryAsync(
            string key,
            DateTime cutoff,
            CancellationToken cancellationToken)
        {
            return await _transaction.ExecuteAsync<bool>(
                async (context, cancellationToken) =>
                {
                    return await context.Set<ProcessExecution>()
                        .AnyAsync(x =>
                            x.Key == key && 
                            x.Status == ProcessExecutionStatus.Failed.ToString() && 
                            (x.Type == ProcessExecutionType.Execute.ToString() || x.Type == ProcessExecutionType.Recovery.ToString()) &&
                            x.CleanedByExecutionId != null &&
                            x.RecoveredByExecutionId == null &&
                            x.StartedAt >= cutoff, cancellationToken);
                },
                cancellationToken: cancellationToken);
        }

        public async Task HeartbeatAsync(
            Guid executionId,
            CancellationToken cancellationToken = default)
        {
            await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    await context.Set<ProcessExecution>()
                        .Where(x => 
                            x.Id == executionId && 
                            x.Status == ProcessExecutionStatus.Running.ToString())
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.HeartbeatAt, DateTime.UtcNow), cancellationToken);
                },
                cancellationToken: cancellationToken);
        }
    }
}
