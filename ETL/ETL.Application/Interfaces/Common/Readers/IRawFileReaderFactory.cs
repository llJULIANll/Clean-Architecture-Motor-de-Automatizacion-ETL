namespace ETL.Application.Interfaces.Common.Readers
{
    public interface IRawFileReaderFactory
    {
        IRawFileReader Resolve(string filePath);
    }
}
