using ETL.Domain.Common;

namespace ETL.Domain.Entities
{
    public class Country : Entity<int>
    {
        private string _code = string.Empty;

        public required string Code
        {
            get => _code;
            set => _code = value.Trim().ToUpperInvariant();
        }


        private string _name = string.Empty;

        public required string Name
        {
            get => _name;
            set => _name = value.Trim();
        }


        private string _canonicalName = string.Empty;

        public required string CanonicalName
        {
            get => _canonicalName;
            set => _canonicalName = value
                .Trim()
                .Replace(" ", string.Empty)
                .ToLowerInvariant();
        }


        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
    }
}