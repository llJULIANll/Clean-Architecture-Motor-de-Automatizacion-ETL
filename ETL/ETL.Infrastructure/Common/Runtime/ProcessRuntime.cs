using ETL.Application.Common.Helper;
using ETL.Application.Common.Runtime;
using ETL.Application.Interfaces.Common.Runtime;
using Microsoft.Extensions.Logging;

namespace ETL.Infrastructure.Common.Runtime
{
    public class ProcessRuntime
    {
        private readonly ProcessExecutionProvider _provider;

        private readonly ILogger<ProcessRuntime> _logger;

        private readonly IExecutionContextAccessor _contextAccessor;

        public ProcessRuntimeConfiguration Configuration { get; set; } = new();

        public ProcessRuntime(
            ProcessExecutionProvider provider,
            ILogger<ProcessRuntime> logger,
            IExecutionContextAccessor contextAccessor)
        {
            _provider = provider;
            _logger = logger;
            _contextAccessor = contextAccessor;
        }

        public async Task ExecuteAsync(
            string key,
            Func<CancellationToken, Task> action,
            CancellationToken cancellationToken = default)
        {
            await RunProcessingExecutionAsync(
                key,
                ProcessExecutionType.Execute,
                action,
                cancellationToken);
        }

        public async Task RecoverAsync(
            string key,
            Func<CancellationToken, Task> action,
            CancellationToken cancellationToken = default)
        {
            var cutoff = Configuration.EffectiveRecoveryCutoff();

            var hasPendingRecovery =
                await _provider.HasPendingRecoveryAsync(
                    key,
                    cutoff,
                    cancellationToken);

            if (!hasPendingRecovery)
            {
                _logger.LogInformation(
                    "No pending recovery for '{ProcessKey}'",
                    key);

                return;
            }

            await RunProcessingExecutionAsync(
                key,
                ProcessExecutionType.Recovery,
                action,
                cancellationToken);
        }

        public async Task CleanupAsync(
            string key,
            Func<CancellationToken, Task> action,
            CancellationToken cancellationToken = default)
        {
            var cutoff = Configuration.EffectiveCleanupCutoff();

            var targets = await _provider.GetPendingCleanupExecutionsAsync(
                key,
                Configuration.CleanupBatchSize,
                cutoff,
                cancellationToken);

            if (targets.Count == 0)
            {
                _logger.LogInformation(
                    "No pending cleanup targets for '{ProcessKey}'",
                    key);

                return;
            }

            foreach (var target in targets)
            {
                try
                {
                    await RunProcessingExecutionAsync(
                        key,
                        ProcessExecutionType.Cleanup,
                        action,
                        cancellationToken,
                        target.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Cleanup failed for execution '{ExecutionId}'",
                        target.Id);
                }
            }
        }

        private async Task RunProcessingExecutionAsync(
            string key,
            ProcessExecutionType type,
            Func<CancellationToken, Task> action,
            CancellationToken cancellationToken,
            Guid? targetId = null)
        {
            var executionId = Guid.NewGuid();

            var acquired = await _provider.TryAcquireProcessExecutionAsync(
                executionId,
                key,
                type,
                Configuration.ZombieThreshold,
                cancellationToken);

            if (!acquired)
            {
                _logger.LogInformation(
                    "Could not acquire '{ProcessType}' for '{ProcessKey}'",
                    type,
                    key);

                return;
            }

            using var heartbeatFailureCancellation = new CancellationTokenSource();

            using var linkedCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    heartbeatFailureCancellation.Token);

            var executionCancellationToken =
                linkedCancellation.Token;

            var heartbeatTask = Task.CompletedTask;

            try
            {
                var context = new RuntimeExecutionContext(
                    key,
                    executionId,
                    type,
                    targetId);

                _contextAccessor.Current = context;

                if (type.IsCleanup())
                {
                    _logger.LogInformation(
                        "Cleaning execution '{TargetId}'",
                        targetId);
                }
                else
                {
                    _logger.LogInformation(
                        "Starting '{Type}' execution '{ExecutionId}'",
                        type,
                        executionId);
                }

                heartbeatTask = Task.Run(() =>
                    StartHeartbeatLoopAsync(
                        executionId,
                        heartbeatFailureCancellation,
                        executionCancellationToken),
                    CancellationToken.None);

                await action(
                    executionCancellationToken);

                executionCancellationToken.ThrowIfCancellationRequested();

                if (type.IsCleanup())
                {
                    _logger.LogInformation(
                        "Cleanup completed for '{TargetId}'",
                        targetId);
                }
                else
                {
                    _logger.LogInformation(
                        "Execution '{ExecutionId}' finished successfully",
                        executionId);
                }

                if (type.IsCleanup())
                {
                    await _provider.CompleteCleanupExecutionAsync(
                        executionId,
                        targetId!.Value,
                        executionCancellationToken);
                }
                else
                {
                    await _provider.CompleteProcessingExecutionAsync(
                        executionId,
                        key,
                        executionCancellationToken);
                }
            }
            catch (OperationCanceledException)
                when (heartbeatFailureCancellation.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "Execution '{ExecutionId}' canceled due to heartbeat failure",
                    executionId);

                await _provider.FailProcessExecutionAsync(
                    executionId,
                    "HeartbeatFailure",
                    "Heartbeat loop failed",
                    CancellationToken.None);

                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Execution '{ExecutionId}' of type '{Type}' failed for '{ProcessKey}'",
                    executionId,
                    type,
                    key);

                await _provider.FailProcessExecutionAsync(
                    executionId,
                    ex.GetType().Name,
                    ex.Message.Truncate(1000) ?? string.Empty,
                    CancellationToken.None);

                throw;
            }
            finally
            {
                _contextAccessor.Current = null;

                linkedCancellation.Cancel();

                try
                {
                    await heartbeatTask;
                }
                catch (OperationCanceledException)
                {
                }
            }
        }

        private async Task StartHeartbeatLoopAsync(
            Guid executionId,
            CancellationTokenSource heartbeatFailureCancellation,
            CancellationToken cancellationToken)
        {
            try
            {
                using var timer =
                    new PeriodicTimer(Configuration.HeartbeatInterval);

                while (await timer.WaitForNextTickAsync(cancellationToken))
                {
                    await _provider.HeartbeatAsync(
                        executionId,
                        cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Heartbeat loop failed for execution '{ExecutionId}'",
                    executionId);

                heartbeatFailureCancellation.Cancel();
            }
        }
    }
}