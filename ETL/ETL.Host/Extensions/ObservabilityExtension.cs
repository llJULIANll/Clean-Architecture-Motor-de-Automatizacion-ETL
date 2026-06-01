using ETL.Host.Options;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Sinks.OpenTelemetry;
using Serilog.Sinks.SystemConsole.Themes;

namespace ETL.Host.Extensions
{
    public static class ObservabilityExtension
    {
        public static HostApplicationBuilder AddObservability(this HostApplicationBuilder builder)
        {
            var env = builder.Environment;

            var options = builder.Configuration
                .GetSection("Observability")
                .Get<ObservabilityOptions>()
                ?? new ObservabilityOptions();

            var logConfig = new LoggerConfiguration()
                .Enrich.FromLogContext()
                .Enrich.WithProperty("service.name", options.ServiceName)
                .Enrich.WithProperty("service.version", options.ServiceVersion)
                .Enrich.WithProperty("deployment.environment", env.EnvironmentName)

                .WriteTo.Console(
                    theme: AnsiConsoleTheme.Literate,
                    outputTemplate:
                        "{NewLine}" +
                        "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}" +
                        "{SourceContext}{NewLine}" +
                        "{Exception}{NewLine}")

                .WriteTo.File(
                    path: "Log/app-.log",
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] {SourceContext} | {Message}{NewLine}{Exception}");

            if (options.OtlpEnabled)
            {
                AppContext.SetSwitch("OpenTelemetry.Exporter.Otlp.LogRetry", true);

                logConfig.WriteTo.OpenTelemetry(otel =>
                {
                    otel.Endpoint = options.GrafanaOtlp.LogEndpoint;
                    otel.Protocol = OtlpProtocol.HttpProtobuf;
                    otel.Headers = new Dictionary<string, string>
                    {
                        ["Authorization"] = options.GrafanaOtlp.AuthHeader
                            .Replace("Authorization=", "")
                    };

                    otel.ResourceAttributes = new Dictionary<string, object>
                    {
                        ["service.name"] = options.ServiceName,
                        ["service.version"] = options.ServiceVersion,
                        ["deployment.environment"] = env.EnvironmentName
                    };
                });
            }

            Log.Logger = logConfig.CreateLogger();

            builder.Logging.ClearProviders();
            builder.Logging.AddSerilog(dispose: true);

            if (options.OtlpEnabled)
            {
                builder.Services.AddOpenTelemetry()
                    .ConfigureResource(r => r
                        .AddService(options.ServiceName, serviceVersion: options.ServiceVersion)
                        .AddAttributes(new Dictionary<string, object>
                        {
                            ["deployment.environment"] = env.EnvironmentName
                        }))

                    .WithTracing(t => t
                        .AddHttpClientInstrumentation()
                        .AddSqlClientInstrumentation()
                        .AddSource("ETL.Infrastructure")

                        .AddOtlpExporter(o =>
                        {
                            o.Endpoint = new Uri(options.GrafanaOtlp.TraceEndpoint);
                            o.Protocol = OtlpExportProtocol.HttpProtobuf;
                            o.Headers = options.GrafanaOtlp.AuthHeader;
                            o.ExportProcessorType = ExportProcessorType.Batch;
                        }))

                    .WithMetrics(m => m
                        .AddHttpClientInstrumentation()
                        .AddRuntimeInstrumentation()
                        .AddMeter("ETL.Infrastructure")

                        .AddOtlpExporter(o =>
                        {
                            o.Endpoint = new Uri(options.GrafanaOtlp.MetricEndpoint);
                            o.Protocol = OtlpExportProtocol.HttpProtobuf;
                            o.Headers = options.GrafanaOtlp.AuthHeader;
                            o.ExportProcessorType = ExportProcessorType.Batch;
                        }));
            }

            return builder;
        }
    }
}
