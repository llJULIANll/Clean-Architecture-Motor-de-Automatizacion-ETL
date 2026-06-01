using ETL.Infrastructure.Persistence;

namespace ETL.Host.Extensions
{
    public static class AppBootstrapperExtension
    {
        public static async Task<IHost> RunAppBootstrapper(this IHost host)
        {
            using (var scope = host.Services.CreateScope())
            {
                var appLifetime = scope.ServiceProvider.GetRequiredService<IHostApplicationLifetime>();
                var appBootstraper = scope.ServiceProvider.GetRequiredService<AppBootstrapper>();

                await appBootstraper.StartUp(appLifetime.ApplicationStopping);
            }
            return host;
        }
    }
}
