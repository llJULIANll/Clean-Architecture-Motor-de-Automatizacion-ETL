namespace ETL.Application.Interfaces.Common.WorkspaceStorage
{
    public interface IWorkspaceScope : IAsyncDisposable
    {
        string Path { get; }
    }
}