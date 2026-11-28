-- DBA ke liye: pehle correct SQL instance verify karna.
-- Explicit approval ke baad sirf new test DB create karna.
IF DB_ID(N'fyp_Humrah_Test') IS NULL
    CREATE DATABASE [fyp_Humrah_Test] COLLATE SQL_Latin1_General_CP1_CI_AS;
GO
ALTER DATABASE [fyp_Humrah_Test] SET COMPATIBILITY_LEVEL = 170;
GO
USE [fyp_Humrah_Test];
GO
-- Actual reviewed schema script yahan apply karna.
-- Production records ya credentials copy nahi karne.
SELECT DB_NAME() AS CurrentDatabase;
