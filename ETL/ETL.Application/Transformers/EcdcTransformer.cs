using ETL.Application.Interfaces.Cache;
using ETL.Application.Interfaces.Common.Readers;
using ETL.Application.Models.Transformers;
using ETL.Domain.Entities;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace ETL.Application.Transformers
{
    public sealed class EcdcTransformer
    {
        private const int _batchSize = 5000;
        private readonly IBatchReader _batchReader;
        private readonly ICountryCache _countryCache;

        public EcdcTransformer(IBatchReader batchReader,
            ICountryCache countryCache)
        {
            _batchReader = batchReader;
            _countryCache = countryCache;
        }

        public async IAsyncEnumerable<IReadOnlyList<RawCovidCase>> ExecuteAsync(
            string filePath,
            Guid fileId,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var countries = await _countryCache.GetAllAsync(cancellationToken);

            await foreach (var batch in _batchReader.ReadBatchesAsync(filePath, _batchSize, cancellationToken))
            {
                var result = new List<RawCovidCase>(batch.Count);
                var batchId = Guid.NewGuid();
                var batchDate = DateTime.UtcNow;

                foreach (var line in batch)
                {
                    var row = Parse(line);

                    if (row is null)
                        continue;

                    var entity = Enrich(row,
                        fileId,
                        batchId,
                        batchDate,
                        countries);

                    if (entity is null)
                        continue;

                    result.Add(entity);
                }

                yield return result;
            }
        }

        private RawCovidCaseRow? Parse(string[] line)
        {
            if (line == null || line.Length < 10)
                return null;

            if (!DateTime.TryParse(line[0], new CultureInfo("es-ES"), out var date))
                return null;

            return new RawCovidCaseRow
            {
                ReportDate = DateOnly.FromDateTime(date),
                ConfirmedCases = int.TryParse(line[4], out var confirmed) ? confirmed : 0,
                Deaths = int.TryParse(line[5], out var deaths) ? deaths : 0,
                CountryName = line[6],
                Population = int.TryParse(line[9], out var population) ? population : 0
            };
        }

        private RawCovidCase? Enrich(
            RawCovidCaseRow entity,
            Guid fileId,
            Guid batchId,
            DateTime batchDate,
            Dictionary<string, int> countries)
        {
            var normalized = entity.CountryName
                .Trim()
                .Replace(" ", "")
                .Replace("_", "")
                .ToLowerInvariant();

            if (!countries.TryGetValue(normalized, out var countryId))
                return null;

            return new RawCovidCase
            {
                ProcessedFileId = fileId,
                BatchId = batchId,
                BatchDate = batchDate,
                ReportDate = entity.ReportDate,
                ConfirmedCases = entity.ConfirmedCases,
                Deaths = entity.Deaths,
                Population = entity.Population,
                CountryId = countryId
            };
        }
    }
}