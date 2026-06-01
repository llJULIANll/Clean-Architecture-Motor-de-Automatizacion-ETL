using ETL.Application.Common.Runtime;
using ETL.Infrastructure.Persistence;
using ETL.Infrastructure.Persistence.Entities;

namespace ETL.Infrastructure.Common.Runtime
{
    public class ProcessEventProvider
    {
        private readonly TransactionProvider _transaction;

        public ProcessEventProvider(
            TransactionProvider transaction)
        {
            _transaction = transaction;
        }

        public async Task AddAsync(
            Guid executionId,
            ProcessEventType type,
            string message,
            CancellationToken cancellationToken = default)
        {
            await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
            {
                context.Set<ProcessEvent>()
                    .Add(new ProcessEvent
                    {
                        Id = Guid.NewGuid(),
                        ProcessExecutionId = executionId,
                        Type = type.ToString(),
                        Message = message,
                        CreatedAt = DateTime.UtcNow
                    });

            }, cancellationToken: cancellationToken);
        }
    }
}
