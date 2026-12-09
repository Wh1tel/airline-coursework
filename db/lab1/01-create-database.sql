-- Local SQL Server instance. On managed hosting, select the allocated database and begin with 02.
USE [master];
GO
IF DB_ID(N'AirlineLabs') IS NULL
    CREATE DATABASE [AirlineLabs];
GO
