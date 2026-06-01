using ETL.Application.Interfaces.Common.WorkspaceStorage;
using Microsoft.Extensions.Logging;

namespace ETL.Infrastructure.Common.WorkspaceStorage
{
    public sealed class WorkspaceScope : IWorkspaceScope
    {
        private readonly ILogger<WorkspaceScope> _logger;

        public string Path { get; }

        internal WorkspaceScope(
            string path,
            ILogger<WorkspaceScope> logger)
        {
            Path = path;
            _logger = logger;
        }

        public ValueTask DisposeAsync()
        {
            try
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, recursive: true);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to delete workspace {WorkspacePath}",
                    Path);
            }

            return ValueTask.CompletedTask;
        }
    }
}