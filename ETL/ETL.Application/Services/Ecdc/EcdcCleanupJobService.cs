using ETL.Application.Common.Runtime;
using ETL.Application.Interfaces.Common.Runtime;
using ETL.Application.Interfaces.Common.WorkspaceStorage;
using ETL.Application.Interfaces.Providers;

namespace ETL.Application.Services.Ecdc
{
    public sealed class EcdcCleanupJobService
    {
        private readonly IWorkspaceMaintenance _workspaceMaintenance;
        private readonly IProcessFileProvider _processFileProvider;
        private readonly IExecutionContextAccessor _contextAccessor;
        private readonly IRuntimeScopeProvider _scopeProvider;

        private RuntimeExecutionContext Context => _contextAccessor.Current!;

        private static readonly RuntimeTrackOptions Persist = new() { 
            EmitTelemetry = true,
            PersistEvent = true 
        };

        public EcdcCleanupJobService(
            IWorkspaceMaintenance workspaceMaintenance,
            IProcessFileProvider processFileProvider,
            IExecutionContextAccessor contextAccessor,
            IRuntimeScopeProvider scopeProvider)
        {
            _workspaceMaintenance = workspaceMaintenance;
            _processFileProvider = processFileProvider;
            _contextAccessor = contextAccessor;
            _scopeProvider = scopeProvider;
        }

        public async Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            using var tracker = _scopeProvider.CreateScope($"{Context.Type} | ECDC ");

            if (!Context.TargetId.HasValue)
            {
                await tracker.EventAsync(
                    ProcessEventType.Warning,
                    "No target execution id provided for cleanup",
                    Persist,
                    cancellationToken);

                return;
            }

            var targetId = Context.TargetId.Value;

            await _workspaceMaintenance.DeleteAsync(Context.Key, targetId.ToString(), cancellationToken);

            await tracker.TrackAsync(
                "Clean up processed file and staging data",
                async () =>
                {
                    await _processFileProvider.DeleteAndRawDataAsync(targetId, cancellationToken);
                },
                Persist,
                cancellationToken);
        }
    }
}
