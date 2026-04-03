-- =============================================
-- Society Management Database - FULL SETUP SCRIPT
-- This single script creates the complete database
-- Run this in SQL Server Management Studio
-- =============================================

-- Uncomment below to create database
-- CREATE DATABASE SocietyManagement;
-- GO
-- USE SocietyManagement;
-- GO

PRINT 'Starting database creation...';
PRINT '';

-- =============================================
-- Execute Part 1
-- =============================================
:r "CreateDatabase.sql"

-- =============================================
-- Execute Part 2
-- =============================================
:r "CreateDatabase_Part2.sql"

PRINT '';
PRINT '========================================';
PRINT 'DATABASE SETUP COMPLETE!';
PRINT '========================================';
PRINT '';
PRINT 'Tables Created: ~100+';
PRINT 'Seed Data: System Roles added';
PRINT '';
PRINT 'Next: Update appsettings.json with connection string';
GO
