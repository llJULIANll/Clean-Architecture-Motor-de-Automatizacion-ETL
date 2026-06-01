using ETL.Application.Interfaces;
using ETL.Application.Interfaces.Automation;
using ETL.Application.Interfaces.Cache;
using ETL.Application.Interfaces.Common.Readers;
using ETL.Application.Interfaces.Common.Runtime;
using ETL.Application.Interfaces.Providers;
using ETL.Application.Interfaces.Common.WorkspaceStorage;
using ETL.Infrastructure.Automation;
using ETL.Infrastructure.Automation.Bots;
using ETL.Infrastructure.Cache;
using ETL.Infrastructure.Common.Readers;
using ETL.Infrastructure.Common.Runtime;
using ETL.Infrastructure.Common.WorkspaceStorage;
using ETL.Infrastructure.Persistence;
using ETL.Infrastructure.Persistence.Initializers;
using ETL.Infrastructure.Persistence.Initializers.Seeds;
using ETL.Infrastructure.Persistence.Providers;
using ETL.Infrastructure.Scheduling.Schedulers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ETL.Infrastructure
{
    public static class DI
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            AddPersistence(services, configuration);

            AddRuntime(services);

            AddCaching(services);

            AddReaders(services);

            AddWorkspace(services);

            AddAutomation(services);

            AddSchedulers(services);

            AddExceptionHandling(services);

            AddProviders(services);

            AddBootstrap(services);

            return services;
        }

        private static void AddSchedulers(IServiceCollection services)
        {
            services.AddEcdcScheduler();
        }


        private static void AddPersistence(
            IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddDbContextFactory<AppDbContext>(options =>
            {
                options.UseSqlServer(configuration.GetConnectionString("Default"), sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(15),
                        errorNumbersToAdd: new[] { -2, 1205 }); // Timeout y deadlock
                });
            });

            services.AddScoped<TransactionProvider>();
        }

        private static void AddRuntime(
            IServiceCollection services)
        {
            services.AddSingleton<IExecutionContextAccessor, ExecutionContextAccessor>();

            services.AddScoped<IRuntimeScopeProvider, RuntimeScopeProvider>();

            services.AddScoped<ProcessRuntime>();

            services.AddScoped<ProcessExecutionProvider>();

            services.AddScoped<ProcessEventProvider>();
        }

        private static void AddCaching(
            IServiceCollection services)
        {
            services.AddMemoryCache();

            services.AddScoped<ICountryCache, CountryCache>();
        }

        private static void AddReaders(
            IServiceCollection services)
        {
            services.AddScoped<IBatchReader, BatchReader>();

            services.AddScoped<IRawFileReaderFactory, RawFileReaderFactory>();

            services.AddScoped<IRawFileReader, XlsxRawFileReader>();

            services.AddScoped<IRawFileReader, CsvRawFileReader>();
        }

        private static void AddWorkspace(
            IServiceCollection services)
        {
            services.AddScoped<IWorkspaceScopeProvider, WorkspaceScopeProvider>();
            services.AddScoped<IWorkspaceMaintenance, WorkspaceMaintenance>();
        }

        private static void AddAutomation(
            IServiceCollection services)
        {
            services.AddScoped<IBrowserFactory, ChromeBrowserFactory>();

            services.AddScoped<IEcdcDownloaderBot, EcdcDownloadBot>();
        }

        private static void AddProviders(
            IServiceCollection services)
        {
            services.AddScoped<IProcessFileProvider, ProcessFileProvider>();

            services.AddScoped<IRawCovidCaseProvider, RawCovidCaseProvider>();

            services.AddScoped<ICountryProvider, CountryProvider>();
        }

        private static void AddBootstrap(
            IServiceCollection services)
        {
            services.AddScoped<AppBootstrapper>();

            services.AddScoped<IInitializer, DatabaseInitializer>();

            services.AddScoped<ISeed, CountrySeed>();
        }

        private static void AddExceptionHandling(IServiceCollection services)
        {
            services.AddScoped<IExceptionHandler, ExceptionHandler>();
        }
    }
}