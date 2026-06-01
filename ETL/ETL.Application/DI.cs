using ETL.Application.Loaders;
using ETL.Application.Services.Ecdc;
using ETL.Application.Transformers;
using Microsoft.Extensions.DependencyInjection;

namespace ETL.Application
{
    public static class DI
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            AddServices(services);

            AddTransformers(services);

            AddLoaders(services);

            return services;
        }

        private static void AddServices(
            IServiceCollection services)
        {
            services.AddScoped<EcdcJobService>();
            services.AddScoped<EcdcCleanupJobService>();
            services.AddScoped<EcdcRecoveryJobService>();
        }

        private static void AddTransformers(
            IServiceCollection services)
        {
            services.AddScoped<EcdcTransformer>();
        }

        private static void AddLoaders(
            IServiceCollection services)
        {
            services.AddScoped<EcdcLoader>();
        }
    }
}