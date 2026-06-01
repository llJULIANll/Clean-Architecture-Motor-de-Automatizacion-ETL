namespace ETL.Application.Interfaces.Automation
{
    public interface IBot
    {
    }

    public interface IBot<TInput> : IBot
    {
        Task ExecuteAsync(TInput input, CancellationToken cancellationToken = default);
    }

    public interface IBot<TOutput, TInput> : IBot
    {
        Task<TOutput> ExecuteAsync(TInput input, CancellationToken cancellationToken = default);
    }
}
