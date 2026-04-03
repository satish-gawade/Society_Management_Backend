using Microsoft.EntityFrameworkCore;
using Society_Management.Models.Entities;

namespace Society_Management.Data;

public class SocietyManagementDbContext : DbContext
{
    public SocietyManagementDbContext(DbContextOptions<SocietyManagementDbContext> options) : base(options)
    {
    }

    // DbSets for all entities
    public DbSet<Society> Societies { get; set; }
    public DbSet<Building> Buildings { get; set; }
    public DbSet<Wing> Wings { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }
    public DbSet<Unit> Units { get; set; }
    public DbSet<UnitMember> UnitMembers { get; set; }
    public DbSet<UnitOccupancyHistory> UnitOccupancyHistories { get; set; }
    public DbSet<OtpRequest> OtpRequests { get; set; }
    public DbSet<MaintenanceSetting> MaintenanceSettings { get; set; }
    public DbSet<Bill> Bills { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Ledger> Ledgers { get; set; }
    public DbSet<Complaint> Complaints { get; set; }
    public DbSet<Visitor> Visitors { get; set; }
    public DbSet<Amenity> Amenities { get; set; }
    public DbSet<AmenityBooking> AmenityBookings { get; set; }
    public DbSet<ParkingSlot> ParkingSlots { get; set; }
    public DbSet<HouseHelp> HouseHelps { get; set; }
    public DbSet<SosEvent> SosEvents { get; set; }
    public DbSet<LoginHistory> LoginHistories { get; set; }
    public DbSet<FailedLoginAttempt> FailedLoginAttempts { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<ImportHistory> ImportHistories { get; set; }
    public DbSet<BillGenerationEvent> BillGenerationEvents { get; set; }
    public DbSet<LateFeeHistory> LateFeeHistories { get; set; }
    public DbSet<BillStatusHistory> BillStatusHistories { get; set; }
    public DbSet<PaymentStatusHistory> PaymentStatusHistories { get; set; }
    public DbSet<PaymentConfiguration> PaymentConfigurations { get; set; }

    // Webhook entities
    public DbSet<WebhookEventLog> WebhookEventLogs { get; set; }
    public DbSet<WebhookProcessingLock> WebhookProcessingLocks { get; set; }
    public DbSet<WebhookRetryQueue> WebhookRetryQueues { get; set; }
    public DbSet<WebhookConfiguration> WebhookConfigurations { get; set; }
    public DbSet<WebhookStatistics> WebhookStatistics { get; set; }

    // Receipt entities
    public DbSet<Receipt> Receipts { get; set; }
    public DbSet<ReceiptDeliveryAttempt> ReceiptDeliveryAttempts { get; set; }
    public DbSet<ReceiptTemplateConfiguration> ReceiptTemplateConfigurations { get; set; }

    // Unit Ledger entities
    public DbSet<UnitLedger> UnitLedgers { get; set; }
    public DbSet<UnitLedgerAdjustment> UnitLedgerAdjustments { get; set; }
    public DbSet<UnitLedgerBalance> UnitLedgerBalances { get; set; }
    public DbSet<UnitLedgerRecalculation> UnitLedgerRecalculations { get; set; }

    // Expense Category entities
    public DbSet<ExpenseCategory> ExpenseCategories { get; set; }

    // Expense Management entities  
    public DbSet<Expense> Expenses { get; set; }
    public DbSet<ExpenseApproval> ExpenseApprovals { get; set; }
    public DbSet<ExpenseAttachment> ExpenseAttachments { get; set; }
    public DbSet<ExpensePayment> ExpensePayments { get; set; }

    // Offline Payment entities
    public DbSet<OfflinePayment> OfflinePayments { get; set; }
    public DbSet<ChequeTracking> ChequeTrackings { get; set; }
    public DbSet<DailyCollectionSummary> DailyCollectionSummaries { get; set; }

    // Complaint & Helpdesk entities
    public DbSet<ComplaintCategory> ComplaintCategories { get; set; }
    public DbSet<ComplaintAttachment> ComplaintAttachments { get; set; }
    public DbSet<ComplaintComment> ComplaintComments { get; set; }
    public DbSet<ComplaintStatusHistory> ComplaintStatusHistories { get; set; }
    public DbSet<ComplaintAssignmentHistory> ComplaintAssignmentHistories { get; set; }

    // SLA entities
    public DbSet<SlaConfiguration> SlaConfigurations { get; set; }
    public DbSet<SlaBreachEvent> SlaBreachEvents { get; set; }

    // Activity Log and Comment Enhancement entities
    public DbSet<ComplaintActivityLog> ComplaintActivityLogs { get; set; }
    public DbSet<ComplaintCommentMention> ComplaintCommentMentions { get; set; }
    public DbSet<ComplaintCommentReaction> ComplaintCommentReactions { get; set; }
    public DbSet<ComplaintCommentReadStatus> ComplaintCommentReadStatuses { get; set; }

    // Ticket ID Generator entities
    public DbSet<TicketSequence> TicketSequences { get; set; }
    public DbSet<TicketIdLog> TicketIdLogs { get; set; }

    // Visitor & Security Management entities
    public DbSet<VisitorPreApproval> VisitorPreApprovals { get; set; }
    public DbSet<FrequentVisitor> FrequentVisitors { get; set; }
    public DbSet<VisitorBlacklist> VisitorBlacklist { get; set; }
    public DbSet<VisitorPassSequence> VisitorPassSequences { get; set; }

    // Parcel & Delivery Management entities
    public DbSet<Delivery> Deliveries { get; set; }
    public DbSet<DeliveryPreApproval> DeliveryPreApprovals { get; set; }
    public DbSet<DeliveryStatusHistory> DeliveryStatusHistories { get; set; }
    public DbSet<DeliveryPassSequence> DeliveryPassSequences { get; set; }

    // Notification entities
    public DbSet<UserDeviceToken> UserDeviceTokens { get; set; }
    public DbSet<NotificationLog> NotificationLogs { get; set; }
    public DbSet<UserNotificationPreference> UserNotificationPreferences { get; set; }

    // Announcement entities
    public DbSet<Announcement> Announcements { get; set; }
    public DbSet<AnnouncementAttachment> AnnouncementAttachments { get; set; }
    public DbSet<AnnouncementReadReceipt> AnnouncementReadReceipts { get; set; }
    public DbSet<AnnouncementReaction> AnnouncementReactions { get; set; }
    public DbSet<AnnouncementComment> AnnouncementComments { get; set; }
    public DbSet<AnnouncementSequence> AnnouncementSequences { get; set; }

    // Targeted Messaging entities
    public DbSet<TargetedMessage> TargetedMessages { get; set; }
    public DbSet<TargetedMessageDelivery> TargetedMessageDeliveries { get; set; }
    public DbSet<MessageTemplate> MessageTemplates { get; set; }
    public DbSet<TargetedMessageSequence> TargetedMessageSequences { get; set; }

    // Emergency Alert entities
    public DbSet<EmergencyAlert> EmergencyAlerts { get; set; }
    public DbSet<EmergencyAlertDelivery> EmergencyAlertDeliveries { get; set; }
    public DbSet<EmergencyAlertResponse> EmergencyAlertResponses { get; set; }
    public DbSet<EmergencyAlertUpdate> EmergencyAlertUpdates { get; set; }
    public DbSet<EmergencyAlertSequence> EmergencyAlertSequences { get; set; }
    public DbSet<EmergencyContact> EmergencyContacts { get; set; }

    // Vendor Management entities
    public DbSet<Vendor> Vendors { get; set; }
    public DbSet<VendorContract> VendorContracts { get; set; }
    public DbSet<VendorDocument> VendorDocuments { get; set; }
    public DbSet<VendorRating> VendorRatings { get; set; }
    public DbSet<VendorWorkOrder> VendorWorkOrders { get; set; }
    public DbSet<VendorRenewalReminder> VendorRenewalReminders { get; set; }
    public DbSet<VendorSequence> VendorSequences { get; set; }
    public DbSet<WorkOrderStatusHistory> WorkOrderStatusHistories { get; set; }
    public DbSet<WorkOrderMaterial> WorkOrderMaterials { get; set; }
    public DbSet<WorkOrderLabor> WorkOrderLabors { get; set; }

    // Audit Log entities
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<AuditLogRetentionPolicy> AuditLogRetentionPolicies { get; set; }
    public DbSet<AuditLogAlert> AuditLogAlerts { get; set; }

    // Data Retention entities
    public DbSet<DataRetentionPolicy> DataRetentionPolicies { get; set; }
    public DbSet<DataRetentionExecutionLog> DataRetentionExecutionLogs { get; set; }
    public DbSet<BlobLifecycleRule> BlobLifecycleRules { get; set; }
    public DbSet<DataRetentionHold> DataRetentionHolds { get; set; }

    // Offline Sync entities
    public DbSet<OfflineSyncSession> OfflineSyncSessions { get; set; }
    public DbSet<OfflineSyncOperation> OfflineSyncOperations { get; set; }
    public DbSet<OfflineSyncMedia> OfflineSyncMedia { get; set; }
    public DbSet<SyncDevice> SyncDevices { get; set; }
    public DbSet<SyncConflict> SyncConflicts { get; set; }

    // Chunked Upload entities
    public DbSet<ChunkedUpload> ChunkedUploads { get; set; }
    public DbSet<ChunkedUploadPart> ChunkedUploadParts { get; set; }
    public DbSet<MediaAssociation> MediaAssociations { get; set; }

    // Sync Retry & Dead-Letter entities
    public DbSet<SyncRetryItem> SyncRetryItems { get; set; }
    public DbSet<SyncDeadLetterItem> SyncDeadLetterItems { get; set; }
    public DbSet<SyncErrorStatistic> SyncErrorStatistics { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure unique constraint for User (SocietyId, Mobile)
        modelBuilder.Entity<User>()
            .HasIndex(u => new { u.SocietyId, u.Mobile })
            .IsUnique()
            .HasFilter("[SocietyId] IS NOT NULL AND [Mobile] IS NOT NULL");

        // Configure unique constraint for Username
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique()
            .HasFilter("[Username] IS NOT NULL");

        // Configure Role unique constraint per society scope
        modelBuilder.Entity<Role>()
            .HasIndex(r => new { r.Name, r.SocietyId })
            .IsUnique();

        // Configure decimal precision for monetary fields
        modelBuilder.Entity<MaintenanceSetting>(entity =>
        {
            entity.Property(e => e.BaseAmount).HasPrecision(10, 2);
            entity.Property(e => e.RatePerSqFt).HasPrecision(8, 2);
            entity.Property(e => e.LateFeeAmount).HasPrecision(10, 2);
            entity.Property(e => e.LateFeePercentage).HasPrecision(5, 2);
            entity.Property(e => e.MaxLateFee).HasPrecision(10, 2);

            // Configure string lengths
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.ChargeFrequency).HasMaxLength(20).IsRequired();
            entity.Property(e => e.ChargeType).HasMaxLength(20).IsRequired();
            entity.Property(e => e.LateFeeType).HasMaxLength(20);
            entity.Property(e => e.ApplicableToUnits).HasMaxLength(20);
            entity.Property(e => e.CreatedBy).HasMaxLength(100);
            entity.Property(e => e.UpdatedBy).HasMaxLength(100);

            // Configure default values
            entity.Property(e => e.ChargeFrequency).HasDefaultValue("Monthly");
            entity.Property(e => e.ChargeType).HasDefaultValue("Fixed");
            entity.Property(e => e.DueDay).HasDefaultValue(5);
            entity.Property(e => e.GracePeriodDays).HasDefaultValue(7);
            entity.Property(e => e.EnableLateFee).HasDefaultValue(true);
            entity.Property(e => e.LateFeeType).HasDefaultValue("Fixed");
            entity.Property(e => e.ApplicableToUnits).HasDefaultValue("All");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.AutoGenerateBills).HasDefaultValue(true);
            entity.Property(e => e.BillGenerationDay).HasDefaultValue(1);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Add unique constraint for society and name
            entity.HasIndex(e => new { e.SocietyId, e.Name })
                  .IsUnique()
                  .HasDatabaseName("IX_MaintenanceSettings_SocietyId_Name");
        });

        modelBuilder.Entity<Bill>(entity =>
        {
            entity.Property(e => e.Amount).HasPrecision(10, 2);
            entity.Property(e => e.LateFeeAmount).HasPrecision(10, 2);
            entity.Property(e => e.TotalAmount).HasPrecision(10, 2);

            // Configure string lengths
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired();
            entity.Property(e => e.BillType).HasMaxLength(20);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.BillNumber).HasMaxLength(50);
            entity.Property(e => e.PdfUrl).HasMaxLength(500);
            entity.Property(e => e.PdfFileName).HasMaxLength(100);

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Pending");
            entity.Property(e => e.BillType).HasDefaultValue("Maintenance");
            entity.Property(e => e.GeneratedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Add index for bill number uniqueness
            entity.HasIndex(e => e.BillNumber)
                  .IsUnique()
                  .HasFilter("[BillNumber] IS NOT NULL")
                  .HasDatabaseName("IX_Bills_BillNumber");

            // Add index for society and status
            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_Bills_SocietyId_Status");

            // Add index for PDF tracking
            entity.HasIndex(e => e.PdfGeneratedAt)
                  .HasFilter("[PdfGeneratedAt] IS NOT NULL")
                  .HasDatabaseName("IX_Bills_PdfGeneratedAt");
        });

        modelBuilder.Entity<BillGenerationEvent>(entity =>
        {
            entity.Property(e => e.EventType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ErrorMessage).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Add index for processing
            entity.HasIndex(e => new { e.IsProcessed, e.CreatedAt })
                  .HasDatabaseName("IX_BillGenerationEvents_IsProcessed_CreatedAt");

            // Add index for society
            entity.HasIndex(e => e.SocietyId)
                  .HasDatabaseName("IX_BillGenerationEvents_SocietyId");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.Property(e => e.Amount).HasPrecision(10, 2);
        });

        // Configure Payment entity with enhanced properties
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentId);

            // Configure decimal precision
            entity.Property(e => e.Amount).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.RefundedAmount).HasPrecision(18, 2);

            // Configure string lengths
            entity.Property(e => e.PaymentIntentId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.GatewayTransactionId).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(10).IsRequired();
            entity.Property(e => e.PaymentMethod).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.GatewayName).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CustomerName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.CustomerEmail).HasMaxLength(100).IsRequired();
            entity.Property(e => e.CustomerPhone).HasMaxLength(15).IsRequired();
            entity.Property(e => e.UpiId).HasMaxLength(100);
            entity.Property(e => e.BankCode).HasMaxLength(20);
            entity.Property(e => e.CardLastFour).HasMaxLength(100);
            entity.Property(e => e.CardType).HasMaxLength(50);
            entity.Property(e => e.FailureReason).HasMaxLength(500);
            entity.Property(e => e.RefundTransactionId).HasMaxLength(100);
            entity.Property(e => e.RefundReason).HasMaxLength(500);

            // Configure URLs with appropriate length
            entity.Property(e => e.RedirectUrl).HasMaxLength(1000);
            entity.Property(e => e.SuccessUrl).HasMaxLength(1000);
            entity.Property(e => e.FailureUrl).HasMaxLength(1000);
            entity.Property(e => e.CancelUrl).HasMaxLength(1000);
            entity.Property(e => e.UpiDeepLink).HasMaxLength(1000);

            // Configure JSON columns
            entity.Property(e => e.GatewayResponse).HasColumnType("nvarchar(max)");
            entity.Property(e => e.GatewayMetadata).HasColumnType("nvarchar(max)");
            entity.Property(e => e.UpiQrCode).HasColumnType("nvarchar(max)");
            entity.Property(e => e.AdditionalData).HasColumnType("nvarchar(max)");

            // Configure default values
            entity.Property(e => e.Currency).HasDefaultValue("INR");
            entity.Property(e => e.Status).HasDefaultValue("Created");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Configure indexes
            entity.HasIndex(e => e.PaymentIntentId).IsUnique().HasDatabaseName("IX_Payment_PaymentIntentId");
            entity.HasIndex(e => e.GatewayTransactionId).HasDatabaseName("IX_Payment_GatewayTransactionId");
            entity.HasIndex(e => new { e.BillId, e.Status }).HasDatabaseName("IX_Payment_Bill_Status");
            entity.HasIndex(e => new { e.UserId, e.CreatedAt }).HasDatabaseName("IX_Payment_User_CreatedAt");
            entity.HasIndex(e => e.Status).HasDatabaseName("IX_Payment_Status");
            entity.HasIndex(e => e.ExpiryTime).HasDatabaseName("IX_Payment_ExpiryTime");
        });

        // Configure PaymentStatusHistory entity
        modelBuilder.Entity<PaymentStatusHistory>(entity =>
        {
            entity.HasKey(e => e.PaymentStatusHistoryId);

            entity.Property(e => e.FromStatus).HasMaxLength(30).IsRequired();
            entity.Property(e => e.ToStatus).HasMaxLength(30).IsRequired();
            entity.Property(e => e.StatusReason).HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.GatewayResponse).HasColumnType("nvarchar(max)");
            entity.Property(e => e.ChangedAt).HasDefaultValueSql("GETUTCDATE()");

            // Configure indexes
            entity.HasIndex(e => new { e.PaymentId, e.ChangedAt }).HasDatabaseName("IX_PaymentStatusHistory_Payment_ChangedAt");

            // Configure relationships
            entity.HasOne(e => e.Payment)
                  .WithMany(p => p.PaymentStatusHistories)
                  .HasForeignKey(e => e.PaymentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure PaymentConfiguration entity
        modelBuilder.Entity<PaymentConfiguration>(entity =>
        {
            entity.HasKey(e => e.ConfigurationId);

            // Configure decimal precision
            entity.Property(e => e.MinAmount).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.MaxAmount).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.DailyLimit).HasPrecision(18, 2).IsRequired();

            // Configure string lengths
            entity.Property(e => e.GatewayName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.MerchantId).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ApiKey).HasMaxLength(500).IsRequired();
            entity.Property(e => e.SecretKey).HasMaxLength(500);
            entity.Property(e => e.WebhookSecret).HasMaxLength(500);
            entity.Property(e => e.CallbackUrl).HasMaxLength(500).IsRequired();
            entity.Property(e => e.WebhookUrl).HasMaxLength(500).IsRequired();
            entity.Property(e => e.AdditionalSettings).HasColumnType("nvarchar(max)");

            // Configure default values
            entity.Property(e => e.IsEnabled).HasDefaultValue(true);
            entity.Property(e => e.IsTestMode).HasDefaultValue(false);
            entity.Property(e => e.MinAmount).HasDefaultValue(1);
            entity.Property(e => e.MaxAmount).HasDefaultValue(100000);
            entity.Property(e => e.DailyLimit).HasDefaultValue(500000);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Configure unique constraint - one configuration per society per gateway
            entity.HasIndex(e => new { e.SocietyId, e.GatewayName })
                  .IsUnique()
                  .HasDatabaseName("IX_PaymentConfiguration_Society_Gateway");
        });

        modelBuilder.Entity<Ledger>(entity =>
        {
            entity.Property(e => e.Amount).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Amenity>(entity =>
        {
            entity.Property(e => e.Fee).HasPrecision(10, 2);
        });

        // Configure default values
        modelBuilder.Entity<Society>()
            .Property(s => s.SocietyId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        modelBuilder.Entity<Building>()
            .Property(b => b.BuildingId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        modelBuilder.Entity<Wing>()
            .Property(w => w.WingId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        modelBuilder.Entity<User>()
            .Property(u => u.UserId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        modelBuilder.Entity<UserRole>()
            .Property(ur => ur.UserRoleId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        modelBuilder.Entity<Unit>()
            .Property(u => u.UnitId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        // Configure DateTime default values
        modelBuilder.Entity<Society>()
            .Property(s => s.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<User>()
            .Property(u => u.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<OtpRequest>()
            .Property(o => o.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<Payment>()
            .Property(p => p.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<Ledger>()
            .Property(l => l.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<Complaint>()
            .Property(c => c.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<SosEvent>()
            .Property(s => s.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<LoginHistory>()
            .Property(l => l.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<FailedLoginAttempt>()
            .Property(f => f.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // Create index for efficient lookups on failed login attempts
        modelBuilder.Entity<FailedLoginAttempt>()
            .HasIndex(f => new { f.Mobile, f.SocietyId, f.CreatedAt })
            .HasDatabaseName("IX_FailedLoginAttempt_Mobile_Society_CreatedAt");

        // Create indexes for refresh token lookups
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(r => r.TokenHash)
            .HasDatabaseName("IX_RefreshToken_TokenHash");

        modelBuilder.Entity<RefreshToken>()
            .HasIndex(r => new { r.UserId, r.CreatedAt })
            .HasDatabaseName("IX_RefreshToken_User_CreatedAt");

        modelBuilder.Entity<RefreshToken>()
            .Property(r => r.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // Seed initial roles
        modelBuilder.Entity<Role>().HasData(
            new Role { RoleId = 1, Name = "SuperAdmin" },
            new Role { RoleId = 2, Name = "SocietyAdmin" },
            new Role { RoleId = 3, Name = "Resident" },
            new Role { RoleId = 4, Name = "Security" }
        );

        // Configure Webhook entities
        ConfigureWebhookEntities(modelBuilder);
    }

    private void ConfigureWebhookEntities(ModelBuilder modelBuilder)
    {
        // Configure WebhookEventLog entity
        modelBuilder.Entity<WebhookEventLog>(entity =>
        {
            entity.HasKey(e => e.WebhookEventLogId);

            // Configure string lengths
            entity.Property(e => e.EventId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.EventType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.GatewayName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.PaymentIntentId).HasMaxLength(100);
            entity.Property(e => e.GatewayTransactionId).HasMaxLength(200);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(10);
            entity.Property(e => e.Signature).HasMaxLength(500);
            entity.Property(e => e.SignatureAlgorithm).HasMaxLength(50);
            entity.Property(e => e.ProcessingError).HasMaxLength(1000);
            entity.Property(e => e.ProcessingNotes).HasMaxLength(500);
            entity.Property(e => e.RawPayload).HasColumnType("nvarchar(max)");
            entity.Property(e => e.ProcessingResult).HasColumnType("nvarchar(max)");
            entity.Property(e => e.EventData).HasColumnType("nvarchar(max)");
            entity.Property(e => e.Headers).HasColumnType("nvarchar(max)");

            // Configure decimal precision
            entity.Property(e => e.Amount).HasPrecision(18, 2);

            // Configure default values
            entity.Property(e => e.ProcessingAttempts).HasDefaultValue(0);
            entity.Property(e => e.RequiresRetry).HasDefaultValue(false);
            entity.Property(e => e.SignatureVerified).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Configure indexes for efficient querying
            entity.HasIndex(e => e.EventId)
                  .IsUnique()
                  .HasDatabaseName("IX_WebhookEventLog_EventId");

            entity.HasIndex(e => new { e.GatewayName, e.Status })
                  .HasDatabaseName("IX_WebhookEventLog_Gateway_Status");

            entity.HasIndex(e => new { e.Status, e.RequiresRetry })
                  .HasDatabaseName("IX_WebhookEventLog_Status_RequiresRetry");

            entity.HasIndex(e => e.ReceivedAt)
                  .HasDatabaseName("IX_WebhookEventLog_ReceivedAt");

            entity.HasIndex(e => e.PaymentIntentId)
                  .HasFilter("[PaymentIntentId] IS NOT NULL")
                  .HasDatabaseName("IX_WebhookEventLog_PaymentIntentId");
        });

        // Configure WebhookProcessingLock entity
        modelBuilder.Entity<WebhookProcessingLock>(entity =>
        {
            entity.HasKey(e => e.LockId);

            // Configure string lengths
            entity.Property(e => e.EventId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.GatewayName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ProcessingInstanceId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.LockStatus).HasMaxLength(30).IsRequired();
            entity.Property(e => e.ProcessingContext).HasMaxLength(500);

            // Configure default values
            entity.Property(e => e.LockStatus).HasDefaultValue("Active");
            entity.Property(e => e.LockedAt).HasDefaultValueSql("GETUTCDATE()");

            // Configure unique constraint to prevent duplicate locks
            entity.HasIndex(e => new { e.EventId, e.GatewayName })
                  .IsUnique()
                  .HasDatabaseName("IX_WebhookProcessingLock_EventId_Gateway");

            // Configure index for cleanup
            entity.HasIndex(e => e.ExpiresAt)
                  .HasDatabaseName("IX_WebhookProcessingLock_ExpiresAt");
        });

        // Configure WebhookRetryQueue entity
        modelBuilder.Entity<WebhookRetryQueue>(entity =>
        {
            entity.HasKey(e => e.RetryQueueId);

            // Configure string lengths
            entity.Property(e => e.EventId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.RetryReason).HasMaxLength(500).IsRequired();
            entity.Property(e => e.LastError).HasMaxLength(1000);
            entity.Property(e => e.RetryContext).HasColumnType("nvarchar(max)");

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Pending");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Configure relationships
            entity.HasOne(e => e.WebhookEventLog)
                  .WithMany()
                  .HasForeignKey(e => e.WebhookEventLogId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Configure indexes
            entity.HasIndex(e => new { e.Status, e.ScheduledAt })
                  .HasDatabaseName("IX_WebhookRetryQueue_Status_ScheduledAt");

            entity.HasIndex(e => e.EventId)
                  .HasDatabaseName("IX_WebhookRetryQueue_EventId");
        });

        // Configure WebhookConfiguration entity
        modelBuilder.Entity<WebhookConfiguration>(entity =>
        {
            entity.HasKey(e => e.ConfigurationId);

            // Configure string lengths
            entity.Property(e => e.GatewayName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.SignatureHeader).HasMaxLength(100).IsRequired();
            entity.Property(e => e.SignatureAlgorithm).HasMaxLength(50).IsRequired();
            entity.Property(e => e.WebhookSecret).HasMaxLength(500).IsRequired();
            entity.Property(e => e.SupportedEvents).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(e => e.AdditionalSettings).HasColumnType("nvarchar(max)");

            // Configure default values
            entity.Property(e => e.IsEnabled).HasDefaultValue(true);
            entity.Property(e => e.MaxRetryAttempts).HasDefaultValue(3);
            entity.Property(e => e.RetryDelayMinutes).HasDefaultValue(5);
            entity.Property(e => e.RequireSignatureVerification).HasDefaultValue(true);
            entity.Property(e => e.EnableIdempotencyCheck).HasDefaultValue(true);
            entity.Property(e => e.IdempotencyWindowHours).HasDefaultValue(24);
            entity.Property(e => e.EnableRetries).HasDefaultValue(true);
            entity.Property(e => e.LogRawPayloads).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Configure unique constraint - one config per society per gateway
            entity.HasIndex(e => new { e.SocietyId, e.GatewayName })
                  .IsUnique()
                  .HasDatabaseName("IX_WebhookConfiguration_Society_Gateway");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.UpdatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UpdatedBy)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure WebhookStatistics entity
        modelBuilder.Entity<WebhookStatistics>(entity =>
        {
            entity.HasKey(e => e.StatisticsId);

            // Configure string lengths
            entity.Property(e => e.GatewayName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.EventTypeBreakdown).HasColumnType("nvarchar(max)");
            entity.Property(e => e.StatusBreakdown).HasColumnType("nvarchar(max)");

            // Configure decimal precision
            entity.Property(e => e.SuccessRate).HasPrecision(5, 2);
            entity.Property(e => e.AverageProcessingTimeMs).HasPrecision(10, 2);

            // Configure default values
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Configure unique constraint - one statistics record per society per gateway per date
            entity.HasIndex(e => new { e.SocietyId, e.GatewayName, e.StatisticsDate })
                  .IsUnique()
                  .HasDatabaseName("IX_WebhookStatistics_Society_Gateway_Date");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure Unit Ledger entities
        ConfigureLedgerEntities(modelBuilder);
    }

    private void ConfigureLedgerEntities(ModelBuilder modelBuilder)
    {
        // Configure UnitLedger entity
        modelBuilder.Entity<UnitLedger>(entity =>
        {
            entity.HasKey(e => e.LedgerId);

            // Configure string lengths
            entity.Property(e => e.TransactionType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.EntryType).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Mode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.ReferenceNumber).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.CreatedByName).HasMaxLength(100);
            entity.Property(e => e.ReversalReason).HasMaxLength(200);

            // Configure decimal precision
            entity.Property(e => e.Amount).HasPrecision(12, 2);
            entity.Property(e => e.RunningBalance).HasPrecision(12, 2);

            // Configure default values
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(e => e.IsReversed).HasDefaultValue(false);

            // Configure relationships
            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Bill)
                  .WithMany()
                  .HasForeignKey(e => e.BillId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Payment)
                  .WithMany()
                  .HasForeignKey(e => e.PaymentId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.LateFeeHistory)
                  .WithMany()
                  .HasForeignKey(e => e.LateFeeHistoryId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ExpenseCategory)
                  .WithMany(ec => ec.LedgerEntries)
                  .HasForeignKey(e => e.ExpenseCategoryId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.UpdatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UpdatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.ReversalEntry)
                  .WithMany()
                  .HasForeignKey(e => e.ReversalLedgerId)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => new { e.UnitId, e.TransactionDate })
                  .HasDatabaseName("IX_UnitLedger_Unit_TransactionDate");

            entity.HasIndex(e => new { e.SocietyId, e.TransactionDate })
                  .HasDatabaseName("IX_UnitLedger_Society_TransactionDate");

            entity.HasIndex(e => e.BillId)
                  .HasDatabaseName("IX_UnitLedger_BillId");

            entity.HasIndex(e => e.PaymentId)
                  .HasDatabaseName("IX_UnitLedger_PaymentId");

            entity.HasIndex(e => new { e.TransactionType, e.EntryType })
                  .HasDatabaseName("IX_UnitLedger_TransactionType_EntryType");

            entity.HasIndex(e => e.IsReversed)
                  .HasDatabaseName("IX_UnitLedger_IsReversed");
        });

        // Configure UnitLedgerAdjustment entity
        modelBuilder.Entity<UnitLedgerAdjustment>(entity =>
        {
            entity.HasKey(e => e.AdjustmentId);

            // Configure string lengths
            entity.Property(e => e.AdjustmentType).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.ApprovalRequired).HasMaxLength(100);
            entity.Property(e => e.ApprovedBy).HasMaxLength(100);
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Pending");

            // Configure decimal precision
            entity.Property(e => e.Amount).HasPrecision(12, 2);

            // Configure default values
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.UpdatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UpdatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => new { e.UnitId, e.Status })
                  .HasDatabaseName("IX_UnitLedgerAdjustment_Unit_Status");

            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_UnitLedgerAdjustment_Society_Status");

            entity.HasIndex(e => e.CreatedAt)
                  .HasDatabaseName("IX_UnitLedgerAdjustment_CreatedAt");
        });

        // Configure UnitLedgerBalance entity
        modelBuilder.Entity<UnitLedgerBalance>(entity =>
        {
            entity.HasKey(e => e.BalanceId);

            // Configure decimal precision
            entity.Property(e => e.CurrentBalance).HasPrecision(12, 2);
            entity.Property(e => e.TotalDebits).HasPrecision(12, 2);
            entity.Property(e => e.TotalCredits).HasPrecision(12, 2);

            // Configure default values
            entity.Property(e => e.LastCalculatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.LastLedgerEntry)
                  .WithMany()
                  .HasForeignKey(e => e.LastLedgerId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure unique constraint
            entity.HasIndex(e => e.UnitId)
                  .IsUnique()
                  .HasDatabaseName("IX_UnitLedgerBalance_UnitId_Unique");

            // Configure indexes
            entity.HasIndex(e => e.SocietyId)
                  .HasDatabaseName("IX_UnitLedgerBalance_SocietyId");

            entity.HasIndex(e => e.LastCalculatedAt)
                  .HasDatabaseName("IX_UnitLedgerBalance_LastCalculatedAt");
        });

        // Configure UnitLedgerRecalculation entity
        modelBuilder.Entity<UnitLedgerRecalculation>(entity =>
        {
            entity.HasKey(e => e.RecalculationId);

            // Configure string lengths
            entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
            entity.Property(e => e.TriggerType).HasMaxLength(50).IsRequired();

            // Configure decimal precision
            entity.Property(e => e.PreviousBalance).HasPrecision(12, 2);
            entity.Property(e => e.NewBalance).HasPrecision(12, 2);
            entity.Property(e => e.Variance).HasPrecision(12, 2);

            // Configure default values
            entity.Property(e => e.RecalculatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.RecalculatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.RecalculatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => new { e.UnitId, e.RecalculatedAt })
                  .HasDatabaseName("IX_UnitLedgerRecalculation_Unit_RecalculatedAt");

            entity.HasIndex(e => e.TriggerType)
                  .HasDatabaseName("IX_UnitLedgerRecalculation_TriggerType");
        });

        // Configure ExpenseCategory entity
        modelBuilder.Entity<ExpenseCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId);

            // Configure string lengths
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.CategoryCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.CategoryType).HasMaxLength(50);
            entity.Property(e => e.AccountingCode).HasMaxLength(20);
            entity.Property(e => e.ApprovalWorkflow).HasMaxLength(500);
            entity.Property(e => e.UsageGuidelines).HasMaxLength(1000);

            // Configure decimal precision
            entity.Property(e => e.DefaultAmount).HasPrecision(10, 2);
            entity.Property(e => e.MinAmount).HasPrecision(10, 2);
            entity.Property(e => e.MaxAmount).HasPrecision(10, 2);

            // Configure default values
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.IsSystemDefined).HasDefaultValue(false);
            entity.Property(e => e.RequiresApproval).HasDefaultValue(false);
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.UpdatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UpdatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure unique constraints
            entity.HasIndex(e => new { e.SocietyId, e.CategoryCode })
                  .IsUnique()
                  .HasDatabaseName("IX_ExpenseCategory_Society_CategoryCode");

            entity.HasIndex(e => new { e.SocietyId, e.Name })
                  .IsUnique()
                  .HasDatabaseName("IX_ExpenseCategory_Society_Name");

            // Configure indexes for efficient querying
            entity.HasIndex(e => new { e.SocietyId, e.IsActive })
                  .HasDatabaseName("IX_ExpenseCategory_Society_IsActive");

            entity.HasIndex(e => new { e.SocietyId, e.CategoryType })
                  .HasDatabaseName("IX_ExpenseCategory_Society_CategoryType");

            entity.HasIndex(e => new { e.SocietyId, e.DisplayOrder })
                  .HasDatabaseName("IX_ExpenseCategory_Society_DisplayOrder");

            entity.HasIndex(e => e.IsSystemDefined)
                  .HasDatabaseName("IX_ExpenseCategory_IsSystemDefined");
        });

        // Configure Expense Management entities
        ConfigureExpenseEntities(modelBuilder);
    }

    private void ConfigureExpenseEntities(ModelBuilder modelBuilder)
    {
        // Configure Expense entity
        modelBuilder.Entity<Expense>(entity =>
        {
            entity.HasKey(e => e.ExpenseId);

            // Configure string lengths
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(50).IsRequired();
            entity.Property(e => e.PaymentMethod).HasMaxLength(50);
            entity.Property(e => e.ReferenceNumber).HasMaxLength(100);
            entity.Property(e => e.PaymentStatus).HasMaxLength(50).IsRequired();
            entity.Property(e => e.InvoiceNumber).HasMaxLength(500);
            entity.Property(e => e.InvoiceFileUrl).HasMaxLength(1000);
            entity.Property(e => e.InvoiceFileName).HasMaxLength(100);
            entity.Property(e => e.InvoiceFileType).HasMaxLength(20);
            entity.Property(e => e.ReceiptFileUrl).HasMaxLength(1000);
            entity.Property(e => e.ReceiptFileName).HasMaxLength(100);
            entity.Property(e => e.VendorName).HasMaxLength(200);
            entity.Property(e => e.VendorPhone).HasMaxLength(15);
            entity.Property(e => e.VendorEmail).HasMaxLength(100);
            entity.Property(e => e.TaxType).HasMaxLength(50);
            entity.Property(e => e.TaxNumber).HasMaxLength(50);
            entity.Property(e => e.ApprovalNotes).HasMaxLength(500);
            entity.Property(e => e.RejectionReason).HasMaxLength(500);
            entity.Property(e => e.Department).HasMaxLength(100);
            entity.Property(e => e.BudgetCode).HasMaxLength(100);
            entity.Property(e => e.RecurrencePattern).HasMaxLength(20);
            entity.Property(e => e.Priority).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.Tags).HasMaxLength(500);

            // Configure decimal precision
            entity.Property(e => e.Amount).HasPrecision(12, 2).IsRequired();
            entity.Property(e => e.PaidAmount).HasPrecision(12, 2);
            entity.Property(e => e.TaxRate).HasPrecision(5, 2);
            entity.Property(e => e.TaxAmount).HasPrecision(10, 2);

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Pending");
            entity.Property(e => e.PaymentStatus).HasDefaultValue("Unpaid");
            entity.Property(e => e.PaidAmount).HasDefaultValue(0);
            entity.Property(e => e.RequiresApproval).HasDefaultValue(true);
            entity.Property(e => e.IsRecurring).HasDefaultValue(false);
            entity.Property(e => e.Priority).HasDefaultValue("Medium");
            entity.Property(e => e.IsUrgent).HasDefaultValue(false);
            entity.Property(e => e.IsLedgerPosted).HasDefaultValue(false);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ExpenseCategory)
                  .WithMany()
                  .HasForeignKey(e => e.ExpenseCategoryId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Vendor)
                  .WithMany()
                  .HasForeignKey(e => e.VendorId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.UpdatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UpdatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.ApprovedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.ApprovedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.DeletedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.DeletedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.LedgerEntry)
                  .WithMany()
                  .HasForeignKey(e => e.LedgerEntryId)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => new { e.SocietyId, e.ExpenseDate })
                  .HasDatabaseName("IX_Expense_Society_ExpenseDate");

            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_Expense_Society_Status");

            entity.HasIndex(e => new { e.SocietyId, e.PaymentStatus })
                  .HasDatabaseName("IX_Expense_Society_PaymentStatus");

            entity.HasIndex(e => e.ExpenseCategoryId)
                  .HasDatabaseName("IX_Expense_ExpenseCategoryId");

            entity.HasIndex(e => e.VendorId)
                  .HasDatabaseName("IX_Expense_VendorId");

            entity.HasIndex(e => new { e.Priority, e.IsUrgent })
                  .HasDatabaseName("IX_Expense_Priority_IsUrgent");

            entity.HasIndex(e => e.DueDate)
                  .HasFilter("[DueDate] IS NOT NULL")
                  .HasDatabaseName("IX_Expense_DueDate");

            entity.HasIndex(e => e.IsDeleted)
                  .HasDatabaseName("IX_Expense_IsDeleted");

            entity.HasIndex(e => new { e.IsRecurring, e.NextRecurrenceDate })
                  .HasFilter("[IsRecurring] = 1")
                  .HasDatabaseName("IX_Expense_Recurring_NextDate");
        });

        // Configure ExpenseApproval entity
        modelBuilder.Entity<ExpenseApproval>(entity =>
        {
            entity.HasKey(e => e.ExpenseApprovalId);

            // Configure string lengths
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.ApprovalRole).HasMaxLength(100);

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Pending");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Expense)
                  .WithMany(exp => exp.ExpenseApprovals)
                  .HasForeignKey(e => e.ExpenseId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Approver)
                  .WithMany()
                  .HasForeignKey(e => e.ApproverId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => new { e.ExpenseId, e.ApprovalLevel })
                  .HasDatabaseName("IX_ExpenseApproval_Expense_Level");

            entity.HasIndex(e => new { e.ApproverId, e.Status })
                  .HasDatabaseName("IX_ExpenseApproval_Approver_Status");
        });

        // Configure ExpenseAttachment entity
        modelBuilder.Entity<ExpenseAttachment>(entity =>
        {
            entity.HasKey(e => e.ExpenseAttachmentId);

            // Configure string lengths
            entity.Property(e => e.FileName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.FileUrl).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.FileType).HasMaxLength(20);
            entity.Property(e => e.AttachmentType).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);

            // Configure default values
            entity.Property(e => e.UploadedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Expense)
                  .WithMany(exp => exp.ExpenseAttachments)
                  .HasForeignKey(e => e.ExpenseId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.UploadedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UploadedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => e.ExpenseId)
                  .HasDatabaseName("IX_ExpenseAttachment_ExpenseId");

            entity.HasIndex(e => e.AttachmentType)
                  .HasDatabaseName("IX_ExpenseAttachment_AttachmentType");
        });

        // Configure ExpensePayment entity
        modelBuilder.Entity<ExpensePayment>(entity =>
        {
            entity.HasKey(e => e.ExpensePaymentId);

            // Configure string lengths
            entity.Property(e => e.PaymentMethod).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ReferenceNumber).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.ReceiptFileUrl).HasMaxLength(1000);
            entity.Property(e => e.ReceiptFileName).HasMaxLength(100);
            entity.Property(e => e.BankName).HasMaxLength(100);
            entity.Property(e => e.AccountNumber).HasMaxLength(50);
            entity.Property(e => e.TransactionId).HasMaxLength(20);
            entity.Property(e => e.ChequeNumber).HasMaxLength(20);
            entity.Property(e => e.ChequeBankName).HasMaxLength(100);
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired();

            // Configure decimal precision
            entity.Property(e => e.Amount).HasPrecision(12, 2).IsRequired();

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Pending");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Expense)
                  .WithMany(exp => exp.ExpensePayments)
                  .HasForeignKey(e => e.ExpenseId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.UpdatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UpdatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => e.ExpenseId)
                  .HasDatabaseName("IX_ExpensePayment_ExpenseId");

            entity.HasIndex(e => new { e.PaymentDate, e.Status })
                  .HasDatabaseName("IX_ExpensePayment_PaymentDate_Status");

            entity.HasIndex(e => e.ReferenceNumber)
                  .HasFilter("[ReferenceNumber] IS NOT NULL")
                  .HasDatabaseName("IX_ExpensePayment_ReferenceNumber");
        });

        // Configure Offline Payment entities
        ConfigureOfflinePaymentEntities(modelBuilder);

        // Configure Complaint entities
        ConfigureComplaintEntities(modelBuilder);

        // Configure Ticket ID Generator entities
        ConfigureTicketIdEntities(modelBuilder);
    }

    private void ConfigureOfflinePaymentEntities(ModelBuilder modelBuilder)
    {
        // Configure OfflinePayment entity
        modelBuilder.Entity<OfflinePayment>(entity =>
        {
            entity.HasKey(e => e.OfflinePaymentId);

            // Configure string lengths
            entity.Property(e => e.PaymentMethod).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.ReferenceNumber).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.ChequeNumber).HasMaxLength(20);
            entity.Property(e => e.ChequeBankName).HasMaxLength(100);
            entity.Property(e => e.ChequeBranch).HasMaxLength(50);
            entity.Property(e => e.ChequeStatus).HasMaxLength(20);
            entity.Property(e => e.BounceReason).HasMaxLength(200);
            entity.Property(e => e.BankName).HasMaxLength(100);
            entity.Property(e => e.AccountNumber).HasMaxLength(50);
            entity.Property(e => e.TransactionId).HasMaxLength(20);
            entity.Property(e => e.IfscCode).HasMaxLength(20);
            entity.Property(e => e.UpiId).HasMaxLength(100);
            entity.Property(e => e.UpiTransactionId).HasMaxLength(100);
            entity.Property(e => e.PayerName).HasMaxLength(100);
            entity.Property(e => e.PayerPhone).HasMaxLength(15);
            entity.Property(e => e.ManualReceiptNumber).HasMaxLength(50);
            entity.Property(e => e.VoidReason).HasMaxLength(500);
            entity.Property(e => e.BatchId).HasMaxLength(50);

            // Configure decimal precision
            entity.Property(e => e.Amount).HasPrecision(12, 2).IsRequired();
            entity.Property(e => e.BounceCharges).HasPrecision(10, 2);

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Completed");
            entity.Property(e => e.IsPostedToLedger).HasDefaultValue(false);
            entity.Property(e => e.IsVoided).HasDefaultValue(false);
            entity.Property(e => e.IsLedgerReversed).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Bill)
                  .WithMany()
                  .HasForeignKey(e => e.BillId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Receipt)
                  .WithMany()
                  .HasForeignKey(e => e.ReceiptId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.LedgerEntry)
                  .WithMany()
                  .HasForeignKey(e => e.LedgerEntryId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.ReversalLedgerEntry)
                  .WithMany()
                  .HasForeignKey(e => e.ReversalLedgerEntryId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.UpdatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UpdatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.VoidedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.VoidedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => new { e.SocietyId, e.PaymentDate })
                  .HasDatabaseName("IX_OfflinePayment_Society_PaymentDate");

            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_OfflinePayment_Society_Status");

            entity.HasIndex(e => e.BillId)
                  .HasDatabaseName("IX_OfflinePayment_BillId");

            entity.HasIndex(e => e.UnitId)
                  .HasDatabaseName("IX_OfflinePayment_UnitId");

            entity.HasIndex(e => new { e.PaymentMethod, e.PaymentDate })
                  .HasDatabaseName("IX_OfflinePayment_Method_Date");

            entity.HasIndex(e => e.ChequeNumber)
                  .HasFilter("[ChequeNumber] IS NOT NULL")
                  .HasDatabaseName("IX_OfflinePayment_ChequeNumber");

            entity.HasIndex(e => e.ChequeStatus)
                  .HasFilter("[ChequeStatus] IS NOT NULL")
                  .HasDatabaseName("IX_OfflinePayment_ChequeStatus");

            entity.HasIndex(e => e.IsPostedToLedger)
                  .HasDatabaseName("IX_OfflinePayment_IsPostedToLedger");

            entity.HasIndex(e => e.IsVoided)
                  .HasDatabaseName("IX_OfflinePayment_IsVoided");

            entity.HasIndex(e => e.BatchId)
                  .HasFilter("[BatchId] IS NOT NULL")
                  .HasDatabaseName("IX_OfflinePayment_BatchId");
        });

        // Configure ChequeTracking entity
        modelBuilder.Entity<ChequeTracking>(entity =>
        {
            entity.HasKey(e => e.ChequeTrackingId);

            // Configure string lengths
            entity.Property(e => e.ChequeNumber).HasMaxLength(20).IsRequired();
            entity.Property(e => e.BankName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Branch).HasMaxLength(50);
            entity.Property(e => e.IfscCode).HasMaxLength(20);
            entity.Property(e => e.AccountNumber).HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.BounceReason).HasMaxLength(200);
            entity.Property(e => e.DepositBankName).HasMaxLength(100);
            entity.Property(e => e.DepositAccountNumber).HasMaxLength(50);
            entity.Property(e => e.Notes).HasMaxLength(500);

            // Configure decimal precision
            entity.Property(e => e.Amount).HasPrecision(12, 2).IsRequired();
            entity.Property(e => e.BounceCharges).HasPrecision(10, 2);

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Deposited");
            entity.Property(e => e.BounceCount).HasDefaultValue(0);
            entity.Property(e => e.IsRedeposit).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.OfflinePayment)
                  .WithMany()
                  .HasForeignKey(e => e.OfflinePaymentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.UpdatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UpdatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.OriginalCheque)
                  .WithMany(c => c.Redeposits)
                  .HasForeignKey(e => e.OriginalChequeTrackingId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_ChequeTracking_Society_Status");

            entity.HasIndex(e => e.ChequeNumber)
                  .HasDatabaseName("IX_ChequeTracking_ChequeNumber");

            entity.HasIndex(e => e.ChequeDate)
                  .HasDatabaseName("IX_ChequeTracking_ChequeDate");

            entity.HasIndex(e => e.OfflinePaymentId)
                  .HasDatabaseName("IX_ChequeTracking_OfflinePaymentId");
        });

        // Configure DailyCollectionSummary entity
        modelBuilder.Entity<DailyCollectionSummary>(entity =>
        {
            entity.HasKey(e => e.SummaryId);

            // Configure string lengths
            entity.Property(e => e.ReconciliationNotes).HasMaxLength(500);

            // Configure decimal precision
            entity.Property(e => e.CashAmount).HasPrecision(14, 2);
            entity.Property(e => e.ChequeAmount).HasPrecision(14, 2);
            entity.Property(e => e.BankTransferAmount).HasPrecision(14, 2);
            entity.Property(e => e.UpiAmount).HasPrecision(14, 2);
            entity.Property(e => e.OnlinePaymentAmount).HasPrecision(14, 2);
            entity.Property(e => e.TotalAmount).HasPrecision(14, 2);

            // Configure default values
            entity.Property(e => e.IsReconciled).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.ReconciledByUser)
                  .WithMany()
                  .HasForeignKey(e => e.ReconciledBy)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure unique constraint
            entity.HasIndex(e => new { e.SocietyId, e.CollectionDate })
                  .IsUnique()
                  .HasDatabaseName("IX_DailyCollectionSummary_Society_Date");

            // Configure indexes
            entity.HasIndex(e => e.CollectionDate)
                  .HasDatabaseName("IX_DailyCollectionSummary_CollectionDate");

            entity.HasIndex(e => e.IsReconciled)
                  .HasDatabaseName("IX_DailyCollectionSummary_IsReconciled");
        });
    }

    private void ConfigureComplaintEntities(ModelBuilder modelBuilder)
    {
        // Configure Complaint entity
        modelBuilder.Entity<Complaint>(entity =>
        {
            entity.HasKey(e => e.ComplaintId);

            // Configure string lengths
            entity.Property(e => e.ComplaintNumber).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Subject).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(4000).IsRequired();
            entity.Property(e => e.Urgency).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.SubStatus).HasMaxLength(50);
            entity.Property(e => e.Location).HasMaxLength(500);
            entity.Property(e => e.ResolutionNotes).HasMaxLength(2000);
            entity.Property(e => e.Feedback).HasMaxLength(1000);
            entity.Property(e => e.EscalationReason).HasMaxLength(500);
            entity.Property(e => e.InternalNotes).HasMaxLength(2000);
            entity.Property(e => e.Tags).HasMaxLength(500);

            // Configure decimal precision
            entity.Property(e => e.EstimatedCost).HasPrecision(12, 2);
            entity.Property(e => e.ActualCost).HasPrecision(12, 2);

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Open");
            entity.Property(e => e.Urgency).HasDefaultValue("Medium");
            entity.Property(e => e.Priority).HasDefaultValue(3);
            entity.Property(e => e.IsEscalated).HasDefaultValue(false);
            entity.Property(e => e.EscalationLevel).HasDefaultValue(0);
            entity.Property(e => e.ReopenCount).HasDefaultValue(0);
            entity.Property(e => e.IsPublic).HasDefaultValue(false);
            entity.Property(e => e.SlaBreach).HasDefaultValue(false);
            entity.Property(e => e.TimeSpentMinutes).HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Building)
                  .WithMany()
                  .HasForeignKey(e => e.BuildingId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Category)
                  .WithMany(c => c.Complaints)
                  .HasForeignKey(e => e.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.RaisedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.RaisedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.AssignedToUser)
                  .WithMany()
                  .HasForeignKey(e => e.AssignedTo)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.AssignedVendor)
                  .WithMany()
                  .HasForeignKey(e => e.AssignedVendorId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.ResolvedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.ResolvedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.ClosedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.ClosedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.EscalatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.EscalatedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.RelatedComplaint)
                  .WithMany()
                  .HasForeignKey(e => e.RelatedComplaintId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Expense)
                  .WithMany()
                  .HasForeignKey(e => e.ExpenseId)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => e.ComplaintNumber)
                  .IsUnique()
                  .HasDatabaseName("IX_Complaint_ComplaintNumber");

            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_Complaint_Society_Status");

            entity.HasIndex(e => new { e.SocietyId, e.RaisedAt })
                  .HasDatabaseName("IX_Complaint_Society_RaisedAt");

            entity.HasIndex(e => e.CategoryId)
                  .HasDatabaseName("IX_Complaint_CategoryId");

            entity.HasIndex(e => e.AssignedTo)
                  .HasFilter("[AssignedTo] IS NOT NULL")
                  .HasDatabaseName("IX_Complaint_AssignedTo");

            entity.HasIndex(e => e.AssignedVendorId)
                  .HasFilter("[AssignedVendorId] IS NOT NULL")
                  .HasDatabaseName("IX_Complaint_AssignedVendorId");

            entity.HasIndex(e => e.AssignmentType)
                  .HasFilter("[AssignmentType] IS NOT NULL")
                  .HasDatabaseName("IX_Complaint_AssignmentType");

            entity.HasIndex(e => new { e.SocietyId, e.Priority })
                  .HasDatabaseName("IX_Complaint_Society_Priority");

            entity.HasIndex(e => e.IsEscalated)
                  .HasDatabaseName("IX_Complaint_IsEscalated");

            entity.HasIndex(e => e.SlaBreach)
                  .HasDatabaseName("IX_Complaint_SlaBreach");

            entity.HasIndex(e => e.ExpectedResolutionDate)
                  .HasFilter("[ExpectedResolutionDate] IS NOT NULL")
                  .HasDatabaseName("IX_Complaint_ExpectedResolutionDate");
        });

        // Configure ComplaintCategory entity
        modelBuilder.Entity<ComplaintCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId);

            // Configure string lengths
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Icon).HasMaxLength(100);
            entity.Property(e => e.ColorCode).HasMaxLength(20);

            // Configure default values
            entity.Property(e => e.DefaultPriority).HasDefaultValue(3);
            entity.Property(e => e.SlaHours).HasDefaultValue(48);
            entity.Property(e => e.AutoAssign).HasDefaultValue(false);
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.ParentCategory)
                  .WithMany(c => c.SubCategories)
                  .HasForeignKey(e => e.ParentCategoryId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.DefaultAssignee)
                  .WithMany()
                  .HasForeignKey(e => e.DefaultAssigneeId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure unique constraint
            entity.HasIndex(e => new { e.SocietyId, e.Name })
                  .IsUnique()
                  .HasDatabaseName("IX_ComplaintCategory_Society_Name");

            // Configure indexes
            entity.HasIndex(e => new { e.SocietyId, e.IsActive })
                  .HasDatabaseName("IX_ComplaintCategory_Society_IsActive");

            entity.HasIndex(e => new { e.SocietyId, e.DisplayOrder })
                  .HasDatabaseName("IX_ComplaintCategory_Society_DisplayOrder");
        });

        // Configure ComplaintAttachment entity
        modelBuilder.Entity<ComplaintAttachment>(entity =>
        {
            entity.HasKey(e => e.AttachmentId);

            // Configure string lengths
            entity.Property(e => e.FileName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.FileType).HasMaxLength(30).IsRequired();
            entity.Property(e => e.BlobUrl).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.ContainerName).HasMaxLength(100);
            entity.Property(e => e.ThumbnailUrl).HasMaxLength(1000);
            entity.Property(e => e.Description).HasMaxLength(500);

            // Configure default values
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
            entity.Property(e => e.IsInitialAttachment).HasDefaultValue(true);
            entity.Property(e => e.UploadedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Complaint)
                  .WithMany(c => c.Attachments)
                  .HasForeignKey(e => e.ComplaintId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Comment)
                  .WithMany(c => c.Attachments)
                  .HasForeignKey(e => e.CommentId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.UploadedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.UploadedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => e.ComplaintId)
                  .HasDatabaseName("IX_ComplaintAttachment_ComplaintId");

            entity.HasIndex(e => e.FileType)
                  .HasDatabaseName("IX_ComplaintAttachment_FileType");
        });

        // Configure ComplaintComment entity
        modelBuilder.Entity<ComplaintComment>(entity =>
        {
            entity.HasKey(e => e.CommentId);

            // Configure string lengths
            entity.Property(e => e.Content).HasMaxLength(4000).IsRequired();
            entity.Property(e => e.CommentType).HasMaxLength(30).IsRequired();

            // Configure default values
            entity.Property(e => e.CommentType).HasDefaultValue("Comment");
            entity.Property(e => e.IsInternal).HasDefaultValue(false);
            entity.Property(e => e.IsVisibleToRaiser).HasDefaultValue(true);
            entity.Property(e => e.IsSystemGenerated).HasDefaultValue(false);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Complaint)
                  .WithMany(c => c.Comments)
                  .HasForeignKey(e => e.ComplaintId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.ParentComment)
                  .WithMany(c => c.Replies)
                  .HasForeignKey(e => e.ParentCommentId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => e.ComplaintId)
                  .HasDatabaseName("IX_ComplaintComment_ComplaintId");

            entity.HasIndex(e => new { e.ComplaintId, e.IsDeleted })
                  .HasDatabaseName("IX_ComplaintComment_Complaint_IsDeleted");

            entity.HasIndex(e => e.ParentCommentId)
                  .HasFilter("[ParentCommentId] IS NOT NULL")
                  .HasDatabaseName("IX_ComplaintComment_ParentCommentId");
        });

        // Configure ComplaintStatusHistory entity
        modelBuilder.Entity<ComplaintStatusHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId);

            // Configure string lengths
            entity.Property(e => e.OldStatus).HasMaxLength(30).IsRequired();
            entity.Property(e => e.NewStatus).HasMaxLength(30).IsRequired();
            entity.Property(e => e.OldSubStatus).HasMaxLength(50);
            entity.Property(e => e.NewSubStatus).HasMaxLength(50);
            entity.Property(e => e.Reason).HasMaxLength(500);

            // Configure default values
            entity.Property(e => e.TimeInOldStatusMinutes).HasDefaultValue(0);
            entity.Property(e => e.ChangedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Complaint)
                  .WithMany(c => c.StatusHistory)
                  .HasForeignKey(e => e.ComplaintId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.ChangedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.ChangedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => e.ComplaintId)
                  .HasDatabaseName("IX_ComplaintStatusHistory_ComplaintId");

            entity.HasIndex(e => new { e.ComplaintId, e.ChangedAt })
                  .HasDatabaseName("IX_ComplaintStatusHistory_Complaint_ChangedAt");
        });

        // Configure ComplaintAssignmentHistory entity
        modelBuilder.Entity<ComplaintAssignmentHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId);

            // Configure string lengths
            entity.Property(e => e.AssignmentType).HasMaxLength(30);
            entity.Property(e => e.Reason).HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(1000);

            // Configure default values
            entity.Property(e => e.NotificationSent).HasDefaultValue(false);
            entity.Property(e => e.AssignedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Complaint)
                  .WithMany(c => c.AssignmentHistory)
                  .HasForeignKey(e => e.ComplaintId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.OldAssignee)
                  .WithMany()
                  .HasForeignKey(e => e.OldAssigneeId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.NewAssignee)
                  .WithMany()
                  .HasForeignKey(e => e.NewAssigneeId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.OldVendor)
                  .WithMany()
                  .HasForeignKey(e => e.OldVendorId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.NewVendor)
                  .WithMany()
                  .HasForeignKey(e => e.NewVendorId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.AssignedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.AssignedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => e.ComplaintId)
                  .HasDatabaseName("IX_ComplaintAssignmentHistory_ComplaintId");

            entity.HasIndex(e => new { e.ComplaintId, e.AssignedAt })
                  .HasDatabaseName("IX_ComplaintAssignmentHistory_Complaint_AssignedAt");

            entity.HasIndex(e => e.NewVendorId)
                  .HasFilter("[NewVendorId] IS NOT NULL")
                  .HasDatabaseName("IX_ComplaintAssignmentHistory_NewVendorId");
        });
    }

    private void ConfigureTicketIdEntities(ModelBuilder modelBuilder)
    {
        // Configure TicketSequence entity
        modelBuilder.Entity<TicketSequence>(entity =>
        {
            entity.HasKey(e => e.SequenceId);

            // Configure string lengths
            entity.Property(e => e.ModulePrefix).HasMaxLength(20).IsRequired();
            entity.Property(e => e.PeriodKey).HasMaxLength(6).IsRequired();

            // Configure concurrency token
            entity.Property(e => e.RowVersion).IsRowVersion();

            // Configure default values
            entity.Property(e => e.CurrentSequence).HasDefaultValue(0);
            entity.Property(e => e.TotalGenerated).HasDefaultValue(0);
            entity.Property(e => e.LastUpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Configure unique constraint for sequence lookup
            entity.HasIndex(e => new { e.ModulePrefix, e.SocietyId, e.PeriodKey })
                  .IsUnique()
                  .HasDatabaseName("IX_TicketSequence_Module_Society_Period");

            // Configure indexes
            entity.HasIndex(e => e.ModulePrefix)
                  .HasDatabaseName("IX_TicketSequence_ModulePrefix");

            entity.HasIndex(e => e.SocietyId)
                  .HasFilter("[SocietyId] IS NOT NULL")
                  .HasDatabaseName("IX_TicketSequence_SocietyId");
        });

        // Configure TicketIdLog entity
        modelBuilder.Entity<TicketIdLog>(entity =>
        {
            entity.HasKey(e => e.LogId);

            // Configure string lengths
            entity.Property(e => e.TicketId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ModulePrefix).HasMaxLength(20).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(50);
            entity.Property(e => e.GenerationMethod).HasMaxLength(30).IsRequired();
            entity.Property(e => e.IdHash).HasMaxLength(64);

            // Configure default values
            entity.Property(e => e.GeneratedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure unique constraint for collision detection
            entity.HasIndex(e => new { e.IdHash, e.ModulePrefix })
                  .IsUnique()
                  .HasFilter("[IdHash] IS NOT NULL")
                  .HasDatabaseName("IX_TicketIdLog_Hash_Module");

            // Configure indexes for lookups
            entity.HasIndex(e => e.TicketId)
                  .HasDatabaseName("IX_TicketIdLog_TicketId");

            entity.HasIndex(e => new { e.ModulePrefix, e.GeneratedAt })
                  .HasDatabaseName("IX_TicketIdLog_Module_GeneratedAt");

            entity.HasIndex(e => e.SocietyId)
                  .HasFilter("[SocietyId] IS NOT NULL")
                  .HasDatabaseName("IX_TicketIdLog_SocietyId");

            entity.HasIndex(e => e.EntityId)
                  .HasFilter("[EntityId] IS NOT NULL")
                  .HasDatabaseName("IX_TicketIdLog_EntityId");

            entity.HasIndex(e => e.GeneratedBy)
                  .HasFilter("[GeneratedBy] IS NOT NULL")
                  .HasDatabaseName("IX_TicketIdLog_GeneratedBy");
        });

        // Configure SLA entities
        ConfigureSlaEntities(modelBuilder);
    }

    private void ConfigureSlaEntities(ModelBuilder modelBuilder)
    {
        // Configure SlaConfiguration entity
        modelBuilder.Entity<SlaConfiguration>(entity =>
        {
            entity.HasKey(e => e.SlaConfigurationId);

            // Configure string lengths
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Urgency).HasMaxLength(20).IsRequired();
            entity.Property(e => e.BusinessHoursStart).HasMaxLength(10);
            entity.Property(e => e.BusinessHoursEnd).HasMaxLength(10);

            // Configure default values
            entity.Property(e => e.Urgency).HasDefaultValue("All");
            entity.Property(e => e.FirstResponseHours).HasDefaultValue(4);
            entity.Property(e => e.ResolutionHours).HasDefaultValue(48);
            entity.Property(e => e.WarningThresholdPercent).HasDefaultValue(75);
            entity.Property(e => e.AutoEscalate).HasDefaultValue(true);
            entity.Property(e => e.EscalationBeforeBreachHours).HasDefaultValue(2);
            entity.Property(e => e.MaxEscalationLevels).HasDefaultValue(3);
            entity.Property(e => e.EmailNotifications).HasDefaultValue(true);
            entity.Property(e => e.SmsNotifications).HasDefaultValue(false);
            entity.Property(e => e.NotifyAssigneeOnWarning).HasDefaultValue(true);
            entity.Property(e => e.NotifyRaiserOnBreach).HasDefaultValue(true);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.UseBusinessHours).HasDefaultValue(false);
            entity.Property(e => e.ExcludeWeekends).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Category)
                  .WithMany()
                  .HasForeignKey(e => e.CategoryId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.EscalationLevel1User)
                  .WithMany()
                  .HasForeignKey(e => e.EscalationLevel1UserId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.EscalationLevel2User)
                  .WithMany()
                  .HasForeignKey(e => e.EscalationLevel2UserId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.EscalationLevel3User)
                  .WithMany()
                  .HasForeignKey(e => e.EscalationLevel3UserId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => new { e.SocietyId, e.IsActive })
                  .HasDatabaseName("IX_SlaConfiguration_Society_IsActive");

            entity.HasIndex(e => new { e.SocietyId, e.CategoryId, e.Urgency })
                  .HasDatabaseName("IX_SlaConfiguration_Society_Category_Urgency");

            entity.HasIndex(e => new { e.SocietyId, e.Priority })
                  .HasDatabaseName("IX_SlaConfiguration_Society_Priority");
        });

        // Configure SlaBreachEvent entity
        modelBuilder.Entity<SlaBreachEvent>(entity =>
        {
            entity.HasKey(e => e.BreachEventId);

            // Configure string lengths
            entity.Property(e => e.BreachType).HasMaxLength(30).IsRequired();
            entity.Property(e => e.ActionTaken).HasMaxLength(50).IsRequired();
            entity.Property(e => e.NotificationDetails).HasMaxLength(500);

            // Configure default values
            entity.Property(e => e.ActionTaken).HasDefaultValue("None");
            entity.Property(e => e.NotificationsSent).HasDefaultValue(false);
            entity.Property(e => e.IsAcknowledged).HasDefaultValue(false);

            // Configure relationships
            entity.HasOne(e => e.Complaint)
                  .WithMany()
                  .HasForeignKey(e => e.ComplaintId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.SlaConfiguration)
                  .WithMany()
                  .HasForeignKey(e => e.SlaConfigurationId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.EscalatedToUser)
                  .WithMany()
                  .HasForeignKey(e => e.EscalatedToUserId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.AcknowledgedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.AcknowledgedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => e.ComplaintId)
                  .HasDatabaseName("IX_SlaBreachEvent_ComplaintId");

            entity.HasIndex(e => new { e.BreachType, e.OccurredAt })
                  .HasDatabaseName("IX_SlaBreachEvent_BreachType_OccurredAt");

            entity.HasIndex(e => e.IsAcknowledged)
                  .HasDatabaseName("IX_SlaBreachEvent_IsAcknowledged");

            entity.HasIndex(e => e.SlaConfigurationId)
                  .HasDatabaseName("IX_SlaBreachEvent_SlaConfigurationId");
        });

        // Configure ComplaintActivityLog entity
        modelBuilder.Entity<ComplaintActivityLog>(entity =>
        {
            entity.HasKey(e => e.ActivityLogId);

            // Configure string lengths
            entity.Property(e => e.ActivityType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.FieldName).HasMaxLength(100);
            entity.Property(e => e.OldValue).HasMaxLength(1000);
            entity.Property(e => e.NewValue).HasMaxLength(1000);
            entity.Property(e => e.RelatedEntityType).HasMaxLength(50);
            entity.Property(e => e.Metadata).HasMaxLength(4000);
            entity.Property(e => e.IpAddress).HasMaxLength(50);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.Importance).HasMaxLength(20);

            // Configure default values
            entity.Property(e => e.Category).HasDefaultValue("Complaint");
            entity.Property(e => e.IsVisibleToRaiser).HasDefaultValue(true);
            entity.Property(e => e.IsSystemGenerated).HasDefaultValue(false);
            entity.Property(e => e.Importance).HasDefaultValue("Normal");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Complaint)
                  .WithMany(c => c.ActivityLogs)
                  .HasForeignKey(e => e.ComplaintId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => e.ComplaintId)
                  .HasDatabaseName("IX_ComplaintActivityLog_ComplaintId");

            entity.HasIndex(e => new { e.ComplaintId, e.CreatedAt })
                  .HasDatabaseName("IX_ComplaintActivityLog_Complaint_CreatedAt");

            entity.HasIndex(e => e.ActivityType)
                  .HasDatabaseName("IX_ComplaintActivityLog_ActivityType");

            entity.HasIndex(e => e.Category)
                  .HasDatabaseName("IX_ComplaintActivityLog_Category");

            entity.HasIndex(e => new { e.CreatedBy, e.CreatedAt })
                  .HasDatabaseName("IX_ComplaintActivityLog_CreatedBy_CreatedAt");

            entity.HasIndex(e => e.IsVisibleToRaiser)
                  .HasDatabaseName("IX_ComplaintActivityLog_IsVisibleToRaiser");
        });

        // Configure ComplaintCommentMention entity
        modelBuilder.Entity<ComplaintCommentMention>(entity =>
        {
            entity.HasKey(e => e.MentionId);

            // Configure default values
            entity.Property(e => e.NotificationSent).HasDefaultValue(false);
            entity.Property(e => e.IsRead).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Comment)
                  .WithMany(c => c.Mentions)
                  .HasForeignKey(e => e.CommentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.MentionedUser)
                  .WithMany()
                  .HasForeignKey(e => e.MentionedUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => e.CommentId)
                  .HasDatabaseName("IX_ComplaintCommentMention_CommentId");

            entity.HasIndex(e => e.MentionedUserId)
                  .HasDatabaseName("IX_ComplaintCommentMention_MentionedUserId");

            entity.HasIndex(e => new { e.MentionedUserId, e.IsRead })
                  .HasDatabaseName("IX_ComplaintCommentMention_MentionedUser_IsRead");

            // Unique constraint - one mention per user per comment
            entity.HasIndex(e => new { e.CommentId, e.MentionedUserId })
                  .IsUnique()
                  .HasDatabaseName("IX_ComplaintCommentMention_Comment_User");
        });

        // Configure ComplaintCommentReaction entity
        modelBuilder.Entity<ComplaintCommentReaction>(entity =>
        {
            entity.HasKey(e => e.ReactionId);

            // Configure string lengths
            entity.Property(e => e.ReactionType).HasMaxLength(30).IsRequired();

            // Configure default values
            entity.Property(e => e.ReactionType).HasDefaultValue("Like");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Comment)
                  .WithMany(c => c.Reactions)
                  .HasForeignKey(e => e.CommentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => e.CommentId)
                  .HasDatabaseName("IX_ComplaintCommentReaction_CommentId");

            entity.HasIndex(e => new { e.CommentId, e.ReactionType })
                  .HasDatabaseName("IX_ComplaintCommentReaction_Comment_ReactionType");

            // Unique constraint - one reaction type per user per comment
            entity.HasIndex(e => new { e.CommentId, e.UserId, e.ReactionType })
                  .IsUnique()
                  .HasDatabaseName("IX_ComplaintCommentReaction_Comment_User_Type");
        });

        // Configure ComplaintCommentReadStatus entity
        modelBuilder.Entity<ComplaintCommentReadStatus>(entity =>
        {
            entity.HasKey(e => e.ReadStatusId);

            // Configure default values
            entity.Property(e => e.ReadAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Comment)
                  .WithMany(c => c.ReadStatuses)
                  .HasForeignKey(e => e.CommentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => e.CommentId)
                  .HasDatabaseName("IX_ComplaintCommentReadStatus_CommentId");

            entity.HasIndex(e => e.UserId)
                  .HasDatabaseName("IX_ComplaintCommentReadStatus_UserId");

            // Unique constraint - one read status per user per comment
            entity.HasIndex(e => new { e.CommentId, e.UserId })
                  .IsUnique()
                  .HasDatabaseName("IX_ComplaintCommentReadStatus_Comment_User");
        });

        ConfigureVisitorEntities(modelBuilder);
    }

    private void ConfigureVisitorEntities(ModelBuilder modelBuilder)
    {
        // Configure Visitor entity
        modelBuilder.Entity<Visitor>(entity =>
        {
            entity.HasKey(e => e.VisitorId);

            // Configure string lengths
            entity.Property(e => e.PassNumber).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Mobile).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.PhotoUrl).HasMaxLength(1000);
            entity.Property(e => e.IdProofType).HasMaxLength(30);
            entity.Property(e => e.IdProofNumber).HasMaxLength(50);
            entity.Property(e => e.Purpose).HasMaxLength(50).IsRequired();
            entity.Property(e => e.PurposeDetails).HasMaxLength(500);
            entity.Property(e => e.CompanyName).HasMaxLength(200);
            entity.Property(e => e.AdditionalVisitorNames).HasMaxLength(1000);
            entity.Property(e => e.VehicleType).HasMaxLength(30);
            entity.Property(e => e.VehicleNumber).HasMaxLength(30);
            entity.Property(e => e.ParkingSlot).HasMaxLength(30);
            entity.Property(e => e.ItemsDescription).HasMaxLength(500);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.EntryGate).HasMaxLength(50);
            entity.Property(e => e.ExitGate).HasMaxLength(50);
            entity.Property(e => e.DenialReason).HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.SecurityRemarks).HasMaxLength(500);

            // Configure decimal precision
            entity.Property(e => e.BodyTemperature).HasPrecision(4, 1);

            // Configure default values
            entity.Property(e => e.Purpose).HasDefaultValue("Guest");
            entity.Property(e => e.NumberOfVisitors).HasDefaultValue(1);
            entity.Property(e => e.Status).HasDefaultValue("CheckedIn");
            entity.Property(e => e.HasVehicle).HasDefaultValue(false);
            entity.Property(e => e.CarryingItems).HasDefaultValue(false);
            entity.Property(e => e.IsPreApproved).HasDefaultValue(false);
            entity.Property(e => e.IsFrequentVisitor).HasDefaultValue(false);
            entity.Property(e => e.OtpSent).HasDefaultValue(false);
            entity.Property(e => e.OtpVerified).HasDefaultValue(false);
            entity.Property(e => e.IsBlacklisted).HasDefaultValue(false);
            entity.Property(e => e.BlacklistChecked).HasDefaultValue(false);
            entity.Property(e => e.HealthDeclarationDone).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CheckedInByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CheckedInBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.CheckedOutByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CheckedOutBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.ApprovedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.ApprovedBy)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.PreApproval)
                  .WithMany(p => p.Visitors)
                  .HasForeignKey(e => e.PreApprovalId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.FrequentVisitorRegistration)
                  .WithMany(f => f.Visits)
                  .HasForeignKey(e => e.FrequentVisitorId)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => e.SocietyId)
                  .HasDatabaseName("IX_Visitor_SocietyId");

            entity.HasIndex(e => e.UnitId)
                  .HasDatabaseName("IX_Visitor_UnitId");

            entity.HasIndex(e => e.PassNumber)
                  .IsUnique()
                  .HasDatabaseName("IX_Visitor_PassNumber");

            entity.HasIndex(e => new { e.SocietyId, e.EntryTime })
                  .HasDatabaseName("IX_Visitor_Society_EntryTime");

            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_Visitor_Society_Status");

            entity.HasIndex(e => e.Mobile)
                  .HasDatabaseName("IX_Visitor_Mobile");

            entity.HasIndex(e => e.VehicleNumber)
                  .HasFilter("[VehicleNumber] IS NOT NULL")
                  .HasDatabaseName("IX_Visitor_VehicleNumber");
        });

        // Configure VisitorPreApproval entity
        modelBuilder.Entity<VisitorPreApproval>(entity =>
        {
            entity.HasKey(e => e.PreApprovalId);

            // Configure string lengths
            entity.Property(e => e.VisitorName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.VisitorMobile).HasMaxLength(30);
            entity.Property(e => e.Purpose).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ExpectedVehicleNumber).HasMaxLength(30);
            entity.Property(e => e.Instructions).HasMaxLength(500);
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired();

            // Configure default values
            entity.Property(e => e.Purpose).HasDefaultValue("Guest");
            entity.Property(e => e.ExpectedCount).HasDefaultValue(1);
            entity.Property(e => e.ExpectVehicle).HasDefaultValue(false);
            entity.Property(e => e.AutoApprove).HasDefaultValue(false);
            entity.Property(e => e.Status).HasDefaultValue("Active");
            entity.Property(e => e.NotificationSent).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => new { e.UnitId, e.Status, e.ExpectedDate })
                  .HasDatabaseName("IX_VisitorPreApproval_Unit_Status_Date");

            entity.HasIndex(e => new { e.SocietyId, e.ExpectedDate })
                  .HasDatabaseName("IX_VisitorPreApproval_Society_Date");

            entity.HasIndex(e => e.VisitorMobile)
                  .HasFilter("[VisitorMobile] IS NOT NULL")
                  .HasDatabaseName("IX_VisitorPreApproval_VisitorMobile");
        });

        // Configure FrequentVisitor entity
        modelBuilder.Entity<FrequentVisitor>(entity =>
        {
            entity.HasKey(e => e.FrequentVisitorId);

            // Configure string lengths
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Mobile).HasMaxLength(30).IsRequired();
            entity.Property(e => e.PhotoUrl).HasMaxLength(1000);
            entity.Property(e => e.IdProofType).HasMaxLength(30);
            entity.Property(e => e.IdProofNumber).HasMaxLength(50);
            entity.Property(e => e.Category).HasMaxLength(50).IsRequired();
            entity.Property(e => e.WorkingDays).HasMaxLength(50);
            entity.Property(e => e.VehicleNumber).HasMaxLength(30);
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired();
            entity.Property(e => e.VerificationDetails).HasMaxLength(200);
            entity.Property(e => e.Notes).HasMaxLength(500);

            // Configure default values
            entity.Property(e => e.Category).HasDefaultValue("DomesticHelp");
            entity.Property(e => e.HasVehicle).HasDefaultValue(false);
            entity.Property(e => e.Status).HasDefaultValue("Active");
            entity.Property(e => e.BackgroundVerified).HasDefaultValue(false);
            entity.Property(e => e.TotalVisits).HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => new { e.UnitId, e.Status })
                  .HasDatabaseName("IX_FrequentVisitor_Unit_Status");

            entity.HasIndex(e => new { e.SocietyId, e.Mobile })
                  .HasDatabaseName("IX_FrequentVisitor_Society_Mobile");

            entity.HasIndex(e => new { e.UnitId, e.Mobile, e.Status })
                  .IsUnique()
                  .HasFilter("[Status] = 'Active'")
                  .HasDatabaseName("IX_FrequentVisitor_Unit_Mobile_Status");
        });

        // Configure VisitorBlacklist entity
        modelBuilder.Entity<VisitorBlacklist>(entity =>
        {
            entity.HasKey(e => e.BlacklistId);

            // Configure string lengths
            entity.Property(e => e.Mobile).HasMaxLength(30);
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.VehicleNumber).HasMaxLength(30);
            entity.Property(e => e.IdProofNumber).HasMaxLength(50);
            entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
            entity.Property(e => e.PhotoUrl).HasMaxLength(1000);
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired();

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Active");
            entity.Property(e => e.IsSocietyWide).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_VisitorBlacklist_Society_Status");

            entity.HasIndex(e => e.Mobile)
                  .HasFilter("[Mobile] IS NOT NULL")
                  .HasDatabaseName("IX_VisitorBlacklist_Mobile");

            entity.HasIndex(e => e.VehicleNumber)
                  .HasFilter("[VehicleNumber] IS NOT NULL")
                  .HasDatabaseName("IX_VisitorBlacklist_VehicleNumber");

            entity.HasIndex(e => e.IdProofNumber)
                  .HasFilter("[IdProofNumber] IS NOT NULL")
                  .HasDatabaseName("IX_VisitorBlacklist_IdProofNumber");
        });

        // Configure VisitorPassSequence entity
        modelBuilder.Entity<VisitorPassSequence>(entity =>
        {
            entity.HasKey(e => e.SequenceId);

            // Configure string lengths
            entity.Property(e => e.Prefix).HasMaxLength(10);

            // Configure default values
            entity.Property(e => e.LastSequence).HasDefaultValue(0);

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Configure unique constraint
            entity.HasIndex(e => new { e.SocietyId, e.SequenceDate })
                  .IsUnique()
                  .HasDatabaseName("IX_VisitorPassSequence_Society_Date");
        });

        // Configure VisitorApprovalRequest entity
        modelBuilder.Entity<VisitorApprovalRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId);

            // Configure string lengths
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired();
            entity.Property(e => e.ApprovalToken).HasMaxLength(100).IsRequired();
            entity.Property(e => e.DenialReason).HasMaxLength(500);
            entity.Property(e => e.Instructions).HasMaxLength(500);
            entity.Property(e => e.ParkingSlot).HasMaxLength(30);

            // Configure default values
            entity.Property(e => e.Status).HasDefaultValue("Pending");
            entity.Property(e => e.SmsSent).HasDefaultValue(false);
            entity.Property(e => e.PushSent).HasDefaultValue(false);
            entity.Property(e => e.WhatsAppSent).HasDefaultValue(false);
            entity.Property(e => e.ReminderCount).HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Visitor)
                  .WithMany()
                  .HasForeignKey(e => e.VisitorId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Unit)
                  .WithMany()
                  .HasForeignKey(e => e.UnitId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ResidentUser)
                  .WithMany()
                  .HasForeignKey(e => e.ResidentUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure unique constraint for token
            entity.HasIndex(e => e.ApprovalToken)
                  .IsUnique()
                  .HasDatabaseName("IX_VisitorApprovalRequest_Token");

            // Configure indexes
            entity.HasIndex(e => e.VisitorId)
                  .HasDatabaseName("IX_VisitorApprovalRequest_VisitorId");

            entity.HasIndex(e => new { e.ResidentUserId, e.Status })
                  .HasDatabaseName("IX_VisitorApprovalRequest_Resident_Status");

            entity.HasIndex(e => new { e.Status, e.ExpiresAt })
                  .HasDatabaseName("IX_VisitorApprovalRequest_Status_ExpiresAt");

            entity.HasIndex(e => e.CreatedAt)
                  .HasDatabaseName("IX_VisitorApprovalRequest_CreatedAt");
        });

        // Configure SyncRetryItem entity
        modelBuilder.Entity<SyncRetryItem>(entity =>
        {
            entity.HasKey(e => e.RetryId);

            // Configure string lengths
            entity.Property(e => e.DeviceId).HasMaxLength(200).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.OperationType).HasMaxLength(20).IsRequired();
            entity.Property(e => e.TempId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.PayloadHash).HasMaxLength(64);
            entity.Property(e => e.ErrorCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ErrorMessage).HasMaxLength(2000);
            entity.Property(e => e.ExceptionType).HasMaxLength(200);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();

            // Configure default values
            entity.Property(e => e.RetryCount).HasDefaultValue(0);
            entity.Property(e => e.MaxRetries).HasDefaultValue(5);
            entity.Property(e => e.Status).HasDefaultValue("Pending");
            entity.Property(e => e.Priority).HasDefaultValue(5);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.OriginalOperation)
                  .WithMany()
                  .HasForeignKey(e => e.OriginalOperationId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Session)
                  .WithMany()
                  .HasForeignKey(e => e.SessionId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes
            entity.HasIndex(e => new { e.Status, e.NextRetryAt })
                  .HasDatabaseName("IX_SyncRetryItem_Status_NextRetry");

            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_SyncRetryItem_Society_Status");

            entity.HasIndex(e => e.ErrorCode)
                  .HasDatabaseName("IX_SyncRetryItem_ErrorCode");

            entity.HasIndex(e => new { e.EntityType, e.Status })
                  .HasDatabaseName("IX_SyncRetryItem_EntityType_Status");

            entity.HasIndex(e => e.OriginalOperationId)
                  .HasDatabaseName("IX_SyncRetryItem_OriginalOperation");
        });

        // Configure SyncDeadLetterItem entity
        modelBuilder.Entity<SyncDeadLetterItem>(entity =>
        {
            entity.HasKey(e => e.DeadLetterId);

            // Configure string lengths
            entity.Property(e => e.DeviceId).HasMaxLength(200).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.OperationType).HasMaxLength(20).IsRequired();
            entity.Property(e => e.TempId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(50).IsRequired();
            entity.Property(e => e.LastErrorCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.LastErrorMessage).HasMaxLength(2000);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.ServiceBusMessageId).HasMaxLength(100);
            entity.Property(e => e.ReviewNotes).HasMaxLength(2000);

            // Configure default values
            entity.Property(e => e.TotalRetries).HasDefaultValue(0);
            entity.Property(e => e.Status).HasDefaultValue("Pending");
            entity.Property(e => e.SentToServiceBus).HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.OriginalOperation)
                  .WithMany()
                  .HasForeignKey(e => e.OriginalOperationId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Session)
                  .WithMany()
                  .HasForeignKey(e => e.SessionId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.RetryItem)
                  .WithMany()
                  .HasForeignKey(e => e.RetryItemId)
                  .OnDelete(DeleteBehavior.SetNull);

            // Configure indexes
            entity.HasIndex(e => new { e.SocietyId, e.Status })
                  .HasDatabaseName("IX_SyncDeadLetter_Society_Status");

            entity.HasIndex(e => e.Reason)
                  .HasDatabaseName("IX_SyncDeadLetter_Reason");

            entity.HasIndex(e => e.LastErrorCode)
                  .HasDatabaseName("IX_SyncDeadLetter_ErrorCode");

            entity.HasIndex(e => e.CreatedAt)
                  .HasDatabaseName("IX_SyncDeadLetter_CreatedAt");

            entity.HasIndex(e => new { e.Status, e.SentToServiceBus })
                  .HasDatabaseName("IX_SyncDeadLetter_Status_ServiceBus");
        });

        // Configure SyncErrorStatistic entity
        modelBuilder.Entity<SyncErrorStatistic>(entity =>
        {
            entity.HasKey(e => e.StatisticId);

            // Configure string lengths
            entity.Property(e => e.ErrorCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(50).IsRequired();

            // Configure decimal precision
            entity.Property(e => e.AvgRetriesBeforeSuccess).HasPrecision(8, 2);
            entity.Property(e => e.AvgTimeToSuccessSeconds).HasPrecision(12, 2);

            // Configure default values
            entity.Property(e => e.TotalCount).HasDefaultValue(0);
            entity.Property(e => e.RetriedSuccessCount).HasDefaultValue(0);
            entity.Property(e => e.RetriedFailedCount).HasDefaultValue(0);
            entity.Property(e => e.DeadLetteredCount).HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            // Configure relationships
            entity.HasOne(e => e.Society)
                  .WithMany()
                  .HasForeignKey(e => e.SocietyId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Configure unique constraint
            entity.HasIndex(e => new { e.SocietyId, e.StatDate, e.Hour, e.ErrorCode, e.EntityType })
                  .IsUnique()
                  .HasDatabaseName("IX_SyncErrorStatistic_Unique");

            // Configure indexes
            entity.HasIndex(e => new { e.StatDate, e.ErrorCode })
                  .HasDatabaseName("IX_SyncErrorStatistic_Date_ErrorCode");

            entity.HasIndex(e => new { e.SocietyId, e.StatDate })
                  .HasDatabaseName("IX_SyncErrorStatistic_Society_Date");
        });
    }
}