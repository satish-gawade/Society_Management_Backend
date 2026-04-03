using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Announcement;

#region Create/Update DTOs

/// <summary>
/// Request DTO for creating an announcement
/// </summary>
public class CreateAnnouncementDto
{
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
    /// Plain text summary for notifications (auto-generated if not provided)
    /// </summary>
    [MaxLength(500)]
    public string? Summary { get; set; }

    /// <summary>
    /// Announcement type: General, Maintenance, Emergency, Event, Meeting, Notice, Alert
    /// </summary>
    [MaxLength(50)]
    public string AnnouncementType { get; set; } = "General";

    /// <summary>
    /// Priority: Low, Normal, High, Urgent
    /// </summary>
    [MaxLength(20)]
    public string Priority { get; set; } = "Normal";

    /// <summary>
    /// Target audience: All, Owners, Tenants, Committee, Building, Wing, Custom
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string TargetAudience { get; set; } = "All";

    /// <summary>
    /// Target building ID (required if audience is Building)
    /// </summary>
    public Guid? TargetBuildingId { get; set; }

    /// <summary>
    /// Target wing ID (required if audience is Wing)
    /// </summary>
    public Guid? TargetWingId { get; set; }

    /// <summary>
    /// Custom target user IDs (if audience is Custom)
    /// </summary>
    public List<Guid>? CustomTargetUserIds { get; set; }

    /// <summary>
    /// Custom target unit IDs (if audience is Custom)
    /// </summary>
    public List<Guid>? CustomTargetUnitIds { get; set; }

    /// <summary>
    /// Scheduled publish date/time (null = publish immediately or save as draft)
    /// </summary>
    public DateTime? ScheduledPublishAt { get; set; }

    /// <summary>
    /// Expiry date (auto-archive after this date)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Cover image as base64 (optional)
    /// </summary>
    public string? CoverImageBase64 { get; set; }

    /// <summary>
    /// Cover image URL (if already uploaded)
    /// </summary>
    [MaxLength(1000)]
    public string? CoverImageUrl { get; set; }

    /// <summary>
    /// Enable comments
    /// </summary>
    public bool AllowComments { get; set; } = true;

    /// <summary>
    /// Enable reactions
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
    /// Send push notification when published
    /// </summary>
    public bool SendPushNotification { get; set; } = true;

    /// <summary>
    /// Send SMS notification when published
    /// </summary>
    public bool SendSms { get; set; } = false;

    /// <summary>
    /// Send email notification when published
    /// </summary>
    public bool SendEmail { get; set; } = false;

    /// <summary>
    /// Tags for categorization
    /// </summary>
    public List<string>? Tags { get; set; }

    /// <summary>
    /// Save as draft (don't publish immediately)
    /// </summary>
    public bool SaveAsDraft { get; set; } = false;

    /// <summary>
    /// Publish immediately (ignores SaveAsDraft)
    /// </summary>
    public bool PublishImmediately { get; set; } = false;
}

/// <summary>
/// Request DTO for updating an announcement
/// </summary>
public class UpdateAnnouncementDto
{
    /// <summary>
    /// Announcement title
    /// </summary>
    [MaxLength(300)]
    public string? Title { get; set; }

    /// <summary>
    /// Rich text content
    /// </summary>
    public string? Content { get; set; }

    /// <summary>
    /// Plain text summary
    /// </summary>
    [MaxLength(500)]
    public string? Summary { get; set; }

    /// <summary>
    /// Announcement type
    /// </summary>
    [MaxLength(50)]
    public string? AnnouncementType { get; set; }

    /// <summary>
    /// Priority
    /// </summary>
    [MaxLength(20)]
    public string? Priority { get; set; }

    /// <summary>
    /// Target audience
    /// </summary>
    [MaxLength(50)]
    public string? TargetAudience { get; set; }

    /// <summary>
    /// Target building ID
    /// </summary>
    public Guid? TargetBuildingId { get; set; }

    /// <summary>
    /// Target wing ID
    /// </summary>
    public Guid? TargetWingId { get; set; }

    /// <summary>
    /// Custom target user IDs
    /// </summary>
    public List<Guid>? CustomTargetUserIds { get; set; }

    /// <summary>
    /// Custom target unit IDs
    /// </summary>
    public List<Guid>? CustomTargetUnitIds { get; set; }

    /// <summary>
    /// Scheduled publish date/time
    /// </summary>
    public DateTime? ScheduledPublishAt { get; set; }

    /// <summary>
    /// Expiry date
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Cover image as base64
    /// </summary>
    public string? CoverImageBase64 { get; set; }

    /// <summary>
    /// Cover image URL
    /// </summary>
    [MaxLength(1000)]
    public string? CoverImageUrl { get; set; }

    /// <summary>
    /// Enable comments
    /// </summary>
    public bool? AllowComments { get; set; }

    /// <summary>
    /// Enable reactions
    /// </summary>
    public bool? AllowReactions { get; set; }

    /// <summary>
    /// Require acknowledgment
    /// </summary>
    public bool? RequireAcknowledgment { get; set; }

    /// <summary>
    /// Pin to top
    /// </summary>
    public bool? IsPinned { get; set; }

    /// <summary>
    /// Pin expiry
    /// </summary>
    public DateTime? PinnedUntil { get; set; }

    /// <summary>
    /// Send push notification
    /// </summary>
    public bool? SendPushNotification { get; set; }

    /// <summary>
    /// Send SMS
    /// </summary>
    public bool? SendSms { get; set; }

    /// <summary>
    /// Send email
    /// </summary>
    public bool? SendEmail { get; set; }

    /// <summary>
    /// Tags
    /// </summary>
    public List<string>? Tags { get; set; }
}

#endregion

#region Response DTOs

/// <summary>
/// Response DTO for created/updated announcement
/// </summary>
public class AnnouncementResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? AnnouncementId { get; set; }
    public string? AnnouncementNumber { get; set; }
    public string? Status { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? ScheduledPublishAt { get; set; }
    public int? TargetAudienceCount { get; set; }
    public bool NotificationsSent { get; set; }
}

/// <summary>
/// Full announcement details DTO
/// </summary>
public class AnnouncementDto
{
    public Guid AnnouncementId { get; set; }
    public string AnnouncementNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string AnnouncementType { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string TargetAudience { get; set; } = string.Empty;
    public string? TargetAudienceDescription { get; set; }
    public Guid? TargetBuildingId { get; set; }
    public string? TargetBuildingName { get; set; }
    public Guid? TargetWingId { get; set; }
    public string? TargetWingName { get; set; }
    public DateTime? ScheduledPublishAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? CoverImageUrl { get; set; }
    public bool AllowComments { get; set; }
    public bool AllowReactions { get; set; }
    public bool RequireAcknowledgment { get; set; }
    public bool IsPinned { get; set; }
    public DateTime? PinnedUntil { get; set; }
    public bool SendPushNotification { get; set; }
    public bool SendSms { get; set; }
    public bool SendEmail { get; set; }
    public int ViewCount { get; set; }
    public int ReactionCount { get; set; }
    public int CommentCount { get; set; }
    public int AcknowledgmentCount { get; set; }
    public List<string> Tags { get; set; } = [];
    public List<AnnouncementAttachmentDto> Attachments { get; set; } = [];
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? UpdatedByName { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? PublishedByName { get; set; }

    // For current user
    public bool HasRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public bool HasAcknowledged { get; set; }
    public string? UserReaction { get; set; }
}

/// <summary>
/// Announcement summary for lists
/// </summary>
public class AnnouncementSummaryDto
{
    public Guid AnnouncementId { get; set; }
    public string AnnouncementNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string AnnouncementType { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string TargetAudience { get; set; } = string.Empty;
    public string? CoverImageUrl { get; set; }
    public bool IsPinned { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int ViewCount { get; set; }
    public int ReactionCount { get; set; }
    public int CommentCount { get; set; }
    public bool HasAttachments { get; set; }
    public int AttachmentCount { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasRead { get; set; }
    public bool HasAcknowledged { get; set; }
}

/// <summary>
/// Attachment DTO
/// </summary>
public class AnnouncementAttachmentDto
{
    public Guid AttachmentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? FileExtension { get; set; }
    public string? ContentType { get; set; }
    public long FileSizeBytes { get; set; }
    public string FileSizeFormatted { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public int DownloadCount { get; set; }
    public DateTime UploadedAt { get; set; }
}

#endregion

#region Attachment DTOs

/// <summary>
/// Request DTO for adding attachment
/// </summary>
public class AddAnnouncementAttachmentDto
{
    /// <summary>
    /// File as base64 encoded string
    /// </summary>
    [Required]
    public string FileBase64 { get; set; } = string.Empty;

    /// <summary>
    /// Original file name
    /// </summary>
    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Content type (MIME type)
    /// </summary>
    [MaxLength(100)]
    public string? ContentType { get; set; }

    /// <summary>
    /// Optional description
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Display order
    /// </summary>
    public int DisplayOrder { get; set; } = 0;
}

/// <summary>
/// Response for attachment upload
/// </summary>
public class AttachmentUploadResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? AttachmentId { get; set; }
    public string? FileUrl { get; set; }
    public string? ThumbnailUrl { get; set; }
    public long FileSizeBytes { get; set; }
}

#endregion

#region Query DTOs

/// <summary>
/// Query DTO for searching announcements
/// </summary>
public class AnnouncementQueryDto
{
    /// <summary>
    /// Filter by status: Draft, Scheduled, Published, Archived
    /// </summary>
    [MaxLength(20)]
    public string? Status { get; set; }

    /// <summary>
    /// Filter by type
    /// </summary>
    [MaxLength(50)]
    public string? AnnouncementType { get; set; }

    /// <summary>
    /// Filter by priority
    /// </summary>
    [MaxLength(20)]
    public string? Priority { get; set; }

    /// <summary>
    /// Filter by target audience
    /// </summary>
    [MaxLength(50)]
    public string? TargetAudience { get; set; }

    /// <summary>
    /// Filter by building
    /// </summary>
    public Guid? BuildingId { get; set; }

    /// <summary>
    /// Filter by wing
    /// </summary>
    public Guid? WingId { get; set; }

    /// <summary>
    /// Search in title and content
    /// </summary>
    [MaxLength(200)]
    public string? SearchTerm { get; set; }

    /// <summary>
    /// Filter by tag
    /// </summary>
    [MaxLength(100)]
    public string? Tag { get; set; }

    /// <summary>
    /// Filter by date range (from)
    /// </summary>
    public DateTime? FromDate { get; set; }

    /// <summary>
    /// Filter by date range (to)
    /// </summary>
    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Include only pinned
    /// </summary>
    public bool? IsPinned { get; set; }

    /// <summary>
    /// Include only unread (for current user)
    /// </summary>
    public bool? UnreadOnly { get; set; }

    /// <summary>
    /// Include only requiring acknowledgment
    /// </summary>
    public bool? RequiresAcknowledgment { get; set; }

    /// <summary>
    /// Include archived
    /// </summary>
    public bool IncludeArchived { get; set; } = false;

    /// <summary>
    /// Sort by: PublishedAt, CreatedAt, ViewCount, ReactionCount
    /// </summary>
    [MaxLength(30)]
    public string SortBy { get; set; } = "PublishedAt";

    /// <summary>
    /// Sort direction
    /// </summary>
    [MaxLength(4)]
    public string SortDirection { get; set; } = "desc";

    /// <summary>
    /// Page number
    /// </summary>
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size
    /// </summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Paginated announcement list response
/// </summary>
public class AnnouncementListResponseDto
{
    public List<AnnouncementSummaryDto> Announcements { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
    public int UnreadCount { get; set; }
    public int PendingAcknowledgmentCount { get; set; }
}

#endregion

#region Action DTOs

/// <summary>
/// Request DTO for publishing announcement
/// </summary>
public class PublishAnnouncementDto
{
    /// <summary>
    /// Override scheduled time and publish now
    /// </summary>
    public bool PublishNow { get; set; } = true;

    /// <summary>
    /// New scheduled time (if not publishing now)
    /// </summary>
    public DateTime? NewScheduledTime { get; set; }

    /// <summary>
    /// Override notification settings
    /// </summary>
    public bool? SendPushNotification { get; set; }
    public bool? SendSms { get; set; }
    public bool? SendEmail { get; set; }
}

/// <summary>
/// Request DTO for acknowledging announcement
/// </summary>
public class AcknowledgeAnnouncementDto
{
    /// <summary>
    /// Optional acknowledgment note
    /// </summary>
    [MaxLength(500)]
    public string? Note { get; set; }
}

/// <summary>
/// Request DTO for reacting to announcement
/// </summary>
public class ReactToAnnouncementDto
{
    /// <summary>
    /// Reaction type: Like, Love, Celebrate, Support, Insightful
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string ReactionType { get; set; } = "Like";
}

/// <summary>
/// Request DTO for adding comment
/// </summary>
public class AddAnnouncementCommentDto
{
    /// <summary>
    /// Comment content
    /// </summary>
    [Required]
    [MaxLength(2000)]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Parent comment ID (for replies)
    /// </summary>
    public Guid? ParentCommentId { get; set; }
}

/// <summary>
/// Comment DTO
/// </summary>
public class AnnouncementCommentDto
{
    public Guid CommentId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? UserPhotoUrl { get; set; }
    public string Content { get; set; } = string.Empty;
    public Guid? ParentCommentId { get; set; }
    public int LikeCount { get; set; }
    public int ReplyCount { get; set; }
    public bool IsEdited { get; set; }
    public DateTime? EditedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsLikedByCurrentUser { get; set; }
    public List<AnnouncementCommentDto> Replies { get; set; } = [];
}

#endregion

#region Statistics DTOs

/// <summary>
/// Announcement statistics
/// </summary>
public class AnnouncementStatisticsDto
{
    public Guid AnnouncementId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int TotalTargetAudience { get; set; }
    public int ViewCount { get; set; }
    public double ViewPercentage { get; set; }
    public int UniqueViewers { get; set; }
    public int ReactionCount { get; set; }
    public Dictionary<string, int> ReactionsByType { get; set; } = [];
    public int CommentCount { get; set; }
    public int AcknowledgmentCount { get; set; }
    public double AcknowledgmentPercentage { get; set; }
    public int AttachmentDownloads { get; set; }
    public double AverageReadTimeSeconds { get; set; }
    public List<ViewerDto> RecentViewers { get; set; } = [];
    public List<PendingAcknowledgerDto> PendingAcknowledgers { get; set; } = [];
}

/// <summary>
/// Viewer info
/// </summary>
public class ViewerDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? UnitNumber { get; set; }
    public DateTime ReadAt { get; set; }
    public bool Acknowledged { get; set; }
}

/// <summary>
/// Pending acknowledger info
/// </summary>
public class PendingAcknowledgerDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? UnitNumber { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
}

/// <summary>
/// Society-wide announcement statistics
/// </summary>
public class AnnouncementDashboardDto
{
    public int TotalAnnouncements { get; set; }
    public int DraftCount { get; set; }
    public int ScheduledCount { get; set; }
    public int PublishedCount { get; set; }
    public int ArchivedCount { get; set; }
    public int ThisMonthCount { get; set; }
    public Dictionary<string, int> ByType { get; set; } = [];
    public Dictionary<string, int> ByPriority { get; set; } = [];
    public List<AnnouncementSummaryDto> RecentAnnouncements { get; set; } = [];
    public List<AnnouncementSummaryDto> UpcomingScheduled { get; set; } = [];
}

#endregion
