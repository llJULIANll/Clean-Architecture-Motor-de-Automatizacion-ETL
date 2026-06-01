using ETL.Application.Services.Ecdc;
using ETL.Infrastructure.Common.Runtime;
using Quartz;

namespace ETL.Infrastructure.Scheduling.Jobs
{
    [DisallowConcurrentExecution]
    public class EcdcCleanupJob : IJob
    {
        private readonly ProcessRuntime _runtime;
        private readonly EcdcCleanupJobService _service;

        public EcdcCleanupJob(
            ProcessRuntime runtime,
            EcdcCleanupJobService service)
        {
            _runtime = runtime;
            _service = service;
        }

        public async Task Execute(IJobExecutionContext context)
        {
            _runtime.Configuration.HeartbeatInterval = TimeSpan.FromSeconds(30);
            _runtime.Configuration.ZombieThreshold = TimeSpan.FromMinutes(5);

            await _runtime.CleanupAsync(
                nameof(EcdcJobService),
                async cancellationToken =>
                {
                    await _service.ExecuteAsync(cancellationToken);
                },
                context.CancellationToken);
        }
    }
}
