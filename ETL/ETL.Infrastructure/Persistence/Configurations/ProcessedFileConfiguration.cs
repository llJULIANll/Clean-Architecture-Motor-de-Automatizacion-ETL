using ETL.Domain.Entities;
using ETL.Infrastructure.Persistence.Types;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETL.Infrastructure.Persistence.Configurations
{
    public class ProcessedFileConfiguration : IEntityTypeConfiguration<ProcessedFile>
    {
        public void Configure(EntityTypeBuilder<ProcessedFile> builder)
        {
            builder.ToTable(DbTables.ProcessedFiles, DbSchemas.Audit);

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnType(SqlTypes.UniqueIdentifier)
                .HasDefaultValueSql(SqlDefaults.NewSequentialId)
                .ValueGeneratedOnAdd();

            builder.Property(x => x.ProcessExecutionId)
                .HasColumnType(SqlTypes.UniqueIdentifier)
                .IsRequired();

            builder.Property(x => x.Hash)
                .HasColumnType(SqlTypes.NVarChar(64))
                .HasMaxLength(64);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasColumnType(SqlTypes.NVarChar(255))
                .HasMaxLength(255);

            builder.Property(x => x.TotalRecords)
                .IsRequired()
                .HasColumnType(SqlTypes.Int)
                .HasDefaultValue(0);

            builder.Property(x => x.ImportedAt)
                .IsRequired()
                .HasColumnType(SqlTypes.DateTime2)
                .HasDefaultValueSql(SqlDefaults.SysUtcDateTime)
                .ValueGeneratedOnAdd();

            builder.HasIndex(x => x.ProcessExecutionId);

            builder.HasIndex(x => x.Name);

            builder.HasIndex(x => x.Hash).IsUnique();

            builder.HasIndex(x => x.ImportedAt);
        }
    }
}
