namespace ETL.Domain.Common
{
    public class Entity
    {

    }

    public class Entity<TId> : Entity
    {
        public TId Id { get; set; } = default!;
    }
}