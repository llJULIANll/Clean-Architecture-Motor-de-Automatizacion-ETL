using ETL.Application.Interfaces.Common.Readers;
using System.Runtime.CompilerServices;

namespace ETL.Infrastructure.Common.Readers
{
    public sealed class BatchReader : IBatchReader
    {
        private readonly IRawFileReaderFactory _factory;

        public BatchReader(
            IRawFileReaderFactory factory)
        {
            _factory = factory;
        }

        public async IAsyncEnumerable<IReadOnlyList<string[]>> ReadBatchesAsync(
            string filePath,
            int batchSize,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var reader = _factory.Resolve(filePath);

            var batch = new List<string[]>(batchSize);

            await foreach (var row in reader.ReadRowsAsync(
                filePath,
                skipHeader: true,
                cancellationToken))
            {
                batch.Add(row);

                if (batch.Count >= batchSize)
                {
                    yield return batch;

                    batch = new List<string[]>(batchSize);
                }
            }

            if (batch.Count > 0)
            {
                yield return batch;
            }
        }
    }
}