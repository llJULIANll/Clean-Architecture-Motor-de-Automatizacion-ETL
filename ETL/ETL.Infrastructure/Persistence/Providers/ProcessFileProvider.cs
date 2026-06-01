using ETL.Application.Common.Runtime;
using ETL.Application.Interfaces.Providers;
using ETL.Domain.Entities;
using ETL.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ETL.Infrastructure.Persistence.Providers
{
    public class ProcessFileProvider : IProcessFileProvider
    {
        private readonly TransactionProvider _transaction;

        public ProcessFileProvider(TransactionProvider transaction)
        {
            _transaction = transaction;
        }

        public async Task<bool> ExistsCompletedByHashAsync(string fileHash, CancellationToken cancellationToken = default)
        {
            return await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    var query = from pf in context.ProcessedFiles
                                join pe in context.Set<ProcessExecution>()
                                    on pf.ProcessExecutionId equals pe.Id
                                where pf.Hash == fileHash
                                       && pe.Status == ProcessExecutionStatus.Completed.ToString()
                                select pf;

                    return await query.AnyAsync(cancellationToken);
                }, cancellationToken: cancellationToken);
        }

        public async Task<Guid> CreateAsync(
            Guid processExecutionId,
            string fileName,
            string fileHash,
            CancellationToken cancellationToken = default)
        {
            return await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    var processedFile = new ProcessedFile
                    {
                        Id = Guid.NewGuid(),
                        ProcessExecutionId = processExecutionId,
                        Name = fileName,
                        Hash = fileHash,
                        TotalRecords = 0,
                        ImportedAt = DateTime.UtcNow
                    };

                    await context.ProcessedFiles.AddAsync(
                        processedFile,
                        cancellationToken);

                    return processedFile.Id;

                }, cancellationToken: cancellationToken);
        }

        public async Task<Guid?> GetByExecutionIdAsync(
            Guid processExecutionId,
            CancellationToken cancellationToken = default)
        {
            return await _transaction.ExecuteAsync<Guid?>(
                async (context, cancellationToken) =>
                {
                    return await context.ProcessedFiles
                        .Where(x => x.ProcessExecutionId == processExecutionId)
                        .Select(x => (Guid?)x.Id)
                        .FirstOrDefaultAsync(cancellationToken);
                }, cancellationToken: cancellationToken);
        }

        public async Task DeleteAndRawDataAsync(
            Guid processExecutionId,
            CancellationToken cancellationToken = default)
        {
            await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    var processedFile = await context.ProcessedFiles
                        .FirstOrDefaultAsync(x => x.ProcessExecutionId == processExecutionId, cancellationToken);

                    if (processedFile is null)
                        return;

                    await context.Database.ExecuteSqlInterpolatedAsync(
                        $"EXEC sp_DeleteStagingRawCovidCasesByFileId {processedFile.Id}",
                        cancellationToken);

                    context.ProcessedFiles.Remove(processedFile);
                },
                cancellationToken: cancellationToken);
        }

        public async Task UpdateAsync(
            Guid id,
            int totalRecords,
            CancellationToken cancellationToken = default)
        {
            await _transaction.ExecuteAsync(
                async (context, cancellationToken) =>
                {
                    await context.ProcessedFiles
                        .Where(x => x.Id == id)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.TotalRecords, totalRecords),
                            cancellationToken);
                },
                cancellationToken: cancellationToken);
        }
    }
}
