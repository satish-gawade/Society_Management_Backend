using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Webhook event log for tracking all webhook events
/// </summary>
[Table("WebhookEventLog")]
public class WebhookEventLog
{
    [Key]
    public Guid WebhookEventLogId { get; set; }

    [Required]
    [MaxLength(100)]
    public string EventId { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string EventType { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string GatewayName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? PaymentIntentId { get; set; }

    [MaxLength(200)]
    public string? GatewayTransactionId { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = string.Empty; // Received, Processing, Processed, Failed, Duplicate

    [Column(TypeName = "decimal(18,2)")]
    public decimal? Amount { get; set; }

    [MaxLength(10)]
    public string? Currency { get; set; }

    public DateTime EventTimestamp { get; set; }

    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ProcessedAt { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? RawPayload { get; set; }

    [MaxLength(500)]
    public string? Signature { get; set; }

    public bool SignatureVerified { get; set; }

    [MaxLength(50)]
    public string? SignatureAlgorithm { get; set; }

    public int ProcessingAttempts { get; set; } = 0;

    [MaxLength(1000)]
    public string? ProcessingError { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? ProcessingResult { get; set; }

    [MaxLength(500)]
    public string? ProcessingNotes { get; set; }

    public bool RequiresRetry { get; set; }

    public DateTime? NextRetryAt { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? EventData { get; set; } // JSON

    [Column(TypeName = "nvarchar(max)")]
    public string? Headers { get; set; } // JSON

    public double? ProcessingTimeMs { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation Properties
    public virtual Payment? Payment { get; set; }

    // Indexing hints
    // Index on EventId for duplicate detection
    // Index on GatewayName for gateway-specific queries
    // Index on Status for processing queries
    // Index on ReceivedAt for time-based queries
    // Index on RequiresRetry for retry processing
}

/// <summary>
/// Webhook processing lock to prevent concurrent processing of same event
/// </summary>
[Table("WebhookProcessingLock")]
public class WebhookProcessingLock
{
    [Key]
    public Guid LockId { get; set; }

    [Required]
    [MaxLength(100)]
    public string EventId { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string GatewayName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ProcessingInstanceId { get; set; } = string.Empty; // Machine/container identifier

    [Required]
    public DateTime LockedAt { get; set; } = DateTime.UtcNow;

    [Required]
    public DateTime ExpiresAt { get; set; }

    [MaxLength(30)]
    public string LockStatus { get; set; } = "Active"; // Active, Released, Expired

    [MaxLength(500)]
    public string? ProcessingContext { get; set; }

    public DateTime? ReleasedAt { get; set; }

    // Unique constraint on EventId to ensure only one lock per event
}

/// <summary>
/// Webhook retry queue for failed webhook processing
/// </summary>
[Table("WebhookRetryQueue")]
public class WebhookRetryQueue
{
    [Key]
    public Guid RetryQueueId { get; set; }

    [Required]
    public Guid WebhookEventLogId { get; set; }

    [Required]
    [MaxLength(100)]
    public string EventId { get; set; } = string.Empty;

    [Required]
    public int RetryAttempt { get; set; }

    [Required]
    public DateTime ScheduledAt { get; set; }

    [MaxLength(30)]
    public string Status { get; set; } = "Pending"; // Pending, Processing, Completed, Failed

    [MaxLength(500)]
    public string RetryReason { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? LastError { get; set; }

    public DateTime? ProcessedAt { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? RetryContext { get; set; } // JSON

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation Properties
    public virtual WebhookEventLog WebhookEventLog { get; set; } = null!;
}

/// <summary>
/// Webhook configuration per gateway
/// </summary>
[Table("WebhookConfiguration")]
public class WebhookConfiguration
{
    [Key]
    public Guid ConfigurationId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(50)]
    public string GatewayName { get; set; } = string.Empty;

    [Required]
    public bool IsEnabled { get; set; } = true;

    [Required]
    [MaxLength(100)]
    public string SignatureHeader { get; set; } = string.Empty; // e.g., "X-Razorpay-Signature"

    [Required]
    [MaxLength(50)]
    public string SignatureAlgorithm { get; set; } = string.Empty; // e.g., "HMAC-SHA256"

    [Required]
    [MaxLength(500)]
    public string WebhookSecret { get; set; } = string.Empty; // Encrypted

    [Required]
    public int MaxRetryAttempts { get; set; } = 3;

    [Required]
    public int RetryDelayMinutes { get; set; } = 5;

    [Column(TypeName = "nvarchar(max)")]
    public string SupportedEvents { get; set; } = string.Empty; // JSON array

    [Required]
    public bool RequireSignatureVerification { get; set; } = true;

    [Required]
    public bool EnableIdempotencyCheck { get; set; } = true;

    [Required]
    public int IdempotencyWindowHours { get; set; } = 24;

    [Required]
    public bool EnableRetries { get; set; } = true;

    [Required]
    public bool LogRawPayloads { get; set; } = true;

    [Column(TypeName = "nvarchar(max)")]
    public string? AdditionalSettings { get; set; } // JSON

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Navigation Properties
    public virtual Society Society { get; set; } = null!;
    public virtual User? CreatedByUser { get; set; }
    public virtual User? UpdatedByUser { get; set; }
}

/// <summary>
/// Webhook statistics aggregation table
/// </summary>
[Table("WebhookStatistics")]
public class WebhookStatistics
{
    [Key]
    public Guid StatisticsId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(50)]
    public string GatewayName { get; set; } = string.Empty;

    [Required]
    public DateTime StatisticsDate { get; set; } // Date for which stats are calculated

    [Required]
    public int TotalWebhooks { get; set; }

    [Required]
    public int SuccessfulWebhooks { get; set; }

    [Required]
    public int FailedWebhooks { get; set; }

    [Required]
    public int DuplicateWebhooks { get; set; }

    [Required]
    public int RetriedWebhooks { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal SuccessRate { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal AverageProcessingTimeMs { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? EventTypeBreakdown { get; set; } // JSON

    [Column(TypeName = "nvarchar(max)")]
    public string? StatusBreakdown { get; set; } // JSON

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation Properties
    public virtual Society Society { get; set; } = null!;
}