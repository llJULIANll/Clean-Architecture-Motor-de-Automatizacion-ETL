using ETL.Domain.Common;

namespace ETL.Infrastructure.Persistence.Entities
{
    public class ProcessEvent : Entity<Guid>
    {
        public Guid ProcessExecutionId { get; set; }
        public string Type { get; set; } = default!;
        public string Message { get; set; } = default!;
        public DateTime CreatedAt { get; set; }
    }
}
