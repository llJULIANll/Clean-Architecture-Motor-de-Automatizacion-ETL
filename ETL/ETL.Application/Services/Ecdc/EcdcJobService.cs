using ETL.Application.Common.Runtime;
using ETL.Application.Interfaces.Automation;
using ETL.Application.Interfaces.Common.Runtime;
using ETL.Application.Interfaces.Common.WorkspaceStorage;
using ETL.Application.Interfaces.Providers;
using ETL.Application.Loaders;
using ETL.Application.Models.Automation;
using ETL.Application.Transformers;

namespace ETL.Application.Services.Ecdc
{
    public sealed class EcdcJobService
    {
        private readonly IWorkspaceScopeProvider _workspaceProvider;
        private readonly IEcdcDownloaderBot _bot;
        private readonly EcdcTransformer _transformer;
        private readonly EcdcLoader _loader;
        private readonly IProcessFileProvider _processFileProvider;
        private readonly IExecutionContextAccessor _contextAccessor;
        private readonly IRuntimeScopeProvider _scopeProvider;

        private RuntimeExecutionContext Context => _contextAccessor.Current!;

        private static readonly RuntimeTrackOptions Persist = new() { 
            EmitTelemetry = true,
            PersistEvent = true 
        };

        public EcdcJobService(
            IEcdcDownloaderBot bot,
            EcdcTransformer transformer,
            EcdcLoader loader,
            IProcessFileProvider processFileProvider,
            IExecutionContextAccessor contextAccessor,
            IRuntimeScopeProvider scopeProvider,
            IWorkspaceScopeProvider workspaceProvider)
        {
            _bot = bot;
            _transformer = transformer;
            _loader = loader;

            _processFileProvider = processFileProvider;

            _contextAccessor = contextAccessor;
            _scopeProvider = scopeProvider;
            _workspaceProvider = workspaceProvider;
        }

        public async Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            using var tracker = _scopeProvider.CreateScope($"{Context.Type} | ECDC ");

            await using var workspace = await _workspaceProvider.CreateScope(Context.Key, Context.ExecutionId.ToString(), cancellationToken);

            var output = await tracker.TrackAsync(
                "Download source file",
                async () => await _bot.ExecuteAsync(
                    new EcdcDownloaderInput { DownloadPath = workspace.Path }, cancellationToken),
                Persist,
                cancellationToken);

            if (await _processFileProvider.ExistsCompletedByHashAsync(output.FileHash, cancellationToken))
            {
                await tracker.EventAsync(
                    ProcessEventType.Warning,
                    $"File '{output.FileName}' was already processed",
                    Persist,
                    cancellationToken);

                return;
            }

            var fileId = await tracker.TrackAsync(
                "Create processed file record",
                async () => await _processFileProvider.CreateAsync(
                    Context.ExecutionId, output.FileName, output.FileHash, cancellationToken),
                Persist,
                cancellationToken);

            var totalRecords = 0;

            await tracker.TrackAsync(
                "Transform and load batches",
                async () =>
                {
                    var batchNumber = 0;

                    await foreach (var batch in _transformer.ExecuteAsync(output.FilePath, fileId, cancellationToken))
                    {
                        await _loader.SaveBatchAsync(batch, cancellationToken);

                        batchNumber++;
                        totalRecords += batch.Count;

                        await tracker.EventAsync(
                            ProcessEventType.Info,
                            $"Processed batch {batchNumber} with {batch.Count} records. Total: {totalRecords}",
                            Persist,
                            cancellationToken);
                    }
                },
                Persist,
                cancellationToken);

            await tracker.TrackAsync(
                "Delete duplicates",
                async () => await _loader.DeleteDuplicatesForBatch(fileId, cancellationToken),
                Persist,
                cancellationToken);

            await tracker.TrackAsync(
                "Update pandemic timeline",
                async () => await _loader.UpdatePandemicTimelineForBatch(fileId, cancellationToken),
                Persist,
                cancellationToken);

            await tracker.TrackAsync(
                "Merge Covid cases",
                async () => await _loader.MergeCovidCasesForBatch(fileId, cancellationToken),
                Persist,
                cancellationToken);

            await _processFileProvider.UpdateAsync(fileId, totalRecords, cancellationToken);

            await tracker.TrackAsync(
                "Clean staging data",
                async () => await _loader.DeleteStagingForBatch(fileId, cancellationToken),
                Persist,
                cancellationToken);
        }
    }
}
