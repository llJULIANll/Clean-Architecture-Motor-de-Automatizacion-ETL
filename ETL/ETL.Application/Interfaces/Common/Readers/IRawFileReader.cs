namespace ETL.Application.Interfaces.Common.Readers
{
    public interface IRawFileReader
    {
        bool CanRead(string extension);

        IAsyncEnumerable<string[]> ReadRowsAsync(
            string filePath,
            bool skipHeader = true,
            CancellationToken cancellationToken = default);
    }
}