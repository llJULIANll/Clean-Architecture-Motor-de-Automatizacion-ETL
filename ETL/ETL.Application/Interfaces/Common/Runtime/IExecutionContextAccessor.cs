namespace ETL.Application.Interfaces.Common.Runtime
{
    using ETL.Application.Common.Runtime;

    public interface IExecutionContextAccessor
    {
        RuntimeExecutionContext? Current { get; set; }
    }
}
