-- =============================================
-- Society Management Database Creation Script
-- Generated for .NET 10 / C# 14.0 Application
-- Run this script in SQL Server to create the database
-- =============================================

-- Create Database (uncomment if needed)
-- CREATE DATABASE SocietyManagement;
-- GO
-- USE SocietyManagement;
-- GO

-- =============================================
-- CORE TABLES
-- =============================================

-- Society Table
CREATE TABLE [dbo].[Society] (
    [SocietyId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [Name] NVARCHAR(200) NOT NULL,
    [RegistrationNumber] NVARCHAR(100) NULL,
    [Address] NVARCHAR(500) NULL,
    [City] NVARCHAR(100) NULL,
    [State] NVARCHAR(100) NULL,
    [PinCode] NVARCHAR(10) NULL,
    [Country] NVARCHAR(100) NULL,
    [ContactEmail] NVARCHAR(200) NULL,
    [ContactPhone] NVARCHAR(30) NULL,
    [ContactPersonName] NVARCHAR(100) NULL,
    [ContactPersonDesignation] NVARCHAR(100) NULL,
    [GstNumber] NVARCHAR(50) NULL,
    [PanNumber] NVARCHAR(50) NULL,
    [TanNumber] NVARCHAR(50) NULL,
    [TotalBuildings] INT NULL,
    [TotalUnits] INT NULL,
    [EstablishedDate] DATETIME2 NULL,
    [Description] NVARCHAR(1000) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL
);
GO

-- Building Table
CREATE TABLE [dbo].[Building] (
    [BuildingId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [Name] NVARCHAR(100) NOT NULL,
    [BuildingNumber] NVARCHAR(10) NULL,
    [Description] NVARCHAR(500) NULL,
    [TotalFloors] INT NOT NULL DEFAULT 0,
    [TotalWings] INT NOT NULL DEFAULT 0,
    [TotalUnits] INT NOT NULL DEFAULT 0,
    [BuildingType] NVARCHAR(100) NULL,
    [ConstructionYear] DATETIME2 NULL,
    [Address] NVARCHAR(200) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_Building_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- Wing Table
CREATE TABLE [dbo].[Wing] (
    [WingId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [BuildingId] UNIQUEIDENTIFIER NOT NULL,
    [Name] NVARCHAR(50) NOT NULL,
    [WingCode] NVARCHAR(10) NULL,
    [Description] NVARCHAR(500) NULL,
    [TotalFloors] INT NOT NULL DEFAULT 0,
    [TotalUnits] INT NOT NULL DEFAULT 0,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_Wing_Building] FOREIGN KEY ([BuildingId]) REFERENCES [dbo].[Building]([BuildingId]) ON DELETE CASCADE
);
GO

-- Role Table
CREATE TABLE [dbo].[Role] (
    [RoleId] INT NOT NULL PRIMARY KEY IDENTITY(1,1),
    [Name] NVARCHAR(50) NOT NULL,
    [Description] NVARCHAR(200) NULL,
    [IsSystemRole] BIT NOT NULL DEFAULT 0,
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [Permissions] NVARCHAR(2000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_Role_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE SET NULL
);
GO

CREATE UNIQUE INDEX [IX_Role_Name_SocietyId] ON [dbo].[Role]([Name], [SocietyId]);
GO

-- User Table
CREATE TABLE [dbo].[User] (
    [UserId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [FullName] NVARCHAR(150) NULL,
    [Mobile] NVARCHAR(30) NULL,
    [Email] NVARCHAR(200) NULL,
    [ProfilePhotoUrl] NVARCHAR(500) NULL,
    [Username] NVARCHAR(100) NULL,
    [PasswordHash] VARBINARY(MAX) NULL,
    [PasswordSalt] VARBINARY(MAX) NULL,
    [LastPasswordChange] DATETIME2 NULL,
    [RequirePasswordChange] BIT NOT NULL DEFAULT 0,
    [Status] TINYINT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_User_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE SET NULL
);
GO

CREATE UNIQUE INDEX [IX_User_SocietyId_Mobile] ON [dbo].[User]([SocietyId], [Mobile]) WHERE [SocietyId] IS NOT NULL AND [Mobile] IS NOT NULL;
CREATE UNIQUE INDEX [IX_User_Username] ON [dbo].[User]([Username]) WHERE [Username] IS NOT NULL;
GO

-- UserRole Table (Many-to-Many)
CREATE TABLE [dbo].[UserRole] (
    [UserRoleId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [RoleId] INT NOT NULL,
    [AssignedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [AssignedBy] UNIQUEIDENTIFIER NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    CONSTRAINT [FK_UserRole_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE CASCADE,
    CONSTRAINT [FK_UserRole_Role] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Role]([RoleId]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_UserRole_UserId_RoleId] ON [dbo].[UserRole]([UserId], [RoleId]);
GO

-- Unit Table
CREATE TABLE [dbo].[Unit] (
    [UnitId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [BuildingId] UNIQUEIDENTIFIER NULL,
    [WingId] UNIQUEIDENTIFIER NULL,
    [UnitNumber] NVARCHAR(20) NOT NULL,
    [Floor] INT NOT NULL DEFAULT 1,
    [UnitType] NVARCHAR(100) NULL,
    [CarpetArea] DECIMAL(10,2) NULL,
    [BuiltUpArea] DECIMAL(10,2) NULL,
    [OccupancyStatus] NVARCHAR(50) NOT NULL DEFAULT 'Vacant',
    [PrimaryOwnerId] UNIQUEIDENTIFIER NULL,
    [CurrentTenantId] UNIQUEIDENTIFIER NULL,
    [OccupiedSince] DATETIME2 NULL,
    [MonthlyRent] DECIMAL(10,2) NULL,
    [Bedrooms] INT NULL,
    [Bathrooms] INT NULL,
    [HasBalcony] BIT NULL,
    [HasParking] BIT NULL,
    [Description] NVARCHAR(500) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [FlatNumber] NVARCHAR(20) NULL,
    [OwnerUserId] UNIQUEIDENTIFIER NULL,
    CONSTRAINT [FK_Unit_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Unit_Building] FOREIGN KEY ([BuildingId]) REFERENCES [dbo].[Building]([BuildingId]) ON DELETE SET NULL,
    CONSTRAINT [FK_Unit_Wing] FOREIGN KEY ([WingId]) REFERENCES [dbo].[Wing]([WingId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Unit_PrimaryOwner] FOREIGN KEY ([PrimaryOwnerId]) REFERENCES [dbo].[User]([UserId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Unit_CurrentTenant] FOREIGN KEY ([CurrentTenantId]) REFERENCES [dbo].[User]([UserId]) ON DELETE NO ACTION
);
GO

-- UnitMember Table
CREATE TABLE [dbo].[UnitMember] (
    [MemberId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [RelationType] NVARCHAR(50) NOT NULL DEFAULT 'Owner',
    [IsPrimary] BIT NOT NULL DEFAULT 0,
    [MoveInDate] DATETIME2 NULL,
    [MoveOutDate] DATETIME2 NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_UnitMember_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE CASCADE,
    CONSTRAINT [FK_UnitMember_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE CASCADE
);
GO

-- UnitOccupancyHistory Table
CREATE TABLE [dbo].[UnitOccupancyHistory] (
    [HistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [ChangeType] NVARCHAR(50) NOT NULL,
    [PreviousStatus] NVARCHAR(50) NULL,
    [NewStatus] NVARCHAR(50) NOT NULL,
    [PreviousOwnerId] UNIQUEIDENTIFIER NULL,
    [NewOwnerId] UNIQUEIDENTIFIER NULL,
    [PreviousTenantId] UNIQUEIDENTIFIER NULL,
    [NewTenantId] UNIQUEIDENTIFIER NULL,
    [EffectiveDate] DATETIME2 NOT NULL,
    [Notes] NVARCHAR(1000) NULL,
    [DocumentUrl] NVARCHAR(500) NULL,
    [ChangedBy] UNIQUEIDENTIFIER NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_UnitOccupancyHistory_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE CASCADE
);
GO

-- =============================================
-- AUTHENTICATION & SECURITY TABLES
-- =============================================

-- OtpRequest Table
CREATE TABLE [dbo].[OtpRequest] (
    [OtpRequestId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [Mobile] NVARCHAR(30) NOT NULL,
    [Otp] NVARCHAR(10) NOT NULL,
    [Purpose] NVARCHAR(50) NOT NULL DEFAULT 'Login',
    [AttemptCount] INT NOT NULL DEFAULT 0,
    [IsVerified] BIT NOT NULL DEFAULT 0,
    [ExpiresAt] DATETIME2 NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [VerifiedAt] DATETIME2 NULL
);
GO

CREATE INDEX [IX_OtpRequest_Mobile_ExpiresAt] ON [dbo].[OtpRequest]([Mobile], [ExpiresAt]);
GO

-- RefreshToken Table
CREATE TABLE [dbo].[RefreshToken] (
    [TokenId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [Token] NVARCHAR(500) NOT NULL,
    [ExpiresAt] DATETIME2 NOT NULL,
    [IsRevoked] BIT NOT NULL DEFAULT 0,
    [RevokedAt] DATETIME2 NULL,
    [RevokedReason] NVARCHAR(200) NULL,
    [ReplacedByToken] NVARCHAR(500) NULL,
    [DeviceInfo] NVARCHAR(500) NULL,
    [IpAddress] NVARCHAR(50) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_RefreshToken_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_RefreshToken_Token] ON [dbo].[RefreshToken]([Token]);
CREATE INDEX [IX_RefreshToken_UserId] ON [dbo].[RefreshToken]([UserId]);
GO

-- LoginHistory Table
CREATE TABLE [dbo].[LoginHistory] (
    [LoginHistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [LoginType] NVARCHAR(20) NOT NULL,
    [IpAddress] NVARCHAR(50) NULL,
    [UserAgent] NVARCHAR(500) NULL,
    [DeviceType] NVARCHAR(50) NULL,
    [IsSuccessful] BIT NOT NULL DEFAULT 1,
    [FailureReason] NVARCHAR(200) NULL,
    [LoginAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [LogoutAt] DATETIME2 NULL,
    [SessionDurationMinutes] INT NULL,
    CONSTRAINT [FK_LoginHistory_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE CASCADE
);
GO

-- FailedLoginAttempt Table
CREATE TABLE [dbo].[FailedLoginAttempt] (
    [AttemptId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [Identifier] NVARCHAR(200) NOT NULL,
    [IdentifierType] NVARCHAR(20) NOT NULL,
    [AttemptCount] INT NOT NULL DEFAULT 1,
    [LastAttemptAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [LockedUntil] DATETIME2 NULL,
    [IpAddress] NVARCHAR(50) NULL,
    [UserAgent] NVARCHAR(500) NULL
);
GO

CREATE INDEX [IX_FailedLoginAttempt_Identifier] ON [dbo].[FailedLoginAttempt]([Identifier]);
GO

-- ImportHistory Table
CREATE TABLE [dbo].[ImportHistory] (
    [ImportHistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [ImportType] NVARCHAR(50) NOT NULL,
    [FileName] NVARCHAR(255) NOT NULL,
    [FileSize] BIGINT NOT NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [TotalRecords] INT NULL,
    [SuccessCount] INT NULL,
    [FailedCount] INT NULL,
    [SkippedCount] INT NULL,
    [ErrorDetails] NVARCHAR(MAX) NULL,
    [ImportedBy] UNIQUEIDENTIFIER NOT NULL,
    [StartedAt] DATETIME2 NULL,
    [CompletedAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_ImportHistory_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- =============================================
-- BILLING & PAYMENT TABLES
-- =============================================

-- MaintenanceSetting Table
CREATE TABLE [dbo].[MaintenanceSetting] (
    [MaintenanceSettingId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [Name] NVARCHAR(100) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [CalculationType] NVARCHAR(30) NOT NULL DEFAULT 'Fixed',
    [BaseAmount] DECIMAL(10,2) NOT NULL DEFAULT 0,
    [RatePerSqFt] DECIMAL(8,2) NULL,
    [ApplicableUnitTypes] NVARCHAR(500) NULL,
    [EffectiveFrom] DATETIME2 NOT NULL,
    [EffectiveTo] DATETIME2 NULL,
    [BillingCycleDay] INT NOT NULL DEFAULT 1,
    [DueDayOfMonth] INT NOT NULL DEFAULT 10,
    [LateFeeType] NVARCHAR(20) NOT NULL DEFAULT 'None',
    [LateFeeAmount] DECIMAL(10,2) NULL,
    [LateFeePercentage] DECIMAL(5,2) NULL,
    [MaxLateFee] DECIMAL(10,2) NULL,
    [GracePeriodDays] INT NOT NULL DEFAULT 0,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NULL,
    CONSTRAINT [FK_MaintenanceSetting_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- Bills Table
CREATE TABLE [dbo].[Bills] (
    [BillId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [MaintenanceSettingId] UNIQUEIDENTIFIER NULL,
    [Amount] DECIMAL(10,2) NOT NULL,
    [LateFeeAmount] DECIMAL(10,2) NULL,
    [TotalAmount] DECIMAL(10,2) NOT NULL,
    [DueDate] DATETIME2 NOT NULL,
    [LateFeeApplicableDate] DATETIME2 NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [BillType] NVARCHAR(20) NOT NULL DEFAULT 'Maintenance',
    [Description] NVARCHAR(500) NULL,
    [BillNumber] NVARCHAR(50) NULL,
    [GeneratedAt] DATETIME2 NOT NULL,
    [PaidAt] DATETIME2 NULL,
    [PdfUrl] NVARCHAR(500) NULL,
    [PdfFileName] NVARCHAR(100) NULL,
    [PdfGeneratedAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_Bills_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Bills_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Bills_MaintenanceSetting] FOREIGN KEY ([MaintenanceSettingId]) REFERENCES [dbo].[MaintenanceSetting]([MaintenanceSettingId]) ON DELETE SET NULL
);
GO

CREATE INDEX [IX_Bills_SocietyId_Status] ON [dbo].[Bills]([SocietyId], [Status]);
CREATE INDEX [IX_Bills_UnitId_DueDate] ON [dbo].[Bills]([UnitId], [DueDate]);
GO

-- Payment Table
CREATE TABLE [dbo].[Payment] (
    [PaymentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [BillId] UNIQUEIDENTIFIER NULL,
    [TxnId] NVARCHAR(100) NULL,
    [Amount] DECIMAL(10,2) NULL,
    [Status] TINYINT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [PaymentIntentId] NVARCHAR(100) NULL,
    [GatewayTransactionId] NVARCHAR(200) NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [Currency] NVARCHAR(10) NOT NULL DEFAULT 'INR',
    [PaymentMethod] NVARCHAR(50) NULL,
    [PaymentStatus] NVARCHAR(30) NULL,
    [GatewayName] NVARCHAR(50) NULL,
    [Description] NVARCHAR(500) NULL,
    [CustomerName] NVARCHAR(100) NULL,
    [CustomerEmail] NVARCHAR(100) NULL,
    [CustomerPhone] NVARCHAR(15) NULL,
    [UpiId] NVARCHAR(100) NULL,
    [BankCode] NVARCHAR(20) NULL,
    [CardLastFour] NVARCHAR(100) NULL,
    [CardType] NVARCHAR(50) NULL,
    [GatewayResponse] NVARCHAR(MAX) NULL,
    [GatewayMetadata] NVARCHAR(MAX) NULL,
    [FailureReason] NVARCHAR(500) NULL,
    [RedirectUrl] NVARCHAR(1000) NULL,
    [SuccessUrl] NVARCHAR(1000) NULL,
    [FailureUrl] NVARCHAR(1000) NULL,
    [CancelUrl] NVARCHAR(1000) NULL,
    [UpiDeepLink] NVARCHAR(1000) NULL,
    [UpiQrCode] NVARCHAR(MAX) NULL,
    [ProcessedAt] DATETIME2 NULL,
    [CompletedAt] DATETIME2 NULL,
    [FailedAt] DATETIME2 NULL,
    [ExpiryTime] DATETIME2 NOT NULL,
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NULL,
    [UpdatedBy] UNIQUEIDENTIFIER NULL,
    [AdditionalData] NVARCHAR(MAX) NULL,
    [RefundedAmount] DECIMAL(18,2) NULL,
    [RefundTransactionId] NVARCHAR(100) NULL,
    [RefundedAt] DATETIME2 NULL,
    [RefundReason] NVARCHAR(500) NULL,
    CONSTRAINT [FK_Payment_Bill] FOREIGN KEY ([BillId]) REFERENCES [dbo].[Bills]([BillId]) ON DELETE SET NULL,
    CONSTRAINT [FK_Payment_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Payment_PaymentIntentId] ON [dbo].[Payment]([PaymentIntentId]);
CREATE INDEX [IX_Payment_UserId] ON [dbo].[Payment]([UserId]);
GO

-- PaymentStatusHistory Table
CREATE TABLE [dbo].[PaymentStatusHistory] (
    [PaymentStatusHistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [PaymentId] UNIQUEIDENTIFIER NOT NULL,
    [FromStatus] NVARCHAR(30) NOT NULL,
    [ToStatus] NVARCHAR(30) NOT NULL,
    [StatusReason] NVARCHAR(500) NULL,
    [GatewayResponse] NVARCHAR(MAX) NULL,
    [ChangedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [ChangedBy] UNIQUEIDENTIFIER NULL,
    [Notes] NVARCHAR(500) NULL,
    CONSTRAINT [FK_PaymentStatusHistory_Payment] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[Payment]([PaymentId]) ON DELETE CASCADE
);
GO

-- PaymentConfiguration Table
CREATE TABLE [dbo].[PaymentConfiguration] (
    [ConfigurationId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [GatewayName] NVARCHAR(50) NOT NULL,
    [IsEnabled] BIT NOT NULL DEFAULT 0,
    [IsTestMode] BIT NOT NULL DEFAULT 1,
    [ApiKey] NVARCHAR(500) NULL,
    [SecretKey] NVARCHAR(500) NULL,
    [WebhookSecret] NVARCHAR(500) NULL,
    [MerchantId] NVARCHAR(100) NULL,
    [TerminalId] NVARCHAR(100) NULL,
    [SupportedMethods] NVARCHAR(500) NULL,
    [DefaultCurrency] NVARCHAR(10) NOT NULL DEFAULT 'INR',
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_PaymentConfiguration_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- BillGenerationEvent Table
CREATE TABLE [dbo].[BillGenerationEvent] (
    [EventId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [EventType] NVARCHAR(30) NOT NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [TotalUnits] INT NOT NULL DEFAULT 0,
    [ProcessedUnits] INT NOT NULL DEFAULT 0,
    [SuccessCount] INT NOT NULL DEFAULT 0,
    [FailedCount] INT NOT NULL DEFAULT 0,
    [SkippedCount] INT NOT NULL DEFAULT 0,
    [BillingMonth] INT NOT NULL,
    [BillingYear] INT NOT NULL,
    [ErrorDetails] NVARCHAR(MAX) NULL,
    [TriggeredBy] UNIQUEIDENTIFIER NULL,
    [StartedAt] DATETIME2 NULL,
    [CompletedAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_BillGenerationEvent_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- LateFeeHistory Table
CREATE TABLE [dbo].[LateFeeHistory] (
    [LateFeeHistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [BillId] UNIQUEIDENTIFIER NOT NULL,
    [FeeAmount] DECIMAL(10,2) NOT NULL,
    [FeeType] NVARCHAR(20) NOT NULL,
    [FeePercentage] DECIMAL(5,2) NULL,
    [DaysOverdue] INT NOT NULL,
    [CalculatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [AppliedAt] DATETIME2 NULL,
    [WaivedAt] DATETIME2 NULL,
    [WaivedBy] UNIQUEIDENTIFIER NULL,
    [WaiverReason] NVARCHAR(500) NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Applied',
    [Notes] NVARCHAR(500) NULL,
    CONSTRAINT [FK_LateFeeHistory_Bill] FOREIGN KEY ([BillId]) REFERENCES [dbo].[Bills]([BillId]) ON DELETE CASCADE
);
GO

-- BillStatusHistory Table
CREATE TABLE [dbo].[BillStatusHistory] (
    [BillStatusHistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [BillId] UNIQUEIDENTIFIER NOT NULL,
    [FromStatus] NVARCHAR(20) NOT NULL,
    [ToStatus] NVARCHAR(20) NOT NULL,
    [Reason] NVARCHAR(500) NULL,
    [ChangedBy] UNIQUEIDENTIFIER NULL,
    [ChangedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [Notes] NVARCHAR(500) NULL,
    CONSTRAINT [FK_BillStatusHistory_Bill] FOREIGN KEY ([BillId]) REFERENCES [dbo].[Bills]([BillId]) ON DELETE CASCADE
);
GO

-- Ledger Table
CREATE TABLE [dbo].[Ledger] (
    [LedgerId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [TransactionType] NVARCHAR(30) NOT NULL,
    [ReferenceType] NVARCHAR(30) NOT NULL,
    [ReferenceId] UNIQUEIDENTIFIER NULL,
    [Description] NVARCHAR(500) NOT NULL,
    [DebitAmount] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [CreditAmount] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [RunningBalance] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [TransactionDate] DATETIME2 NOT NULL,
    [FinancialYear] NVARCHAR(10) NULL,
    [Notes] NVARCHAR(1000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [CreatedBy] UNIQUEIDENTIFIER NULL,
    CONSTRAINT [FK_Ledger_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Ledger_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Ledger_UnitId_TransactionDate] ON [dbo].[Ledger]([UnitId], [TransactionDate]);
GO

-- =============================================
-- RECEIPT TABLES
-- =============================================

-- Receipt Table
CREATE TABLE [dbo].[Receipt] (
    [ReceiptId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ReceiptNumber] NVARCHAR(50) NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [PaymentId] UNIQUEIDENTIFIER NOT NULL,
    [BillId] UNIQUEIDENTIFIER NULL,
    [Amount] DECIMAL(12,2) NOT NULL,
    [PaymentMethod] NVARCHAR(50) NOT NULL,
    [PaymentReference] NVARCHAR(200) NULL,
    [PdfUrl] NVARCHAR(500) NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Generated',
    [GeneratedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [EmailSentAt] DATETIME2 NULL,
    [SmsSentAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_Receipt_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Receipt_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Receipt_Payment] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[Payment]([PaymentId]) ON DELETE NO ACTION
);
GO

-- ReceiptDeliveryAttempt Table
CREATE TABLE [dbo].[ReceiptDeliveryAttempt] (
    [AttemptId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ReceiptId] UNIQUEIDENTIFIER NOT NULL,
    [Channel] NVARCHAR(20) NOT NULL,
    [Recipient] NVARCHAR(200) NOT NULL,
    [Status] NVARCHAR(20) NOT NULL,
    [ErrorMessage] NVARCHAR(500) NULL,
    [AttemptedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [RetryCount] INT NOT NULL DEFAULT 0,
    CONSTRAINT [FK_ReceiptDeliveryAttempt_Receipt] FOREIGN KEY ([ReceiptId]) REFERENCES [dbo].[Receipt]([ReceiptId]) ON DELETE CASCADE
);
GO

-- ReceiptTemplateConfiguration Table
CREATE TABLE [dbo].[ReceiptTemplateConfiguration] (
    [ConfigurationId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [TemplateName] NVARCHAR(100) NOT NULL,
    [TemplateContent] NVARCHAR(MAX) NULL,
    [IsDefault] BIT NOT NULL DEFAULT 0,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_ReceiptTemplateConfiguration_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- =============================================
-- UNIT LEDGER TABLES
-- =============================================

-- UnitLedger Table
CREATE TABLE [dbo].[UnitLedger] (
    [LedgerId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [BillId] UNIQUEIDENTIFIER NULL,
    [PaymentId] UNIQUEIDENTIFIER NULL,
    [LateFeeHistoryId] UNIQUEIDENTIFIER NULL,
    [ExpenseCategoryId] UNIQUEIDENTIFIER NULL,
    [EntryType] NVARCHAR(20) NOT NULL,
    [Description] NVARCHAR(500) NOT NULL,
    [Amount] DECIMAL(12,2) NOT NULL,
    [RunningBalance] DECIMAL(12,2) NOT NULL,
    [Mode] NVARCHAR(20) NOT NULL,
    [ReferenceNumber] NVARCHAR(100) NULL,
    [Notes] NVARCHAR(1000) NULL,
    [IsReversed] BIT NOT NULL DEFAULT 0,
    [ReversalReason] NVARCHAR(200) NULL,
    [ReversedAt] DATETIME2 NULL,
    [ReversedBy] UNIQUEIDENTIFIER NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [CreatedBy] UNIQUEIDENTIFIER NULL,
    [CreatedByName] NVARCHAR(100) NULL,
    CONSTRAINT [FK_UnitLedger_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UnitLedger_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UnitLedger_Bill] FOREIGN KEY ([BillId]) REFERENCES [dbo].[Bills]([BillId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UnitLedger_Payment] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[Payment]([PaymentId]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_UnitLedger_UnitId_CreatedAt] ON [dbo].[UnitLedger]([UnitId], [CreatedAt]);
GO

-- UnitLedgerAdjustment Table
CREATE TABLE [dbo].[UnitLedgerAdjustment] (
    [AdjustmentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [LedgerId] UNIQUEIDENTIFIER NULL,
    [AdjustmentType] NVARCHAR(50) NOT NULL,
    [Amount] DECIMAL(12,2) NOT NULL,
    [Reason] NVARCHAR(500) NOT NULL,
    [ApprovedBy] UNIQUEIDENTIFIER NULL,
    [ApprovedAt] DATETIME2 NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_UnitLedgerAdjustment_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UnitLedgerAdjustment_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION
);
GO

-- UnitLedgerBalance Table
CREATE TABLE [dbo].[UnitLedgerBalance] (
    [BalanceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [CurrentBalance] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [TotalDebits] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [TotalCredits] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [LastLedgerId] UNIQUEIDENTIFIER NULL,
    [LastCalculatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_UnitLedgerBalance_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE CASCADE,
    CONSTRAINT [FK_UnitLedgerBalance_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_UnitLedgerBalance_UnitId_Unique] ON [dbo].[UnitLedgerBalance]([UnitId]);
GO

-- UnitLedgerRecalculation Table
CREATE TABLE [dbo].[UnitLedgerRecalculation] (
    [RecalculationId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [Reason] NVARCHAR(500) NOT NULL,
    [TriggerType] NVARCHAR(50) NOT NULL,
    [PreviousBalance] DECIMAL(12,2) NULL,
    [NewBalance] DECIMAL(12,2) NULL,
    [Variance] DECIMAL(12,2) NULL,
    [RecalculatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [RecalculatedBy] UNIQUEIDENTIFIER NULL,
    CONSTRAINT [FK_UnitLedgerRecalculation_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UnitLedgerRecalculation_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION
);
GO

-- =============================================
-- EXPENSE TABLES
-- =============================================

-- ExpenseCategory Table
CREATE TABLE [dbo].[ExpenseCategory] (
    [CategoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [ParentCategoryId] UNIQUEIDENTIFIER NULL,
    [Name] NVARCHAR(100) NOT NULL,
    [Code] NVARCHAR(20) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [CategoryType] NVARCHAR(30) NOT NULL DEFAULT 'Expense',
    [BudgetAmount] DECIMAL(12,2) NULL,
    [BudgetPeriod] NVARCHAR(20) NULL,
    [DisplayOrder] INT NOT NULL DEFAULT 0,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NULL,
    CONSTRAINT [FK_ExpenseCategory_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ExpenseCategory_Parent] FOREIGN KEY ([ParentCategoryId]) REFERENCES [dbo].[ExpenseCategory]([CategoryId]) ON DELETE NO ACTION
);
GO

-- Expense Table
CREATE TABLE [dbo].[Expense] (
    [ExpenseId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [CategoryId] UNIQUEIDENTIFIER NOT NULL,
    [VendorId] UNIQUEIDENTIFIER NULL,
    [ExpenseNumber] NVARCHAR(50) NOT NULL,
    [Title] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(2000) NULL,
    [Amount] DECIMAL(12,2) NOT NULL,
    [TaxAmount] DECIMAL(12,2) NULL,
    [TotalAmount] DECIMAL(12,2) NOT NULL,
    [ExpenseDate] DATETIME2 NOT NULL,
    [DueDate] DATETIME2 NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [PaymentStatus] NVARCHAR(30) NOT NULL DEFAULT 'Unpaid',
    [PaymentMethod] NVARCHAR(50) NULL,
    [PaymentReference] NVARCHAR(100) NULL,
    [PaidAt] DATETIME2 NULL,
    [InvoiceNumber] NVARCHAR(100) NULL,
    [InvoiceDate] DATETIME2 NULL,
    [IsRecurring] BIT NOT NULL DEFAULT 0,
    [RecurrencePattern] NVARCHAR(50) NULL,
    [Notes] NVARCHAR(1000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_Expense_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Expense_Category] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[ExpenseCategory]([CategoryId]) ON DELETE NO ACTION
);
GO

-- ExpenseApproval Table
CREATE TABLE [dbo].[ExpenseApproval] (
    [ApprovalId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ExpenseId] UNIQUEIDENTIFIER NOT NULL,
    [ApprovalLevel] INT NOT NULL DEFAULT 1,
    [ApproverId] UNIQUEIDENTIFIER NOT NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [Comments] NVARCHAR(500) NULL,
    [ActionAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_ExpenseApproval_Expense] FOREIGN KEY ([ExpenseId]) REFERENCES [dbo].[Expense]([ExpenseId]) ON DELETE CASCADE
);
GO

-- ExpenseAttachment Table
CREATE TABLE [dbo].[ExpenseAttachment] (
    [AttachmentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ExpenseId] UNIQUEIDENTIFIER NOT NULL,
    [FileName] NVARCHAR(255) NOT NULL,
    [FileUrl] NVARCHAR(500) NOT NULL,
    [FileSize] BIGINT NOT NULL,
    [ContentType] NVARCHAR(100) NOT NULL,
    [AttachmentType] NVARCHAR(50) NOT NULL DEFAULT 'Invoice',
    [UploadedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UploadedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_ExpenseAttachment_Expense] FOREIGN KEY ([ExpenseId]) REFERENCES [dbo].[Expense]([ExpenseId]) ON DELETE CASCADE
);
GO

-- ExpensePayment Table
CREATE TABLE [dbo].[ExpensePayment] (
    [ExpensePaymentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ExpenseId] UNIQUEIDENTIFIER NOT NULL,
    [Amount] DECIMAL(12,2) NOT NULL,
    [PaymentMethod] NVARCHAR(50) NOT NULL,
    [PaymentReference] NVARCHAR(100) NULL,
    [PaymentDate] DATETIME2 NOT NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_ExpensePayment_Expense] FOREIGN KEY ([ExpenseId]) REFERENCES [dbo].[Expense]([ExpenseId]) ON DELETE CASCADE
);
GO

-- =============================================
-- OFFLINE PAYMENT TABLES
-- =============================================

-- OfflinePayment Table
CREATE TABLE [dbo].[OfflinePayment] (
    [OfflinePaymentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [BillId] UNIQUEIDENTIFIER NULL,
    [PaymentId] UNIQUEIDENTIFIER NULL,
    [ReceiptNumber] NVARCHAR(50) NOT NULL,
    [Amount] DECIMAL(12,2) NOT NULL,
    [PaymentMethod] NVARCHAR(30) NOT NULL,
    [PaymentDate] DATETIME2 NOT NULL,
    [ChequeNumber] NVARCHAR(50) NULL,
    [ChequeDate] DATETIME2 NULL,
    [BankName] NVARCHAR(100) NULL,
    [BranchName] NVARCHAR(100) NULL,
    [TransactionReference] NVARCHAR(100) NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [Notes] NVARCHAR(500) NULL,
    [CollectedBy] UNIQUEIDENTIFIER NOT NULL,
    [ApprovedBy] UNIQUEIDENTIFIER NULL,
    [ApprovedAt] DATETIME2 NULL,
    [RejectionReason] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_OfflinePayment_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OfflinePayment_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OfflinePayment_Bill] FOREIGN KEY ([BillId]) REFERENCES [dbo].[Bills]([BillId]) ON DELETE NO ACTION
);
GO

-- ChequeTracking Table
CREATE TABLE [dbo].[ChequeTracking] (
    [TrackingId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [OfflinePaymentId] UNIQUEIDENTIFIER NOT NULL,
    [ChequeNumber] NVARCHAR(50) NOT NULL,
    [ChequeDate] DATETIME2 NOT NULL,
    [BankName] NVARCHAR(100) NOT NULL,
    [Amount] DECIMAL(12,2) NOT NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Received',
    [DepositDate] DATETIME2 NULL,
    [ClearanceDate] DATETIME2 NULL,
    [BounceReason] NVARCHAR(200) NULL,
    [BouncedAt] DATETIME2 NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_ChequeTracking_OfflinePayment] FOREIGN KEY ([OfflinePaymentId]) REFERENCES [dbo].[OfflinePayment]([OfflinePaymentId]) ON DELETE CASCADE
);
GO

-- DailyCollectionSummary Table
CREATE TABLE [dbo].[DailyCollectionSummary] (
    [SummaryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [CollectionDate] DATE NOT NULL,
    [TotalCash] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [TotalCheque] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [TotalOnline] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [TotalAmount] DECIMAL(12,2) NOT NULL DEFAULT 0,
    [TransactionCount] INT NOT NULL DEFAULT 0,
    [CollectedBy] UNIQUEIDENTIFIER NOT NULL,
    [VerifiedBy] UNIQUEIDENTIFIER NULL,
    [VerifiedAt] DATETIME2 NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_DailyCollectionSummary_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- =============================================
-- COMPLAINT & HELPDESK TABLES
-- =============================================

-- ComplaintCategory Table
CREATE TABLE [dbo].[ComplaintCategory] (
    [CategoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [ParentCategoryId] UNIQUEIDENTIFIER NULL,
    [Name] NVARCHAR(100) NOT NULL,
    [Code] NVARCHAR(20) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [DefaultPriority] INT NOT NULL DEFAULT 3,
    [ExpectedResolutionHours] INT NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [DisplayOrder] INT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_ComplaintCategory_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ComplaintCategory_Parent] FOREIGN KEY ([ParentCategoryId]) REFERENCES [dbo].[ComplaintCategory]([CategoryId]) ON DELETE NO ACTION
);
GO

-- Complaints Table
CREATE TABLE [dbo].[Complaints] (
    [ComplaintId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NULL,
    [BuildingId] UNIQUEIDENTIFIER NULL,
    [CategoryId] UNIQUEIDENTIFIER NOT NULL,
    [ComplaintNumber] NVARCHAR(50) NOT NULL,
    [Subject] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(4000) NOT NULL,
    [Urgency] NVARCHAR(20) NOT NULL DEFAULT 'Medium',
    [Priority] INT NOT NULL DEFAULT 3,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Open',
    [SubStatus] NVARCHAR(50) NULL,
    [Location] NVARCHAR(500) NULL,
    [RaisedBy] UNIQUEIDENTIFIER NOT NULL,
    [RaisedAt] DATETIME2 NOT NULL,
    [AssignedTo] UNIQUEIDENTIFIER NULL,
    [AssignedVendorId] UNIQUEIDENTIFIER NULL,
    [AssignmentType] NVARCHAR(20) NULL,
    [AssignedAt] DATETIME2 NULL,
    [AssignmentNotes] NVARCHAR(1000) NULL,
    [ScheduledVisitDate] DATETIME2 NULL,
    [ExpectedResolutionDate] DATETIME2 NULL,
    [ResolvedAt] DATETIME2 NULL,
    [ResolvedBy] UNIQUEIDENTIFIER NULL,
    [ResolutionNotes] NVARCHAR(2000) NULL,
    [ClosedAt] DATETIME2 NULL,
    [ClosedBy] UNIQUEIDENTIFIER NULL,
    [IsSatisfied] BIT NULL,
    [Rating] INT NULL,
    [Feedback] NVARCHAR(1000) NULL,
    [IsEscalated] BIT NOT NULL DEFAULT 0,
    [EscalationLevel] INT NOT NULL DEFAULT 0,
    [EscalatedAt] DATETIME2 NULL,
    [EscalatedBy] UNIQUEIDENTIFIER NULL,
    [EscalationReason] NVARCHAR(500) NULL,
    [SlaBreached] BIT NOT NULL DEFAULT 0,
    [SlaBreachedAt] DATETIME2 NULL,
    [FirstResponseAt] DATETIME2 NULL,
    [FirstResponseSlaBreached] BIT NOT NULL DEFAULT 0,
    [Tags] NVARCHAR(500) NULL,
    [IsPrivate] BIT NOT NULL DEFAULT 0,
    [WatcherUserIds] NVARCHAR(MAX) NULL,
    [InternalNotes] NVARCHAR(2000) NULL,
    [ReopenCount] INT NOT NULL DEFAULT 0,
    [LastReopenedAt] DATETIME2 NULL,
    [LastReopenedBy] UNIQUEIDENTIFIER NULL,
    [ReopenReason] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_Complaints_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Complaints_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Complaints_Building] FOREIGN KEY ([BuildingId]) REFERENCES [dbo].[Building]([BuildingId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Complaints_Category] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[ComplaintCategory]([CategoryId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Complaints_RaisedBy] FOREIGN KEY ([RaisedBy]) REFERENCES [dbo].[User]([UserId]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Complaints_SocietyId_Status] ON [dbo].[Complaints]([SocietyId], [Status]);
CREATE INDEX [IX_Complaints_ComplaintNumber] ON [dbo].[Complaints]([ComplaintNumber]);
GO

-- ComplaintAttachment Table
CREATE TABLE [dbo].[ComplaintAttachment] (
    [AttachmentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ComplaintId] UNIQUEIDENTIFIER NOT NULL,
    [FileName] NVARCHAR(255) NOT NULL,
    [FileUrl] NVARCHAR(500) NOT NULL,
    [FileSize] BIGINT NOT NULL,
    [ContentType] NVARCHAR(100) NOT NULL,
    [AttachmentType] NVARCHAR(50) NOT NULL DEFAULT 'Image',
    [UploadedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UploadedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_ComplaintAttachment_Complaint] FOREIGN KEY ([ComplaintId]) REFERENCES [dbo].[Complaints]([ComplaintId]) ON DELETE CASCADE
);
GO

-- ComplaintComment Table
CREATE TABLE [dbo].[ComplaintComment] (
    [CommentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ComplaintId] UNIQUEIDENTIFIER NOT NULL,
    [ParentCommentId] UNIQUEIDENTIFIER NULL,
    [Content] NVARCHAR(4000) NOT NULL,
    [CommentType] NVARCHAR(30) NOT NULL DEFAULT 'Public',
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [IsEdited] BIT NOT NULL DEFAULT 0,
    [IsDeleted] BIT NOT NULL DEFAULT 0,
    CONSTRAINT [FK_ComplaintComment_Complaint] FOREIGN KEY ([ComplaintId]) REFERENCES [dbo].[Complaints]([ComplaintId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ComplaintComment_Parent] FOREIGN KEY ([ParentCommentId]) REFERENCES [dbo].[ComplaintComment]([CommentId]) ON DELETE NO ACTION
);
GO

-- ComplaintStatusHistory Table
CREATE TABLE [dbo].[ComplaintStatusHistory] (
    [HistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ComplaintId] UNIQUEIDENTIFIER NOT NULL,
    [FromStatus] NVARCHAR(30) NOT NULL,
    [ToStatus] NVARCHAR(30) NOT NULL,
    [Reason] NVARCHAR(500) NULL,
    [ChangedBy] UNIQUEIDENTIFIER NOT NULL,
    [ChangedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_ComplaintStatusHistory_Complaint] FOREIGN KEY ([ComplaintId]) REFERENCES [dbo].[Complaints]([ComplaintId]) ON DELETE CASCADE
);
GO

-- ComplaintAssignmentHistory Table
CREATE TABLE [dbo].[ComplaintAssignmentHistory] (
    [HistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ComplaintId] UNIQUEIDENTIFIER NOT NULL,
    [PreviousAssigneeId] UNIQUEIDENTIFIER NULL,
    [NewAssigneeId] UNIQUEIDENTIFIER NULL,
    [PreviousVendorId] UNIQUEIDENTIFIER NULL,
    [NewVendorId] UNIQUEIDENTIFIER NULL,
    [AssignmentType] NVARCHAR(20) NOT NULL,
    [Reason] NVARCHAR(500) NULL,
    [AssignedBy] UNIQUEIDENTIFIER NOT NULL,
    [AssignedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_ComplaintAssignmentHistory_Complaint] FOREIGN KEY ([ComplaintId]) REFERENCES [dbo].[Complaints]([ComplaintId]) ON DELETE CASCADE
);
GO

-- ComplaintActivityLog Table
CREATE TABLE [dbo].[ComplaintActivityLog] (
    [ActivityId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ComplaintId] UNIQUEIDENTIFIER NOT NULL,
    [ActivityType] NVARCHAR(50) NOT NULL,
    [Description] NVARCHAR(1000) NOT NULL,
    [OldValue] NVARCHAR(MAX) NULL,
    [NewValue] NVARCHAR(MAX) NULL,
    [PerformedBy] UNIQUEIDENTIFIER NOT NULL,
    [PerformedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [IpAddress] NVARCHAR(50) NULL,
    [UserAgent] NVARCHAR(500) NULL,
    CONSTRAINT [FK_ComplaintActivityLog_Complaint] FOREIGN KEY ([ComplaintId]) REFERENCES [dbo].[Complaints]([ComplaintId]) ON DELETE CASCADE
);
GO

-- ComplaintCommentMention Table
CREATE TABLE [dbo].[ComplaintCommentMention] (
    [MentionId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [CommentId] UNIQUEIDENTIFIER NOT NULL,
    [MentionedUserId] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_ComplaintCommentMention_Comment] FOREIGN KEY ([CommentId]) REFERENCES [dbo].[ComplaintComment]([CommentId]) ON DELETE CASCADE
);
GO

-- ComplaintCommentReaction Table
CREATE TABLE [dbo].[ComplaintCommentReaction] (
    [ReactionId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [CommentId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [ReactionType] NVARCHAR(20) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_ComplaintCommentReaction_Comment] FOREIGN KEY ([CommentId]) REFERENCES [dbo].[ComplaintComment]([CommentId]) ON DELETE CASCADE
);
GO

-- ComplaintCommentReadStatus Table
CREATE TABLE [dbo].[ComplaintCommentReadStatus] (
    [ReadStatusId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [CommentId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [ReadAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_ComplaintCommentReadStatus_Comment] FOREIGN KEY ([CommentId]) REFERENCES [dbo].[ComplaintComment]([CommentId]) ON DELETE CASCADE
);
GO

-- SlaConfiguration Table
CREATE TABLE [dbo].[SlaConfiguration] (
    [SlaConfigurationId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [CategoryId] UNIQUEIDENTIFIER NULL,
    [Urgency] NVARCHAR(20) NOT NULL,
    [FirstResponseHours] INT NOT NULL DEFAULT 4,
    [ResolutionHours] INT NOT NULL DEFAULT 48,
    [WarningThresholdPercent] INT NOT NULL DEFAULT 75,
    [AutoEscalate] BIT NOT NULL DEFAULT 1,
    [EscalationBeforeBreachHours] INT NOT NULL DEFAULT 2,
    [MaxEscalationLevels] INT NOT NULL DEFAULT 3,
    [EscalationLevel1UserId] UNIQUEIDENTIFIER NULL,
    [EscalationLevel2UserId] UNIQUEIDENTIFIER NULL,
    [EscalationLevel3UserId] UNIQUEIDENTIFIER NULL,
    [EmailNotifications] BIT NOT NULL DEFAULT 1,
    [SmsNotifications] BIT NOT NULL DEFAULT 0,
    [NotifyAssigneeOnWarning] BIT NOT NULL DEFAULT 1,
    [NotifyRaiserOnBreach] BIT NOT NULL DEFAULT 1,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [UseBusinessHours] BIT NOT NULL DEFAULT 0,
    [BusinessHoursStart] TIME NULL,
    [BusinessHoursEnd] TIME NULL,
    [ExcludeWeekends] BIT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_SlaConfiguration_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- SlaBreachEvent Table
CREATE TABLE [dbo].[SlaBreachEvent] (
    [BreachEventId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ComplaintId] UNIQUEIDENTIFIER NOT NULL,
    [SlaConfigurationId] UNIQUEIDENTIFIER NOT NULL,
    [BreachType] NVARCHAR(30) NOT NULL,
    [ExpectedAt] DATETIME2 NOT NULL,
    [BreachedAt] DATETIME2 NOT NULL,
    [DurationOverdueMinutes] INT NOT NULL,
    [EscalationLevel] INT NOT NULL DEFAULT 0,
    [NotificationsSent] BIT NOT NULL DEFAULT 0,
    [AcknowledgedBy] UNIQUEIDENTIFIER NULL,
    [AcknowledgedAt] DATETIME2 NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_SlaBreachEvent_Complaint] FOREIGN KEY ([ComplaintId]) REFERENCES [dbo].[Complaints]([ComplaintId]) ON DELETE CASCADE
);
GO

-- TicketSequence Table
CREATE TABLE [dbo].[TicketSequence] (
    [SequenceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [SequenceDate] DATE NOT NULL,
    [LastNumber] INT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_TicketSequence_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_TicketSequence_Society_Date] ON [dbo].[TicketSequence]([SocietyId], [SequenceDate]);
GO

-- TicketIdLog Table
CREATE TABLE [dbo].[TicketIdLog] (
    [LogId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [TicketId] NVARCHAR(50) NOT NULL,
    [EntityType] NVARCHAR(30) NOT NULL,
    [EntityId] UNIQUEIDENTIFIER NOT NULL,
    [GeneratedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_TicketIdLog_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- =============================================
-- VISITOR & SECURITY TABLES
-- =============================================

-- Visitors Table
CREATE TABLE [dbo].[Visitors] (
    [VisitorId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [PassNumber] NVARCHAR(50) NOT NULL,
    [Name] NVARCHAR(150) NOT NULL,
    [Mobile] NVARCHAR(30) NOT NULL,
    [Email] NVARCHAR(200) NULL,
    [PhotoUrl] NVARCHAR(1000) NULL,
    [IdProofType] NVARCHAR(30) NULL,
    [IdProofNumber] NVARCHAR(50) NULL,
    [Purpose] NVARCHAR(50) NOT NULL DEFAULT 'Guest',
    [PurposeDetails] NVARCHAR(500) NULL,
    [CompanyName] NVARCHAR(200) NULL,
    [NumberOfVisitors] INT NOT NULL DEFAULT 1,
    [AdditionalVisitorNames] NVARCHAR(1000) NULL,
    [HasVehicle] BIT NOT NULL DEFAULT 0,
    [VehicleType] NVARCHAR(30) NULL,
    [VehicleNumber] NVARCHAR(30) NULL,
    [ParkingSlot] NVARCHAR(30) NULL,
    [CarryingItems] BIT NOT NULL DEFAULT 0,
    [ItemsDescription] NVARCHAR(500) NULL,
    [EntryTime] DATETIME2 NOT NULL,
    [ExitTime] DATETIME2 NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'CheckedIn',
    [EntryGate] NVARCHAR(50) NULL,
    [ExitGate] NVARCHAR(50) NULL,
    [CheckedInBy] UNIQUEIDENTIFIER NULL,
    [CheckedOutBy] UNIQUEIDENTIFIER NULL,
    [ResidentApproved] BIT NULL,
    [ApprovedBy] UNIQUEIDENTIFIER NULL,
    [ApprovedAt] DATETIME2 NULL,
    [DenialReason] NVARCHAR(500) NULL,
    [IsPreApproved] BIT NOT NULL DEFAULT 0,
    [PreApprovalId] UNIQUEIDENTIFIER NULL,
    [QrCode] NVARCHAR(MAX) NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_Visitors_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Visitors_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Visitors_SocietyId_EntryTime] ON [dbo].[Visitors]([SocietyId], [EntryTime]);
CREATE INDEX [IX_Visitors_PassNumber] ON [dbo].[Visitors]([PassNumber]);
GO

-- VisitorPreApproval Table
CREATE TABLE [dbo].[VisitorPreApproval] (
    [PreApprovalId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [VisitorName] NVARCHAR(150) NOT NULL,
    [VisitorMobile] NVARCHAR(30) NOT NULL,
    [Purpose] NVARCHAR(50) NOT NULL,
    [ExpectedDate] DATE NOT NULL,
    [ExpectedTimeFrom] TIME NULL,
    [ExpectedTimeTo] TIME NULL,
    [NumberOfVisitors] INT NOT NULL DEFAULT 1,
    [VehicleNumber] NVARCHAR(30) NULL,
    [SpecialInstructions] NVARCHAR(500) NULL,
    [QrCode] NVARCHAR(MAX) NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Active',
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [ExpiresAt] DATETIME2 NOT NULL,
    [UsedAt] DATETIME2 NULL,
    CONSTRAINT [FK_VisitorPreApproval_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_VisitorPreApproval_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION
);
GO

-- FrequentVisitor Table
CREATE TABLE [dbo].[FrequentVisitor] (
    [FrequentVisitorId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [Name] NVARCHAR(150) NOT NULL,
    [Mobile] NVARCHAR(30) NOT NULL,
    [Purpose] NVARCHAR(50) NOT NULL,
    [CompanyName] NVARCHAR(200) NULL,
    [PhotoUrl] NVARCHAR(1000) NULL,
    [IdProofType] NVARCHAR(30) NULL,
    [IdProofNumber] NVARCHAR(50) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [ValidFrom] DATETIME2 NOT NULL,
    [ValidTo] DATETIME2 NULL,
    [AllowedDays] NVARCHAR(50) NULL,
    [AllowedTimeFrom] TIME NULL,
    [AllowedTimeTo] TIME NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_FrequentVisitor_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_FrequentVisitor_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION
);
GO

-- VisitorBlacklist Table
CREATE TABLE [dbo].[VisitorBlacklist] (
    [BlacklistId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [Name] NVARCHAR(150) NOT NULL,
    [Mobile] NVARCHAR(30) NOT NULL,
    [IdProofType] NVARCHAR(30) NULL,
    [IdProofNumber] NVARCHAR(50) NULL,
    [PhotoUrl] NVARCHAR(1000) NULL,
    [Reason] NVARCHAR(500) NOT NULL,
    [BlacklistedBy] UNIQUEIDENTIFIER NOT NULL,
    [BlacklistedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [IsActive] BIT NOT NULL DEFAULT 1,
    [ExpiresAt] DATETIME2 NULL,
    CONSTRAINT [FK_VisitorBlacklist_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- VisitorPassSequence Table
CREATE TABLE [dbo].[VisitorPassSequence] (
    [SequenceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [SequenceDate] DATE NOT NULL,
    [LastNumber] INT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_VisitorPassSequence_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_VisitorPassSequence_Society_Date] ON [dbo].[VisitorPassSequence]([SocietyId], [SequenceDate]);
GO

-- VisitorApprovalRequest Table
CREATE TABLE [dbo].[VisitorApprovalRequest] (
    [RequestId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [VisitorId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [ResidentUserId] UNIQUEIDENTIFIER NOT NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [ApprovalToken] NVARCHAR(100) NOT NULL,
    [DenialReason] NVARCHAR(500) NULL,
    [Instructions] NVARCHAR(500) NULL,
    [ParkingSlot] NVARCHAR(30) NULL,
    [SmsSent] BIT NOT NULL DEFAULT 0,
    [PushSent] BIT NOT NULL DEFAULT 0,
    [WhatsAppSent] BIT NOT NULL DEFAULT 0,
    [ReminderCount] INT NOT NULL DEFAULT 0,
    [LastReminderAt] DATETIME2 NULL,
    [ExpiresAt] DATETIME2 NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [RespondedAt] DATETIME2 NULL,
    CONSTRAINT [FK_VisitorApprovalRequest_Visitor] FOREIGN KEY ([VisitorId]) REFERENCES [dbo].[Visitors]([VisitorId]) ON DELETE CASCADE,
    CONSTRAINT [FK_VisitorApprovalRequest_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_VisitorApprovalRequest_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_VisitorApprovalRequest_Resident] FOREIGN KEY ([ResidentUserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE NO ACTION
);
GO

CREATE UNIQUE INDEX [IX_VisitorApprovalRequest_Token] ON [dbo].[VisitorApprovalRequest]([ApprovalToken]);
GO

-- =============================================
-- DELIVERY TABLES
-- =============================================

-- Delivery Table
CREATE TABLE [dbo].[Delivery] (
    [DeliveryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [PassNumber] NVARCHAR(50) NOT NULL,
    [CourierCompany] NVARCHAR(100) NULL,
    [CourierPersonName] NVARCHAR(150) NULL,
    [CourierPersonMobile] NVARCHAR(30) NULL,
    [AwbNumber] NVARCHAR(100) NULL,
    [DeliveryType] NVARCHAR(50) NOT NULL DEFAULT 'Parcel',
    [PackageCount] INT NOT NULL DEFAULT 1,
    [PackageDescription] NVARCHAR(500) NULL,
    [PackagePhotoUrl] NVARCHAR(1000) NULL,
    [SignatureUrl] NVARCHAR(1000) NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [EntryTime] DATETIME2 NOT NULL,
    [CollectedAt] DATETIME2 NULL,
    [CollectedBy] UNIQUEIDENTIFIER NULL,
    [ReceivedBy] NVARCHAR(150) NULL,
    [ReceiverRelation] NVARCHAR(50) NULL,
    [ReceiverMobile] NVARCHAR(30) NULL,
    [EntryGate] NVARCHAR(50) NULL,
    [CheckedInBy] UNIQUEIDENTIFIER NULL,
    [IsPreApproved] BIT NOT NULL DEFAULT 0,
    [PreApprovalId] UNIQUEIDENTIFIER NULL,
    [StorageLocation] NVARCHAR(100) NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_Delivery_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Delivery_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Delivery_SocietyId_Status] ON [dbo].[Delivery]([SocietyId], [Status]);
CREATE INDEX [IX_Delivery_PassNumber] ON [dbo].[Delivery]([PassNumber]);
GO

-- DeliveryPreApproval Table
CREATE TABLE [dbo].[DeliveryPreApproval] (
    [PreApprovalId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [CourierCompany] NVARCHAR(100) NULL,
    [AwbNumber] NVARCHAR(100) NULL,
    [ExpectedDate] DATE NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Active',
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [ExpiresAt] DATETIME2 NOT NULL,
    [UsedAt] DATETIME2 NULL,
    CONSTRAINT [FK_DeliveryPreApproval_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_DeliveryPreApproval_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION
);
GO

-- DeliveryStatusHistory Table
CREATE TABLE [dbo].[DeliveryStatusHistory] (
    [HistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [DeliveryId] UNIQUEIDENTIFIER NOT NULL,
    [FromStatus] NVARCHAR(30) NOT NULL,
    [ToStatus] NVARCHAR(30) NOT NULL,
    [Notes] NVARCHAR(500) NULL,
    [ChangedBy] UNIQUEIDENTIFIER NOT NULL,
    [ChangedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_DeliveryStatusHistory_Delivery] FOREIGN KEY ([DeliveryId]) REFERENCES [dbo].[Delivery]([DeliveryId]) ON DELETE CASCADE
);
GO

-- DeliveryPassSequence Table
CREATE TABLE [dbo].[DeliveryPassSequence] (
    [SequenceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [SequenceDate] DATE NOT NULL,
    [LastNumber] INT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_DeliveryPassSequence_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_DeliveryPassSequence_Society_Date] ON [dbo].[DeliveryPassSequence]([SocietyId], [SequenceDate]);
GO

-- =============================================
-- NOTIFICATION TABLES
-- =============================================

-- UserDeviceToken Table
CREATE TABLE [dbo].[UserDeviceToken] (
    [TokenId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [DeviceToken] NVARCHAR(500) NOT NULL,
    [Platform] NVARCHAR(20) NOT NULL,
    [DeviceId] NVARCHAR(200) NULL,
    [DeviceName] NVARCHAR(200) NULL,
    [AppVersion] NVARCHAR(20) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [LastUsedAt] DATETIME2 NULL,
    CONSTRAINT [FK_UserDeviceToken_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE CASCADE
);
GO

-- NotificationLog Table
CREATE TABLE [dbo].[NotificationLog] (
    [LogId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [NotificationType] NVARCHAR(50) NOT NULL,
    [Channel] NVARCHAR(20) NOT NULL,
    [Title] NVARCHAR(200) NOT NULL,
    [Body] NVARCHAR(2000) NOT NULL,
    [Data] NVARCHAR(MAX) NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [ErrorMessage] NVARCHAR(500) NULL,
    [SentAt] DATETIME2 NULL,
    [ReadAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_NotificationLog_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE CASCADE
);
GO

-- UserNotificationPreference Table
CREATE TABLE [dbo].[UserNotificationPreference] (
    [PreferenceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [NotificationType] NVARCHAR(50) NOT NULL,
    [PushEnabled] BIT NOT NULL DEFAULT 1,
    [EmailEnabled] BIT NOT NULL DEFAULT 1,
    [SmsEnabled] BIT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_UserNotificationPreference_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE CASCADE
);
GO

-- =============================================
-- ANNOUNCEMENT TABLES
-- =============================================

-- Announcement Table
CREATE TABLE [dbo].[Announcement] (
    [AnnouncementId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [AnnouncementNumber] NVARCHAR(50) NOT NULL,
    [Title] NVARCHAR(200) NOT NULL,
    [Content] NVARCHAR(MAX) NOT NULL,
    [Category] NVARCHAR(50) NOT NULL DEFAULT 'General',
    [Priority] NVARCHAR(20) NOT NULL DEFAULT 'Normal',
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Draft',
    [TargetAudience] NVARCHAR(500) NULL,
    [TargetBuildingIds] NVARCHAR(MAX) NULL,
    [TargetWingIds] NVARCHAR(MAX) NULL,
    [TargetFloors] NVARCHAR(500) NULL,
    [TargetUnitTypes] NVARCHAR(500) NULL,
    [PublishedAt] DATETIME2 NULL,
    [ExpiresAt] DATETIME2 NULL,
    [IsPinned] BIT NOT NULL DEFAULT 0,
    [AllowComments] BIT NOT NULL DEFAULT 1,
    [AllowReactions] BIT NOT NULL DEFAULT 1,
    [RequireAcknowledgement] BIT NOT NULL DEFAULT 0,
    [SendPushNotification] BIT NOT NULL DEFAULT 1,
    [SendEmail] BIT NOT NULL DEFAULT 0,
    [SendSms] BIT NOT NULL DEFAULT 0,
    [ViewCount] INT NOT NULL DEFAULT 0,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_Announcement_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_Announcement_SocietyId_Status] ON [dbo].[Announcement]([SocietyId], [Status]);
GO

-- AnnouncementAttachment Table
CREATE TABLE [dbo].[AnnouncementAttachment] (
    [AttachmentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [AnnouncementId] UNIQUEIDENTIFIER NOT NULL,
    [FileName] NVARCHAR(255) NOT NULL,
    [FileUrl] NVARCHAR(500) NOT NULL,
    [FileSize] BIGINT NOT NULL,
    [ContentType] NVARCHAR(100) NOT NULL,
    [DisplayOrder] INT NOT NULL DEFAULT 0,
    [UploadedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_AnnouncementAttachment_Announcement] FOREIGN KEY ([AnnouncementId]) REFERENCES [dbo].[Announcement]([AnnouncementId]) ON DELETE CASCADE
);
GO

-- AnnouncementReadReceipt Table
CREATE TABLE [dbo].[AnnouncementReadReceipt] (
    [ReceiptId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [AnnouncementId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [ReadAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [Acknowledged] BIT NOT NULL DEFAULT 0,
    [AcknowledgedAt] DATETIME2 NULL,
    CONSTRAINT [FK_AnnouncementReadReceipt_Announcement] FOREIGN KEY ([AnnouncementId]) REFERENCES [dbo].[Announcement]([AnnouncementId]) ON DELETE CASCADE
);
GO

-- AnnouncementReaction Table
CREATE TABLE [dbo].[AnnouncementReaction] (
    [ReactionId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [AnnouncementId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [ReactionType] NVARCHAR(20) NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_AnnouncementReaction_Announcement] FOREIGN KEY ([AnnouncementId]) REFERENCES [dbo].[Announcement]([AnnouncementId]) ON DELETE CASCADE
);
GO

-- AnnouncementComment Table
CREATE TABLE [dbo].[AnnouncementComment] (
    [CommentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [AnnouncementId] UNIQUEIDENTIFIER NOT NULL,
    [ParentCommentId] UNIQUEIDENTIFIER NULL,
    [Content] NVARCHAR(2000) NOT NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [IsEdited] BIT NOT NULL DEFAULT 0,
    [IsDeleted] BIT NOT NULL DEFAULT 0,
    CONSTRAINT [FK_AnnouncementComment_Announcement] FOREIGN KEY ([AnnouncementId]) REFERENCES [dbo].[Announcement]([AnnouncementId]) ON DELETE CASCADE
);
GO

-- AnnouncementSequence Table
CREATE TABLE [dbo].[AnnouncementSequence] (
    [SequenceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [SequenceYear] INT NOT NULL,
    [LastNumber] INT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_AnnouncementSequence_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- =============================================
-- Continue in Part 2 file due to size...
-- =============================================

PRINT 'Part 1 of database schema created successfully.';
PRINT 'Please run CreateDatabase_Part2.sql to complete the setup.';
GO
