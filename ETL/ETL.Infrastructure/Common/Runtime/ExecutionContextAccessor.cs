using ETL.Application.Common.Runtime;
using ETL.Application.Interfaces.Common.Runtime;

namespace ETL.Infrastructure.Common.Runtime
{
    public sealed class ExecutionContextAccessor : IExecutionContextAccessor
    {
        private static readonly AsyncLocal<RuntimeExecutionContext?> _current = new();

        public RuntimeExecutionContext? Current
        {
            get => _current.Value;
            set => _current.Value = value;
        }
    }
}
