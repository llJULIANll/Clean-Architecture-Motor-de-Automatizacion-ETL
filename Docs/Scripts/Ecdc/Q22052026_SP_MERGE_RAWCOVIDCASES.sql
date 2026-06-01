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

EXEC sp_MergeCovidCasesBatch @ProcessedFileId = '';