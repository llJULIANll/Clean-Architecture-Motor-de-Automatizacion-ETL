namespace ETL.Application.Common.Runtime
{
    public enum ProcessExecutionType
    {
        Execute,
        Cleanup,
        Recovery
    }

    public static class ProcessExecutionTypeExtensions
    {
        public static bool IsProcessing(this ProcessExecutionType type)
        {
            return type is
                ProcessExecutionType.Execute or
                ProcessExecutionType.Recovery;
        }

        public static bool IsCleanup(this ProcessExecutionType type)
        {
            return type == ProcessExecutionType.Cleanup;
        }
    }
}