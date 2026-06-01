using ETL.Application.Common.Runtime;

namespace ETL.Application.Interfaces.Common.Runtime
{
    public interface IRuntimeScope : IDisposable
    {
        Task TrackAsync(
            string operation,
            Func<ValueTask> action,
            RuntimeTrackOptions? options = null,
            CancellationToken cancellationToken = default);

        Task<T> TrackAsync<T>(
            string operation,
            Func<ValueTask<T>> action,
            RuntimeTrackOptions? options = null,
            CancellationToken cancellationToken = default);

        Task EventAsync(
            ProcessEventType type,
            string message,
            RuntimeTrackOptions? options = null,
            CancellationToken cancellationToken = default);
    }
}
