using ClosedXML.Excel;
using ETL.Application.Interfaces.Common.Readers;
using System.Runtime.CompilerServices;

namespace ETL.Infrastructure.Common.Readers
{
    public sealed class XlsxRawFileReader : IRawFileReader
    {
        public bool CanRead(string extension)
        {
            return extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase);
        }

        public async IAsyncEnumerable<string[]> ReadRowsAsync(
            string filePath,
            bool skipHeader = true,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            using var workbook = new XLWorkbook(filePath);
            var ws = workbook.Worksheet(1);

            var rows = ws.RowsUsed();

            bool first = true;

            foreach (var row in rows)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (skipHeader && first)
                {
                    first = false;
                    continue;
                }

                first = false;

                yield return row.Cells()
                    .Select(c => c.GetString())
                    .ToArray();
            }
        }
    }
}
