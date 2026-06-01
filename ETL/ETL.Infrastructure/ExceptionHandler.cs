using ETL.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace ETL.Infrastructure
{
    public class ExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<ExceptionHandler> _logger;

        public ExceptionHandler(ILogger<ExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async Task SafeExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
        {
            try
            {
                await action(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Safe execution caught exception");
            }
        }
    }
}
