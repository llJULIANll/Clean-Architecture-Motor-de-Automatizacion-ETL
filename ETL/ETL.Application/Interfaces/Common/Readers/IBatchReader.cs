namespace ETL.Application.Interfaces.Common.Readers
{
    public interface IBatchReader
    {
        IAsyncEnumerable<IReadOnlyList<string[]>> ReadBatchesAsync(
            string filePath,
            int batchSize,
            CancellationToken cancellationToken = default);
    }
}