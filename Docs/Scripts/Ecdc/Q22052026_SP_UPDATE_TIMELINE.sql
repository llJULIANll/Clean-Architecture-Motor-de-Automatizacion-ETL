--DROP PROCEDURE IF EXISTS sp_UpdatePandemicTimelineForBatch;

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

EXEC sp_UpdatePandemicTimelineForBatch @ProcessedFileId = '';