using ETL.Application.Services.Ecdc;
using ETL.Infrastructure.Common.Runtime;
using Quartz;

namespace ETL.Infrastructure.Scheduling.Jobs
{
    [DisallowConcurrentExecution]
    public class EcdcJob : IJob
    {
        private readonly ProcessRuntime _runtime;
        private readonly EcdcJobService _service;

        public EcdcJob(
            ProcessRuntime runtime,
            EcdcJobService service)
        {
            _runtime = runtime;
            _service = service;
        }

        public async Task Execute(IJobExecutionContext context)
        {
            _runtime.Configuration.HeartbeatInterval = TimeSpan.FromSeconds(30);
            _runtime.Configuration.ZombieThreshold = TimeSpan.FromMinutes(10);

            await _runtime.ExecuteAsync(
                nameof(EcdcJobService),
                async cancellationToken =>
                {
                    await _service.ExecuteAsync(cancellationToken);
                },
                context.CancellationToken);
        }
    }
}
