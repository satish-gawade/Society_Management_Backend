using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Targeted message record for tracking targeted notifications
/// </summary>
[Table("TargetedMessages")]
public class TargetedMessage
{
    [Key]
    public Guid MessageId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Message reference number (TM-2024-0001)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string MessageNumber { get; set; } = string.Empty;

    /// <summary>
    /// Message title
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Message body/content
    /// </summary>
    [Required]
    [MaxLength(2000)]
    public string Body { get; set; } = string.Empty;

    /// <summary>
    /// Message category: General, Maintenance, Emergency, Reminder, Payment, Event, Security, Alert
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = "General";

    /// <summary>
    /// Priority: Low, Normal, High, Urgent
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Priority { get; set; } = "Normal";

    /// <summary>
    /// Target scope: Society, Building, Wing, Floor, Units, Users
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string TargetScope { get; set; } = "Society";

    /// <summary>
    /// Target building IDs (JSON array) - for Building/Wing/Floor scope
    /// </summary>
    public string? TargetBuildingIdsJson { get; set; }

    /// <summary>
    /// Target wing IDs (JSON array) - for Wing scope
    /// </summary>
    public string? TargetWingIdsJson { get; set; }

    /// <summary>
    /// Target floors (JSON array) - for Floor scope
    /// </summary>
    public string? TargetFloorsJson { get; set; }

    /// <summary>
    /// Target unit IDs (JSON array) - for Units scope
    /// </summary>
    public string? TargetUnitIdsJson { get; set; }

    /// <summary>
    /// Target user IDs (JSON array) - for Users scope
    /// </summary>
    public string? TargetUserIdsJson { get; set; }

    /// <summary>
    /// Filter by user type: All, Owners, Tenants, Staff
    /// </summary>
    [MaxLength(30)]
    public string? UserTypeFilter { get; set; }

    /// <summary>
    /// Notification Hub tags used for targeting
    /// </summary>
    public string? NotificationTagsJson { get; set; }

    /// <summary>
    /// Deep link for action
    /// </summary>
    [MaxLength(500)]
    public string? DeepLink { get; set; }

    /// <summary>
    /// Image URL for rich notification
    /// </summary>
    [MaxLength(1000)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Additional data payload (JSON)
    /// </summary>
    public string? DataPayloadJson { get; set; }

    /// <summary>
    /// Scheduled send time (null = immediate)
    /// </summary>
    public DateTime? ScheduledAt { get; set; }

    /// <summary>
    /// Actual send time
    /// </summary>
    public DateTime? SentAt { get; set; }

    /// <summary>
    /// Message status: Draft, Scheduled, Sending, Sent, Failed, Cancelled
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Draft";

    /// <summary>
    /// Channels to send: Push, SMS, Email, WhatsApp
    /// </summary>
    [MaxLength(100)]
    public string Channels { get; set; } = "Push";

    /// <summary>
    /// Total target audience count
    /// </summary>
    public int TargetCount { get; set; } = 0;

    /// <summary>
    /// Successfully delivered count
    /// </summary>
    public int DeliveredCount { get; set; } = 0;

    /// <summary>
    /// Failed delivery count
    /// </summary>
    public int FailedCount { get; set; } = 0;

    /// <summary>
    /// Read/opened count
    /// </summary>
    public int ReadCount { get; set; } = 0;

    /// <summary>
    /// Click/action count
    /// </summary>
    public int ClickCount { get; set; } = 0;

    /// <summary>
    /// Error message if failed
    /// </summary>
    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Expires at (message no longer relevant)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Allow reply/response
    /// </summary>
    public bool AllowReply { get; set; } = false;

    /// <summary>
    /// Require acknowledgment
    /// </summary>
    public bool RequireAcknowledgment { get; set; } = false;

    /// <summary>
    /// Created by user
    /// </summary>
    [Required]
    public Guid CreatedBy { get; set; }

    /// <summary>
    /// Creation timestamp
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Last updated by
    /// </summary>
    public Guid? UpdatedBy { get; set; }

    /// <summary>
    /// Last update timestamp
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Soft delete flag
    /// </summary>
    public bool IsDeleted { get; set; } = false;

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    public virtual ICollection<TargetedMessageDelivery> Deliveries { get; set; } = new List<TargetedMessageDelivery>();
}

/// <summary>
/// Individual delivery record for targeted message
/// </summary>
[Table("TargetedMessageDeliveries")]
public class TargetedMessageDelivery
{
    [Key]
    public Guid DeliveryId { get; set; }

    [Required]
    public Guid MessageId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    /// <summary>
    /// Unit ID (if applicable)
    /// </summary>
    public Guid? UnitId { get; set; }

    /// <summary>
    /// Channel used: Push, SMS, Email, WhatsApp
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Channel { get; set; } = "Push";

    /// <summary>
    /// Delivery status: Pending, Sent, Delivered, Failed, Read
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Sent timestamp
    /// </summary>
    public DateTime? SentAt { get; set; }

    /// <summary>
    /// Delivered timestamp
    /// </summary>
    public DateTime? DeliveredAt { get; set; }

    /// <summary>
    /// Read/opened timestamp
    /// </summary>
    public DateTime? ReadAt { get; set; }

    /// <summary>
    /// Click/action timestamp
    /// </summary>
    public DateTime? ClickedAt { get; set; }

    /// <summary>
    /// Acknowledged timestamp
    /// </summary>
    public DateTime? AcknowledgedAt { get; set; }

    /// <summary>
    /// Platform: Android, iOS, Web
    /// </summary>
    [MaxLength(20)]
    public string? Platform { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    [MaxLength(500)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Retry count
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// External message ID (from notification hub)
    /// </summary>
    [MaxLength(200)]
    public string? ExternalMessageId { get; set; }

    // Navigation
    [ForeignKey("MessageId")]
    public virtual TargetedMessage? Message { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }
}

/// <summary>
/// Message template for reusable messages
/// </summary>
[Table("MessageTemplates")]
public class MessageTemplate
{
    [Key]
    public Guid TemplateId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Template name
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Template description
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Message category
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = "General";

    /// <summary>
    /// Title template (supports placeholders like {ResidentName})
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string TitleTemplate { get; set; } = string.Empty;

    /// <summary>
    /// Body template
    /// </summary>
    [Required]
    [MaxLength(2000)]
    public string BodyTemplate { get; set; } = string.Empty;

    /// <summary>
    /// Default priority
    /// </summary>
    [MaxLength(20)]
    public string DefaultPriority { get; set; } = "Normal";

    /// <summary>
    /// Default channels
    /// </summary>
    [MaxLength(100)]
    public string DefaultChannels { get; set; } = "Push";

    /// <summary>
    /// Deep link template
    /// </summary>
    [MaxLength(500)]
    public string? DeepLinkTemplate { get; set; }

    /// <summary>
    /// Available placeholders (JSON array)
    /// </summary>
    public string? PlaceholdersJson { get; set; }

    /// <summary>
    /// Is system template (cannot be deleted)
    /// </summary>
    public bool IsSystem { get; set; } = false;

    /// <summary>
    /// Is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Usage count
    /// </summary>
    public int UsageCount { get; set; } = 0;

    /// <summary>
    /// Created by
    /// </summary>
    public Guid CreatedBy { get; set; }

    /// <summary>
    /// Creation timestamp
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Last updated
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}

/// <summary>
/// Sequence generator for message numbers
/// </summary>
[Table("TargetedMessageSequences")]
public class TargetedMessageSequence
{
    [Key]
    public Guid SequenceId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    public int Year { get; set; }

    public int LastSequence { get; set; } = 0;

    [MaxLength(10)]
    public string Prefix { get; set; } = "TM";

    // Navigation
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}
