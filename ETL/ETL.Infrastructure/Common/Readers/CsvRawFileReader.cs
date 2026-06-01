using ETL.Application.Interfaces.Common.Readers;
using System.Runtime.CompilerServices;

namespace ETL.Infrastructure.Common.Readers
{
    public sealed class CsvRawFileReader
        : IRawFileReader
    {
        public bool CanRead(string extension)
        {
            return extension.Equals(".csv", StringComparison.OrdinalIgnoreCase);
        }

        public async IAsyncEnumerable<string[]> ReadRowsAsync(
            string filePath,
            bool skipHeader = true,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            using var reader = new StreamReader(filePath);

            if (skipHeader)
            {
                await reader.ReadLineAsync(cancellationToken);
            }

            string? line;

            while ((line = await reader.ReadLineAsync(cancellationToken)) is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();

                yield return line.Split(',');
            }
        }
    }
}