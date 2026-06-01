using ETL.Domain.Common;

namespace ETL.Infrastructure.Persistence.Entities
{
    public class ProcessExecution: Entity<Guid>
    {
        public string Key { get; set; } = default!;
        public string Type { get; set; } = default!;
        public string Status { get; set; } = default!;
        public DateTime StartedAt { get; set; }
        public DateTime? HeartbeatAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public Guid? CleanedByExecutionId { get; set; }
        public Guid? RecoveredByExecutionId { get; set; }
        public string? ErrorType { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
