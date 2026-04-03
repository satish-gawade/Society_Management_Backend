using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Represents a complaint/helpdesk ticket raised by residents or admins
/// </summary>
[Table("Complaints")]
public class Complaint
{
    [Key]
    public Guid ComplaintId { get; set; }

    /// <summary>
    /// Society the complaint belongs to
    /// </summary>
    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Unit associated with the complaint (optional, for unit-specific issues)
    /// </summary>
    public Guid? UnitId { get; set; }

    /// <summary>
    /// Building associated with the complaint (optional, for building-specific issues)
    /// </summary>
    public Guid? BuildingId { get; set; }

    /// <summary>
    /// Complaint category ID
    /// </summary>
    [Required]
    public Guid CategoryId { get; set; }

    /// <summary>
    /// Unique complaint/ticket number
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ComplaintNumber { get; set; } = string.Empty;

    /// <summary>
    /// Brief subject/title of the complaint
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    /// <summary>
    /// Detailed description of the complaint
    /// </summary>
    [Required]
    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Urgency level: Low, Medium, High, Critical
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Urgency { get; set; } = "Medium";

    /// <summary>
    /// Priority calculated based on urgency and category: 1 (Highest) to 5 (Lowest)
    /// </summary>
    public int Priority { get; set; } = 3;

    /// <summary>
    /// Current status: Open, InProgress, OnHold, Resolved, Closed, Reopened
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Open";

    /// <summary>
    /// Sub-status for more detail: AwaitingAssignment, UnderReview, AwaitingParts, etc.
    /// </summary>
    [MaxLength(50)]
    public string? SubStatus { get; set; }

    /// <summary>
    /// Location details within the society
    /// </summary>
    [MaxLength(500)]
    public string? Location { get; set; }

    /// <summary>
    /// User who raised the complaint
    /// </summary>
    [Required]
    public Guid RaisedBy { get; set; }

    /// <summary>
    /// Date and time when complaint was raised
    /// </summary>
    [Required]
    public DateTime RaisedAt { get; set; }

    /// <summary>
    /// User assigned to handle the complaint (staff)
    /// </summary>
    public Guid? AssignedTo { get; set; }

    /// <summary>
    /// Vendor assigned to handle the complaint
    /// </summary>
    public Guid? AssignedVendorId { get; set; }

    /// <summary>
    /// Assignment type: Staff, Vendor, Both
    /// </summary>
    [MaxLength(20)]
    public string? AssignmentType { get; set; }

    /// <summary>
    /// Date when assigned
    /// </summary>
    public DateTime? AssignedAt { get; set; }

    /// <summary>
    /// Assignment notes/instructions
    /// </summary>
    [MaxLength(1000)]
    public string? AssignmentNotes { get; set; }

    /// <summary>
    /// Scheduled visit date for vendor/staff
    /// </summary>
    public DateTime? ScheduledVisitDate { get; set; }

    /// <summary>
    /// Expected resolution date based on SLA
    /// </summary>
    public DateTime? ExpectedResolutionDate { get; set; }

    /// <summary>
    /// Actual resolution date
    /// </summary>
    public DateTime? ResolvedAt { get; set; }

    /// <summary>
    /// User who resolved the complaint
    /// </summary>
    public Guid? ResolvedBy { get; set; }

    /// <summary>
    /// Resolution description/notes
    /// </summary>
    [MaxLength(2000)]
    public string? ResolutionNotes { get; set; }

    /// <summary>
    /// Closed date
    /// </summary>
    public DateTime? ClosedAt { get; set; }

    /// <summary>
    /// User who closed the complaint
    /// </summary>
    public Guid? ClosedBy { get; set; }

    /// <summary>
    /// Whether the raiser is satisfied with resolution
    /// </summary>
    public bool? IsSatisfied { get; set; }

    /// <summary>
    /// Rating given by raiser (1-5)
    /// </summary>
    public int? Rating { get; set; }

    /// <summary>
    /// Feedback from the raiser
    /// </summary>
    [MaxLength(1000)]
    public string? Feedback { get; set; }

    /// <summary>
    /// Whether this complaint was escalated
    /// </summary>
    public bool IsEscalated { get; set; } = false;

    /// <summary>
    /// Escalation level (1, 2, 3, etc.)
    /// </summary>
    public int EscalationLevel { get; set; } = 0;

    /// <summary>
    /// When was it escalated
    /// </summary>
    public DateTime? EscalatedAt { get; set; }

    /// <summary>
    /// User who escalated
    /// </summary>
    public Guid? EscalatedBy { get; set; }

    /// <summary>
    /// Reason for escalation
    /// </summary>
    [MaxLength(500)]
    public string? EscalationReason { get; set; }

    /// <summary>
    /// Number of times reopened
    /// </summary>
    public int ReopenCount { get; set; } = 0;

    /// <summary>
    /// Is complaint visible to all society members
    /// </summary>
    public bool IsPublic { get; set; } = false;

    /// <summary>
    /// Internal notes (visible only to admins/staff)
    /// </summary>
    [MaxLength(2000)]
    public string? InternalNotes { get; set; }

    /// <summary>
    /// Tags for categorization and search
    /// </summary>
    [MaxLength(500)]
    public string? Tags { get; set; }

    /// <summary>
    /// Related complaint ID (for linked issues)
    /// </summary>
    public Guid? RelatedComplaintId { get; set; }

    /// <summary>
    /// Whether SLA was breached
    /// </summary>
    public bool SlaBreach { get; set; } = false;

    /// <summary>
    /// Time spent on this complaint in minutes
    /// </summary>
    public int TimeSpentMinutes { get; set; } = 0;

    /// <summary>
    /// Estimated cost to resolve
    /// </summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal? EstimatedCost { get; set; }

    /// <summary>
    /// Actual cost incurred
    /// </summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal? ActualCost { get; set; }

    /// <summary>
    /// Related expense ID if an expense was created
    /// </summary>
    public Guid? ExpenseId { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }

    [ForeignKey("BuildingId")]
    public virtual Building? Building { get; set; }

    [ForeignKey("CategoryId")]
    public virtual ComplaintCategory? Category { get; set; }

    [ForeignKey("RaisedBy")]
    public virtual User? RaisedByUser { get; set; }

    [ForeignKey("AssignedTo")]
    public virtual User? AssignedToUser { get; set; }

    [ForeignKey("AssignedVendorId")]
    public virtual Vendor? AssignedVendor { get; set; }

    [ForeignKey("ResolvedBy")]
    public virtual User? ResolvedByUser { get; set; }

    [ForeignKey("ClosedBy")]
    public virtual User? ClosedByUser { get; set; }

    [ForeignKey("EscalatedBy")]
    public virtual User? EscalatedByUser { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    [ForeignKey("RelatedComplaintId")]
    public virtual Complaint? RelatedComplaint { get; set; }

    [ForeignKey("ExpenseId")]
    public virtual Expense? Expense { get; set; }

    public virtual ICollection<ComplaintAttachment> Attachments { get; set; } = [];
    public virtual ICollection<ComplaintComment> Comments { get; set; } = [];
    public virtual ICollection<ComplaintStatusHistory> StatusHistory { get; set; } = [];
    public virtual ICollection<ComplaintAssignmentHistory> AssignmentHistory { get; set; } = [];
    public virtual ICollection<ComplaintActivityLog> ActivityLogs { get; set; } = [];
    public virtual ICollection<SlaBreachEvent> SlaBreachEvents { get; set; } = [];
}

/// <summary>
/// Complaint category for classification
/// </summary>
[Table("ComplaintCategories")]
public class ComplaintCategory
{
    [Key]
    public Guid CategoryId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Parent category for hierarchical structure
    /// </summary>
    public Guid? ParentCategoryId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Icon name/class for UI
    /// </summary>
    [MaxLength(100)]
    public string? Icon { get; set; }

    /// <summary>
    /// Color code for UI
    /// </summary>
    [MaxLength(20)]
    public string? ColorCode { get; set; }

    /// <summary>
    /// Default priority for this category (1-5)
    /// </summary>
    public int DefaultPriority { get; set; } = 3;

    /// <summary>
    /// SLA hours for resolution
    /// </summary>
    public int SlaHours { get; set; } = 48;

    /// <summary>
    /// Default assignee for this category
    /// </summary>
    public Guid? DefaultAssigneeId { get; set; }

    /// <summary>
    /// Whether auto-assignment is enabled
    /// </summary>
    public bool AutoAssign { get; set; } = false;

    /// <summary>
    /// Order for display
    /// </summary>
    public int DisplayOrder { get; set; } = 0;

    public bool IsActive { get; set; } = true;

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("ParentCategoryId")]
    public virtual ComplaintCategory? ParentCategory { get; set; }

    [ForeignKey("DefaultAssigneeId")]
    public virtual User? DefaultAssignee { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    public virtual ICollection<ComplaintCategory> SubCategories { get; set; } = [];
    public virtual ICollection<Complaint> Complaints { get; set; } = [];
}

/// <summary>
/// Attachment for a complaint (images, videos, documents)
/// </summary>
[Table("ComplaintAttachments")]
public class ComplaintAttachment
{
    [Key]
    public Guid AttachmentId { get; set; }

    [Required]
    public Guid ComplaintId { get; set; }

    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// File type category: Image, Video, Document
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string FileType { get; set; } = string.Empty;

    /// <summary>
    /// File size in bytes
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// Blob storage URL
    /// </summary>
    [Required]
    [MaxLength(1000)]
    public string BlobUrl { get; set; } = string.Empty;

    /// <summary>
    /// Blob container name
    /// </summary>
    [MaxLength(100)]
    public string? ContainerName { get; set; }

    /// <summary>
    /// Thumbnail URL for images/videos
    /// </summary>
    [MaxLength(1000)]
    public string? ThumbnailUrl { get; set; }

    /// <summary>
    /// Description of the attachment
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Order in the attachment list
    /// </summary>
    public int DisplayOrder { get; set; } = 0;

    /// <summary>
    /// Whether attachment was uploaded during creation or as a comment
    /// </summary>
    public bool IsInitialAttachment { get; set; } = true;

    /// <summary>
    /// Comment ID if uploaded with a comment
    /// </summary>
    public Guid? CommentId { get; set; }

    // Audit fields
    public DateTime UploadedAt { get; set; }
    public Guid UploadedBy { get; set; }

    // Navigation properties
    [ForeignKey("ComplaintId")]
    public virtual Complaint? Complaint { get; set; }

    [ForeignKey("CommentId")]
    public virtual ComplaintComment? Comment { get; set; }

    [ForeignKey("UploadedBy")]
    public virtual User? UploadedByUser { get; set; }
}

/// <summary>
/// Comments/notes on a complaint
/// </summary>
[Table("ComplaintComments")]
public class ComplaintComment
{
    [Key]
    public Guid CommentId { get; set; }

    [Required]
    public Guid ComplaintId { get; set; }

    /// <summary>
    /// Parent comment ID for threaded replies
    /// </summary>
    public Guid? ParentCommentId { get; set; }

    [Required]
    [MaxLength(4000)]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Type: Comment, Note, StatusUpdate, Assignment
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string CommentType { get; set; } = "Comment";

    /// <summary>
    /// Whether this is an internal note (visible only to staff)
    /// </summary>
    public bool IsInternal { get; set; } = false;

    /// <summary>
    /// Whether this comment is visible to the raiser
    /// </summary>
    public bool IsVisibleToRaiser { get; set; } = true;

    /// <summary>
    /// Whether this is a system-generated comment
    /// </summary>
    public bool IsSystemGenerated { get; set; } = false;

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// Number of reactions on this comment
    /// </summary>
    public int ReactionCount { get; set; } = 0;

    /// <summary>
    /// Number of replies to this comment
    /// </summary>
    public int ReplyCount { get; set; } = 0;

    // Navigation properties
    [ForeignKey("ComplaintId")]
    public virtual Complaint? Complaint { get; set; }

    [ForeignKey("ParentCommentId")]
    public virtual ComplaintComment? ParentComment { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    public virtual ICollection<ComplaintComment> Replies { get; set; } = [];
    public virtual ICollection<ComplaintAttachment> Attachments { get; set; } = [];
    public virtual ICollection<ComplaintCommentMention> Mentions { get; set; } = [];
    public virtual ICollection<ComplaintCommentReaction> Reactions { get; set; } = [];
    public virtual ICollection<ComplaintCommentReadStatus> ReadStatuses { get; set; } = [];
}

/// <summary>
/// Status change history for a complaint
/// </summary>
[Table("ComplaintStatusHistory")]
public class ComplaintStatusHistory
{
    [Key]
    public Guid HistoryId { get; set; }

    [Required]
    public Guid ComplaintId { get; set; }

    [Required]
    [MaxLength(30)]
    public string OldStatus { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string NewStatus { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? OldSubStatus { get; set; }

    [MaxLength(50)]
    public string? NewSubStatus { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }

    /// <summary>
    /// Time spent in the old status in minutes
    /// </summary>
    public int TimeInOldStatusMinutes { get; set; } = 0;

    // Audit fields
    public DateTime ChangedAt { get; set; }
    public Guid ChangedBy { get; set; }

    // Navigation properties
    [ForeignKey("ComplaintId")]
    public virtual Complaint? Complaint { get; set; }

    [ForeignKey("ChangedBy")]
    public virtual User? ChangedByUser { get; set; }
}

/// <summary>
/// Assignment history for a complaint
/// </summary>
[Table("ComplaintAssignmentHistory")]
public class ComplaintAssignmentHistory
{
    [Key]
    public Guid HistoryId { get; set; }

    [Required]
    public Guid ComplaintId { get; set; }

    /// <summary>
    /// Assignment type: Staff, Vendor, Both
    /// </summary>
    [MaxLength(20)]
    public string AssignmentType { get; set; } = "Staff";

    /// <summary>
    /// Previous user assignee (for staff assignments)
    /// </summary>
    public Guid? OldAssigneeId { get; set; }

    /// <summary>
    /// New user assignee (for staff assignments)
    /// </summary>
    public Guid? NewAssigneeId { get; set; }

    /// <summary>
    /// Previous vendor assignee (for vendor assignments)
    /// </summary>
    public Guid? OldVendorId { get; set; }

    /// <summary>
    /// New vendor assignee (for vendor assignments)
    /// </summary>
    public Guid? NewVendorId { get; set; }

    /// <summary>
    /// Reason for assignment/reassignment
    /// </summary>
    [MaxLength(500)]
    public string? Reason { get; set; }

    /// <summary>
    /// Assignment notes/instructions
    /// </summary>
    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// Scheduled visit date
    /// </summary>
    public DateTime? ScheduledVisitDate { get; set; }

    /// <summary>
    /// Whether notification was sent
    /// </summary>
    public bool NotificationSent { get; set; } = false;

    // Audit fields
    public DateTime AssignedAt { get; set; }
    public Guid AssignedBy { get; set; }

    // Navigation properties
    [ForeignKey("ComplaintId")]
    public virtual Complaint? Complaint { get; set; }

    [ForeignKey("OldAssigneeId")]
    public virtual User? OldAssignee { get; set; }

    [ForeignKey("NewAssigneeId")]
    public virtual User? NewAssignee { get; set; }

    [ForeignKey("OldVendorId")]
    public virtual Vendor? OldVendor { get; set; }

    [ForeignKey("NewVendorId")]
    public virtual Vendor? NewVendor { get; set; }

    [ForeignKey("AssignedBy")]
    public virtual User? AssignedByUser { get; set; }
}

/// <summary>
/// SLA Configuration for complaints - defines resolution targets by urgency/priority
/// </summary>
[Table("SlaConfigurations")]
public class SlaConfiguration
{
    [Key]
    public Guid SlaConfigurationId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Optional category-specific SLA (null = society-wide default)
    /// </summary>
    public Guid? CategoryId { get; set; }

    /// <summary>
    /// SLA name for identification
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Description of the SLA
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Urgency level this SLA applies to: Low, Medium, High, Critical, or All
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Urgency { get; set; } = "All";

    /// <summary>
    /// Hours for first response
    /// </summary>
    public int FirstResponseHours { get; set; } = 4;

    /// <summary>
    /// Hours for resolution
    /// </summary>
    public int ResolutionHours { get; set; } = 48;

    /// <summary>
    /// Percentage of resolution time when warning is triggered
    /// </summary>
    public int WarningThresholdPercent { get; set; } = 75;

    /// <summary>
    /// Enable auto-escalation when SLA breached
    /// </summary>
    public bool AutoEscalate { get; set; } = true;

    /// <summary>
    /// Hours before breach to escalate (negative = after breach)
    /// </summary>
    public int EscalationBeforeBreachHours { get; set; } = 2;

    /// <summary>
    /// Maximum escalation levels
    /// </summary>
    public int MaxEscalationLevels { get; set; } = 3;

    /// <summary>
    /// User to escalate to at level 1
    /// </summary>
    public Guid? EscalationLevel1UserId { get; set; }

    /// <summary>
    /// User to escalate to at level 2
    /// </summary>
    public Guid? EscalationLevel2UserId { get; set; }

    /// <summary>
    /// User to escalate to at level 3
    /// </summary>
    public Guid? EscalationLevel3UserId { get; set; }

    /// <summary>
    /// Send email notifications on SLA events
    /// </summary>
    public bool EmailNotifications { get; set; } = true;

    /// <summary>
    /// Send SMS notifications on SLA events
    /// </summary>
    public bool SmsNotifications { get; set; } = false;

    /// <summary>
    /// Notify assignee on warning
    /// </summary>
    public bool NotifyAssigneeOnWarning { get; set; } = true;

    /// <summary>
    /// Notify raiser on breach
    /// </summary>
    public bool NotifyRaiserOnBreach { get; set; } = true;

    /// <summary>
    /// Priority for this SLA (higher = more specific)
    /// </summary>
    public int Priority { get; set; } = 0;

    /// <summary>
    /// Whether this SLA is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    // Business hours configuration
    /// <summary>
    /// Whether to count only business hours
    /// </summary>
    public bool UseBusinessHours { get; set; } = false;

    /// <summary>
    /// Business hours start (e.g., "09:00")
    /// </summary>
    [MaxLength(10)]
    public string? BusinessHoursStart { get; set; }

    /// <summary>
    /// Business hours end (e.g., "18:00")
    /// </summary>
    [MaxLength(10)]
    public string? BusinessHoursEnd { get; set; }

    /// <summary>
    /// Exclude weekends from SLA calculation
    /// </summary>
    public bool ExcludeWeekends { get; set; } = false;

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("CategoryId")]
    public virtual ComplaintCategory? Category { get; set; }

    [ForeignKey("EscalationLevel1UserId")]
    public virtual User? EscalationLevel1User { get; set; }

    [ForeignKey("EscalationLevel2UserId")]
    public virtual User? EscalationLevel2User { get; set; }

    [ForeignKey("EscalationLevel3UserId")]
    public virtual User? EscalationLevel3User { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }
}

/// <summary>
/// SLA Breach event tracking
/// </summary>
[Table("SlaBreachEvents")]
public class SlaBreachEvent
{
    [Key]
    public Guid BreachEventId { get; set; }

    [Required]
    public Guid ComplaintId { get; set; }

    [Required]
    public Guid SlaConfigurationId { get; set; }

    /// <summary>
    /// Type of breach: Warning, FirstResponse, Resolution
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string BreachType { get; set; } = string.Empty;

    /// <summary>
    /// When the breach/warning occurred
    /// </summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>
    /// Target time that was missed
    /// </summary>
    public DateTime TargetTime { get; set; }

    /// <summary>
    /// Hours overdue (negative for warning)
    /// </summary>
    public double HoursOverdue { get; set; }

    /// <summary>
    /// Action taken: None, Escalated, Notified
    /// </summary>
    [MaxLength(50)]
    public string ActionTaken { get; set; } = "None";

    /// <summary>
    /// Escalation level triggered
    /// </summary>
    public int? EscalationLevelTriggered { get; set; }

    /// <summary>
    /// User escalated to
    /// </summary>
    public Guid? EscalatedToUserId { get; set; }

    /// <summary>
    /// Notifications sent
    /// </summary>
    public bool NotificationsSent { get; set; } = false;

    /// <summary>
    /// Details of notification recipients
    /// </summary>
    [MaxLength(500)]
    public string? NotificationDetails { get; set; }

    /// <summary>
    /// Whether this breach was acknowledged
    /// </summary>
    public bool IsAcknowledged { get; set; } = false;

    /// <summary>
    /// Who acknowledged
    /// </summary>
    public Guid? AcknowledgedBy { get; set; }

    /// <summary>
    /// When acknowledged
    /// </summary>
    public DateTime? AcknowledgedAt { get; set; }

    // Navigation properties
    [ForeignKey("ComplaintId")]
    public virtual Complaint? Complaint { get; set; }

    [ForeignKey("SlaConfigurationId")]
    public virtual SlaConfiguration? SlaConfiguration { get; set; }

    [ForeignKey("EscalatedToUserId")]
    public virtual User? EscalatedToUser { get; set; }

    [ForeignKey("AcknowledgedBy")]
    public virtual User? AcknowledgedByUser { get; set; }
}

/// <summary>
/// Activity log entry for comprehensive audit trail of complaint actions
/// </summary>
[Table("ComplaintActivityLogs")]
public class ComplaintActivityLog
{
    [Key]
    public Guid ActivityLogId { get; set; }

    [Required]
    public Guid ComplaintId { get; set; }

    /// <summary>
    /// Activity type: Created, Updated, StatusChanged, Assigned, Reassigned, Unassigned,
    /// Commented, CommentEdited, CommentDeleted, AttachmentAdded, AttachmentDeleted,
    /// Escalated, SlaWarning, SlaBreach, Resolved, Closed, Reopened, Rated, AutoClosed,
    /// Merged, Split, CategoryChanged, PriorityChanged, FieldUpdated, Viewed, Mentioned, Tagged
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ActivityType { get; set; } = string.Empty;

    /// <summary>
    /// Activity category for grouping: Complaint, Status, Assignment, Comment, Attachment, SLA, Feedback, System
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string Category { get; set; } = "Complaint";

    /// <summary>
    /// Human-readable title for the activity
    /// </summary>
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Detailed description of the activity
    /// </summary>
    [MaxLength(2000)]
    public string? Description { get; set; }

    /// <summary>
    /// Field name if a specific field was changed
    /// </summary>
    [MaxLength(100)]
    public string? FieldName { get; set; }

    /// <summary>
    /// Old value (for change tracking)
    /// </summary>
    [MaxLength(1000)]
    public string? OldValue { get; set; }

    /// <summary>
    /// New value (for change tracking)
    /// </summary>
    [MaxLength(1000)]
    public string? NewValue { get; set; }

    /// <summary>
    /// Related entity type (Comment, Attachment, User, etc.)
    /// </summary>
    [MaxLength(50)]
    public string? RelatedEntityType { get; set; }

    /// <summary>
    /// Related entity ID
    /// </summary>
    public Guid? RelatedEntityId { get; set; }

    /// <summary>
    /// Additional metadata as JSON
    /// </summary>
    [MaxLength(4000)]
    public string? Metadata { get; set; }

    /// <summary>
    /// IP address of the user performing the action
    /// </summary>
    [MaxLength(50)]
    public string? IpAddress { get; set; }

    /// <summary>
    /// User agent of the client
    /// </summary>
    [MaxLength(500)]
    public string? UserAgent { get; set; }

    /// <summary>
    /// Whether this activity is visible to the complaint raiser
    /// </summary>
    public bool IsVisibleToRaiser { get; set; } = true;

    /// <summary>
    /// Whether this is a system-generated activity
    /// </summary>
    public bool IsSystemGenerated { get; set; } = false;

    /// <summary>
    /// Importance level: Low, Normal, High, Critical
    /// </summary>
    [MaxLength(20)]
    public string Importance { get; set; } = "Normal";

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }

    // Navigation properties
    [ForeignKey("ComplaintId")]
    public virtual Complaint? Complaint { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }
}

/// <summary>
/// Comment mention - tracks @mentions in comments
/// </summary>
[Table("ComplaintCommentMentions")]
public class ComplaintCommentMention
{
    [Key]
    public Guid MentionId { get; set; }

    [Required]
    public Guid CommentId { get; set; }

    [Required]
    public Guid MentionedUserId { get; set; }

    /// <summary>
    /// Position in the comment text where mention starts
    /// </summary>
    public int StartPosition { get; set; }

    /// <summary>
    /// Length of the mention text
    /// </summary>
    public int Length { get; set; }

    /// <summary>
    /// Whether the mentioned user has been notified
    /// </summary>
    public bool NotificationSent { get; set; } = false;

    /// <summary>
    /// Whether the mentioned user has read the comment
    /// </summary>
    public bool IsRead { get; set; } = false;

    /// <summary>
    /// When the mentioned user read the comment
    /// </summary>
    public DateTime? ReadAt { get; set; }

    public DateTime CreatedAt { get; set; }

    // Navigation properties
    [ForeignKey("CommentId")]
    public virtual ComplaintComment? Comment { get; set; }

    [ForeignKey("MentionedUserId")]
    public virtual User? MentionedUser { get; set; }
}

/// <summary>
/// Comment reaction (like, helpful, etc.)
/// </summary>
[Table("ComplaintCommentReactions")]
public class ComplaintCommentReaction
{
    [Key]
    public Guid ReactionId { get; set; }

    [Required]
    public Guid CommentId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    /// <summary>
    /// Reaction type: Like, Helpful, ThumbsUp, ThumbsDown, Heart, Celebrate
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string ReactionType { get; set; } = "Like";

    public DateTime CreatedAt { get; set; }

    // Navigation properties
    [ForeignKey("CommentId")]
    public virtual ComplaintComment? Comment { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}

/// <summary>
/// Comment read status tracking
/// </summary>
[Table("ComplaintCommentReadStatus")]
public class ComplaintCommentReadStatus
{
    [Key]
    public Guid ReadStatusId { get; set; }

    [Required]
    public Guid CommentId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    public DateTime ReadAt { get; set; }

    // Navigation properties
    [ForeignKey("CommentId")]
    public virtual ComplaintComment? Comment { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}