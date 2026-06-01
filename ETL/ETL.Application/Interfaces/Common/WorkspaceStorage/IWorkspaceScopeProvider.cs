namespace ETL.Application.Interfaces.Common.WorkspaceStorage
{
    public interface IWorkspaceScopeProvider
    {
        Task<IWorkspaceScope> CreateScope(
            string module,
            string instance,
            CancellationToken cancellationToken = default);
    }
}