using ETL.Application.Interfaces.Common.WorkspaceStorage;
using Microsoft.Extensions.Logging;

namespace ETL.Infrastructure.Common.WorkspaceStorage
{
    public sealed class WorkspaceMaintenance : IWorkspaceMaintenance
    {
        private readonly ILogger<WorkspaceMaintenance> _logger;
        private readonly string _workspaceRoot;

        public WorkspaceMaintenance(
            ILogger<WorkspaceMaintenance> logger)
        {
            _logger = logger;
            _workspaceRoot = ResolveWorkspaceRoot();
        }

        public Task DeleteAsync(
            string module,
            string instance,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var workspacePath =
                Path.Combine(
                    _workspaceRoot,
                    module,
                    instance);

            try
            {
                if (Directory.Exists(workspacePath))
                {
                    Directory.Delete(
                        workspacePath,
                        recursive: true);

                    _logger.LogInformation(
                        "Workspace deleted: {WorkspacePath}",
                        workspacePath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to delete workspace {WorkspacePath}",
                    workspacePath);
            }

            return Task.CompletedTask;
        }

        public Task CleanupAsync(
            TimeSpan orphanThreshold,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!Directory.Exists(_workspaceRoot))
            {
                return Task.CompletedTask;
            }

            var cutoff =
                DateTime.UtcNow.Subtract(orphanThreshold);

            foreach (var directory in Directory.EnumerateDirectories(
                         _workspaceRoot,
                         "*",
                         SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var lastWriteTime =
                        Directory.GetLastWriteTimeUtc(directory);

                    if (lastWriteTime > cutoff)
                    {
                        continue;
                    }

                    Directory.Delete(
                        directory,
                        recursive: true);

                    _logger.LogInformation(
                        "Residual workspace deleted: {WorkspacePath}",
                        directory);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Failed to cleanup workspace {WorkspacePath}",
                        directory);
                }
            }

            return Task.CompletedTask;
        }

        private static string ResolveWorkspaceRoot()
        {
            var envRoot =
                Environment.GetEnvironmentVariable(
                    "WORKSPACE_ROOT");

            if (!string.IsNullOrWhiteSpace(envRoot))
            {
                return Path.GetFullPath(envRoot);
            }

            var baseDirectory =
                AppContext.BaseDirectory;

            return Path.GetFullPath(
                Path.Combine(
                    baseDirectory,
                    "..",
                    "..",
                    "..",
                    "..",
                    "Workspace"));
        }
    }
}