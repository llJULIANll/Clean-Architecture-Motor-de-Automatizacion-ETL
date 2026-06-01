using Microsoft.EntityFrameworkCore;

namespace ETL.Infrastructure.Persistence
{
    public enum TransactionMode
    {
        None,
        Required
    }

    public class TransactionProvider
    {
        private readonly IDbContextFactory<AppDbContext> _factory;

        public TransactionProvider(IDbContextFactory<AppDbContext> factory)
        {
            _factory = factory;
        }

        public Task ExecuteAsync(
            Func<AppDbContext, CancellationToken, Task> action,
            TransactionMode mode = TransactionMode.None,
            CancellationToken cancellationToken = default)
        {
            return ExecuteAsync<object?>(
                async (context, token) =>
                {
                    await action(context, token);
                    return null;
                },
                mode,
                cancellationToken);
        }

        public async Task<T> ExecuteAsync<T>(
            Func<AppDbContext, CancellationToken, Task<T>> action,
            TransactionMode mode = TransactionMode.Required,
            CancellationToken cancellationToken = default)
        {
            await using var context = await _factory.CreateDbContextAsync(cancellationToken);

            if (mode == TransactionMode.Required)
            {
                var strategy = context.Database.CreateExecutionStrategy();

                return await strategy.ExecuteAsync(async innerCancellationToken =>
                {
                    await using var transaction =
                        await context.Database.BeginTransactionAsync(innerCancellationToken);

                    try
                    {
                        var result = await action(context, innerCancellationToken);
                        await context.SaveChangesAsync(innerCancellationToken);
                        await transaction.CommitAsync(innerCancellationToken);
                        return result;
                    }
                    catch (Exception)
                    {
                        try
                        {
                            await transaction.RollbackAsync(innerCancellationToken);
                        }
                        catch
                        {
                        }

                        throw;
                    }
                }, cancellationToken);
            }
            else
            {
                var result = await action(context, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
                return result;
            }
        }
    }
}
