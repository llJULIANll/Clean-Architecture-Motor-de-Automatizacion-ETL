using ETL.Infrastructure.Persistence.Entities;
using ETL.Infrastructure.Persistence.Types;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETL.Infrastructure.Persistence.Configurations.Common
{
    public class ProcessEventConfiguration
        : IEntityTypeConfiguration<ProcessEvent>
    {
        public void Configure(
            EntityTypeBuilder<ProcessEvent> builder)
        {
            builder.ToTable(
                "ProcessEvents",
                DbSchemas.Audit);

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasColumnType(SqlTypes.UniqueIdentifier)
                .ValueGeneratedNever();

            builder.Property(x => x.ProcessExecutionId)
                .IsRequired()
                .HasColumnType(SqlTypes.UniqueIdentifier);

            builder.Property(x => x.Type)
                .IsRequired()
                .HasColumnType(SqlTypes.NVarChar(50))
                .HasMaxLength(50);

            builder.Property(x => x.Message)
                .IsRequired()
                .HasColumnType(SqlTypes.NVarChar(1000))
                .HasMaxLength(1000);

            builder.Property(x => x.CreatedAt)
                .IsRequired()
                .HasColumnType(SqlTypes.DateTime2);

            builder.HasOne<ProcessExecution>()
                .WithMany()
                .HasForeignKey(x => x.ProcessExecutionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => x.ProcessExecutionId);

            builder.HasIndex(x => x.Type);

            builder.HasIndex(x => x.CreatedAt);
        }
    }
}
