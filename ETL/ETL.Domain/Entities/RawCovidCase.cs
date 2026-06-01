using ETL.Domain.Common;

namespace ETL.Domain.Entities
{
    public class RawCovidCase : Entity
    {
        public required Guid ProcessedFileId { get; set; }
        public required Guid BatchId { get; set; }
        public required DateTime BatchDate { get; set; }
        public required DateOnly ReportDate { get; set; }
        public required int CountryId { get; set; }

        private int _confirmedCases;

        public required int ConfirmedCases
        {
            get => _confirmedCases;
            set => _confirmedCases = Math.Max(0, value);
        }

        private int _deaths;

        public required int Deaths
        {
            get => _deaths;
            set => _deaths = Math.Max(0, value);
        }

        private int _population;

        public required int Population
        {
            get => _population;
            set => _population = Math.Max(0, value);
        }


        public int PandemicDay { get; set; }
        public int PandemicWeek { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}