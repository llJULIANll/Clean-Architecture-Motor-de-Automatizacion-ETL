using ETL.Infrastructure.Scheduling.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace ETL.Infrastructure.Scheduling.Schedulers
{
    public static class EcdcScheduler
    {
        public static IServiceCollection AddEcdcScheduler(this IServiceCollection services)
        {
            services.AddQuartz(q =>
            {
                var jobKey = new JobKey(SchedulerKeys.EcdcJob);

                q.AddJob<EcdcJob>(opts => opts.WithIdentity(jobKey));

                q.AddTrigger(opts => opts
                    .ForJob(jobKey)
                    .WithIdentity(SchedulerKeys.EcdcTrigger)
                    .WithSimpleSchedule(x => x
                        .WithInterval(TimeSpan.FromMinutes(10))
                        .WithMisfireHandlingInstructionNextWithExistingCount()
                        .RepeatForever()));

                var cleanupJobKey = new JobKey(SchedulerKeys.EcdcCleanupJob);

                q.AddJob<EcdcCleanupJob>(opts => opts.WithIdentity(cleanupJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(cleanupJobKey)
                    .WithIdentity(SchedulerKeys.EcdcCleanupTrigger)
                    .WithSimpleSchedule(x => x
                        .WithInterval(TimeSpan.FromSeconds(30))
                        .WithMisfireHandlingInstructionNextWithExistingCount()
                        .RepeatForever()));

                var recoveryJobKey = new JobKey(SchedulerKeys.EcdcRecoveryJob);

                q.AddJob<EcdcRecoveryJob>(opts => opts.WithIdentity(recoveryJobKey));

                q.AddTrigger(opts => opts
                    .ForJob(recoveryJobKey)
                    .WithIdentity(SchedulerKeys.EcdcRecoveryTrigger)
                    .WithSimpleSchedule(x => x
                        .WithInterval(TimeSpan.FromMinutes(1))
                        .WithMisfireHandlingInstructionNextWithExistingCount()
                        .RepeatForever()));
            });

            return services;
        }
    }
}
