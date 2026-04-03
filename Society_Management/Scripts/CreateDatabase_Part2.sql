-- =============================================
-- Society Management Database Creation Script - Part 2
-- Run this after CreateDatabase.sql
-- =============================================

-- =============================================
-- TARGETED MESSAGING TABLES
-- =============================================

-- TargetedMessage Table
CREATE TABLE [dbo].[TargetedMessage] (
    [MessageId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [MessageNumber] NVARCHAR(50) NOT NULL,
    [Subject] NVARCHAR(200) NOT NULL,
    [Content] NVARCHAR(MAX) NOT NULL,
    [MessageType] NVARCHAR(50) NOT NULL DEFAULT 'General',
    [Priority] NVARCHAR(20) NOT NULL DEFAULT 'Normal',
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Draft',
    [TargetType] NVARCHAR(50) NOT NULL,
    [TargetUserIds] NVARCHAR(MAX) NULL,
    [TargetUnitIds] NVARCHAR(MAX) NULL,
    [TargetBuildingIds] NVARCHAR(MAX) NULL,
    [TargetRoleIds] NVARCHAR(MAX) NULL,
    [SendPush] BIT NOT NULL DEFAULT 1,
    [SendEmail] BIT NOT NULL DEFAULT 0,
    [SendSms] BIT NOT NULL DEFAULT 0,
    [ScheduledAt] DATETIME2 NULL,
    [SentAt] DATETIME2 NULL,
    [TotalRecipients] INT NOT NULL DEFAULT 0,
    [DeliveredCount] INT NOT NULL DEFAULT 0,
    [ReadCount] INT NOT NULL DEFAULT 0,
    [FailedCount] INT NOT NULL DEFAULT 0,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_TargetedMessage_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- TargetedMessageDelivery Table
CREATE TABLE [dbo].[TargetedMessageDelivery] (
    [DeliveryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [MessageId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [Channel] NVARCHAR(20) NOT NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [SentAt] DATETIME2 NULL,
    [DeliveredAt] DATETIME2 NULL,
    [ReadAt] DATETIME2 NULL,
    [FailureReason] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_TargetedMessageDelivery_Message] FOREIGN KEY ([MessageId]) REFERENCES [dbo].[TargetedMessage]([MessageId]) ON DELETE CASCADE
);
GO

-- MessageTemplate Table
CREATE TABLE [dbo].[MessageTemplate] (
    [TemplateId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [Name] NVARCHAR(100) NOT NULL,
    [Subject] NVARCHAR(200) NOT NULL,
    [Content] NVARCHAR(MAX) NOT NULL,
    [Category] NVARCHAR(50) NOT NULL,
    [Variables] NVARCHAR(500) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_MessageTemplate_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- TargetedMessageSequence Table
CREATE TABLE [dbo].[TargetedMessageSequence] (
    [SequenceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [SequenceYear] INT NOT NULL,
    [LastNumber] INT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_TargetedMessageSequence_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- =============================================
-- EMERGENCY ALERT TABLES
-- =============================================

-- EmergencyAlert Table
CREATE TABLE [dbo].[EmergencyAlert] (
    [AlertId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [AlertNumber] NVARCHAR(50) NOT NULL,
    [AlertType] NVARCHAR(50) NOT NULL,
    [Severity] NVARCHAR(20) NOT NULL DEFAULT 'High',
    [Title] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(2000) NOT NULL,
    [Instructions] NVARCHAR(2000) NULL,
    [Location] NVARCHAR(500) NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Active',
    [AffectedArea] NVARCHAR(500) NULL,
    [TargetAllResidents] BIT NOT NULL DEFAULT 1,
    [TargetBuildingIds] NVARCHAR(MAX) NULL,
    [TargetWingIds] NVARCHAR(MAX) NULL,
    [SendPush] BIT NOT NULL DEFAULT 1,
    [SendSms] BIT NOT NULL DEFAULT 1,
    [SendEmail] BIT NOT NULL DEFAULT 0,
    [TriggerSiren] BIT NOT NULL DEFAULT 0,
    [RequireAcknowledgement] BIT NOT NULL DEFAULT 0,
    [TotalRecipients] INT NOT NULL DEFAULT 0,
    [AcknowledgedCount] INT NOT NULL DEFAULT 0,
    [SafeCount] INT NOT NULL DEFAULT 0,
    [NeedHelpCount] INT NOT NULL DEFAULT 0,
    [TriggeredBy] UNIQUEIDENTIFIER NOT NULL,
    [TriggeredAt] DATETIME2 NOT NULL,
    [ResolvedAt] DATETIME2 NULL,
    [ResolvedBy] UNIQUEIDENTIFIER NULL,
    [ResolutionNotes] NVARCHAR(1000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_EmergencyAlert_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- EmergencyAlertDelivery Table
CREATE TABLE [dbo].[EmergencyAlertDelivery] (
    [DeliveryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [AlertId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [Channel] NVARCHAR(20) NOT NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [SentAt] DATETIME2 NULL,
    [DeliveredAt] DATETIME2 NULL,
    [FailureReason] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_EmergencyAlertDelivery_Alert] FOREIGN KEY ([AlertId]) REFERENCES [dbo].[EmergencyAlert]([AlertId]) ON DELETE CASCADE
);
GO

-- EmergencyAlertResponse Table
CREATE TABLE [dbo].[EmergencyAlertResponse] (
    [ResponseId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [AlertId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [ResponseType] NVARCHAR(30) NOT NULL,
    [Message] NVARCHAR(500) NULL,
    [Location] NVARCHAR(500) NULL,
    [RespondedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_EmergencyAlertResponse_Alert] FOREIGN KEY ([AlertId]) REFERENCES [dbo].[EmergencyAlert]([AlertId]) ON DELETE CASCADE
);
GO

-- EmergencyAlertUpdate Table
CREATE TABLE [dbo].[EmergencyAlertUpdate] (
    [UpdateId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [AlertId] UNIQUEIDENTIFIER NOT NULL,
    [UpdateType] NVARCHAR(50) NOT NULL,
    [Title] NVARCHAR(200) NOT NULL,
    [Content] NVARCHAR(2000) NOT NULL,
    [SendNotification] BIT NOT NULL DEFAULT 1,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_EmergencyAlertUpdate_Alert] FOREIGN KEY ([AlertId]) REFERENCES [dbo].[EmergencyAlert]([AlertId]) ON DELETE CASCADE
);
GO

-- EmergencyAlertSequence Table
CREATE TABLE [dbo].[EmergencyAlertSequence] (
    [SequenceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [SequenceYear] INT NOT NULL,
    [LastNumber] INT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_EmergencyAlertSequence_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- EmergencyContact Table
CREATE TABLE [dbo].[EmergencyContact] (
    [ContactId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [Name] NVARCHAR(150) NOT NULL,
    [ContactType] NVARCHAR(50) NOT NULL,
    [Phone] NVARCHAR(30) NOT NULL,
    [AlternatePhone] NVARCHAR(30) NULL,
    [Email] NVARCHAR(200) NULL,
    [Address] NVARCHAR(500) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [DisplayOrder] INT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_EmergencyContact_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- =============================================
-- VENDOR TABLES
-- =============================================

-- Vendor Table
CREATE TABLE [dbo].[Vendor] (
    [VendorId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [VendorCode] NVARCHAR(50) NOT NULL,
    [Name] NVARCHAR(200) NOT NULL,
    [CompanyName] NVARCHAR(200) NULL,
    [ContactPerson] NVARCHAR(150) NULL,
    [Email] NVARCHAR(200) NULL,
    [Phone] NVARCHAR(30) NOT NULL,
    [AlternatePhone] NVARCHAR(30) NULL,
    [Address] NVARCHAR(500) NULL,
    [City] NVARCHAR(100) NULL,
    [State] NVARCHAR(100) NULL,
    [PinCode] NVARCHAR(10) NULL,
    [GstNumber] NVARCHAR(50) NULL,
    [PanNumber] NVARCHAR(50) NULL,
    [BankName] NVARCHAR(100) NULL,
    [BankAccountNumber] NVARCHAR(50) NULL,
    [BankIfscCode] NVARCHAR(20) NULL,
    [ServiceCategories] NVARCHAR(500) NULL,
    [Rating] DECIMAL(3,2) NULL,
    [TotalRatings] INT NOT NULL DEFAULT 0,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Active',
    [IsPreferred] BIT NOT NULL DEFAULT 0,
    [Notes] NVARCHAR(1000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_Vendor_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_Vendor_SocietyId_Status] ON [dbo].[Vendor]([SocietyId], [Status]);
GO

-- VendorContract Table
CREATE TABLE [dbo].[VendorContract] (
    [ContractId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [VendorId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [ContractNumber] NVARCHAR(50) NOT NULL,
    [Title] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(2000) NULL,
    [ContractType] NVARCHAR(50) NOT NULL,
    [ContractValue] DECIMAL(12,2) NOT NULL,
    [PaymentTerms] NVARCHAR(500) NULL,
    [StartDate] DATETIME2 NOT NULL,
    [EndDate] DATETIME2 NOT NULL,
    [RenewalDate] DATETIME2 NULL,
    [AutoRenewal] BIT NOT NULL DEFAULT 0,
    [RenewalPeriodMonths] INT NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Active',
    [TermsAndConditions] NVARCHAR(MAX) NULL,
    [Notes] NVARCHAR(1000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_VendorContract_Vendor] FOREIGN KEY ([VendorId]) REFERENCES [dbo].[Vendor]([VendorId]) ON DELETE CASCADE,
    CONSTRAINT [FK_VendorContract_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION
);
GO

-- VendorDocument Table
CREATE TABLE [dbo].[VendorDocument] (
    [DocumentId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [VendorId] UNIQUEIDENTIFIER NOT NULL,
    [DocumentType] NVARCHAR(50) NOT NULL,
    [DocumentName] NVARCHAR(200) NOT NULL,
    [FileUrl] NVARCHAR(500) NOT NULL,
    [FileSize] BIGINT NOT NULL,
    [ContentType] NVARCHAR(100) NOT NULL,
    [ExpiryDate] DATETIME2 NULL,
    [IsVerified] BIT NOT NULL DEFAULT 0,
    [VerifiedBy] UNIQUEIDENTIFIER NULL,
    [VerifiedAt] DATETIME2 NULL,
    [UploadedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UploadedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_VendorDocument_Vendor] FOREIGN KEY ([VendorId]) REFERENCES [dbo].[Vendor]([VendorId]) ON DELETE CASCADE
);
GO

-- VendorRating Table
CREATE TABLE [dbo].[VendorRating] (
    [RatingId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [VendorId] UNIQUEIDENTIFIER NOT NULL,
    [WorkOrderId] UNIQUEIDENTIFIER NULL,
    [ComplaintId] UNIQUEIDENTIFIER NULL,
    [Rating] INT NOT NULL,
    [QualityRating] INT NULL,
    [TimelinessRating] INT NULL,
    [CommunicationRating] INT NULL,
    [Review] NVARCHAR(1000) NULL,
    [RatedBy] UNIQUEIDENTIFIER NOT NULL,
    [RatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_VendorRating_Vendor] FOREIGN KEY ([VendorId]) REFERENCES [dbo].[Vendor]([VendorId]) ON DELETE CASCADE
);
GO

-- VendorWorkOrder Table
CREATE TABLE [dbo].[VendorWorkOrder] (
    [WorkOrderId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [VendorId] UNIQUEIDENTIFIER NOT NULL,
    [ComplaintId] UNIQUEIDENTIFIER NULL,
    [WorkOrderNumber] NVARCHAR(50) NOT NULL,
    [Title] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(2000) NOT NULL,
    [WorkType] NVARCHAR(50) NOT NULL,
    [Priority] NVARCHAR(20) NOT NULL DEFAULT 'Normal',
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [Location] NVARCHAR(500) NULL,
    [ScheduledDate] DATETIME2 NULL,
    [ScheduledTimeSlot] NVARCHAR(50) NULL,
    [StartedAt] DATETIME2 NULL,
    [CompletedAt] DATETIME2 NULL,
    [EstimatedCost] DECIMAL(12,2) NULL,
    [ActualCost] DECIMAL(12,2) NULL,
    [LaborCost] DECIMAL(12,2) NULL,
    [MaterialCost] DECIMAL(12,2) NULL,
    [Notes] NVARCHAR(1000) NULL,
    [CompletionNotes] NVARCHAR(2000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_VendorWorkOrder_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_VendorWorkOrder_Vendor] FOREIGN KEY ([VendorId]) REFERENCES [dbo].[Vendor]([VendorId]) ON DELETE NO ACTION
);
GO

-- VendorRenewalReminder Table
CREATE TABLE [dbo].[VendorRenewalReminder] (
    [ReminderId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [ContractId] UNIQUEIDENTIFIER NOT NULL,
    [ReminderDate] DATETIME2 NOT NULL,
    [ReminderType] NVARCHAR(50) NOT NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [SentAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_VendorRenewalReminder_Contract] FOREIGN KEY ([ContractId]) REFERENCES [dbo].[VendorContract]([ContractId]) ON DELETE CASCADE
);
GO

-- VendorSequence Table
CREATE TABLE [dbo].[VendorSequence] (
    [SequenceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [SequenceType] NVARCHAR(30) NOT NULL,
    [SequenceYear] INT NOT NULL,
    [LastNumber] INT NOT NULL DEFAULT 0,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_VendorSequence_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- WorkOrderStatusHistory Table
CREATE TABLE [dbo].[WorkOrderStatusHistory] (
    [HistoryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [WorkOrderId] UNIQUEIDENTIFIER NOT NULL,
    [FromStatus] NVARCHAR(30) NOT NULL,
    [ToStatus] NVARCHAR(30) NOT NULL,
    [Notes] NVARCHAR(500) NULL,
    [ChangedBy] UNIQUEIDENTIFIER NOT NULL,
    [ChangedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_WorkOrderStatusHistory_WorkOrder] FOREIGN KEY ([WorkOrderId]) REFERENCES [dbo].[VendorWorkOrder]([WorkOrderId]) ON DELETE CASCADE
);
GO

-- WorkOrderMaterial Table
CREATE TABLE [dbo].[WorkOrderMaterial] (
    [MaterialId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [WorkOrderId] UNIQUEIDENTIFIER NOT NULL,
    [MaterialName] NVARCHAR(200) NOT NULL,
    [Quantity] DECIMAL(10,2) NOT NULL,
    [Unit] NVARCHAR(30) NOT NULL,
    [UnitCost] DECIMAL(12,2) NOT NULL,
    [TotalCost] DECIMAL(12,2) NOT NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_WorkOrderMaterial_WorkOrder] FOREIGN KEY ([WorkOrderId]) REFERENCES [dbo].[VendorWorkOrder]([WorkOrderId]) ON DELETE CASCADE
);
GO

-- WorkOrderLabor Table
CREATE TABLE [dbo].[WorkOrderLabor] (
    [LaborId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [WorkOrderId] UNIQUEIDENTIFIER NOT NULL,
    [WorkerName] NVARCHAR(150) NOT NULL,
    [WorkType] NVARCHAR(100) NOT NULL,
    [HoursWorked] DECIMAL(5,2) NOT NULL,
    [HourlyRate] DECIMAL(10,2) NOT NULL,
    [TotalCost] DECIMAL(12,2) NOT NULL,
    [WorkDate] DATETIME2 NOT NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_WorkOrderLabor_WorkOrder] FOREIGN KEY ([WorkOrderId]) REFERENCES [dbo].[VendorWorkOrder]([WorkOrderId]) ON DELETE CASCADE
);
GO

-- =============================================
-- WEBHOOK TABLES
-- =============================================

-- WebhookEventLog Table
CREATE TABLE [dbo].[WebhookEventLog] (
    [EventLogId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [GatewayName] NVARCHAR(50) NOT NULL,
    [EventType] NVARCHAR(100) NOT NULL,
    [EventId] NVARCHAR(200) NULL,
    [PaymentId] UNIQUEIDENTIFIER NULL,
    [RawPayload] NVARCHAR(MAX) NOT NULL,
    [Signature] NVARCHAR(500) NULL,
    [IsSignatureValid] BIT NULL,
    [ProcessingStatus] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [ProcessingAttempts] INT NOT NULL DEFAULT 0,
    [LastAttemptAt] DATETIME2 NULL,
    [ProcessedAt] DATETIME2 NULL,
    [ErrorMessage] NVARCHAR(2000) NULL,
    [IpAddress] NVARCHAR(50) NULL,
    [UserAgent] NVARCHAR(500) NULL,
    [ReceivedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE INDEX [IX_WebhookEventLog_EventId] ON [dbo].[WebhookEventLog]([EventId]);
CREATE INDEX [IX_WebhookEventLog_ProcessingStatus] ON [dbo].[WebhookEventLog]([ProcessingStatus]);
GO

-- WebhookProcessingLock Table
CREATE TABLE [dbo].[WebhookProcessingLock] (
    [LockId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [EventId] NVARCHAR(200) NOT NULL,
    [LockToken] NVARCHAR(100) NOT NULL,
    [LockedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [ExpiresAt] DATETIME2 NOT NULL,
    [ProcessorId] NVARCHAR(100) NULL
);
GO

CREATE UNIQUE INDEX [IX_WebhookProcessingLock_EventId] ON [dbo].[WebhookProcessingLock]([EventId]);
GO

-- WebhookRetryQueue Table
CREATE TABLE [dbo].[WebhookRetryQueue] (
    [RetryQueueId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [EventLogId] UNIQUEIDENTIFIER NOT NULL,
    [RetryCount] INT NOT NULL DEFAULT 0,
    [MaxRetries] INT NOT NULL DEFAULT 5,
    [NextRetryAt] DATETIME2 NOT NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [LastError] NVARCHAR(2000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_WebhookRetryQueue_EventLog] FOREIGN KEY ([EventLogId]) REFERENCES [dbo].[WebhookEventLog]([EventLogId]) ON DELETE CASCADE
);
GO

-- WebhookConfiguration Table
CREATE TABLE [dbo].[WebhookConfiguration] (
    [ConfigurationId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [GatewayName] NVARCHAR(50) NOT NULL,
    [EndpointUrl] NVARCHAR(500) NOT NULL,
    [SecretKey] NVARCHAR(500) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [EventTypes] NVARCHAR(1000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_WebhookConfiguration_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- WebhookStatistics Table
CREATE TABLE [dbo].[WebhookStatistics] (
    [StatisticsId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [GatewayName] NVARCHAR(50) NOT NULL,
    [StatDate] DATE NOT NULL,
    [TotalReceived] INT NOT NULL DEFAULT 0,
    [TotalProcessed] INT NOT NULL DEFAULT 0,
    [TotalFailed] INT NOT NULL DEFAULT 0,
    [AvgProcessingTimeMs] INT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL
);
GO

-- =============================================
-- AUDIT LOG TABLES
-- =============================================

-- AuditLog Table
CREATE TABLE [dbo].[AuditLog] (
    [AuditLogId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [UserId] UNIQUEIDENTIFIER NULL,
    [UserName] NVARCHAR(150) NULL,
    [UserEmail] NVARCHAR(200) NULL,
    [UserRoles] NVARCHAR(500) NULL,
    [EntityType] NVARCHAR(100) NOT NULL,
    [EntityId] NVARCHAR(100) NULL,
    [Action] NVARCHAR(50) NOT NULL,
    [HttpMethod] NVARCHAR(10) NOT NULL,
    [RequestPath] NVARCHAR(500) NOT NULL,
    [QueryString] NVARCHAR(2000) NULL,
    [RequestBody] NVARCHAR(MAX) NULL,
    [ResponseStatusCode] INT NOT NULL,
    [ResponseBody] NVARCHAR(MAX) NULL,
    [OldValues] NVARCHAR(MAX) NULL,
    [NewValues] NVARCHAR(MAX) NULL,
    [ChangedProperties] NVARCHAR(MAX) NULL,
    [IpAddress] NVARCHAR(50) NULL,
    [UserAgent] NVARCHAR(500) NULL,
    [Duration] INT NOT NULL DEFAULT 0,
    [IsSuccessful] BIT NOT NULL DEFAULT 1,
    [ErrorMessage] NVARCHAR(2000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE INDEX [IX_AuditLog_SocietyId_CreatedAt] ON [dbo].[AuditLog]([SocietyId], [CreatedAt]);
CREATE INDEX [IX_AuditLog_UserId_CreatedAt] ON [dbo].[AuditLog]([UserId], [CreatedAt]);
CREATE INDEX [IX_AuditLog_EntityType_EntityId] ON [dbo].[AuditLog]([EntityType], [EntityId]);
GO

-- AuditLogRetentionPolicy Table
CREATE TABLE [dbo].[AuditLogRetentionPolicy] (
    [PolicyId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [EntityType] NVARCHAR(100) NULL,
    [Action] NVARCHAR(50) NULL,
    [RetentionDays] INT NOT NULL DEFAULT 365,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL
);
GO

-- AuditLogAlert Table
CREATE TABLE [dbo].[AuditLogAlert] (
    [AlertId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [AlertType] NVARCHAR(50) NOT NULL,
    [Condition] NVARCHAR(500) NOT NULL,
    [Threshold] INT NULL,
    [TimeWindowMinutes] INT NULL,
    [NotificationEmail] NVARCHAR(500) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [LastTriggeredAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL
);
GO

-- =============================================
-- DATA RETENTION TABLES
-- =============================================

-- DataRetentionPolicy Table
CREATE TABLE [dbo].[DataRetentionPolicy] (
    [PolicyId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [PolicyName] NVARCHAR(100) NOT NULL,
    [EntityType] NVARCHAR(100) NOT NULL,
    [RetentionDays] INT NOT NULL,
    [ArchiveBeforeDelete] BIT NOT NULL DEFAULT 1,
    [ArchiveDestination] NVARCHAR(200) NULL,
    [DeletionStrategy] NVARCHAR(50) NOT NULL DEFAULT 'SoftDelete',
    [IsActive] BIT NOT NULL DEFAULT 1,
    [LastExecutedAt] DATETIME2 NULL,
    [NextScheduledAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    [CreatedBy] UNIQUEIDENTIFIER NULL
);
GO

-- DataRetentionExecutionLog Table
CREATE TABLE [dbo].[DataRetentionExecutionLog] (
    [ExecutionId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [PolicyId] UNIQUEIDENTIFIER NOT NULL,
    [ExecutionStatus] NVARCHAR(30) NOT NULL,
    [RecordsProcessed] INT NOT NULL DEFAULT 0,
    [RecordsArchived] INT NOT NULL DEFAULT 0,
    [RecordsDeleted] INT NOT NULL DEFAULT 0,
    [ErrorMessage] NVARCHAR(2000) NULL,
    [StartedAt] DATETIME2 NOT NULL,
    [CompletedAt] DATETIME2 NULL,
    [DurationMs] INT NULL,
    CONSTRAINT [FK_DataRetentionExecutionLog_Policy] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[DataRetentionPolicy]([PolicyId]) ON DELETE CASCADE
);
GO

-- BlobLifecycleRule Table
CREATE TABLE [dbo].[BlobLifecycleRule] (
    [RuleId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [RuleName] NVARCHAR(100) NOT NULL,
    [ContainerName] NVARCHAR(100) NOT NULL,
    [BlobPrefix] NVARCHAR(200) NULL,
    [TierToArchiveAfterDays] INT NULL,
    [DeleteAfterDays] INT NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [LastAppliedAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL
);
GO

-- DataRetentionHold Table
CREATE TABLE [dbo].[DataRetentionHold] (
    [HoldId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [EntityType] NVARCHAR(100) NOT NULL,
    [EntityId] NVARCHAR(100) NULL,
    [HoldReason] NVARCHAR(500) NOT NULL,
    [HoldType] NVARCHAR(50) NOT NULL DEFAULT 'LegalHold',
    [StartDate] DATETIME2 NOT NULL,
    [EndDate] DATETIME2 NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedBy] UNIQUEIDENTIFIER NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [ReleasedBy] UNIQUEIDENTIFIER NULL,
    [ReleasedAt] DATETIME2 NULL
);
GO

-- =============================================
-- OFFLINE SYNC TABLES
-- =============================================

-- OfflineSyncSessions Table
CREATE TABLE [dbo].[OfflineSyncSessions] (
    [SessionId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [DeviceId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [DeviceType] NVARCHAR(30) NOT NULL DEFAULT 'Android',
    [AppVersion] NVARCHAR(20) NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [TotalOperations] INT NOT NULL DEFAULT 0,
    [SuccessfulOperations] INT NOT NULL DEFAULT 0,
    [FailedOperations] INT NOT NULL DEFAULT 0,
    [SkippedOperations] INT NOT NULL DEFAULT 0,
    [DataSizeBytes] BIGINT NOT NULL DEFAULT 0,
    [ProcessingStartedAt] DATETIME2 NULL,
    [ProcessingCompletedAt] DATETIME2 NULL,
    [ProcessingDurationMs] BIGINT NULL,
    [LastSyncTimestamp] DATETIME2 NULL,
    [ErrorMessage] NVARCHAR(2000) NULL,
    [IpAddress] NVARCHAR(50) NULL,
    [UserAgent] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_OfflineSyncSessions_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OfflineSyncSessions_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION
);
GO

-- OfflineSyncOperations Table
CREATE TABLE [dbo].[OfflineSyncOperations] (
    [OperationId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SessionId] UNIQUEIDENTIFIER NOT NULL,
    [TempId] NVARCHAR(100) NOT NULL,
    [ServerId] UNIQUEIDENTIFIER NULL,
    [EntityType] NVARCHAR(50) NOT NULL,
    [OperationType] NVARCHAR(20) NOT NULL DEFAULT 'Create',
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [SequenceNumber] INT NOT NULL DEFAULT 0,
    [ClientTimestamp] DATETIME2 NOT NULL,
    [Payload] NVARCHAR(MAX) NULL,
    [PayloadHash] NVARCHAR(64) NULL,
    [ErrorMessage] NVARCHAR(1000) NULL,
    [ErrorCode] NVARCHAR(50) NULL,
    [IsRetry] BIT NOT NULL DEFAULT 0,
    [OriginalOperationId] UNIQUEIDENTIFIER NULL,
    [ProcessingDurationMs] INT NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [ProcessedAt] DATETIME2 NULL,
    CONSTRAINT [FK_OfflineSyncOperations_Session] FOREIGN KEY ([SessionId]) REFERENCES [dbo].[OfflineSyncSessions]([SessionId]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_OfflineSyncOperations_SessionId] ON [dbo].[OfflineSyncOperations]([SessionId]);
CREATE INDEX [IX_OfflineSyncOperations_PayloadHash] ON [dbo].[OfflineSyncOperations]([PayloadHash]);
GO

-- OfflineSyncMedia Table
CREATE TABLE [dbo].[OfflineSyncMedia] (
    [MediaId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SessionId] UNIQUEIDENTIFIER NOT NULL,
    [OperationId] UNIQUEIDENTIFIER NOT NULL,
    [TempMediaId] NVARCHAR(100) NOT NULL,
    [ServerUrl] NVARCHAR(1000) NULL,
    [MediaType] NVARCHAR(30) NOT NULL DEFAULT 'Photo',
    [FileName] NVARCHAR(255) NULL,
    [ContentType] NVARCHAR(100) NULL,
    [FileSizeBytes] BIGINT NOT NULL DEFAULT 0,
    [Base64Content] NVARCHAR(MAX) NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [ErrorMessage] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UploadedAt] DATETIME2 NULL,
    CONSTRAINT [FK_OfflineSyncMedia_Session] FOREIGN KEY ([SessionId]) REFERENCES [dbo].[OfflineSyncSessions]([SessionId]) ON DELETE CASCADE,
    CONSTRAINT [FK_OfflineSyncMedia_Operation] FOREIGN KEY ([OperationId]) REFERENCES [dbo].[OfflineSyncOperations]([OperationId]) ON DELETE NO ACTION
);
GO

-- SyncDevice Table
CREATE TABLE [dbo].[SyncDevice] (
    [DeviceId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [DeviceIdentifier] NVARCHAR(200) NOT NULL,
    [DeviceName] NVARCHAR(200) NULL,
    [DeviceType] NVARCHAR(30) NOT NULL,
    [Platform] NVARCHAR(30) NOT NULL,
    [OsVersion] NVARCHAR(50) NULL,
    [AppVersion] NVARCHAR(20) NOT NULL,
    [PushToken] NVARCHAR(500) NULL,
    [LastSyncAt] DATETIME2 NULL,
    [LastSyncStatus] NVARCHAR(30) NULL,
    [TotalSyncs] INT NOT NULL DEFAULT 0,
    [SuccessfulSyncs] INT NOT NULL DEFAULT 0,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_SyncDevice_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_SyncDevice_DeviceIdentifier] ON [dbo].[SyncDevice]([DeviceIdentifier]);
GO

-- SyncConflict Table
CREATE TABLE [dbo].[SyncConflict] (
    [ConflictId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SessionId] UNIQUEIDENTIFIER NOT NULL,
    [OperationId] UNIQUEIDENTIFIER NOT NULL,
    [EntityType] NVARCHAR(50) NOT NULL,
    [EntityId] UNIQUEIDENTIFIER NOT NULL,
    [ConflictType] NVARCHAR(50) NOT NULL,
    [ClientValue] NVARCHAR(MAX) NULL,
    [ServerValue] NVARCHAR(MAX) NULL,
    [ConflictField] NVARCHAR(100) NULL,
    [Resolution] NVARCHAR(30) NULL,
    [ResolvedValue] NVARCHAR(MAX) NULL,
    [ResolvedBy] UNIQUEIDENTIFIER NULL,
    [ResolvedAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_SyncConflict_Session] FOREIGN KEY ([SessionId]) REFERENCES [dbo].[OfflineSyncSessions]([SessionId]) ON DELETE CASCADE,
    CONSTRAINT [FK_SyncConflict_Operation] FOREIGN KEY ([OperationId]) REFERENCES [dbo].[OfflineSyncOperations]([OperationId]) ON DELETE NO ACTION
);
GO

-- =============================================
-- CHUNKED UPLOAD TABLES
-- =============================================

-- ChunkedUpload Table
CREATE TABLE [dbo].[ChunkedUpload] (
    [UploadId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SessionId] UNIQUEIDENTIFIER NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [DeviceId] NVARCHAR(200) NOT NULL,
    [TempMediaId] NVARCHAR(100) NOT NULL,
    [FileName] NVARCHAR(255) NOT NULL,
    [ContentType] NVARCHAR(100) NOT NULL,
    [MediaType] NVARCHAR(30) NOT NULL DEFAULT 'Photo',
    [TotalSizeBytes] BIGINT NOT NULL,
    [ChunkSizeBytes] INT NOT NULL,
    [TotalChunks] INT NOT NULL,
    [UploadedChunks] INT NOT NULL DEFAULT 0,
    [UploadedBytes] BIGINT NOT NULL DEFAULT 0,
    [FileHash] NVARCHAR(64) NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Initialized',
    [ServerUrl] NVARCHAR(1000) NULL,
    [EntityType] NVARCHAR(50) NULL,
    [EntityId] UNIQUEIDENTIFIER NULL,
    [FieldName] NVARCHAR(50) NULL,
    [ExpiresAt] DATETIME2 NOT NULL,
    [CompletedAt] DATETIME2 NULL,
    [ErrorMessage] NVARCHAR(500) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_ChunkedUpload_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ChunkedUpload_Session] FOREIGN KEY ([SessionId]) REFERENCES [dbo].[OfflineSyncSessions]([SessionId]) ON DELETE SET NULL
);
GO

CREATE INDEX [IX_ChunkedUpload_TempMediaId] ON [dbo].[ChunkedUpload]([TempMediaId]);
CREATE INDEX [IX_ChunkedUpload_Status_ExpiresAt] ON [dbo].[ChunkedUpload]([Status], [ExpiresAt]);
GO

-- ChunkedUploadPart Table
CREATE TABLE [dbo].[ChunkedUploadPart] (
    [PartId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UploadId] UNIQUEIDENTIFIER NOT NULL,
    [ChunkNumber] INT NOT NULL,
    [ChunkSizeBytes] INT NOT NULL,
    [ChunkHash] NVARCHAR(64) NULL,
    [BlobUrl] NVARCHAR(1000) NULL,
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [ReceivedAt] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_ChunkedUploadPart_Upload] FOREIGN KEY ([UploadId]) REFERENCES [dbo].[ChunkedUpload]([UploadId]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_ChunkedUploadPart_Upload_Chunk] ON [dbo].[ChunkedUploadPart]([UploadId], [ChunkNumber]);
GO

-- MediaAssociation Table
CREATE TABLE [dbo].[MediaAssociation] (
    [AssociationId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [UploadId] UNIQUEIDENTIFIER NOT NULL,
    [EntityType] NVARCHAR(50) NOT NULL,
    [EntityId] UNIQUEIDENTIFIER NOT NULL,
    [FieldName] NVARCHAR(50) NOT NULL,
    [ServerUrl] NVARCHAR(1000) NOT NULL,
    [AssociatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [AssociatedBy] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [FK_MediaAssociation_Upload] FOREIGN KEY ([UploadId]) REFERENCES [dbo].[ChunkedUpload]([UploadId]) ON DELETE CASCADE
);
GO

-- =============================================
-- SYNC RETRY & DEAD-LETTER TABLES
-- =============================================

-- SyncRetryItem Table
CREATE TABLE [dbo].[SyncRetryItem] (
    [RetryId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [OriginalOperationId] UNIQUEIDENTIFIER NOT NULL,
    [SessionId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [DeviceId] NVARCHAR(200) NOT NULL,
    [EntityType] NVARCHAR(50) NOT NULL,
    [OperationType] NVARCHAR(20) NOT NULL,
    [TempId] NVARCHAR(100) NOT NULL,
    [ServerId] UNIQUEIDENTIFIER NULL,
    [Payload] NVARCHAR(MAX) NULL,
    [PayloadHash] NVARCHAR(64) NULL,
    [ErrorCode] NVARCHAR(50) NOT NULL,
    [ErrorMessage] NVARCHAR(2000) NULL,
    [ExceptionType] NVARCHAR(200) NULL,
    [StackTrace] NVARCHAR(MAX) NULL,
    [RetryCount] INT NOT NULL DEFAULT 0,
    [MaxRetries] INT NOT NULL DEFAULT 5,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [Priority] INT NOT NULL DEFAULT 5,
    [NextRetryAt] DATETIME2 NULL,
    [LastRetryAt] DATETIME2 NULL,
    [SucceededAt] DATETIME2 NULL,
    [ResultServerId] UNIQUEIDENTIFIER NULL,
    [RetryHistory] NVARCHAR(MAX) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_SyncRetryItem_OriginalOperation] FOREIGN KEY ([OriginalOperationId]) REFERENCES [dbo].[OfflineSyncOperations]([OperationId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SyncRetryItem_Session] FOREIGN KEY ([SessionId]) REFERENCES [dbo].[OfflineSyncSessions]([SessionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SyncRetryItem_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_SyncRetryItem_Status_NextRetry] ON [dbo].[SyncRetryItem]([Status], [NextRetryAt]);
CREATE INDEX [IX_SyncRetryItem_Society_Status] ON [dbo].[SyncRetryItem]([SocietyId], [Status]);
CREATE INDEX [IX_SyncRetryItem_ErrorCode] ON [dbo].[SyncRetryItem]([ErrorCode]);
CREATE INDEX [IX_SyncRetryItem_EntityType_Status] ON [dbo].[SyncRetryItem]([EntityType], [Status]);
CREATE INDEX [IX_SyncRetryItem_OriginalOperation] ON [dbo].[SyncRetryItem]([OriginalOperationId]);
GO

-- SyncDeadLetterItem Table
CREATE TABLE [dbo].[SyncDeadLetterItem] (
    [DeadLetterId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [RetryItemId] UNIQUEIDENTIFIER NULL,
    [OriginalOperationId] UNIQUEIDENTIFIER NOT NULL,
    [SessionId] UNIQUEIDENTIFIER NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [SocietyId] UNIQUEIDENTIFIER NULL,
    [DeviceId] NVARCHAR(200) NOT NULL,
    [EntityType] NVARCHAR(50) NOT NULL,
    [OperationType] NVARCHAR(20) NOT NULL,
    [TempId] NVARCHAR(100) NOT NULL,
    [Payload] NVARCHAR(MAX) NULL,
    [Reason] NVARCHAR(50) NOT NULL,
    [LastErrorCode] NVARCHAR(50) NOT NULL,
    [LastErrorMessage] NVARCHAR(2000) NULL,
    [TotalRetries] INT NOT NULL DEFAULT 0,
    [RetryHistory] NVARCHAR(MAX) NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [SentToServiceBus] BIT NOT NULL DEFAULT 0,
    [ServiceBusMessageId] NVARCHAR(100) NULL,
    [ReviewedBy] UNIQUEIDENTIFIER NULL,
    [ReviewedAt] DATETIME2 NULL,
    [ReviewNotes] NVARCHAR(2000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_SyncDeadLetter_OriginalOperation] FOREIGN KEY ([OriginalOperationId]) REFERENCES [dbo].[OfflineSyncOperations]([OperationId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SyncDeadLetter_Session] FOREIGN KEY ([SessionId]) REFERENCES [dbo].[OfflineSyncSessions]([SessionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SyncDeadLetter_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([UserId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SyncDeadLetter_RetryItem] FOREIGN KEY ([RetryItemId]) REFERENCES [dbo].[SyncRetryItem]([RetryId]) ON DELETE SET NULL
);
GO

CREATE INDEX [IX_SyncDeadLetter_Society_Status] ON [dbo].[SyncDeadLetterItem]([SocietyId], [Status]);
CREATE INDEX [IX_SyncDeadLetter_Reason] ON [dbo].[SyncDeadLetterItem]([Reason]);
CREATE INDEX [IX_SyncDeadLetter_ErrorCode] ON [dbo].[SyncDeadLetterItem]([LastErrorCode]);
CREATE INDEX [IX_SyncDeadLetter_CreatedAt] ON [dbo].[SyncDeadLetterItem]([CreatedAt]);
CREATE INDEX [IX_SyncDeadLetter_Status_ServiceBus] ON [dbo].[SyncDeadLetterItem]([Status], [SentToServiceBus]);
GO

-- SyncErrorStatistic Table
CREATE TABLE [dbo].[SyncErrorStatistic] (
    [StatisticId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [StatDate] DATE NOT NULL,
    [Hour] INT NOT NULL DEFAULT 0,
    [ErrorCode] NVARCHAR(50) NOT NULL,
    [EntityType] NVARCHAR(50) NOT NULL,
    [TotalCount] INT NOT NULL DEFAULT 0,
    [RetriedSuccessCount] INT NOT NULL DEFAULT 0,
    [RetriedFailedCount] INT NOT NULL DEFAULT 0,
    [DeadLetteredCount] INT NOT NULL DEFAULT 0,
    [AvgRetriesBeforeSuccess] DECIMAL(8,2) NULL,
    [AvgTimeToSuccessSeconds] DECIMAL(12,2) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_SyncErrorStatistic_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_SyncErrorStatistic_Unique] ON [dbo].[SyncErrorStatistic]([SocietyId], [StatDate], [Hour], [ErrorCode], [EntityType]);
CREATE INDEX [IX_SyncErrorStatistic_Date_ErrorCode] ON [dbo].[SyncErrorStatistic]([StatDate], [ErrorCode]);
CREATE INDEX [IX_SyncErrorStatistic_Society_Date] ON [dbo].[SyncErrorStatistic]([SocietyId], [StatDate]);
GO

-- =============================================
-- OTHER TABLES
-- =============================================

-- Amenity Table
CREATE TABLE [dbo].[Amenity] (
    [AmenityId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [Name] NVARCHAR(100) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [Type] NVARCHAR(50) NOT NULL,
    [Location] NVARCHAR(200) NULL,
    [Capacity] INT NULL,
    [IsBookable] BIT NOT NULL DEFAULT 1,
    [BookingFee] DECIMAL(10,2) NULL,
    [AdvanceBookingDays] INT NOT NULL DEFAULT 7,
    [MaxBookingHours] INT NOT NULL DEFAULT 4,
    [OperatingHoursStart] TIME NULL,
    [OperatingHoursEnd] TIME NULL,
    [Rules] NVARCHAR(2000) NULL,
    [ImageUrl] NVARCHAR(500) NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_Amenity_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE
);
GO

-- AmenityBooking Table
CREATE TABLE [dbo].[AmenityBooking] (
    [BookingId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [AmenityId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [BookedBy] UNIQUEIDENTIFIER NOT NULL,
    [BookingDate] DATE NOT NULL,
    [StartTime] TIME NOT NULL,
    [EndTime] TIME NOT NULL,
    [Purpose] NVARCHAR(500) NULL,
    [NumberOfPersons] INT NOT NULL DEFAULT 1,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    [BookingFee] DECIMAL(10,2) NULL,
    [PaymentStatus] NVARCHAR(20) NULL,
    [CancellationReason] NVARCHAR(500) NULL,
    [CancelledAt] DATETIME2 NULL,
    [CancelledBy] UNIQUEIDENTIFIER NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_AmenityBooking_Amenity] FOREIGN KEY ([AmenityId]) REFERENCES [dbo].[Amenity]([AmenityId]) ON DELETE CASCADE,
    CONSTRAINT [FK_AmenityBooking_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION
);
GO

-- ParkingSlot Table
CREATE TABLE [dbo].[ParkingSlot] (
    [ParkingSlotId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NULL,
    [SlotNumber] NVARCHAR(20) NOT NULL,
    [SlotType] NVARCHAR(30) NOT NULL DEFAULT 'Car',
    [Location] NVARCHAR(100) NULL,
    [Floor] NVARCHAR(20) NULL,
    [IsAssigned] BIT NOT NULL DEFAULT 0,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_ParkingSlot_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ParkingSlot_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE SET NULL
);
GO

-- HouseHelp Table
CREATE TABLE [dbo].[HouseHelp] (
    [HouseHelpId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [Name] NVARCHAR(150) NOT NULL,
    [Mobile] NVARCHAR(30) NOT NULL,
    [PhotoUrl] NVARCHAR(500) NULL,
    [IdProofType] NVARCHAR(30) NULL,
    [IdProofNumber] NVARCHAR(50) NULL,
    [ServiceType] NVARCHAR(50) NOT NULL,
    [WorkingDays] NVARCHAR(100) NULL,
    [WorkingHoursStart] TIME NULL,
    [WorkingHoursEnd] TIME NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [ValidFrom] DATETIME2 NOT NULL,
    [ValidTo] DATETIME2 NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt] DATETIME2 NULL,
    CONSTRAINT [FK_HouseHelp_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_HouseHelp_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION
);
GO

-- SosEvent Table
CREATE TABLE [dbo].[SosEvent] (
    [SosEventId] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWSEQUENTIALID(),
    [SocietyId] UNIQUEIDENTIFIER NOT NULL,
    [UnitId] UNIQUEIDENTIFIER NOT NULL,
    [TriggeredBy] UNIQUEIDENTIFIER NOT NULL,
    [EmergencyType] NVARCHAR(50) NOT NULL,
    [Description] NVARCHAR(1000) NULL,
    [Location] NVARCHAR(500) NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Active',
    [TriggeredAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    [AcknowledgedBy] UNIQUEIDENTIFIER NULL,
    [AcknowledgedAt] DATETIME2 NULL,
    [ResolvedBy] UNIQUEIDENTIFIER NULL,
    [ResolvedAt] DATETIME2 NULL,
    [ResolutionNotes] NVARCHAR(1000) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT [FK_SosEvent_Society] FOREIGN KEY ([SocietyId]) REFERENCES [dbo].[Society]([SocietyId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SosEvent_Unit] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[Unit]([UnitId]) ON DELETE NO ACTION
);
GO

-- =============================================
-- SEED DATA - System Roles
-- =============================================

INSERT INTO [dbo].[Role] ([Name], [Description], [IsSystemRole], [SocietyId], [Permissions])
VALUES 
    ('SuperAdmin', 'System-wide administrator with full access', 1, NULL, 'all'),
    ('SocietyAdmin', 'Society administrator with full society access', 1, NULL, 'manage_society,manage_users,manage_bills,manage_payments,manage_complaints,manage_visitors,manage_vendors,manage_announcements,view_reports'),
    ('Resident', 'Society resident with basic access', 1, NULL, 'view_own_bills,make_payment,raise_complaint,view_announcements,book_amenities,pre_approve_visitors'),
    ('SecurityGuard', 'Security personnel for visitor and delivery management', 1, NULL, 'manage_visitors,manage_deliveries,view_pre_approvals'),
    ('Accountant', 'Financial management access', 1, NULL, 'manage_bills,manage_payments,view_ledger,manage_expenses,view_financial_reports'),
    ('MaintenanceStaff', 'Maintenance and complaint handling', 1, NULL, 'view_complaints,update_complaint_status,manage_work_orders');
GO

PRINT 'Database schema created successfully!';
PRINT 'Total Tables: ~100+';
PRINT '';
PRINT 'Next Steps:';
PRINT '1. Update connection string in appsettings.json';
PRINT '2. Run the application';
PRINT '';
GO
