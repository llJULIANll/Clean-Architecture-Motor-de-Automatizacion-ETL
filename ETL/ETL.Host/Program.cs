using ETL.Application;
using ETL.Host.Extensions;
using ETL.Infrastructure;
using Quartz;

var builder = Host.CreateApplicationBuilder(args);

builder.AddObservability();

builder.Services.AddApplication();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddQuartzHostedService(opt =>
{
    opt.WaitForJobsToComplete = true;
});

var host = builder.Build();

await host.RunAppBootstrapper();

host.Run();
