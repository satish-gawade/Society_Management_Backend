using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Announcement entity for society-wide or targeted communications
/// </summary>
[Table("Announcements")]
public class Announcement
{
    [Key]
    public Guid AnnouncementId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Announcement title
    /// </summary>
    [Required]
    [MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Rich text content (HTML supported)
    /// </summary>
    [Required]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Plain text summary for notifications
    /// </summary>
    [MaxLength(500)]
    public string? Summary { get; set; }

    /// <summary>
    /// Announcement type: General, Maintenance, Emergency, Event, Meeting, Notice, Alert
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string AnnouncementType { get; set; } = "General";

    /// <summary>
    /// Priority: Low, Normal, High, Urgent
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Priority { get; set; } = "Normal";

    /// <summary>
    /// Status: Draft, Scheduled, Published, Archived, Cancelled
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Draft";

    /// <summary>
    /// Target audience: All, Owners, Tenants, Committee, Building, Wing, Custom
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string TargetAudience { get; set; } = "All";

    /// <summary>
    /// Target building ID (if audience is Building)
    /// </summary>
    public Guid? TargetBuildingId { get; set; }

    /// <summary>
    /// Target wing ID (if audience is Wing)
    /// </summary>
    public Guid? TargetWingId { get; set; }

    /// <summary>
    /// Custom target user IDs as JSON array (if audience is Custom)
    /// </summary>
    public string? CustomTargetUsersJson { get; set; }

    /// <summary>
    /// Custom target unit IDs as JSON array (if audience is Custom)
    /// </summary>
    public string? CustomTargetUnitsJson { get; set; }

    /// <summary>
    /// Scheduled publish date/time (null = immediate)
    /// </summary>
    public DateTime? ScheduledPublishAt { get; set; }

    /// <summary>
    /// Actual publish timestamp
    /// </summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>
    /// Expiry date (auto-archive after this date)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Cover image URL
    /// </summary>
    [MaxLength(1000)]
    public string? CoverImageUrl { get; set; }

    /// <summary>
    /// Enable comments on this announcement
    /// </summary>
    public bool AllowComments { get; set; } = true;

    /// <summary>
    /// Enable reactions (like, etc.)
    /// </summary>
    public bool AllowReactions { get; set; } = true;

    /// <summary>
    /// Require read acknowledgment
    /// </summary>
    public bool RequireAcknowledgment { get; set; } = false;

    /// <summary>
    /// Pin to top of feed
    /// </summary>
    public bool IsPinned { get; set; } = false;

    /// <summary>
    /// Pin expiry date
    /// </summary>
    public DateTime? PinnedUntil { get; set; }

    /// <summary>
    /// Send push notification
    /// </summary>
    public bool SendPushNotification { get; set; } = true;

    /// <summary>
    /// Send SMS notification
    /// </summary>
    public bool SendSms { get; set; } = false;

    /// <summary>
    /// Send email notification
    /// </summary>
    public bool SendEmail { get; set; } = false;

    /// <summary>
    /// View count
    /// </summary>
    public int ViewCount { get; set; } = 0;

    /// <summary>
    /// Like/reaction count
    /// </summary>
    public int ReactionCount { get; set; } = 0;

    /// <summary>
    /// Comment count
    /// </summary>
    public int CommentCount { get; set; } = 0;

    /// <summary>
    /// Acknowledgment count
    /// </summary>
    public int AcknowledgmentCount { get; set; } = 0;

    /// <summary>
    /// Tags for categorization (JSON array)
    /// </summary>
    public string? TagsJson { get; set; }

    /// <summary>
    /// Related event ID (if linked to event)
    /// </summary>
    public Guid? RelatedEventId { get; set; }

    /// <summary>
    /// Related poll ID (if linked to poll)
    /// </summary>
    public Guid? RelatedPollId { get; set; }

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
    /// Last updated by user
    /// </summary>
    public Guid? UpdatedBy { get; set; }

    /// <summary>
    /// Last update timestamp
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Published by user
    /// </summary>
    public Guid? PublishedBy { get; set; }

    /// <summary>
    /// Archived by user
    /// </summary>
    public Guid? ArchivedBy { get; set; }

    /// <summary>
    /// Archive timestamp
    /// </summary>
    public DateTime? ArchivedAt { get; set; }

    /// <summary>
    /// Whether announcement is deleted (soft delete)
    /// </summary>
    public bool IsDeleted { get; set; } = false;

    /// <summary>
    /// Deleted timestamp
    /// </summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// Deleted by user
    /// </summary>
    public Guid? DeletedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("TargetBuildingId")]
    public virtual Building? TargetBuilding { get; set; }

    [ForeignKey("TargetWingId")]
    public virtual Wing? TargetWing { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    [ForeignKey("UpdatedBy")]
    public virtual User? UpdatedByUser { get; set; }

    [ForeignKey("PublishedBy")]
    public virtual User? PublishedByUser { get; set; }

    public virtual ICollection<AnnouncementAttachment> Attachments { get; set; } = new List<AnnouncementAttachment>();
    public virtual ICollection<AnnouncementReadReceipt> ReadReceipts { get; set; } = new List<AnnouncementReadReceipt>();
    public virtual ICollection<AnnouncementReaction> Reactions { get; set; } = new List<AnnouncementReaction>();
    public virtual ICollection<AnnouncementComment> Comments { get; set; } = new List<AnnouncementComment>();
}

/// <summary>
/// Attachment for announcement
/// </summary>
[Table("AnnouncementAttachments")]
public class AnnouncementAttachment
{
    [Key]
    public Guid AttachmentId { get; set; }

    [Required]
    public Guid AnnouncementId { get; set; }

    /// <summary>
    /// Original file name
    /// </summary>
    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// File extension
    /// </summary>
    [MaxLength(20)]
    public string? FileExtension { get; set; }

    /// <summary>
    /// MIME type
    /// </summary>
    [MaxLength(100)]
    public string? ContentType { get; set; }

    /// <summary>
    /// File size in bytes
    /// </summary>
    public long FileSizeBytes { get; set; }

    /// <summary>
    /// Blob storage URL
    /// </summary>
    [Required]
    [MaxLength(1000)]
    public string FileUrl { get; set; } = string.Empty;

    /// <summary>
    /// Blob storage container
    /// </summary>
    [MaxLength(100)]
    public string? BlobContainer { get; set; }

    /// <summary>
    /// Blob name/path
    /// </summary>
    [MaxLength(500)]
    public string? BlobName { get; set; }

    /// <summary>
    /// Display order
    /// </summary>
    public int DisplayOrder { get; set; } = 0;

    /// <summary>
    /// Thumbnail URL (for images/videos)
    /// </summary>
    [MaxLength(1000)]
    public string? ThumbnailUrl { get; set; }

    /// <summary>
    /// Attachment description
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Download count
    /// </summary>
    public int DownloadCount { get; set; } = 0;

    /// <summary>
    /// Upload timestamp
    /// </summary>
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Uploaded by user
    /// </summary>
    public Guid UploadedBy { get; set; }

    // Navigation
    [ForeignKey("AnnouncementId")]
    public virtual Announcement? Announcement { get; set; }

    [ForeignKey("UploadedBy")]
    public virtual User? UploadedByUser { get; set; }
}

/// <summary>
/// Read receipt for announcement (tracking who has read/acknowledged)
/// </summary>
[Table("AnnouncementReadReceipts")]
public class AnnouncementReadReceipt
{
    [Key]
    public Guid ReadReceiptId { get; set; }

    [Required]
    public Guid AnnouncementId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    /// <summary>
    /// First read timestamp
    /// </summary>
    public DateTime ReadAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Whether user acknowledged (if required)
    /// </summary>
    public bool Acknowledged { get; set; } = false;

    /// <summary>
    /// Acknowledgment timestamp
    /// </summary>
    public DateTime? AcknowledgedAt { get; set; }

    /// <summary>
    /// Time spent reading (seconds)
    /// </summary>
    public int? ReadDurationSeconds { get; set; }

    /// <summary>
    /// Device/platform used
    /// </summary>
    [MaxLength(50)]
    public string? Platform { get; set; }

    // Navigation
    [ForeignKey("AnnouncementId")]
    public virtual Announcement? Announcement { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}

/// <summary>
/// Reaction to announcement (like, love, etc.)
/// </summary>
[Table("AnnouncementReactions")]
public class AnnouncementReaction
{
    [Key]
    public Guid ReactionId { get; set; }

    [Required]
    public Guid AnnouncementId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    /// <summary>
    /// Reaction type: Like, Love, Celebrate, Support, Insightful
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string ReactionType { get; set; } = "Like";

    /// <summary>
    /// Reaction timestamp
    /// </summary>
    public DateTime ReactedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("AnnouncementId")]
    public virtual Announcement? Announcement { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}

/// <summary>
/// Comment on announcement
/// </summary>
[Table("AnnouncementComments")]
public class AnnouncementComment
{
    [Key]
    public Guid CommentId { get; set; }

    [Required]
    public Guid AnnouncementId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    /// <summary>
    /// Parent comment ID (for replies)
    /// </summary>
    public Guid? ParentCommentId { get; set; }

    /// <summary>
    /// Comment content
    /// </summary>
    [Required]
    [MaxLength(2000)]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Like count
    /// </summary>
    public int LikeCount { get; set; } = 0;

    /// <summary>
    /// Reply count
    /// </summary>
    public int ReplyCount { get; set; } = 0;

    /// <summary>
    /// Whether comment is edited
    /// </summary>
    public bool IsEdited { get; set; } = false;

    /// <summary>
    /// Edit timestamp
    /// </summary>
    public DateTime? EditedAt { get; set; }

    /// <summary>
    /// Whether comment is deleted
    /// </summary>
    public bool IsDeleted { get; set; } = false;

    /// <summary>
    /// Deleted timestamp
    /// </summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// Whether comment is hidden by admin
    /// </summary>
    public bool IsHidden { get; set; } = false;

    /// <summary>
    /// Comment timestamp
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("AnnouncementId")]
    public virtual Announcement? Announcement { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    [ForeignKey("ParentCommentId")]
    public virtual AnnouncementComment? ParentComment { get; set; }

    public virtual ICollection<AnnouncementComment> Replies { get; set; } = new List<AnnouncementComment>();
}

/// <summary>
/// Sequence generator for announcement numbers
/// </summary>
[Table("AnnouncementSequences")]
public class AnnouncementSequence
{
    [Key]
    public Guid SequenceId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Year for sequence
    /// </summary>
    public int Year { get; set; }

    /// <summary>
    /// Current sequence number
    /// </summary>
    public int LastSequence { get; set; } = 0;

    /// <summary>
    /// Prefix for announcement number
    /// </summary>
    [MaxLength(10)]
    public string? Prefix { get; set; } = "ANN";

    // Navigation
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}
