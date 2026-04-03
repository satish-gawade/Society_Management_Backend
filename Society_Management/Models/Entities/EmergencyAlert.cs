using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Emergency alert for high-priority broadcasts
/// </summary>
[Table("EmergencyAlerts")]
public class EmergencyAlert
{
    [Key]
    public Guid AlertId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Alert number: EA-YYYY-NNNN
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string AlertNumber { get; set; } = string.Empty;

    /// <summary>
    /// Emergency type: Fire, Medical, Security, NaturalDisaster, Infrastructure, 
    /// GasLeak, WaterSupply, PowerOutage, Elevator, IntruderAlert, Other
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string EmergencyType { get; set; } = string.Empty;

    /// <summary>
    /// Severity: Advisory, Warning, Critical, Evacuation
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Severity { get; set; } = "Warning";

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Specific instructions for residents
    /// </summary>
    [MaxLength(2000)]
    public string? Instructions { get; set; }

    /// <summary>
    /// Target scope: Society, Building, Wing, Floor
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string TargetScope { get; set; } = "Society";

    /// <summary>
    /// Target building IDs (JSON array)
    /// </summary>
    public string? TargetBuildingIdsJson { get; set; }

    /// <summary>
    /// Target wing IDs (JSON array)
    /// </summary>
    public string? TargetWingIdsJson { get; set; }

    /// <summary>
    /// Target floor numbers (JSON array)
    /// </summary>
    public string? TargetFloorsJson { get; set; }

    /// <summary>
    /// Affected area description
    /// </summary>
    [MaxLength(500)]
    public string? AffectedArea { get; set; }

    /// <summary>
    /// Channels: Push, SMS, Email, WhatsApp, Siren (comma-separated)
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Channels { get; set; } = "Push,SMS";

    /// <summary>
    /// Bypass quiet hours for this alert
    /// </summary>
    public bool BypassQuietHours { get; set; } = true;

    /// <summary>
    /// Require acknowledgment from residents
    /// </summary>
    public bool RequireAcknowledgment { get; set; } = true;

    /// <summary>
    /// Enable response collection (Safe, NeedHelp, Evacuated)
    /// </summary>
    public bool EnableResponse { get; set; } = true;

    /// <summary>
    /// Alert status: Active, Resolved, Cancelled, Expired
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Active";

    /// <summary>
    /// Image URL for alert (e.g., evacuation map)
    /// </summary>
    [MaxLength(1000)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// External emergency contact
    /// </summary>
    [MaxLength(100)]
    public string? EmergencyContact { get; set; }

    /// <summary>
    /// Emergency contact phone
    /// </summary>
    [MaxLength(20)]
    public string? EmergencyPhone { get; set; }

    /// <summary>
    /// Location coordinates (lat,lng)
    /// </summary>
    [MaxLength(50)]
    public string? LocationCoordinates { get; set; }

    /// <summary>
    /// Total target count
    /// </summary>
    public int TargetCount { get; set; }

    /// <summary>
    /// Delivered count
    /// </summary>
    public int DeliveredCount { get; set; }

    /// <summary>
    /// Acknowledged count
    /// </summary>
    public int AcknowledgedCount { get; set; }

    /// <summary>
    /// Safe response count
    /// </summary>
    public int SafeCount { get; set; }

    /// <summary>
    /// Need help response count
    /// </summary>
    public int NeedHelpCount { get; set; }

    /// <summary>
    /// Evacuated response count
    /// </summary>
    public int EvacuatedCount { get; set; }

    /// <summary>
    /// No response count
    /// </summary>
    public int NoResponseCount { get; set; }

    /// <summary>
    /// Alert issued timestamp
    /// </summary>
    public DateTime IssuedAt { get; set; }

    /// <summary>
    /// Alert resolved timestamp
    /// </summary>
    public DateTime? ResolvedAt { get; set; }

    /// <summary>
    /// Resolution notes
    /// </summary>
    [MaxLength(1000)]
    public string? ResolutionNotes { get; set; }

    /// <summary>
    /// All-clear message sent
    /// </summary>
    public bool AllClearSent { get; set; } = false;

    /// <summary>
    /// All-clear timestamp
    /// </summary>
    public DateTime? AllClearAt { get; set; }

    /// <summary>
    /// Auto-expire after hours (null = no auto-expire)
    /// </summary>
    public int? AutoExpireHours { get; set; }

    /// <summary>
    /// Repeat interval in minutes (for ongoing alerts)
    /// </summary>
    public int? RepeatIntervalMinutes { get; set; }

    /// <summary>
    /// Last repeat timestamp
    /// </summary>
    public DateTime? LastRepeatAt { get; set; }

    /// <summary>
    /// Total repeat count
    /// </summary>
    public int RepeatCount { get; set; } = 0;

    /// <summary>
    /// Error message if delivery failed
    /// </summary>
    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }

    public Guid CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    public virtual ICollection<EmergencyAlertResponse> Responses { get; set; } = [];
    public virtual ICollection<EmergencyAlertDelivery> Deliveries { get; set; } = [];
    public virtual ICollection<EmergencyAlertUpdate> Updates { get; set; } = [];
}

/// <summary>
/// Individual delivery record for emergency alert
/// </summary>
[Table("EmergencyAlertDeliveries")]
public class EmergencyAlertDelivery
{
    [Key]
    public Guid DeliveryId { get; set; }

    [Required]
    public Guid AlertId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    public Guid? UnitId { get; set; }

    /// <summary>
    /// Channel: Push, SMS, Email, WhatsApp
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Channel { get; set; } = string.Empty;

    /// <summary>
    /// Status: Pending, Sent, Delivered, Failed
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// External message ID from provider
    /// </summary>
    [MaxLength(200)]
    public string? ExternalMessageId { get; set; }

    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? ReadAt { get; set; }

    /// <summary>
    /// Error message if failed
    /// </summary>
    [MaxLength(500)]
    public string? ErrorMessage { get; set; }

    public int RetryCount { get; set; } = 0;

    // Navigation
    [ForeignKey("AlertId")]
    public virtual EmergencyAlert? Alert { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }
}

/// <summary>
/// Resident response to emergency alert
/// </summary>
[Table("EmergencyAlertResponses")]
public class EmergencyAlertResponse
{
    [Key]
    public Guid ResponseId { get; set; }

    [Required]
    public Guid AlertId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    public Guid? UnitId { get; set; }

    /// <summary>
    /// Response type: Acknowledged, Safe, NeedHelp, Evacuated, NotAffected
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string ResponseType { get; set; } = string.Empty;

    /// <summary>
    /// Response message from resident
    /// </summary>
    [MaxLength(500)]
    public string? Message { get; set; }

    /// <summary>
    /// Location if shared
    /// </summary>
    [MaxLength(200)]
    public string? Location { get; set; }

    /// <summary>
    /// Number of people in the unit
    /// </summary>
    public int? PeopleCount { get; set; }

    /// <summary>
    /// Needs assistance (medical, mobility, etc.)
    /// </summary>
    public bool NeedsAssistance { get; set; } = false;

    /// <summary>
    /// Assistance type needed
    /// </summary>
    [MaxLength(200)]
    public string? AssistanceNeeded { get; set; }

    /// <summary>
    /// Response platform: Android, iOS, Web, SMS
    /// </summary>
    [MaxLength(20)]
    public string? Platform { get; set; }

    public DateTime RespondedAt { get; set; }

    /// <summary>
    /// Followup required flag
    /// </summary>
    public bool FollowupRequired { get; set; } = false;

    /// <summary>
    /// Followup completed
    /// </summary>
    public bool FollowupCompleted { get; set; } = false;

    /// <summary>
    /// Followup notes
    /// </summary>
    [MaxLength(500)]
    public string? FollowupNotes { get; set; }

    public Guid? FollowupBy { get; set; }
    public DateTime? FollowupAt { get; set; }

    // Navigation
    [ForeignKey("AlertId")]
    public virtual EmergencyAlert? Alert { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }

    [ForeignKey("FollowupBy")]
    public virtual User? FollowupByUser { get; set; }
}

/// <summary>
/// Updates/announcements for an ongoing emergency
/// </summary>
[Table("EmergencyAlertUpdates")]
public class EmergencyAlertUpdate
{
    [Key]
    public Guid UpdateId { get; set; }

    [Required]
    public Guid AlertId { get; set; }

    /// <summary>
    /// Update sequence number
    /// </summary>
    public int Sequence { get; set; }

    /// <summary>
    /// Update type: Update, Escalation, Deescalation, AllClear, Resolution
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string UpdateType { get; set; } = "Update";

    /// <summary>
    /// New severity if changed
    /// </summary>
    [MaxLength(20)]
    public string? NewSeverity { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Notify all recipients again
    /// </summary>
    public bool NotifyAll { get; set; } = true;

    public int NotifiedCount { get; set; }

    public Guid CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation
    [ForeignKey("AlertId")]
    public virtual EmergencyAlert? Alert { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }
}

/// <summary>
/// Sequence generator for emergency alerts
/// </summary>
[Table("EmergencyAlertSequences")]
public class EmergencyAlertSequence
{
    [Key]
    public Guid SequenceId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    public int Year { get; set; }

    public int LastSequence { get; set; }

    [MaxLength(10)]
    public string Prefix { get; set; } = "EA";
}

/// <summary>
/// Emergency contact for society
/// </summary>
[Table("EmergencyContacts")]
public class EmergencyContact
{
    [Key]
    public Guid ContactId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Contact type: Fire, Police, Ambulance, Hospital, Gas, Electricity, Water, Security, Other
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ContactType { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? AlternatePhone { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public int DisplayOrder { get; set; } = 0;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}
