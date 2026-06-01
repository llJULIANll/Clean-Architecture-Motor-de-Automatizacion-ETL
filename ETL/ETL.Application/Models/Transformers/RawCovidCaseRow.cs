namespace ETL.Application.Models.Transformers
{
    public sealed class RawCovidCaseRow
    {
        public required string CountryName { get; init; }
        public required DateOnly ReportDate { get; init; }
        public required int ConfirmedCases { get; init; }
        public required int Deaths { get; init; }
        public required int Population { get; init; }
    }
}
