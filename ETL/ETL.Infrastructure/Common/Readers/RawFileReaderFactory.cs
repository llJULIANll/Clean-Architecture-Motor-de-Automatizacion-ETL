using ETL.Application.Interfaces.Common.Readers;

namespace ETL.Infrastructure.Common.Readers
{
    public sealed class RawFileReaderFactory : IRawFileReaderFactory
    {
        private readonly IEnumerable<IRawFileReader> _readers;

        public RawFileReaderFactory(IEnumerable<IRawFileReader> readers)
        {
            _readers = readers;
        }

        public IRawFileReader Resolve(string filePath)
        {
            var extension = Path.GetExtension(filePath);

            var reader = _readers.FirstOrDefault(x => x.CanRead(extension));

            if (reader is null)
            {
                throw new NotSupportedException($"No reader found for extension '{extension}'.");
            }

            return reader;
        }
    }
}