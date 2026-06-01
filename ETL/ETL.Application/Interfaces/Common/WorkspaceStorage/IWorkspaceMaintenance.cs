namespace ETL.Application.Interfaces.Common.WorkspaceStorage
{
    public interface IWorkspaceMaintenance
    {
        Task DeleteAsync(
            string module,
            string instance,
            CancellationToken cancellationToken = default);

        Task CleanupAsync(
            TimeSpan orphanThreshold,
            CancellationToken cancellationToken = default);
    }
}