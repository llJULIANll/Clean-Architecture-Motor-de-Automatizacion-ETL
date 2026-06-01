using ETL.Application.Interfaces.Common.Runtime;
using Microsoft.Extensions.Logging;

namespace ETL.Infrastructure.Common.Runtime
{
    public sealed class RuntimeScopeProvider : IRuntimeScopeProvider
    {
        private readonly ILogger<RuntimeScope> _logger;
        private readonly ProcessEventProvider _provider;
        private readonly IExecutionContextAccessor _contextAccessor;

        public RuntimeScopeProvider(
            ILogger<RuntimeScope> logger,
            ProcessEventProvider provider,
            IExecutionContextAccessor contextAccessor)
        {
            _logger = logger;
            _provider = provider;
            _contextAccessor = contextAccessor;
        }

        public IRuntimeScope CreateScope(string name)
        {
            return new RuntimeScope(
                name,
                _logger,
                _provider,
                _contextAccessor);
        }
    }
}