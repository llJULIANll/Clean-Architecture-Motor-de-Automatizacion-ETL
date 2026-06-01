using ETL.Domain.Entities;
using ETL.Infrastructure.Persistence.Types;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ETL.Infrastructure.Persistence.Configurations
{
    public class CovidCaseConfiguration : IEntityTypeConfiguration<CovidCase>
    {
        public void Configure(EntityTypeBuilder<CovidCase> builder)
        {
            builder.ToTable(DbTables.CovidCases, DbSchemas.Core);

            builder.HasKey(x => new
            {
                x.ReportDate,
                x.CountryId
            });

            builder.Property(x => x.ProcessedFileId)
                .IsRequired()
                .HasColumnType(SqlTypes.UniqueIdentifier);

            builder.Property(x => x.ReportDate)
                .IsRequired()
                .HasColumnType(SqlTypes.Date);

            builder.Property(x => x.CountryId)
                .IsRequired()
                .HasColumnType(SqlTypes.SmallInt);

            builder.Property(x => x.ConfirmedCases)
                .IsRequired()
                .HasColumnType(SqlTypes.Int)
                .HasDefaultValue(0);

            builder.Property(x => x.Deaths)
                .IsRequired()
                .HasColumnType(SqlTypes.Int)
                .HasDefaultValue(0);

            builder.Property(x => x.Population)
                .IsRequired()
                .HasColumnType(SqlTypes.Int)
                .HasDefaultValue(0);

            builder.Property(x => x.PandemicDay)
                .IsRequired()
                .HasColumnType(SqlTypes.SmallInt)
                .HasDefaultValue(0);

            builder.Property(x => x.PandemicWeek)
                .IsRequired()
                .HasColumnType(SqlTypes.SmallInt)
                .HasDefaultValue(0);

            builder.Property(x => x.CreatedAt)
                .IsRequired()
                .HasColumnType(SqlTypes.DateTime2)
                .HasDefaultValueSql(SqlDefaults.SysUtcDateTime)
                .ValueGeneratedOnAdd();

            builder.HasOne<Country>()
                .WithMany()
                .HasForeignKey(x => x.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ProcessedFile>()
                .WithMany()
                .HasForeignKey(x => x.ProcessedFileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.ProcessedFileId);

            builder.HasIndex(x => x.CountryId);

            builder.HasIndex(x => x.ReportDate);

            builder.HasIndex(x => x.PandemicDay);

            builder.HasIndex(x => x.PandemicWeek);
        }
    }
}
