USE master;
GO

IF EXISTS (
	SELECT 1
	FROM sys.databases
	WHERE name = 'BI'
)
BEGIN
	ALTER DATABASE BI 
	SET SINGLE_USER 
	WITH ROLLBACK IMMEDIATE;

	DROP DATABASE BI;
END
GO

-- El usuario, contraseña y role aqui creados deberán ser modificados en entornos productivos.
-- Estos son solo una ejemplificación en un entorno local.

IF EXISTS (
	SELECT 1
	FROM sys.server_principals
	WHERE name = 'biadmin'
)
BEGIN
	DROP LOGIN biadmin;
END
GO

CREATE DATABASE BI;
GO

ALTER DATABASE BI
	SET READ_COMMITTED_SNAPSHOT ON;
GO

CREATE LOGIN biadmin
WITH PASSWORD = 'Biadmin12345*';
GO

USE BI;
GO

CREATE USER biadmin
FOR LOGIN biadmin;
GO

IF EXISTS (
	SELECT 1
	FROM sys.database_principals
	WHERE name = 'bi_admin'
)
BEGIN
	DROP ROLE bi_admin;
END
GO

CREATE ROLE bi_admin;
GO

-- DML
GRANT SELECT, INSERT, DELETE, UPDATE, REFERENCES, EXECUTE, ALTER
ON DATABASE::BI TO bi_admin;
GO

-- DDL
GRANT CREATE TABLE, CREATE VIEW, CREATE PROCEDURE, CREATE FUNCTION,
      CREATE SCHEMA, CREATE TYPE
TO bi_admin;
GO

ALTER ROLE bi_admin
ADD MEMBER biadmin;
GO
