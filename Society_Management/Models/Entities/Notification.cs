using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// User device token for push notifications
/// </summary>
[Table("UserDeviceTokens")]
public class UserDeviceToken
{
    [Key]
    public Guid DeviceTokenId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    /// <summary>
    /// FCM/APNS device token
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string DeviceToken { get; set; } = string.Empty;

    /// <summary>
    /// Platform: Android, iOS, Web
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Platform { get; set; } = string.Empty;

    /// <summary>
    /// Device name/model (optional)
    /// </summary>
    [MaxLength(100)]
    public string? DeviceName { get; set; }

    /// <summary>
    /// App version
    /// </summary>
    [MaxLength(20)]
    public string? AppVersion { get; set; }

    /// <summary>
    /// Whether token is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Last notification sent timestamp
    /// </summary>
    public DateTime? LastNotificationAt { get; set; }

    /// <summary>
    /// Creation timestamp
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Last update timestamp
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}

/// <summary>
/// Notification log for tracking sent notifications
/// </summary>
[Table("NotificationLogs")]
public class NotificationLog
{
    [Key]
    public Guid NotificationId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Target user (if user-specific)
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Target unit (if unit-specific)
    /// </summary>
    public Guid? UnitId { get; set; }

    /// <summary>
    /// Notification type: DeliveryArrived, DeliveryStored, DeliveryCollected, 
    /// VisitorArrived, VisitorApprovalRequired, Announcement, etc.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string NotificationType { get; set; } = string.Empty;

    /// <summary>
    /// Related entity type: Delivery, Visitor, Announcement, etc.
    /// </summary>
    [MaxLength(50)]
    public string? EntityType { get; set; }

    /// <summary>
    /// Related entity ID
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// Notification title
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Notification body/message
    /// </summary>
    [Required]
    [MaxLength(1000)]
    public string Body { get; set; } = string.Empty;

    /// <summary>
    /// Image URL (optional)
    /// </summary>
    [MaxLength(1000)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Deep link for navigation
    /// </summary>
    [MaxLength(500)]
    public string? DeepLink { get; set; }

    /// <summary>
    /// Additional data as JSON
    /// </summary>
    public string? DataJson { get; set; }

    /// <summary>
    /// Channels used: SMS, Push, WhatsApp, Email
    /// </summary>
    [MaxLength(100)]
    public string? Channels { get; set; }

    /// <summary>
    /// SMS sent successfully
    /// </summary>
    public bool SmsSent { get; set; } = false;

    /// <summary>
    /// SMS sent timestamp
    /// </summary>
    public DateTime? SmsSentAt { get; set; }

    /// <summary>
    /// Push notification sent successfully
    /// </summary>
    public bool PushSent { get; set; } = false;

    /// <summary>
    /// Push sent timestamp
    /// </summary>
    public DateTime? PushSentAt { get; set; }

    /// <summary>
    /// WhatsApp sent successfully
    /// </summary>
    public bool WhatsAppSent { get; set; } = false;

    /// <summary>
    /// WhatsApp sent timestamp
    /// </summary>
    public DateTime? WhatsAppSentAt { get; set; }

    /// <summary>
    /// Email sent successfully
    /// </summary>
    public bool EmailSent { get; set; } = false;

    /// <summary>
    /// Email sent timestamp
    /// </summary>
    public DateTime? EmailSentAt { get; set; }

    /// <summary>
    /// Whether notification was read
    /// </summary>
    public bool IsRead { get; set; } = false;

    /// <summary>
    /// Read timestamp
    /// </summary>
    public DateTime? ReadAt { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Retry count
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Priority: Low, Normal, High, Urgent
    /// </summary>
    [MaxLength(20)]
    public string Priority { get; set; } = "Normal";

    /// <summary>
    /// Expiry time for notification
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }
}

/// <summary>
/// User notification preferences
/// </summary>
[Table("UserNotificationPreferences")]
public class UserNotificationPreference
{
    [Key]
    public Guid PreferenceId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    /// <summary>
    /// Notification category: Delivery, Visitor, Billing, Announcement, Complaint, etc.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Enable SMS notifications
    /// </summary>
    public bool EnableSms { get; set; } = true;

    /// <summary>
    /// Enable push notifications
    /// </summary>
    public bool EnablePush { get; set; } = true;

    /// <summary>
    /// Enable WhatsApp notifications
    /// </summary>
    public bool EnableWhatsApp { get; set; } = false;

    /// <summary>
    /// Enable email notifications
    /// </summary>
    public bool EnableEmail { get; set; } = true;

    /// <summary>
    /// Quiet hours start (don't send notifications during this time)
    /// </summary>
    public TimeSpan? QuietHoursStart { get; set; }

    /// <summary>
    /// Quiet hours end
    /// </summary>
    public TimeSpan? QuietHoursEnd { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}
