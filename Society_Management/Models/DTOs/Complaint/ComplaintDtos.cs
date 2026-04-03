using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Complaint;

#region Create Complaint DTOs

/// <summary>
/// Request DTO for creating a new complaint
/// </summary>
public class CreateComplaintDto
{
    /// <summary>
    /// Unit associated with the complaint (optional)
    /// </summary>
    public Guid? UnitId { get; set; }

    /// <summary>
    /// Building associated with the complaint (optional)
    /// </summary>
    public Guid? BuildingId { get; set; }

    /// <summary>
    /// Complaint category ID
    /// </summary>
    [Required(ErrorMessage = "Category is required")]
    public Guid CategoryId { get; set; }

    /// <summary>
    /// Brief subject/title of the complaint
    /// </summary>
    [Required(ErrorMessage = "Subject is required")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "Subject must be between 5 and 200 characters")]
    public string Subject { get; set; } = string.Empty;

    /// <summary>
    /// Detailed description of the complaint
    /// </summary>
    [Required(ErrorMessage = "Description is required")]
    [StringLength(4000, MinimumLength = 20, ErrorMessage = "Description must be between 20 and 4000 characters")]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Urgency level: Low, Medium, High, Critical
    /// </summary>
    [Required(ErrorMessage = "Urgency is required")]
    [RegularExpression("^(Low|Medium|High|Critical)$", ErrorMessage = "Urgency must be Low, Medium, High, or Critical")]
    public string Urgency { get; set; } = "Medium";

    /// <summary>
    /// Location details within the society
    /// </summary>
    [StringLength(500, ErrorMessage = "Location must not exceed 500 characters")]
    public string? Location { get; set; }

    /// <summary>
    /// Is complaint visible to all society members
    /// </summary>
    public bool IsPublic { get; set; } = false;

    /// <summary>
    /// Tags for categorization and search (comma separated)
    /// </summary>
    [StringLength(500, ErrorMessage = "Tags must not exceed 500 characters")]
    public string? Tags { get; set; }

    /// <summary>
    /// Related complaint ID (for linked issues)
    /// </summary>
    public Guid? RelatedComplaintId { get; set; }
}

/// <summary>
/// DTO for uploading attachment during complaint creation
/// </summary>
public class ComplaintAttachmentUploadDto
{
    /// <summary>
    /// Base64 encoded file content
    /// </summary>
    [Required(ErrorMessage = "File content is required")]
    public string FileContent { get; set; } = string.Empty;

    /// <summary>
    /// Original file name
    /// </summary>
    [Required(ErrorMessage = "File name is required")]
    [StringLength(255, ErrorMessage = "File name must not exceed 255 characters")]
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Content type (e.g., image/jpeg, video/mp4)
    /// </summary>
    [Required(ErrorMessage = "Content type is required")]
    [StringLength(100, ErrorMessage = "Content type must not exceed 100 characters")]
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Description of the attachment
    /// </summary>
    [StringLength(500, ErrorMessage = "Description must not exceed 500 characters")]
    public string? Description { get; set; }
}

/// <summary>
/// Request DTO for creating complaint with attachments
/// </summary>
public class CreateComplaintWithAttachmentsDto : CreateComplaintDto
{
    /// <summary>
    /// Attachments to upload (images/videos)
    /// </summary>
    public List<ComplaintAttachmentUploadDto> Attachments { get; set; } = [];
}

#endregion

#region Update Complaint DTOs

/// <summary>
/// Request DTO for updating a complaint
/// </summary>
public class UpdateComplaintDto
{
    /// <summary>
    /// Category ID (can be changed)
    /// </summary>
    public Guid? CategoryId { get; set; }

    /// <summary>
    /// Subject/title of the complaint
    /// </summary>
    [StringLength(200, MinimumLength = 5, ErrorMessage = "Subject must be between 5 and 200 characters")]
    public string? Subject { get; set; }

    /// <summary>
    /// Detailed description of the complaint
    /// </summary>
    [StringLength(4000, MinimumLength = 20, ErrorMessage = "Description must be between 20 and 4000 characters")]
    public string? Description { get; set; }

    /// <summary>
    /// Urgency level: Low, Medium, High, Critical
    /// </summary>
    [RegularExpression("^(Low|Medium|High|Critical)$", ErrorMessage = "Urgency must be Low, Medium, High, or Critical")]
    public string? Urgency { get; set; }

    /// <summary>
    /// Location details
    /// </summary>
    [StringLength(500, ErrorMessage = "Location must not exceed 500 characters")]
    public string? Location { get; set; }

    /// <summary>
    /// Is complaint visible to all society members
    /// </summary>
    public bool? IsPublic { get; set; }

    /// <summary>
    /// Tags for categorization
    /// </summary>
    [StringLength(500, ErrorMessage = "Tags must not exceed 500 characters")]
    public string? Tags { get; set; }

    /// <summary>
    /// Internal notes (admin only)
    /// </summary>
    [StringLength(2000, ErrorMessage = "Internal notes must not exceed 2000 characters")]
    public string? InternalNotes { get; set; }
}

/// <summary>
/// Request DTO for updating complaint status
/// </summary>
public class UpdateComplaintStatusDto
{
    /// <summary>
    /// New status: Open, InProgress, OnHold, Resolved, Closed, Reopened
    /// </summary>
    [Required(ErrorMessage = "Status is required")]
    [RegularExpression("^(Open|InProgress|OnHold|Resolved|Closed|Reopened)$", 
        ErrorMessage = "Status must be Open, InProgress, OnHold, Resolved, Closed, or Reopened")]
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Sub-status for more detail
    /// </summary>
    [StringLength(50, ErrorMessage = "Sub-status must not exceed 50 characters")]
    public string? SubStatus { get; set; }

    /// <summary>
    /// Reason for status change
    /// </summary>
    [StringLength(500, ErrorMessage = "Reason must not exceed 500 characters")]
    public string? Reason { get; set; }

    /// <summary>
    /// Resolution notes (when resolving)
    /// </summary>
    [StringLength(2000, ErrorMessage = "Resolution notes must not exceed 2000 characters")]
    public string? ResolutionNotes { get; set; }
}

/// <summary>
/// Request DTO for assigning complaint to staff or vendor
/// </summary>
public class AssignComplaintDto
{
    /// <summary>
    /// Assignment type: Staff, Vendor, Both
    /// </summary>
    [Required(ErrorMessage = "Assignment type is required")]
    [RegularExpression("^(Staff|Vendor|Both)$", ErrorMessage = "Assignment type must be Staff, Vendor, or Both")]
    public string AssignmentType { get; set; } = "Staff";

    /// <summary>
    /// User ID to assign to (required for Staff or Both)
    /// </summary>
    public Guid? AssigneeId { get; set; }

    /// <summary>
    /// Vendor ID to assign to (required for Vendor or Both)
    /// </summary>
    public Guid? VendorId { get; set; }

    /// <summary>
    /// Reason for assignment/reassignment
    /// </summary>
    [StringLength(500, ErrorMessage = "Reason must not exceed 500 characters")]
    public string? Reason { get; set; }

    /// <summary>
    /// Assignment notes/instructions for assignee
    /// </summary>
    [StringLength(1000, ErrorMessage = "Notes must not exceed 1000 characters")]
    public string? Notes { get; set; }

    /// <summary>
    /// Scheduled visit date for on-site work
    /// </summary>
    public DateTime? ScheduledVisitDate { get; set; }

    /// <summary>
    /// Send notification to assignee(s)
    /// </summary>
    public bool SendNotification { get; set; } = true;
}

/// <summary>
/// Request DTO for bulk assignment of complaints
/// </summary>
public class BulkAssignComplaintsDto
{
    /// <summary>
    /// Complaint IDs to assign
    /// </summary>
    [Required(ErrorMessage = "Complaint IDs are required")]
    [MinLength(1, ErrorMessage = "At least one complaint ID is required")]
    public List<Guid> ComplaintIds { get; set; } = [];

    /// <summary>
    /// Assignment type: Staff, Vendor, Both
    /// </summary>
    [Required(ErrorMessage = "Assignment type is required")]
    [RegularExpression("^(Staff|Vendor|Both)$", ErrorMessage = "Assignment type must be Staff, Vendor, or Both")]
    public string AssignmentType { get; set; } = "Staff";

    /// <summary>
    /// User ID to assign to
    /// </summary>
    public Guid? AssigneeId { get; set; }

    /// <summary>
    /// Vendor ID to assign to
    /// </summary>
    public Guid? VendorId { get; set; }

    /// <summary>
    /// Reason for assignment
    /// </summary>
    [StringLength(500, ErrorMessage = "Reason must not exceed 500 characters")]
    public string? Reason { get; set; }

    /// <summary>
    /// Assignment notes/instructions
    /// </summary>
    [StringLength(1000, ErrorMessage = "Notes must not exceed 1000 characters")]
    public string? Notes { get; set; }

    /// <summary>
    /// Send notification to assignee(s)
    /// </summary>
    public bool SendNotification { get; set; } = true;
}

/// <summary>
/// Response DTO for assignment operation
/// </summary>
public class AssignmentResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid ComplaintId { get; set; }
    public string? AssignedToName { get; set; }
    public string? AssignedVendorName { get; set; }
    public string AssignmentType { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
    public bool NotificationSent { get; set; }
}

/// <summary>
/// Response DTO for bulk assignment operation
/// </summary>
public class BulkAssignmentResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalRequested { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public List<AssignmentResponseDto> Results { get; set; } = [];
    public List<AssignmentErrorDto> Errors { get; set; } = [];
}

/// <summary>
/// Error detail for failed assignment
/// </summary>
public class AssignmentErrorDto
{
    public Guid ComplaintId { get; set; }
    public string Error { get; set; } = string.Empty;
}

/// <summary>
/// DTO for assignee workload information
/// </summary>
public class AssigneeWorkloadDto
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Role { get; set; } = string.Empty;
    public int TotalAssigned { get; set; }
    public int OpenComplaints { get; set; }
    public int InProgressComplaints { get; set; }
    public int ResolvedToday { get; set; }
    public int ResolvedThisWeek { get; set; }
    public double AverageResolutionHours { get; set; }
    public bool IsAvailable { get; set; }
}

/// <summary>
/// DTO for vendor workload information
/// </summary>
public class VendorWorkloadDto
{
    public Guid VendorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int TotalAssigned { get; set; }
    public int OpenComplaints { get; set; }
    public int InProgressComplaints { get; set; }
    public int ResolvedThisMonth { get; set; }
    public double AverageResolutionHours { get; set; }
    public bool IsAvailable { get; set; }
}

/// <summary>
/// Request DTO for escalating complaint
/// </summary>
public class EscalateComplaintDto
{
    /// <summary>
    /// Reason for escalation
    /// </summary>
    [Required(ErrorMessage = "Escalation reason is required")]
    [StringLength(500, MinimumLength = 10, ErrorMessage = "Escalation reason must be between 10 and 500 characters")]
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// User to escalate to (optional)
    /// </summary>
    public Guid? EscalateToUserId { get; set; }
}

/// <summary>
/// Request DTO for providing feedback on resolved complaint
/// </summary>
public class ComplaintFeedbackDto
{
    /// <summary>
    /// Is the raiser satisfied with resolution
    /// </summary>
    [Required(ErrorMessage = "Satisfaction status is required")]
    public bool IsSatisfied { get; set; }

    /// <summary>
    /// Rating (1-5)
    /// </summary>
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
    public int? Rating { get; set; }

    /// <summary>
    /// Feedback comments
    /// </summary>
    [StringLength(1000, ErrorMessage = "Feedback must not exceed 1000 characters")]
    public string? Feedback { get; set; }

    /// <summary>
    /// Confirm closure of the complaint
    /// </summary>
    public bool ConfirmClosure { get; set; } = false;
}

/// <summary>
/// Request DTO for confirming complaint closure
/// </summary>
public class ConfirmClosureDto
{
    /// <summary>
    /// Is the raiser satisfied with resolution
    /// </summary>
    [Required(ErrorMessage = "Satisfaction status is required")]
    public bool IsSatisfied { get; set; }

    /// <summary>
    /// Rating (1-5)
    /// </summary>
    [Required(ErrorMessage = "Rating is required")]
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
    public int Rating { get; set; }

    /// <summary>
    /// Feedback comments
    /// </summary>
    [StringLength(1000, ErrorMessage = "Feedback must not exceed 1000 characters")]
    public string? Feedback { get; set; }

    /// <summary>
    /// Additional comments about service quality
    /// </summary>
    [StringLength(500, ErrorMessage = "Service quality notes must not exceed 500 characters")]
    public string? ServiceQualityNotes { get; set; }
}

/// <summary>
/// Response DTO for closure confirmation
/// </summary>
public class ClosureConfirmationResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public string PreviousStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public DateTime ClosedAt { get; set; }
    public int? Rating { get; set; }
    public bool IsSatisfied { get; set; }
    public string? Feedback { get; set; }
}

/// <summary>
/// Response DTO for auto-close preview
/// </summary>
public class AutoClosePreviewDto
{
    public int TotalComplaintsToAutoClose { get; set; }
    public List<AutoCloseComplaintDto> Complaints { get; set; } = [];
}

/// <summary>
/// DTO for complaint pending auto-close
/// </summary>
public class AutoCloseComplaintDto
{
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public DateTime ResolvedAt { get; set; }
    public int DaysUntilAutoClose { get; set; }
    public string RaiserName { get; set; } = string.Empty;
    public string? RaiserEmail { get; set; }
}

/// <summary>
/// Configuration DTO for auto-close settings
/// </summary>
public class AutoCloseSettingsDto
{
    /// <summary>
    /// Number of days after resolution before auto-close
    /// </summary>
    [Range(1, 90, ErrorMessage = "Auto-close days must be between 1 and 90")]
    public int AutoCloseDaysAfterResolution { get; set; } = 7;

    /// <summary>
    /// Whether auto-close is enabled
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Default rating when auto-closed
    /// </summary>
    [Range(1, 5, ErrorMessage = "Default rating must be between 1 and 5")]
    public int DefaultRatingOnAutoClose { get; set; } = 4;

    /// <summary>
    /// Whether to send reminder before auto-close
    /// </summary>
    public bool SendReminderBeforeAutoClose { get; set; } = true;

    /// <summary>
    /// Days before auto-close to send reminder
    /// </summary>
    [Range(1, 14, ErrorMessage = "Reminder days must be between 1 and 14")]
    public int ReminderDaysBeforeAutoClose { get; set; } = 2;
}

/// <summary>
/// Response DTO for quality of service metrics
/// </summary>
public class QualityOfServiceDto
{
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public DateTime? PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }

    // Closure metrics
    public int TotalResolved { get; set; }
    public int TotalClosed { get; set; }
    public int ConfirmedClosures { get; set; }
    public int AutoClosedCount { get; set; }
    public double ConfirmedClosureRate { get; set; }

    // Satisfaction metrics
    public double OverallSatisfactionRate { get; set; }
    public double AverageRating { get; set; }
    public Dictionary<int, int> RatingDistribution { get; set; } = new();

    // Response metrics
    public double AverageResolutionTimeHours { get; set; }
    public double SlaComplianceRate { get; set; }
    public int EscalatedCount { get; set; }
    public int ReopenedCount { get; set; }

    // Category-wise quality
    public List<CategoryQualityDto> ByCategory { get; set; } = [];

    // Assignee performance
    public List<AssigneeQualityDto> TopPerformers { get; set; } = [];
    public List<AssigneeQualityDto> LowPerformers { get; set; } = [];
}

/// <summary>
/// Category-wise quality metrics
/// </summary>
public class CategoryQualityDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int TotalComplaints { get; set; }
    public int ResolvedCount { get; set; }
    public double SatisfactionRate { get; set; }
    public double AverageRating { get; set; }
    public double AverageResolutionHours { get; set; }
    public double SlaComplianceRate { get; set; }
}

/// <summary>
/// Assignee quality metrics
/// </summary>
public class AssigneeQualityDto
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int AssignedCount { get; set; }
    public int ResolvedCount { get; set; }
    public double SatisfactionRate { get; set; }
    public double AverageRating { get; set; }
    public double AverageResolutionHours { get; set; }
    public double SlaComplianceRate { get; set; }
    public int ReopenedCount { get; set; }
}

#endregion

#region Comment DTOs

/// <summary>
/// Request DTO for adding a comment
/// </summary>
public class AddComplaintCommentDto
{
    /// <summary>
    /// Comment content
    /// </summary>
    [Required(ErrorMessage = "Comment content is required")]
    [StringLength(4000, MinimumLength = 2, ErrorMessage = "Comment must be between 2 and 4000 characters")]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Parent comment ID for reply
    /// </summary>
    public Guid? ParentCommentId { get; set; }

    /// <summary>
    /// Whether this is an internal note (staff only)
    /// </summary>
    public bool IsInternal { get; set; } = false;

    /// <summary>
    /// Attachments with comment
    /// </summary>
    public List<ComplaintAttachmentUploadDto>? Attachments { get; set; }
}

/// <summary>
/// Request DTO for updating a comment
/// </summary>
public class UpdateComplaintCommentDto
{
    /// <summary>
    /// Updated content
    /// </summary>
    [Required(ErrorMessage = "Comment content is required")]
    [StringLength(4000, MinimumLength = 2, ErrorMessage = "Comment must be between 2 and 4000 characters")]
    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// Response DTO for a comment
/// </summary>
public class ComplaintCommentDto
{
    public Guid CommentId { get; set; }
    public Guid ComplaintId { get; set; }
    public Guid? ParentCommentId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string CommentType { get; set; } = string.Empty;
    public bool IsInternal { get; set; }
    public bool IsVisibleToRaiser { get; set; }
    public bool IsSystemGenerated { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public string? CreatedByRole { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsEdited { get; set; }
    public int ReplyCount { get; set; }
    public int ReactionCount { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
    public List<ComplaintAttachmentDto> Attachments { get; set; } = [];
    public List<ComplaintCommentDto> Replies { get; set; } = [];
    public List<CommentMentionDto> Mentions { get; set; } = [];
    public List<ReactionSummaryDto> ReactionsSummary { get; set; } = [];
}

#endregion

#region Attachment DTOs

/// <summary>
/// Response DTO for an attachment
/// </summary>
public class ComplaintAttachmentDto
{
    public Guid AttachmentId { get; set; }
    public Guid ComplaintId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string FileSizeFormatted { get; set; } = string.Empty;
    public string BlobUrl { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsInitialAttachment { get; set; }
    public Guid? CommentId { get; set; }
    public DateTime UploadedAt { get; set; }
    public Guid UploadedBy { get; set; }
    public string? UploadedByName { get; set; }
}

#endregion

#region Category DTOs

/// <summary>
/// Request DTO for creating a complaint category
/// </summary>
public class CreateComplaintCategoryDto
{
    /// <summary>
    /// Parent category for hierarchical structure
    /// </summary>
    public Guid? ParentCategoryId { get; set; }

    /// <summary>
    /// Category name
    /// </summary>
    [Required(ErrorMessage = "Category name is required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Description
    /// </summary>
    [StringLength(500, ErrorMessage = "Description must not exceed 500 characters")]
    public string? Description { get; set; }

    /// <summary>
    /// Icon name for UI
    /// </summary>
    [StringLength(100, ErrorMessage = "Icon must not exceed 100 characters")]
    public string? Icon { get; set; }

    /// <summary>
    /// Color code for UI (e.g., #FF5733)
    /// </summary>
    [StringLength(20, ErrorMessage = "Color code must not exceed 20 characters")]
    public string? ColorCode { get; set; }

    /// <summary>
    /// Default priority (1-5)
    /// </summary>
    [Range(1, 5, ErrorMessage = "Default priority must be between 1 and 5")]
    public int DefaultPriority { get; set; } = 3;

    /// <summary>
    /// SLA hours for resolution
    /// </summary>
    [Range(1, 720, ErrorMessage = "SLA hours must be between 1 and 720")]
    public int SlaHours { get; set; } = 48;

    /// <summary>
    /// Default assignee ID
    /// </summary>
    public Guid? DefaultAssigneeId { get; set; }

    /// <summary>
    /// Enable auto-assignment
    /// </summary>
    public bool AutoAssign { get; set; } = false;

    /// <summary>
    /// Display order
    /// </summary>
    public int DisplayOrder { get; set; } = 0;
}

/// <summary>
/// Request DTO for updating a complaint category
/// </summary>
public class UpdateComplaintCategoryDto
{
    public Guid? ParentCategoryId { get; set; }

    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters")]
    public string? Name { get; set; }

    [StringLength(500, ErrorMessage = "Description must not exceed 500 characters")]
    public string? Description { get; set; }

    [StringLength(100, ErrorMessage = "Icon must not exceed 100 characters")]
    public string? Icon { get; set; }

    [StringLength(20, ErrorMessage = "Color code must not exceed 20 characters")]
    public string? ColorCode { get; set; }

    [Range(1, 5, ErrorMessage = "Default priority must be between 1 and 5")]
    public int? DefaultPriority { get; set; }

    [Range(1, 720, ErrorMessage = "SLA hours must be between 1 and 720")]
    public int? SlaHours { get; set; }

    public Guid? DefaultAssigneeId { get; set; }

    public bool? AutoAssign { get; set; }

    public int? DisplayOrder { get; set; }

    public bool? IsActive { get; set; }
}

/// <summary>
/// Response DTO for a complaint category
/// </summary>
public class ComplaintCategoryDto
{
    public Guid CategoryId { get; set; }
    public Guid SocietyId { get; set; }
    public Guid? ParentCategoryId { get; set; }
    public string? ParentCategoryName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public string? ColorCode { get; set; }
    public int DefaultPriority { get; set; }
    public int SlaHours { get; set; }
    public Guid? DefaultAssigneeId { get; set; }
    public string? DefaultAssigneeName { get; set; }
    public bool AutoAssign { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int ComplaintCount { get; set; }
    public int OpenComplaintCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ComplaintCategoryDto> SubCategories { get; set; } = [];
}

#endregion

#region Response DTOs

/// <summary>
/// Response DTO for a complaint
/// </summary>
public class ComplaintDto
{
    public Guid ComplaintId { get; set; }
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public Guid? UnitId { get; set; }
    public string? UnitNumber { get; set; }
    public Guid? BuildingId { get; set; }
    public string? BuildingName { get; set; }
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? CategoryIcon { get; set; }
    public string? CategoryColorCode { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Urgency { get; set; } = string.Empty;
    public int Priority { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? SubStatus { get; set; }
    public string? Location { get; set; }
    public Guid RaisedBy { get; set; }
    public string RaisedByName { get; set; } = string.Empty;
    public string? RaisedByPhone { get; set; }
    public DateTime RaisedAt { get; set; }

    // Assignment fields
    public string? AssignmentType { get; set; }
    public Guid? AssignedTo { get; set; }
    public string? AssignedToName { get; set; }
    public Guid? AssignedVendorId { get; set; }
    public string? AssignedVendorName { get; set; }
    public DateTime? AssignedAt { get; set; }
    public string? AssignmentNotes { get; set; }
    public DateTime? ScheduledVisitDate { get; set; }

    public DateTime? ExpectedResolutionDate { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public Guid? ResolvedBy { get; set; }
    public string? ResolvedByName { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTime? ClosedAt { get; set; }
    public Guid? ClosedBy { get; set; }
    public string? ClosedByName { get; set; }
    public bool? IsSatisfied { get; set; }
    public int? Rating { get; set; }
    public string? Feedback { get; set; }
    public bool IsEscalated { get; set; }
    public int EscalationLevel { get; set; }
    public DateTime? EscalatedAt { get; set; }
    public string? EscalationReason { get; set; }
    public int ReopenCount { get; set; }
    public bool IsPublic { get; set; }
    public string? Tags { get; set; }
    public Guid? RelatedComplaintId { get; set; }
    public string? RelatedComplaintNumber { get; set; }
    public bool SlaBreach { get; set; }
    public int TimeSpentMinutes { get; set; }
    public string TimeSpentFormatted { get; set; } = string.Empty;
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public int AttachmentCount { get; set; }
    public int CommentCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Time-related calculated fields
    public string AgeFormatted { get; set; } = string.Empty;
    public string? SlaRemainingFormatted { get; set; }
    public bool IsOverdue { get; set; }

    // Collections (optionally populated)
    public List<ComplaintAttachmentDto> Attachments { get; set; } = [];
    public List<ComplaintCommentDto> Comments { get; set; } = [];
    public List<ComplaintStatusHistoryDto> StatusHistory { get; set; } = [];
    public List<ComplaintAssignmentHistoryDto> AssignmentHistory { get; set; } = [];
}

/// <summary>
/// Summary DTO for complaint lists
/// </summary>
public class ComplaintSummaryDto
{
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? CategoryIcon { get; set; }
    public string? CategoryColorCode { get; set; }
    public string Urgency { get; set; } = string.Empty;
    public int Priority { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? SubStatus { get; set; }
    public string RaisedByName { get; set; } = string.Empty;
    public DateTime RaisedAt { get; set; }
    public string? AssignedToName { get; set; }
    public DateTime? ExpectedResolutionDate { get; set; }
    public bool IsEscalated { get; set; }
    public bool SlaBreach { get; set; }
    public int AttachmentCount { get; set; }
    public int CommentCount { get; set; }
    public string AgeFormatted { get; set; } = string.Empty;
    public bool IsOverdue { get; set; }
}

/// <summary>
/// Response DTO for complaint status history
/// </summary>
public class ComplaintStatusHistoryDto
{
    public Guid HistoryId { get; set; }
    public string OldStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public string? OldSubStatus { get; set; }
    public string? NewSubStatus { get; set; }
    public string? Reason { get; set; }
    public int TimeInOldStatusMinutes { get; set; }
    public string TimeInOldStatusFormatted { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public Guid ChangedBy { get; set; }
    public string ChangedByName { get; set; } = string.Empty;
}

/// <summary>
/// Response DTO for complaint assignment history
/// </summary>
public class ComplaintAssignmentHistoryDto
{
    public Guid HistoryId { get; set; }
    public string AssignmentType { get; set; } = string.Empty;
    public Guid? OldAssigneeId { get; set; }
    public string? OldAssigneeName { get; set; }
    public Guid? NewAssigneeId { get; set; }
    public string? NewAssigneeName { get; set; }
    public Guid? OldVendorId { get; set; }
    public string? OldVendorName { get; set; }
    public Guid? NewVendorId { get; set; }
    public string? NewVendorName { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public DateTime? ScheduledVisitDate { get; set; }
    public bool NotificationSent { get; set; }
    public DateTime AssignedAt { get; set; }
    public Guid AssignedBy { get; set; }
    public string AssignedByName { get; set; } = string.Empty;
}

/// <summary>
/// Response DTO for create complaint operation
/// </summary>
public class CreateComplaintResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public ComplaintDto? Complaint { get; set; }
}

#endregion

#region Search and Filter DTOs

/// <summary>
/// Search/filter DTO for complaints
/// </summary>
public class ComplaintSearchDto
{
    public Guid? SocietyId { get; set; }
    public Guid? UnitId { get; set; }
    public Guid? BuildingId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? Status { get; set; }
    public string? Urgency { get; set; }
    public int? MinPriority { get; set; }
    public int? MaxPriority { get; set; }
    public Guid? RaisedBy { get; set; }
    public Guid? AssignedTo { get; set; }
    public bool? IsEscalated { get; set; }
    public bool? SlaBreach { get; set; }
    public bool? IsPublic { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? SearchText { get; set; }
    public string? Tags { get; set; }
    public bool? IsOverdue { get; set; }
    public bool? Unassigned { get; set; }

    // Pagination
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    // Sorting
    public string? SortBy { get; set; }
    public bool SortDescending { get; set; } = true;
}

/// <summary>
/// Paginated response for complaints
/// </summary>
public class ComplaintSearchResultDto
{
    public List<ComplaintSummaryDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

#endregion

#region Statistics DTOs

/// <summary>
/// Dashboard statistics for complaints
/// </summary>
public class ComplaintStatisticsDto
{
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public DateTime? PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }

    // Overall counts
    public int TotalComplaints { get; set; }
    public int OpenComplaints { get; set; }
    public int InProgressComplaints { get; set; }
    public int OnHoldComplaints { get; set; }
    public int ResolvedComplaints { get; set; }
    public int ClosedComplaints { get; set; }
    public int EscalatedComplaints { get; set; }
    public int SlaBreachedComplaints { get; set; }

    // By urgency
    public Dictionary<string, int> ByUrgency { get; set; } = [];

    // By category
    public List<CategoryComplaintCountDto> ByCategory { get; set; } = [];

    // Performance metrics
    public double AverageResolutionTimeHours { get; set; }
    public double AverageFirstResponseTimeHours { get; set; }
    public double SlaComplianceRate { get; set; }
    public double CustomerSatisfactionRate { get; set; }
    public double AverageRating { get; set; }

    // Trends
    public List<DailyComplaintTrendDto> DailyTrend { get; set; } = [];

    // Top performers
    public List<AssigneePerformanceDto> TopPerformers { get; set; } = [];
}

/// <summary>
/// Category-wise complaint count
/// </summary>
public class CategoryComplaintCountDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int TotalCount { get; set; }
    public int OpenCount { get; set; }
    public int ResolvedCount { get; set; }
}

/// <summary>
/// Daily trend data
/// </summary>
public class DailyComplaintTrendDto
{
    public DateTime Date { get; set; }
    public int Created { get; set; }
    public int Resolved { get; set; }
    public int Closed { get; set; }
}

/// <summary>
/// Assignee performance data
/// </summary>
public class AssigneePerformanceDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int AssignedCount { get; set; }
    public int ResolvedCount { get; set; }
    public double AverageResolutionTimeHours { get; set; }
    public double SlaComplianceRate { get; set; }
    public double AverageRating { get; set; }
}

#endregion

#region Activity Log DTOs

/// <summary>
/// Response DTO for activity log entry
/// </summary>
public class ComplaintActivityLogDto
{
    public Guid ActivityLogId { get; set; }
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public string ActivityType { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? FieldName { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? Metadata { get; set; }
    public bool IsVisibleToRaiser { get; set; }
    public bool IsSystemGenerated { get; set; }
    public string Importance { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public string? CreatedByRole { get; set; }
    public string? CreatedByAvatar { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
}

/// <summary>
/// Search/filter DTO for activity logs
/// </summary>
public class ActivityLogSearchDto
{
    public Guid? ComplaintId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? ActivityType { get; set; }
    public string? Category { get; set; }
    public Guid? UserId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool? IsSystemGenerated { get; set; }
    public string? Importance { get; set; }

    // Pagination
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;

    // Sorting
    public bool SortDescending { get; set; } = true;
}

/// <summary>
/// Paginated response for activity logs
/// </summary>
public class ActivityLogSearchResultDto
{
    public List<ComplaintActivityLogDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

/// <summary>
/// Grouped activity log for timeline view
/// </summary>
public class ActivityTimelineDto
{
    public DateTime Date { get; set; }
    public List<ComplaintActivityLogDto> Activities { get; set; } = [];
}

/// <summary>
/// Activity feed response with grouped timeline
/// </summary>
public class ActivityFeedDto
{
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public List<ActivityTimelineDto> Timeline { get; set; } = [];
    public int TotalActivities { get; set; }
    public bool HasMore { get; set; }
}

#endregion

#region Enhanced Comment DTOs

/// <summary>
/// Request DTO for adding a comment with mentions
/// </summary>
public class AddCommentWithMentionsDto
{
    /// <summary>
    /// Comment content (can include @mentions)
    /// </summary>
    [Required(ErrorMessage = "Comment content is required")]
    [StringLength(4000, MinimumLength = 2, ErrorMessage = "Comment must be between 2 and 4000 characters")]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Parent comment ID for reply
    /// </summary>
    public Guid? ParentCommentId { get; set; }

    /// <summary>
    /// Whether this is an internal note (staff only)
    /// </summary>
    public bool IsInternal { get; set; } = false;

    /// <summary>
    /// User IDs mentioned in the comment
    /// </summary>
    public List<Guid>? MentionedUserIds { get; set; }

    /// <summary>
    /// Attachments with comment
    /// </summary>
    public List<ComplaintAttachmentUploadDto>? Attachments { get; set; }
}

/// <summary>
/// DTO for a mention in a comment
/// </summary>
public class CommentMentionDto
{
    public Guid MentionId { get; set; }
    public Guid MentionedUserId { get; set; }
    public string MentionedUserName { get; set; } = string.Empty;
    public string? MentionedUserRole { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
}

/// <summary>
/// DTO for a reaction on a comment
/// </summary>
public class CommentReactionDto
{
    public Guid ReactionId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string ReactionType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Aggregated reactions summary
/// </summary>
public class ReactionSummaryDto
{
    public string ReactionType { get; set; } = string.Empty;
    public int Count { get; set; }
    public List<string> UserNames { get; set; } = [];
    public bool CurrentUserReacted { get; set; }
}

/// <summary>
/// Request DTO for adding a reaction
/// </summary>
public class AddReactionDto
{
    /// <summary>
    /// Reaction type: Like, Helpful, ThumbsUp, ThumbsDown, Heart, Celebrate
    /// </summary>
    [Required(ErrorMessage = "Reaction type is required")]
    [RegularExpression("^(Like|Helpful|ThumbsUp|ThumbsDown|Heart|Celebrate)$", 
        ErrorMessage = "Invalid reaction type")]
    public string ReactionType { get; set; } = "Like";
}

/// <summary>
/// Enhanced comment response with mentions and reactions
/// </summary>
public class EnhancedCommentDto
{
    public Guid CommentId { get; set; }
    public Guid ComplaintId { get; set; }
    public Guid? ParentCommentId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string CommentType { get; set; } = string.Empty;
    public bool IsInternal { get; set; }
    public bool IsVisibleToRaiser { get; set; }
    public bool IsSystemGenerated { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public string? CreatedByRole { get; set; }
    public string? CreatedByAvatar { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsEdited { get; set; }
    public int ReplyCount { get; set; }
    public int ReactionCount { get; set; }
    public string TimeAgo { get; set; } = string.Empty;

    // Mentions
    public List<CommentMentionDto> Mentions { get; set; } = [];

    // Reactions summary
    public List<ReactionSummaryDto> ReactionsSummary { get; set; } = [];

    // Attachments
    public List<ComplaintAttachmentDto> Attachments { get; set; } = [];

    // Nested replies (for threaded view)
    public List<EnhancedCommentDto> Replies { get; set; } = [];

    // Read status for current user
    public bool IsReadByCurrentUser { get; set; }
}

/// <summary>
/// Comment thread view with pagination
/// </summary>
public class CommentThreadDto
{
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public int TotalComments { get; set; }
    public int TotalRootComments { get; set; }
    public int UnreadCount { get; set; }
    public List<EnhancedCommentDto> Comments { get; set; } = [];
    public bool HasMore { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

/// <summary>
/// Request DTO for marking comments as read
/// </summary>
public class MarkCommentsReadDto
{
    /// <summary>
    /// Comment IDs to mark as read (empty = all comments)
    /// </summary>
    public List<Guid>? CommentIds { get; set; }
}

/// <summary>
/// Response DTO for mark read operation
/// </summary>
public class MarkCommentsReadResponseDto
{
    public bool Success { get; set; }
    public int MarkedReadCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// DTO for users that can be mentioned
/// </summary>
public class MentionableUserDto
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Role { get; set; }
    public string? Avatar { get; set; }
    public string DisplayLabel { get; set; } = string.Empty;
}

/// <summary>
/// Search for mentionable users
/// </summary>
public class MentionSearchDto
{
    public Guid ComplaintId { get; set; }

    [StringLength(100)]
    public string? SearchTerm { get; set; }

    public int MaxResults { get; set; } = 10;
}

#endregion

#region Collaboration DTOs

/// <summary>
/// Complaint watchers/followers
/// </summary>
public class ComplaintWatcherDto
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Role { get; set; }
    public DateTime WatchingSince { get; set; }
    public bool ReceiveEmailNotifications { get; set; }
    public bool ReceivePushNotifications { get; set; }
}

/// <summary>
/// Request DTO for updating watch settings
/// </summary>
public class UpdateWatchSettingsDto
{
    public bool ReceiveEmailNotifications { get; set; } = true;
    public bool ReceivePushNotifications { get; set; } = true;
}

/// <summary>
/// Unread mentions for a user
/// </summary>
public class UnreadMentionsDto
{
    public int TotalUnread { get; set; }
    public List<UnreadMentionDto> Mentions { get; set; } = [];
}

/// <summary>
/// Individual unread mention
/// </summary>
public class UnreadMentionDto
{
    public Guid MentionId { get; set; }
    public Guid CommentId { get; set; }
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public string ComplaintSubject { get; set; } = string.Empty;
    public string CommentContent { get; set; } = string.Empty;
    public Guid MentionedBy { get; set; }
    public string MentionedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
}

#endregion
