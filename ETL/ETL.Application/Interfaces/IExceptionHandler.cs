namespace ETL.Application.Interfaces
{
    public interface IExceptionHandler
    {
        Task SafeExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
    }
}
