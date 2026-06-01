using ETL.Domain.Common;

namespace ETL.Domain.Entities
{
    public class ProcessedFile : Entity<Guid>
    {
        public required Guid ProcessExecutionId { get; set; }

        public required string Hash { get; set; }

        private string _name = string.Empty;

        public required string Name
        {
            get => _name;
            set => _name = value.Trim();
        }

        private int _totalRecords;

        public int TotalRecords
        {
            get => _totalRecords;
            set => _totalRecords = Math.Max(0, value);
        }

        public DateTime ImportedAt { get; set; } = DateTime.UtcNow;
    }
}
