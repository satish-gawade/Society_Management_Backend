using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.TargetedMessaging;

#region Send Message DTOs

/// <summary>
/// DTO for sending a targeted message
/// </summary>
public class SendTargetedMessageDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Body { get; set; } = string.Empty;

    /// <summary>
    /// Category: General, Maintenance, Emergency, Reminder, Payment, Event, Security, Alert
    /// </summary>
    [MaxLength(50)]
    public string Category { get; set; } = "General";

    /// <summary>
    /// Priority: Low, Normal, High, Urgent
    /// </summary>
    [MaxLength(20)]
    public string Priority { get; set; } = "Normal";

    /// <summary>
    /// Target scope: Society, Building, Wing, Floor, Units, Users
    /// </summary>
    [Required]
    public string TargetScope { get; set; } = "Society";

    /// <summary>
    /// Target building IDs (for Building/Wing/Floor scope)
    /// </summary>
    public List<Guid> TargetBuildingIds { get; set; } = [];

    /// <summary>
    /// Target wing IDs (for Wing scope)
    /// </summary>
    public List<Guid> TargetWingIds { get; set; } = [];

    /// <summary>
    /// Target floors (for Floor scope)
    /// </summary>
    public List<int> TargetFloors { get; set; } = [];

    /// <summary>
    /// Target unit IDs (for Units scope)
    /// </summary>
    public List<Guid> TargetUnitIds { get; set; } = [];

    /// <summary>
    /// Target user IDs (for Users scope)
    /// </summary>
    public List<Guid> TargetUserIds { get; set; } = [];

    /// <summary>
    /// Filter by user type: All, Owners, Tenants, Staff
    /// </summary>
    public string? UserTypeFilter { get; set; }

    /// <summary>
    /// Channels: Push, SMS, Email, WhatsApp (comma-separated)
    /// </summary>
    public string Channels { get; set; } = "Push";

    /// <summary>
    /// Deep link URL for action
    /// </summary>
    [MaxLength(500)]
    public string? DeepLink { get; set; }

    /// <summary>
    /// Image URL for rich notification
    /// </summary>
    [MaxLength(1000)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Additional data payload
    /// </summary>
    public Dictionary<string, string>? DataPayload { get; set; }

    /// <summary>
    /// Schedule for later (null = send immediately)
    /// </summary>
    public DateTime? ScheduledAt { get; set; }

    /// <summary>
    /// Message expiry time
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Allow recipients to reply
    /// </summary>
    public bool AllowReply { get; set; } = false;

    /// <summary>
    /// Require acknowledgment from recipients
    /// </summary>
    public bool RequireAcknowledgment { get; set; } = false;

    /// <summary>
    /// Use template ID instead of custom content
    /// </summary>
    public Guid? TemplateId { get; set; }

    /// <summary>
    /// Template placeholder values
    /// </summary>
    public Dictionary<string, string>? TemplatePlaceholders { get; set; }

    /// <summary>
    /// Save as draft instead of sending
    /// </summary>
    public bool SaveAsDraft { get; set; } = false;
}

/// <summary>
/// Response after sending targeted message
/// </summary>
public class SendTargetedMessageResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? MessageId { get; set; }
    public string? MessageNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TargetCount { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public AudiencePreviewDto? AudiencePreview { get; set; }
    public List<string> Warnings { get; set; } = [];
}

#endregion

#region Message DTOs

/// <summary>
/// Targeted message details
/// </summary>
public class TargetedMessageDto
{
    public Guid MessageId { get; set; }
    public string MessageNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string TargetScope { get; set; } = string.Empty;
    public string TargetDescription { get; set; } = string.Empty;
    public string Channels { get; set; } = string.Empty;
    public string? DeepLink { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TargetCount { get; set; }
    public int DeliveredCount { get; set; }
    public int FailedCount { get; set; }
    public int ReadCount { get; set; }
    public int ClickCount { get; set; }
    public double DeliveryRate { get; set; }
    public double ReadRate { get; set; }
    public bool AllowReply { get; set; }
    public bool RequireAcknowledgment { get; set; }
    public int AcknowledgedCount { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Summary view of targeted message
/// </summary>
public class TargetedMessageSummaryDto
{
    public Guid MessageId { get; set; }
    public string MessageNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string TargetScope { get; set; } = string.Empty;
    public string TargetDescription { get; set; } = string.Empty;
    public string Channels { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int TargetCount { get; set; }
    public int DeliveredCount { get; set; }
    public double DeliveryRate { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

#endregion

#region Query & Search DTOs

/// <summary>
/// Query parameters for searching messages
/// </summary>
public class TargetedMessageQueryDto
{
    public string? Status { get; set; }
    public string? Category { get; set; }
    public string? Priority { get; set; }
    public string? TargetScope { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? SearchTerm { get; set; }
    public Guid? CreatedBy { get; set; }
    public string SortBy { get; set; } = "CreatedAt";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Paginated search results
/// </summary>
public class TargetedMessageSearchResultDto
{
    public List<TargetedMessageSummaryDto> Messages { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
}

#endregion

#region Audience Preview DTOs

/// <summary>
/// Request to preview target audience
/// </summary>
public class PreviewAudienceRequestDto
{
    [Required]
    public string TargetScope { get; set; } = "Society";

    public List<Guid> TargetBuildingIds { get; set; } = [];
    public List<Guid> TargetWingIds { get; set; } = [];
    public List<int> TargetFloors { get; set; } = [];
    public List<Guid> TargetUnitIds { get; set; } = [];
    public List<Guid> TargetUserIds { get; set; } = [];
    public string? UserTypeFilter { get; set; }
    public bool IncludeDetails { get; set; } = false;
}

/// <summary>
/// Audience preview response
/// </summary>
public class AudiencePreviewDto
{
    public int TotalUsers { get; set; }
    public int TotalUnits { get; set; }
    public int UsersWithPush { get; set; }
    public int UsersWithSms { get; set; }
    public int UsersWithEmail { get; set; }
    public string TargetDescription { get; set; } = string.Empty;
    public List<string> NotificationTags { get; set; } = [];
    public Dictionary<string, int> ByBuilding { get; set; } = [];
    public Dictionary<string, int> ByWing { get; set; } = [];
    public Dictionary<string, int> ByUserType { get; set; } = [];
    public List<AudienceMemberDto> Members { get; set; } = [];
}

/// <summary>
/// Individual audience member
/// </summary>
public class AudienceMemberDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? UnitNumber { get; set; }
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public string UserType { get; set; } = string.Empty;
    public bool HasPushToken { get; set; }
    public bool HasMobile { get; set; }
    public bool HasEmail { get; set; }
}

#endregion

#region Delivery Tracking DTOs

/// <summary>
/// Delivery status for a message
/// </summary>
public class MessageDeliveryStatusDto
{
    public Guid MessageId { get; set; }
    public string MessageNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int TotalTargets { get; set; }
    public int Pending { get; set; }
    public int Sent { get; set; }
    public int Delivered { get; set; }
    public int Failed { get; set; }
    public int Read { get; set; }
    public int Clicked { get; set; }
    public int Acknowledged { get; set; }
    public double DeliveryRate { get; set; }
    public double ReadRate { get; set; }
    public double ClickRate { get; set; }
    public Dictionary<string, ChannelDeliveryStatsDto> ByChannel { get; set; } = [];
    public List<DeliveryFailureDto> RecentFailures { get; set; } = [];
}

/// <summary>
/// Per-channel delivery statistics
/// </summary>
public class ChannelDeliveryStatsDto
{
    public string Channel { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Sent { get; set; }
    public int Delivered { get; set; }
    public int Failed { get; set; }
    public double DeliveryRate { get; set; }
}

/// <summary>
/// Delivery failure details
/// </summary>
public class DeliveryFailureDto
{
    public Guid DeliveryId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public int RetryCount { get; set; }
    public DateTime FailedAt { get; set; }
}

/// <summary>
/// Individual delivery record
/// </summary>
public class MessageDeliveryRecordDto
{
    public Guid DeliveryId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? UnitNumber { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Platform { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? ClickedAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Query for delivery records
/// </summary>
public class DeliveryRecordQueryDto
{
    public string? Status { get; set; }
    public string? Channel { get; set; }
    public Guid? UserId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// Paginated delivery records
/// </summary>
public class DeliveryRecordSearchResultDto
{
    public List<MessageDeliveryRecordDto> Records { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

#endregion

#region Template DTOs

/// <summary>
/// Create message template
/// </summary>
public class CreateMessageTemplateDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = "General";

    [Required]
    [MaxLength(200)]
    public string TitleTemplate { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string BodyTemplate { get; set; } = string.Empty;

    [MaxLength(20)]
    public string DefaultPriority { get; set; } = "Normal";

    [MaxLength(100)]
    public string DefaultChannels { get; set; } = "Push";

    [MaxLength(500)]
    public string? DeepLinkTemplate { get; set; }

    public List<string> Placeholders { get; set; } = [];
}

/// <summary>
/// Update message template
/// </summary>
public class UpdateMessageTemplateDto
{
    [MaxLength(100)]
    public string? Name { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string? Category { get; set; }

    [MaxLength(200)]
    public string? TitleTemplate { get; set; }

    [MaxLength(2000)]
    public string? BodyTemplate { get; set; }

    [MaxLength(20)]
    public string? DefaultPriority { get; set; }

    [MaxLength(100)]
    public string? DefaultChannels { get; set; }

    [MaxLength(500)]
    public string? DeepLinkTemplate { get; set; }

    public List<string>? Placeholders { get; set; }

    public bool? IsActive { get; set; }
}

/// <summary>
/// Message template details
/// </summary>
public class MessageTemplateDto
{
    public Guid TemplateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = string.Empty;
    public string TitleTemplate { get; set; } = string.Empty;
    public string BodyTemplate { get; set; } = string.Empty;
    public string DefaultPriority { get; set; } = string.Empty;
    public string DefaultChannels { get; set; } = string.Empty;
    public string? DeepLinkTemplate { get; set; }
    public List<string> Placeholders { get; set; } = [];
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; }
    public int UsageCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Template summary
/// </summary>
public class MessageTemplateSummaryDto
{
    public Guid TemplateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string TitleTemplate { get; set; } = string.Empty;
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; }
    public int UsageCount { get; set; }
}

/// <summary>
/// Preview template with placeholders filled
/// </summary>
public class PreviewTemplateRequestDto
{
    [Required]
    public Guid TemplateId { get; set; }

    public Dictionary<string, string> PlaceholderValues { get; set; } = [];
}

/// <summary>
/// Template preview response
/// </summary>
public class PreviewTemplateResponseDto
{
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? DeepLink { get; set; }
    public List<string> MissingPlaceholders { get; set; } = [];
}

#endregion

#region Statistics DTOs

/// <summary>
/// Messaging statistics
/// </summary>
public class MessagingStatisticsDto
{
    public Guid SocietyId { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int TotalMessages { get; set; }
    public int TotalSent { get; set; }
    public int TotalDelivered { get; set; }
    public int TotalFailed { get; set; }
    public int TotalRead { get; set; }
    public double OverallDeliveryRate { get; set; }
    public double OverallReadRate { get; set; }
    public Dictionary<string, int> ByCategory { get; set; } = [];
    public Dictionary<string, int> ByPriority { get; set; } = [];
    public Dictionary<string, int> ByScope { get; set; } = [];
    public Dictionary<string, int> ByStatus { get; set; } = [];
    public Dictionary<string, ChannelStatisticsDto> ByChannel { get; set; } = [];
    public List<DailyMessagingStatsDto> DailyStats { get; set; } = [];
    public List<TopMessageDto> TopMessages { get; set; } = [];
}

/// <summary>
/// Channel-specific statistics
/// </summary>
public class ChannelStatisticsDto
{
    public string Channel { get; set; } = string.Empty;
    public int TotalSent { get; set; }
    public int Delivered { get; set; }
    public int Failed { get; set; }
    public int Read { get; set; }
    public double DeliveryRate { get; set; }
    public double ReadRate { get; set; }
}

/// <summary>
/// Daily messaging statistics
/// </summary>
public class DailyMessagingStatsDto
{
    public DateTime Date { get; set; }
    public int MessagesSent { get; set; }
    public int Delivered { get; set; }
    public int Failed { get; set; }
    public int Read { get; set; }
}

/// <summary>
/// Top performing message
/// </summary>
public class TopMessageDto
{
    public Guid MessageId { get; set; }
    public string MessageNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int TargetCount { get; set; }
    public int DeliveredCount { get; set; }
    public int ReadCount { get; set; }
    public double ReadRate { get; set; }
    public DateTime SentAt { get; set; }
}

#endregion

#region Action DTOs

/// <summary>
/// Cancel scheduled message
/// </summary>
public class CancelMessageRequestDto
{
    [MaxLength(500)]
    public string? Reason { get; set; }
}

/// <summary>
/// Cancel response
/// </summary>
public class CancelMessageResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid MessageId { get; set; }
    public string PreviousStatus { get; set; } = string.Empty;
    public string CurrentStatus { get; set; } = string.Empty;
}

/// <summary>
/// Resend failed deliveries
/// </summary>
public class ResendFailedRequestDto
{
    public List<Guid>? DeliveryIds { get; set; }
    public bool ResendAll { get; set; } = false;
}

/// <summary>
/// Resend response
/// </summary>
public class ResendFailedResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalFailed { get; set; }
    public int Resending { get; set; }
    public int Skipped { get; set; }
}

/// <summary>
/// Acknowledge message receipt
/// </summary>
public class AcknowledgeMessageDto
{
    public Guid MessageId { get; set; }
}

/// <summary>
/// Mark message as read
/// </summary>
public class MarkMessageReadDto
{
    public Guid MessageId { get; set; }
    public string? Platform { get; set; }
}

/// <summary>
/// Track message click
/// </summary>
public class TrackMessageClickDto
{
    public Guid MessageId { get; set; }
    public string? Action { get; set; }
}

#endregion

#region User Inbox DTOs

/// <summary>
/// User's message inbox query
/// </summary>
public class UserInboxQueryDto
{
    public string? Category { get; set; }
    public bool? UnreadOnly { get; set; }
    public bool? RequiresAcknowledgment { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// User inbox message
/// </summary>
public class UserInboxMessageDto
{
    public Guid MessageId { get; set; }
    public Guid DeliveryId { get; set; }
    public string MessageNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? DeepLink { get; set; }
    public bool IsRead { get; set; }
    public bool RequiresAcknowledgment { get; set; }
    public bool IsAcknowledged { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public DateTime ReceivedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? SenderName { get; set; }
}

/// <summary>
/// User inbox response
/// </summary>
public class UserInboxResponseDto
{
    public List<UserInboxMessageDto> Messages { get; set; } = [];
    public int TotalCount { get; set; }
    public int UnreadCount { get; set; }
    public int PendingAcknowledgmentCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

#endregion
