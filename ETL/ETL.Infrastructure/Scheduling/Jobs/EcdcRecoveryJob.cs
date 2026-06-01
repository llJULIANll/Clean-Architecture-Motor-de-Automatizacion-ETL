using ETL.Application.Services.Ecdc;
using ETL.Infrastructure.Common.Runtime;
using Quartz;

namespace ETL.Infrastructure.Scheduling.Jobs
{
    [DisallowConcurrentExecution]
    public class EcdcRecoveryJob : IJob
    {
        private readonly ProcessRuntime _runtime;
        private readonly EcdcRecoveryJobService _service;

        public EcdcRecoveryJob(
            ProcessRuntime runtime,
            EcdcRecoveryJobService service)
        {
            _runtime = runtime;
            _service = service;
        }

        public async Task Execute(IJobExecutionContext context)
        {
            _runtime.Configuration.HeartbeatInterval = TimeSpan.FromSeconds(30);
            _runtime.Configuration.ZombieThreshold = TimeSpan.FromMinutes(10);

            await _runtime.RecoverAsync(
                nameof(EcdcJobService),
                async cancellationToken =>
                {
                    await _service.ExecuteAsync(cancellationToken);
                },
                context.CancellationToken);
        }
    }
}
