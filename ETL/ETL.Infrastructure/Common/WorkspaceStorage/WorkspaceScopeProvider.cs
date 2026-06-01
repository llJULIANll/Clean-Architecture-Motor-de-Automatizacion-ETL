using ETL.Application.Interfaces.Common.WorkspaceStorage;
using Microsoft.Extensions.Logging;

namespace ETL.Infrastructure.Common.WorkspaceStorage
{
    public sealed class WorkspaceScopeProvider : IWorkspaceScopeProvider
    {
        private readonly ILogger<WorkspaceScope> _logger;
        private readonly string _workspaceRoot;

        public WorkspaceScopeProvider(
            ILogger<WorkspaceScope> logger)
        {
            _logger = logger;
            _workspaceRoot = ResolveWorkspaceRoot();
        }

        public Task<IWorkspaceScope> CreateScope(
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

            Directory.CreateDirectory(workspacePath);

            return Task.FromResult<IWorkspaceScope>(
                new WorkspaceScope(
                    workspacePath,
                    _logger));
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