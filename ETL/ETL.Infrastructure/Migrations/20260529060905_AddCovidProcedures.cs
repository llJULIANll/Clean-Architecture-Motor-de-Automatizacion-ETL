using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ETL.Infrastructure.Migrations
{
    public partial class AddCovidProcedures : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE OR ALTER PROCEDURE sp_UpdatePandemicTimelineForBatch
                    @ProcessedFileId UNIQUEIDENTIFIER
                AS
                BEGIN
                    SET NOCOUNT ON;

                    IF NOT EXISTS (
                        SELECT 1
                        FROM Audit.ProcessedFiles
                        WHERE Id = @ProcessedFileId
                    )
                    BEGIN
                        RAISERROR('ProcessedFileId does not exist in Audit.ProcessedFiles.', 16, 1);
                        RETURN -1;
                    END;

                    DECLARE @RowCount INT;

                    SELECT @RowCount = COUNT(*)
                    FROM Staging.RawCovidCases
                    WHERE ProcessedFileId = @ProcessedFileId;

                    IF @RowCount = 0
                    BEGIN
                        RAISERROR('No rows found in RawCovidCases for this ProcessedFileId.', 16, 1);
                        RETURN -2;
                    END;

                    WITH StartOfPandemicPerCountry AS (
                        SELECT 
                            rcc.CountryId,
                            MIN(rcc.ReportDate) AS FirstPandemicDay
                        FROM Staging.RawCovidCases rcc
                        WHERE rcc.ConfirmedCases != 0
                          AND rcc.ProcessedFileId = @ProcessedFileId
                        GROUP BY rcc.CountryId
                    ),
                    TimelineCalculation AS (
                        SELECT 
                            a.CountryId,
                            a.ReportDate,
                            DATEDIFF(day, b.FirstPandemicDay, a.ReportDate) + 1 AS PandemicDay,
                            (DATEDIFF(day, b.FirstPandemicDay, a.ReportDate) / 7) + 1 AS PandemicWeek
                        FROM Staging.RawCovidCases a
                        INNER JOIN StartOfPandemicPerCountry b 
                            ON a.CountryId = b.CountryId
                        WHERE a.ReportDate >= b.FirstPandemicDay
                          AND a.ProcessedFileId = @ProcessedFileId
                    )

                    UPDATE target
                    SET 
                        target.PandemicDay = calc.PandemicDay,
                        target.PandemicWeek = calc.PandemicWeek
                    FROM Staging.RawCovidCases target
                    INNER JOIN TimelineCalculation calc 
                        ON target.CountryId = calc.CountryId 
                        AND target.ReportDate = calc.ReportDate
                    WHERE target.ProcessedFileId = @ProcessedFileId;
                END;
            ");

            migrationBuilder.Sql(@"
                CREATE OR ALTER PROCEDURE sp_DeleteDuplicateRawCovidCases
                    @ProcessedFileId UNIQUEIDENTIFIER
                AS
                BEGIN
                    SET NOCOUNT ON;

                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM Audit.ProcessedFiles
                        WHERE Id = @ProcessedFileId
                    )
                    BEGIN
                        RAISERROR('ProcessedFileId does not exist in Audit.ProcessedFiles.', 16, 1);
                        RETURN -1;
                    END;

                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM Staging.RawCovidCases
                        WHERE ProcessedFileId = @ProcessedFileId
                    )
                    BEGIN
                        RAISERROR('No rows found in Staging.RawCovidCases for this ProcessedFileId.', 16, 1);
                        RETURN -2;
                    END;

                    WITH Duplicates AS
                    (
                        SELECT 
                            CountryId,
                            ReportDate,
                            ConfirmedCases,
                            ROW_NUMBER() OVER
                            (
                                PARTITION BY 
                                    ProcessedFileId,
                                    CountryId,
                                    ReportDate
                                ORDER BY 
                                    ConfirmedCases DESC
                            ) AS rn
                        FROM Staging.RawCovidCases
                        WHERE ProcessedFileId = @ProcessedFileId
                    )
                    DELETE FROM Duplicates
                    WHERE rn > 1;

                END;
            ");

            migrationBuilder.Sql(@"
                CREATE OR ALTER PROCEDURE sp_MergeCovidCasesBatch
                    @ProcessedFileId UNIQUEIDENTIFIER
                AS
                BEGIN
                    SET NOCOUNT ON;

                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM Audit.ProcessedFiles
                        WHERE Id = @ProcessedFileId
                    )
                    BEGIN
                        RAISERROR('ProcessedFileId does not exist in Audit.ProcessedFiles.', 16 ,1);
                        RETURN -1;
                    END;

                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM Staging.RawCovidCases
                        WHERE ProcessedFileId = @ProcessedFileId
                    )
                    BEGIN
                        RAISERROR('No rows found in Staging.RawCovidCases for this ProcessedFileId.', 16, 1);
                        RETURN -2;
                    END;

                    BEGIN TRANSACTION;

                    BEGIN TRY

                        UPDATE target
                        SET
                            target.ProcessedFileId = source.ProcessedFileId,
                            target.ConfirmedCases = source.ConfirmedCases,
                            target.Deaths = source.Deaths,
                            target.Population = source.Population,
                            target.PandemicDay = source.PandemicDay,
                            target.PandemicWeek = source.PandemicWeek
                        FROM Core.CovidCases target
                        INNER JOIN Staging.RawCovidCases source
                            ON target.CountryId = source.CountryId
                           AND target.ReportDate = source.ReportDate
                        WHERE source.ProcessedFileId = @ProcessedFileId;

                        INSERT INTO Core.CovidCases
                        (
                            ProcessedFileId,
                            ReportDate,
                            CountryId,
                            ConfirmedCases,
                            Deaths,
                            Population,
                            PandemicDay,
                            PandemicWeek
                        )
                        SELECT
                            source.ProcessedFileId,
                            source.ReportDate,
                            source.CountryId,
                            source.ConfirmedCases,
                            source.Deaths,
                            source.Population,
                            source.PandemicDay,
                            source.PandemicWeek
                        FROM Staging.RawCovidCases source
                        WHERE source.ProcessedFileId = @ProcessedFileId
                        AND NOT EXISTS
                        (
                            SELECT 1
                            FROM Core.CovidCases target
                            WHERE target.CountryId = source.CountryId
                              AND target.ReportDate = source.ReportDate
                        );

                        COMMIT TRANSACTION;

                    END TRY
                    BEGIN CATCH

                        ROLLBACK TRANSACTION;

                        THROW;

                    END CATCH;

                END;
            ");

            migrationBuilder.Sql(@"
                CREATE OR ALTER PROCEDURE sp_DeleteStagingRawCovidCasesByFileId
                    @ProcessedFileId UNIQUEIDENTIFIER
                AS
                BEGIN
                    SET NOCOUNT ON;

                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM Audit.ProcessedFiles
                        WHERE Id = @ProcessedFileId
                    )
                    BEGIN
                        RAISERROR('ProcessedFileId does not exist in Audit.ProcessedFiles.', 16, 1);
                        RETURN -1;
                    END;

                    IF NOT EXISTS
                    (
                        SELECT 1
                        FROM Staging.RawCovidCases
                        WHERE ProcessedFileId = @ProcessedFileId
                    )
                    BEGIN
                        RAISERROR('No rows found in Staging.RawCovidCases for this ProcessedFileId.', 16, 1);
                        RETURN -2;
                    END;

                    DELETE FROM Staging.RawCovidCases
                    WHERE ProcessedFileId = @ProcessedFileId;
                END;
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS sp_UpdatePandemicTimelineForBatch;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS sp_DeleteDuplicateRawCovidCases;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS sp_MergeCovidCasesBatch;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS sp_DeleteStagingRawCovidCasesByFileId;");
        }
    }
}
