using ETL.Application.Common.Runtime;
using ETL.Application.Interfaces.Common.Runtime;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace ETL.Infrastructure.Common.Runtime
{
    public sealed class RuntimeScope : IRuntimeScope
    {
        private static readonly ActivitySource ActivitySource = new("ETL.Infrastructure");

        private readonly ILogger<RuntimeScope> _logger;
        private readonly ProcessEventProvider _provider;
        private readonly IExecutionContextAccessor _contextAccessor;

        private readonly Activity? _activity;

        internal RuntimeScope(
            string name,
            ILogger<RuntimeScope> logger,
            ProcessEventProvider provider,
            IExecutionContextAccessor contextAccessor)
        {
            _logger = logger;
            _provider = provider;
            _contextAccessor = contextAccessor;

            _activity = ActivitySource.StartActivity(name);

            ApplyExecutionTags(_activity);
        }

        public void Dispose()
        {
            _activity?.Dispose();
        }

        public Task TrackAsync(
            string operation,
            Func<ValueTask> action,
            RuntimeTrackOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            return TrackAsync<object?>(
                operation,
                async () =>
                {
                    await action();
                    return null;
                },
                options,
                cancellationToken);
        }

        public async Task<T> TrackAsync<T>(
            string operation,
            Func<ValueTask<T>> action,
            RuntimeTrackOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            options ??= new RuntimeTrackOptions();

            Activity? activity = null;

            if (options.EmitTelemetry)
            {
                activity = ActivitySource.StartActivity(operation);

                ApplyExecutionTags(activity);

                if (options.Tags is not null)
                {
                    foreach (var tag in options.Tags)
                    {
                        activity?.SetTag(tag.Key, tag.Value);
                    }
                }
            }

            Stopwatch? stopwatch = null;

            if (options.MeasureDuration)
            {
                stopwatch = Stopwatch.StartNew();
            }

            try
            {
                if (options.EmitLog)
                {
                    _logger.LogInformation(
                        "Started operation {Operation}",
                        operation);
                }

                await PersistEventAsync(
                    ProcessEventType.Info,
                    $"Started '{operation}'",
                    options,
                    cancellationToken);

                var result = await action();

                stopwatch?.Stop();

                var duration =
                    stopwatch?.Elapsed.TotalMilliseconds;

                if (activity is not null)
                {
                    activity.SetStatus(ActivityStatusCode.Ok);

                    if (duration.HasValue)
                    {
                        activity.SetTag(
                            "duration.ms",
                            duration.Value);
                    }

                    activity.AddEvent(
                        new ActivityEvent("Completed"));
                }

                if (options.EmitLog)
                {
                    _logger.LogInformation(
                        "Completed operation {Operation} in {Duration} ms",
                        operation,
                        duration);
                }

                return result;
            }
            catch (Exception ex)
            {
                if (activity is not null)
                {
                    activity.SetStatus(
                        ActivityStatusCode.Error,
                        ex.Message);

                    activity.AddEvent(
                        new ActivityEvent(
                            "Exception",
                            tags: new ActivityTagsCollection
                            {
                                ["exception.message"] = ex.Message
                            }));
                }

                if (options.EmitLog)
                {
                    _logger.LogError(
                        ex,
                        "Operation {Operation} failed",
                        operation);
                }

                throw;
            }
            finally
            {
                activity?.Dispose();
            }
        }

        public async Task EventAsync(
            ProcessEventType type,
            string message,
            RuntimeTrackOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            options ??= new RuntimeTrackOptions();

            if (options.EmitLog)
            {
                switch (type)
                {
                    case ProcessEventType.Info:
                        _logger.LogInformation("{Message}", message);
                        break;

                    case ProcessEventType.Warning:
                        _logger.LogWarning("{Message}", message);
                        break;

                    case ProcessEventType.Error:
                        _logger.LogError("{Message}", message);
                        break;

                    case ProcessEventType.Heartbeat:
                        _logger.LogDebug("{Message}", message);
                        break;
                }
            }

            if (options.EmitTelemetry)
            {
                _activity?.AddEvent(
                    new ActivityEvent(message));
            }

            await PersistEventAsync(
                type,
                message,
                options,
                cancellationToken);
        }

        private async Task PersistEventAsync(
            ProcessEventType type,
            string message,
            RuntimeTrackOptions options,
            CancellationToken cancellationToken)
        {
            if (!options.PersistEvent)
            {
                return;
            }

            var execution = _contextAccessor.Current;

            if (execution is null)
            {
                return;
            }

            await _provider.AddAsync(
                execution.ExecutionId,
                type,
                message,
                cancellationToken);
        }

        private void ApplyExecutionTags(Activity? activity)
        {
            if (activity is null)
            {
                return;
            }

            var execution = _contextAccessor.Current;

            if (execution is null)
            {
                return;
            }

            activity.SetTag(
                "execution.id",
                execution.ExecutionId);

            activity.SetTag(
                "job.key",
                execution.Key);

            if (execution.TargetId.HasValue)
            {
                activity.SetTag(
                    "target.id",
                    execution.TargetId.Value);
            }
        }
    }
}