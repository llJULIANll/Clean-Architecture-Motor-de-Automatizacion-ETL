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

EXEC sp_DeleteDuplicateRawCovidCases @ProcessedFileId = '';