namespace ETL.Application.Services.Ecdc
{
    public sealed class EcdcRecoveryJobService
    {
        private readonly EcdcJobService _jobService;

        public EcdcRecoveryJobService(EcdcJobService jobService)
        {
            _jobService = jobService;
        }

        public async Task ExecuteAsync(
            CancellationToken cancellationToken = default)
        {
            await _jobService.ExecuteAsync(cancellationToken);
        }
    }
}
