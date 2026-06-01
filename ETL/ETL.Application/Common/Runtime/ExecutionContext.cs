namespace ETL.Application.Common.Runtime
{
    public sealed class RuntimeExecutionContext
    {
        public string Key { get; }
        public Guid ExecutionId { get; }
        public Guid? TargetId { get; }
        public ProcessExecutionType Type { get; }

        public RuntimeExecutionContext(
            string key,
            Guid executionId,
            ProcessExecutionType type,
            Guid? targetId = null)
        {
            Key = key;
            ExecutionId = executionId;
            Type = type;
            TargetId = targetId;
        }
    }
}
