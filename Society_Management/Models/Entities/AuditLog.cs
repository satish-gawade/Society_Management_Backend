using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Audit log entry for tracking user actions
/// </summary>
[Table("AuditLogs")]
public class AuditLog
{
    [Key]
    public Guid AuditLogId { get; set; }

    /// <summary>
    /// Society context (null for system-level actions)
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// User who performed the action (null for anonymous/system)
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Username at time of action (for historical reference)
    /// </summary>
    [MaxLength(200)]
    public string? UserName { get; set; }

    /// <summary>
    /// User's email at time of action
    /// </summary>
    [MaxLength(200)]
    public string? UserEmail { get; set; }

    /// <summary>
    /// User's role at time of action
    /// </summary>
    [MaxLength(100)]
    public string? UserRole { get; set; }

    /// <summary>
    /// Action type: Create, Read, Update, Delete, Login, Logout, Export, Import, etc.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ActionType { get; set; } = string.Empty;

    /// <summary>
    /// Entity/Resource type being accessed: User, Bill, Payment, Unit, etc.
    /// </summary>
    [MaxLength(100)]
    public string? EntityType { get; set; }

    /// <summary>
    /// Entity ID being accessed
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// HTTP method: GET, POST, PUT, DELETE, PATCH
    /// </summary>
    [Required]
    [MaxLength(10)]
    public string HttpMethod { get; set; } = string.Empty;

    /// <summary>
    /// Request path/endpoint
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string RequestPath { get; set; } = string.Empty;

    /// <summary>
    /// Query string parameters
    /// </summary>
    [MaxLength(2000)]
    public string? QueryString { get; set; }

    /// <summary>
    /// Request body (sanitized - no sensitive data)
    /// </summary>
    public string? RequestBody { get; set; }

    /// <summary>
    /// Response status code
    /// </summary>
    public int? ResponseStatusCode { get; set; }

    /// <summary>
    /// Response body summary (for errors or important responses)
    /// </summary>
    public string? ResponseSummary { get; set; }

    /// <summary>
    /// Request duration in milliseconds
    /// </summary>
    public long DurationMs { get; set; }

    /// <summary>
    /// Client IP address
    /// </summary>
    [MaxLength(50)]
    public string? IpAddress { get; set; }

    /// <summary>
    /// User agent string
    /// </summary>
    [MaxLength(500)]
    public string? UserAgent { get; set; }

    /// <summary>
    /// Client device type: Web, Mobile, API, Desktop
    /// </summary>
    [MaxLength(50)]
    public string? DeviceType { get; set; }

    /// <summary>
    /// Browser/Client name
    /// </summary>
    [MaxLength(100)]
    public string? ClientName { get; set; }

    /// <summary>
    /// Operating system
    /// </summary>
    [MaxLength(100)]
    public string? OperatingSystem { get; set; }

    /// <summary>
    /// Correlation ID for tracking related requests
    /// </summary>
    [MaxLength(100)]
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Session ID if applicable
    /// </summary>
    [MaxLength(100)]
    public string? SessionId { get; set; }

    /// <summary>
    /// Geographic location (from IP)
    /// </summary>
    [MaxLength(200)]
    public string? GeoLocation { get; set; }

    /// <summary>
    /// Additional context/metadata as JSON
    /// </summary>
    public string? AdditionalData { get; set; }

    /// <summary>
    /// Old values before update (for change tracking)
    /// </summary>
    public string? OldValues { get; set; }

    /// <summary>
    /// New values after update (for change tracking)
    /// </summary>
    public string? NewValues { get; set; }

    /// <summary>
    /// Changed properties list
    /// </summary>
    [MaxLength(2000)]
    public string? ChangedProperties { get; set; }

    /// <summary>
    /// Whether the action was successful
    /// </summary>
    public bool IsSuccess { get; set; } = true;

    /// <summary>
    /// Error message if action failed
    /// </summary>
    [MaxLength(2000)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Exception details (for debugging)
    /// </summary>
    public string? ExceptionDetails { get; set; }

    /// <summary>
    /// Risk level: Low, Medium, High, Critical
    /// </summary>
    [MaxLength(20)]
    public string RiskLevel { get; set; } = "Low";

    /// <summary>
    /// Whether this action requires review
    /// </summary>
    public bool RequiresReview { get; set; } = false;

    /// <summary>
    /// Review status: Pending, Reviewed, Flagged, Cleared
    /// </summary>
    [MaxLength(30)]
    public string? ReviewStatus { get; set; }

    /// <summary>
    /// Reviewer user ID
    /// </summary>
    public Guid? ReviewedBy { get; set; }

    /// <summary>
    /// Review timestamp
    /// </summary>
    public DateTime? ReviewedAt { get; set; }

    /// <summary>
    /// Review notes
    /// </summary>
    [MaxLength(1000)]
    public string? ReviewNotes { get; set; }

    /// <summary>
    /// Category for grouping: Authentication, DataAccess, Configuration, Financial, Security
    /// </summary>
    [MaxLength(50)]
    public string Category { get; set; } = "General";

    /// <summary>
    /// Sub-category for more specific grouping
    /// </summary>
    [MaxLength(100)]
    public string? SubCategory { get; set; }

    /// <summary>
    /// Tags for filtering (comma-separated)
    /// </summary>
    [MaxLength(500)]
    public string? Tags { get; set; }

    /// <summary>
    /// Timestamp of the action
    /// </summary>
    [Required]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Server instance/node that processed the request
    /// </summary>
    [MaxLength(100)]
    public string? ServerInstance { get; set; }

    /// <summary>
    /// Application version
    /// </summary>
    [MaxLength(50)]
    public string? AppVersion { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("ReviewedBy")]
    public virtual User? Reviewer { get; set; }
}

/// <summary>
/// Audit log retention policy settings
/// </summary>
[Table("AuditLogRetentionPolicies")]
public class AuditLogRetentionPolicy
{
    [Key]
    public Guid PolicyId { get; set; }

    public Guid? SocietyId { get; set; }

    [Required]
    [MaxLength(100)]
    public string PolicyName { get; set; } = string.Empty;

    /// <summary>
    /// Category this policy applies to (null for all)
    /// </summary>
    [MaxLength(50)]
    public string? Category { get; set; }

    /// <summary>
    /// Risk level this policy applies to (null for all)
    /// </summary>
    [MaxLength(20)]
    public string? RiskLevel { get; set; }

    /// <summary>
    /// Retention period in days
    /// </summary>
    public int RetentionDays { get; set; } = 365;

    /// <summary>
    /// Archive before deletion
    /// </summary>
    public bool ArchiveBeforeDelete { get; set; } = true;

    /// <summary>
    /// Archive storage location
    /// </summary>
    [MaxLength(500)]
    public string? ArchiveLocation { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Audit log alert configuration
/// </summary>
[Table("AuditLogAlerts")]
public class AuditLogAlert
{
    [Key]
    public Guid AlertId { get; set; }

    public Guid? SocietyId { get; set; }

    [Required]
    [MaxLength(100)]
    public string AlertName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Condition type: ActionType, EntityType, RiskLevel, FailedAttempts, etc.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ConditionType { get; set; } = string.Empty;

    /// <summary>
    /// Condition value to match
    /// </summary>
    [MaxLength(200)]
    public string? ConditionValue { get; set; }

    /// <summary>
    /// Threshold count (for rate-based alerts)
    /// </summary>
    public int? ThresholdCount { get; set; }

    /// <summary>
    /// Time window in minutes (for rate-based alerts)
    /// </summary>
    public int? TimeWindowMinutes { get; set; }

    /// <summary>
    /// Alert severity: Info, Warning, Error, Critical
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Severity { get; set; } = "Warning";

    /// <summary>
    /// Notification channels (comma-separated): Email, SMS, Push, Webhook
    /// </summary>
    [MaxLength(200)]
    public string NotificationChannels { get; set; } = "Email";

    /// <summary>
    /// Email recipients (comma-separated)
    /// </summary>
    [MaxLength(1000)]
    public string? EmailRecipients { get; set; }

    /// <summary>
    /// Webhook URL for external notifications
    /// </summary>
    [MaxLength(500)]
    public string? WebhookUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastTriggeredAt { get; set; }

    public int TriggerCount { get; set; } = 0;
}
