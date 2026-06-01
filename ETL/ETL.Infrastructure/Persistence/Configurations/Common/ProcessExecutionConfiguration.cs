using ETL.Application.Common.Runtime;
using ETL.Infrastructure.Persistence.Entities;
using ETL.Infrastructure.Persistence.Types;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETL.Infrastructure.Persistence.Configurations.Common
{
    public class ProcessExecutionConfiguration
        : IEntityTypeConfiguration<ProcessExecution>
{
    public void Configure(EntityTypeBuilder<ProcessExecution> builder)
    {
        builder.ToTable("ProcessExecutions", DbSchemas.Audit);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnType(SqlTypes.UniqueIdentifier)
            .ValueGeneratedNever();

        builder.Property(x => x.Key)
            .IsRequired()
            .HasColumnType(SqlTypes.NVarChar(200))
            .HasMaxLength(200);

        builder.Property(x => x.Type)
            .IsRequired()
            .HasColumnType(SqlTypes.NVarChar(50))
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasColumnType(SqlTypes.NVarChar(50))
            .HasMaxLength(50);

        builder.Property(x => x.StartedAt)
            .IsRequired()
            .HasColumnType(SqlTypes.DateTime2);

        builder.Property(x => x.HeartbeatAt)
            .HasColumnType(SqlTypes.DateTime2);

        builder.Property(x => x.CompletedAt)
            .HasColumnType(SqlTypes.DateTime2);

        builder.Property(x => x.CleanedByExecutionId)
            .HasColumnType(SqlTypes.UniqueIdentifier);

        builder.Property(x => x.RecoveredByExecutionId)
            .HasColumnType(SqlTypes.UniqueIdentifier);

        builder.Property(x => x.ErrorType)
            .HasColumnType(SqlTypes.NVarChar(100))
            .HasMaxLength(100);

        builder.Property(x => x.ErrorMessage)
            .HasColumnType(SqlTypes.NVarChar(1000))
            .HasMaxLength(1000);

        builder.HasIndex(x => new { x.Key, x.Status, x.Type });

        builder.HasIndex(x => new { x.Key, x.Status, x.HeartbeatAt });

        builder.HasIndex(x => new
        {
            x.Key,
            x.Status,
            x.RecoveredByExecutionId
        });

        builder.HasIndex(x => new
        {
            x.Key,
            x.Status,
            x.CleanedByExecutionId
        });

        builder.HasIndex(x => new { x.Key, x.Type })
            .IsUnique()
            .HasFilter($@"
                [Status] = '{ProcessExecutionStatus.Running}'
                AND [Type] IN (
                    '{ProcessExecutionType.Execute}',
                    '{ProcessExecutionType.Recovery}'
                )
            ")
            .HasDatabaseName("UX_ProcessExecution_Processing");

        builder.HasIndex(x => new { x.Key, x.Status })
            .IsUnique()
            .HasFilter($@"
                [Status] = '{ProcessExecutionStatus.Running}'
                AND [Type] = '{ProcessExecutionType.Cleanup}'
            ")
            .HasDatabaseName("UX_ProcessExecution_Cleanup");

        builder.HasIndex(x => x.CleanedByExecutionId);
        builder.HasIndex(x => x.RecoveredByExecutionId);
    }
}
}
