USE BI;

SELECT *
FROM [Audit].[ProcessedFiles];

SELECT *
FROM [Audit].[ProcessExecutions];

SELECT *
FROM [Audit].[ProcessEvents];

SELECT *
FROM [Core].[Countries];

SELECT *
FROM [Core].[CovidCases];

SELECT *
FROM [Staging].[RawCovidCases];


DELETE FROM [Audit].[ProcessEvents];

DELETE FROM [Audit].[ProcessExecutions];

DELETE FROM [Core].[CovidCases];

DELETE FROM [Staging].[RawCovidCases];

DELETE FROM [Audit].[ProcessedFiles];

DELETE FROM [Core].Countries;
