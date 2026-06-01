using ETL.Domain.Entities;
using ETL.Infrastructure.Persistence.Types;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETL.Infrastructure.Persistence.Configurations
{
    public class CountryConfiguration : IEntityTypeConfiguration<Country>
    {
        public void Configure(EntityTypeBuilder<Country> builder)
        {
            builder.ToTable(DbTables.Countries, DbSchemas.Core);

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnType(SqlTypes.SmallInt)
                .UseIdentityColumn(seed: 1, increment: 1)
                .ValueGeneratedOnAdd();

            builder.Property(x => x.Code)
                .IsRequired()
                .HasColumnType(SqlTypes.NVarChar(16))
                .HasMaxLength(10);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasColumnType(SqlTypes.NVarChar(64))
                .HasMaxLength(64);

            builder.Property(x => x.CanonicalName)
                .IsRequired()
                .HasColumnType(SqlTypes.NVarChar(64))
                .HasMaxLength(64);

            builder.Property(x => x.IsActive)
                .IsRequired()
                .HasColumnType(SqlTypes.Bit)
                .HasDefaultValue(SqlDefaults.True);

            builder.Property(x => x.CreatedAt)
                .IsRequired()
                .HasColumnType(SqlTypes.DateTime2)
                .HasDefaultValueSql(SqlDefaults.SysUtcDateTime)
                .ValueGeneratedOnAdd();

            builder.HasIndex(x => x.Code)
                .IsUnique();

            builder.HasIndex(x => x.CanonicalName)
                .IsUnique();
        }
    }
}
