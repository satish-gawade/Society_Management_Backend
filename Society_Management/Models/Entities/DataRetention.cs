using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Data retention policy definition
/// </summary>
[Table("DataRetentionPolicies")]
public class DataRetentionPolicy
{
    [Key]
    public Guid PolicyId { get; set; }

    /// <summary>
    /// Society-specific policy (null for global policies)
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Policy name
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string PolicyName { get; set; } = string.Empty;

    /// <summary>
    /// Description of the policy
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Entity type this policy applies to
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Category: Financial, Compliance, Operational, Personal, Audit, Document
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = "Operational";

    /// <summary>
    /// Retention period in days
    /// </summary>
    public int RetentionDays { get; set; }

    /// <summary>
    /// Retention period in years (for readability)
    /// </summary>
    [NotMapped]
    public decimal RetentionYears => Math.Round((decimal)RetentionDays / 365, 1);

    /// <summary>
    /// Regulatory requirement reference
    /// </summary>
    [MaxLength(200)]
    public string? RegulatoryReference { get; set; }

    /// <summary>
    /// Action to take after retention period: Delete, Archive, Anonymize
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string ActionAfterRetention { get; set; } = "Archive";

    /// <summary>
    /// Archive location for blob storage
    /// </summary>
    [MaxLength(500)]
    public string? ArchiveLocation { get; set; }

    /// <summary>
    /// Whether to create backup before deletion
    /// </summary>
    public bool CreateBackupBeforeAction { get; set; } = true;

    /// <summary>
    /// Notification days before action (0 = no notification)
    /// </summary>
    public int NotificationDaysBeforeAction { get; set; } = 30;

    /// <summary>
    /// Email recipients for notifications
    /// </summary>
    [MaxLength(1000)]
    public string? NotificationRecipients { get; set; }

    /// <summary>
    /// Filter criteria as JSON (for conditional retention)
    /// </summary>
    public string? FilterCriteria { get; set; }

    /// <summary>
    /// Date field to use for retention calculation
    /// </summary>
    [MaxLength(100)]
    public string DateFieldName { get; set; } = "CreatedAt";

    /// <summary>
    /// Priority (lower number = higher priority)
    /// </summary>
    public int Priority { get; set; } = 100;

    /// <summary>
    /// Whether policy is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Whether this is a system default policy
    /// </summary>
    public bool IsSystemDefault { get; set; } = false;

    /// <summary>
    /// Last execution timestamp
    /// </summary>
    public DateTime? LastExecutedAt { get; set; }

    /// <summary>
    /// Records affected in last execution
    /// </summary>
    public int LastExecutionRecordCount { get; set; } = 0;

    /// <summary>
    /// Next scheduled execution
    /// </summary>
    public DateTime? NextScheduledExecution { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Navigation
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}

/// <summary>
/// Data retention execution log
/// </summary>
[Table("DataRetentionExecutionLogs")]
public class DataRetentionExecutionLog
{
    [Key]
    public Guid ExecutionId { get; set; }

    public Guid PolicyId { get; set; }

    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Start time of execution
    /// </summary>
    public DateTime StartedAt { get; set; }

    /// <summary>
    /// End time of execution
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Status: Running, Completed, Failed, PartialSuccess
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Running";

    /// <summary>
    /// Total records processed
    /// </summary>
    public int TotalRecordsProcessed { get; set; }

    /// <summary>
    /// Records deleted
    /// </summary>
    public int RecordsDeleted { get; set; }

    /// <summary>
    /// Records archived
    /// </summary>
    public int RecordsArchived { get; set; }

    /// <summary>
    /// Records anonymized
    /// </summary>
    public int RecordsAnonymized { get; set; }

    /// <summary>
    /// Records failed to process
    /// </summary>
    public int RecordsFailed { get; set; }

    /// <summary>
    /// Bytes of data processed
    /// </summary>
    public long BytesProcessed { get; set; }

    /// <summary>
    /// Backup file location if created
    /// </summary>
    [MaxLength(500)]
    public string? BackupLocation { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Detailed execution log
    /// </summary>
    public string? ExecutionDetails { get; set; }

    /// <summary>
    /// Who initiated the execution (null for scheduled)
    /// </summary>
    public Guid? InitiatedBy { get; set; }

    /// <summary>
    /// Whether this was a manual or scheduled execution
    /// </summary>
    public bool IsManualExecution { get; set; } = false;

    // Navigation
    [ForeignKey("PolicyId")]
    public virtual DataRetentionPolicy? Policy { get; set; }
}

/// <summary>
/// Blob lifecycle rule configuration
/// </summary>
[Table("BlobLifecycleRules")]
public class BlobLifecycleRule
{
    [Key]
    public Guid RuleId { get; set; }

    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Rule name
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string RuleName { get; set; } = string.Empty;

    /// <summary>
    /// Container this rule applies to
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string ContainerName { get; set; } = string.Empty;

    /// <summary>
    /// Blob prefix filter
    /// </summary>
    [MaxLength(500)]
    public string? BlobPrefix { get; set; }

    /// <summary>
    /// Days after creation to move to cool storage
    /// </summary>
    public int? MoveToCoolAfterDays { get; set; }

    /// <summary>
    /// Days after creation to move to archive storage
    /// </summary>
    public int? MoveToArchiveAfterDays { get; set; }

    /// <summary>
    /// Days after creation to delete
    /// </summary>
    public int? DeleteAfterDays { get; set; }

    /// <summary>
    /// Enable versioning
    /// </summary>
    public bool EnableVersioning { get; set; } = true;

    /// <summary>
    /// Days to keep deleted versions
    /// </summary>
    public int? DeleteVersionsAfterDays { get; set; }

    /// <summary>
    /// Enable soft delete
    /// </summary>
    public bool EnableSoftDelete { get; set; } = true;

    /// <summary>
    /// Soft delete retention days
    /// </summary>
    public int SoftDeleteRetentionDays { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Data retention hold (legal/compliance hold)
/// </summary>
[Table("DataRetentionHolds")]
public class DataRetentionHold
{
    [Key]
    public Guid HoldId { get; set; }

    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Hold name/reference
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string HoldName { get; set; } = string.Empty;

    /// <summary>
    /// Hold type: Legal, Compliance, Investigation, Audit
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string HoldType { get; set; } = "Legal";

    /// <summary>
    /// Entity type to hold
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Specific entity IDs to hold (JSON array, null for all)
    /// </summary>
    public string? EntityIds { get; set; }

    /// <summary>
    /// Filter criteria for records to hold
    /// </summary>
    public string? FilterCriteria { get; set; }

    /// <summary>
    /// Reason for hold
    /// </summary>
    [Required]
    [MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Legal case reference
    /// </summary>
    [MaxLength(200)]
    public string? CaseReference { get; set; }

    /// <summary>
    /// Hold start date
    /// </summary>
    public DateTime StartDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Hold end date (null for indefinite)
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Whether hold is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// User who placed the hold
    /// </summary>
    public Guid PlacedBy { get; set; }

    /// <summary>
    /// User who released the hold
    /// </summary>
    public Guid? ReleasedBy { get; set; }

    /// <summary>
    /// Release reason
    /// </summary>
    [MaxLength(500)]
    public string? ReleaseReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReleasedAt { get; set; }
}

/// <summary>
/// Standard retention periods for different data categories
/// </summary>
public static class RetentionPeriods
{
    // Financial Records - 15 years (as per regulatory requirements)
    public const int FinancialRecordsYears = 15;
    public const int FinancialRecordsDays = 15 * 365; // 5475 days

    // Tax Records - 8 years
    public const int TaxRecordsYears = 8;
    public const int TaxRecordsDays = 8 * 365;

    // Compliance Records - 15 years
    public const int ComplianceRecordsYears = 15;
    public const int ComplianceRecordsDays = 15 * 365;

    // Audit Logs - 7 years
    public const int AuditLogsYears = 7;
    public const int AuditLogsDays = 7 * 365;

    // Legal Documents - 10 years after expiry
    public const int LegalDocumentsYears = 10;
    public const int LegalDocumentsDays = 10 * 365;

    // Operational Records - 3 years
    public const int OperationalRecordsYears = 3;
    public const int OperationalRecordsDays = 3 * 365;

    // Communication Logs - 3 years
    public const int CommunicationLogsYears = 3;
    public const int CommunicationLogsDays = 3 * 365;

    // Visitor Records - 2 years
    public const int VisitorRecordsYears = 2;
    public const int VisitorRecordsDays = 2 * 365;

    // Session/Authentication Data - 90 days
    public const int SessionDataDays = 90;

    // Temporary Files - 7 days
    public const int TemporaryFilesDays = 7;
}
