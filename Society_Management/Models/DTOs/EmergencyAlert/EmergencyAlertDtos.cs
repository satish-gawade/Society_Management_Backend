using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.EmergencyAlert;

#region Issue Alert DTOs

/// <summary>
/// DTO for issuing an emergency alert
/// </summary>
public class IssueEmergencyAlertDto
{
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
    public string TargetScope { get; set; } = "Society";

    public List<Guid> TargetBuildingIds { get; set; } = [];
    public List<Guid> TargetWingIds { get; set; } = [];
    public List<int> TargetFloors { get; set; } = [];

    /// <summary>
    /// Affected area description
    /// </summary>
    [MaxLength(500)]
    public string? AffectedArea { get; set; }

    /// <summary>
    /// Channels: Push, SMS, Email, WhatsApp (comma-separated or list)
    /// </summary>
    public string Channels { get; set; } = "Push,SMS";

    /// <summary>
    /// Bypass quiet hours (default true for emergencies)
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
    /// Image URL (e.g., evacuation map)
    /// </summary>
    [MaxLength(1000)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Image as base64 (will be uploaded)
    /// </summary>
    public string? ImageBase64 { get; set; }

    /// <summary>
    /// Emergency contact name
    /// </summary>
    [MaxLength(100)]
    public string? EmergencyContact { get; set; }

    /// <summary>
    /// Emergency contact phone
    /// </summary>
    [MaxLength(20)]
    public string? EmergencyPhone { get; set; }

    /// <summary>
    /// Auto-expire after hours (null = no auto-expire)
    /// </summary>
    public int? AutoExpireHours { get; set; }

    /// <summary>
    /// Repeat interval in minutes for critical alerts
    /// </summary>
    public int? RepeatIntervalMinutes { get; set; }
}

/// <summary>
/// Response after issuing emergency alert
/// </summary>
public class IssueEmergencyAlertResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? AlertId { get; set; }
    public string? AlertNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public int TargetCount { get; set; }
    public int DeliveredCount { get; set; }
    public DateTime IssuedAt { get; set; }
    public string? AffectedArea { get; set; }
    public List<string> ChannelsUsed { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
}

#endregion

#region Alert DTOs

/// <summary>
/// Emergency alert details
/// </summary>
public class EmergencyAlertDto
{
    public Guid AlertId { get; set; }
    public string AlertNumber { get; set; } = string.Empty;
    public string EmergencyType { get; set; } = string.Empty;
    public string EmergencyTypeDisplay { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string SeverityDisplay { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Instructions { get; set; }
    public string TargetScope { get; set; } = string.Empty;
    public string? AffectedArea { get; set; }
    public string Channels { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? EmergencyContact { get; set; }
    public string? EmergencyPhone { get; set; }
    public int TargetCount { get; set; }
    public int DeliveredCount { get; set; }
    public int AcknowledgedCount { get; set; }
    public int SafeCount { get; set; }
    public int NeedHelpCount { get; set; }
    public int EvacuatedCount { get; set; }
    public int NoResponseCount { get; set; }
    public double AcknowledgmentRate { get; set; }
    public double ResponseRate { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolutionNotes { get; set; }
    public bool AllClearSent { get; set; }
    public DateTime? AllClearAt { get; set; }
    public int? AutoExpireHours { get; set; }
    public int? RepeatIntervalMinutes { get; set; }
    public int RepeatCount { get; set; }
    public string? IssuedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<EmergencyAlertUpdateDto> Updates { get; set; } = [];
}

/// <summary>
/// Alert summary for list views
/// </summary>
public class EmergencyAlertSummaryDto
{
    public Guid AlertId { get; set; }
    public string AlertNumber { get; set; } = string.Empty;
    public string EmergencyType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TargetScope { get; set; } = string.Empty;
    public string? AffectedArea { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TargetCount { get; set; }
    public int AcknowledgedCount { get; set; }
    public int NeedHelpCount { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

/// <summary>
/// Alert update details
/// </summary>
public class EmergencyAlertUpdateDto
{
    public Guid UpdateId { get; set; }
    public int Sequence { get; set; }
    public string UpdateType { get; set; } = string.Empty;
    public string? NewSeverity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int NotifiedCount { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

#endregion

#region Query & Search DTOs

/// <summary>
/// Query parameters for searching alerts
/// </summary>
public class EmergencyAlertQueryDto
{
    public string? Status { get; set; }
    public string? EmergencyType { get; set; }
    public string? Severity { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool? ActiveOnly { get; set; }
    public string SortBy { get; set; } = "IssuedAt";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Search results
/// </summary>
public class EmergencyAlertSearchResultDto
{
    public List<EmergencyAlertSummaryDto> Alerts { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public int ActiveAlerts { get; set; }
    public int CriticalAlerts { get; set; }
}

#endregion

#region Response DTOs

/// <summary>
/// Resident response to emergency
/// </summary>
public class SubmitEmergencyResponseDto
{
    [Required]
    public Guid AlertId { get; set; }

    /// <summary>
    /// Response type: Acknowledged, Safe, NeedHelp, Evacuated, NotAffected
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string ResponseType { get; set; } = string.Empty;

    /// <summary>
    /// Optional message
    /// </summary>
    [MaxLength(500)]
    public string? Message { get; set; }

    /// <summary>
    /// Current location if sharing
    /// </summary>
    [MaxLength(200)]
    public string? Location { get; set; }

    /// <summary>
    /// Number of people in unit
    /// </summary>
    public int? PeopleCount { get; set; }

    /// <summary>
    /// Needs assistance
    /// </summary>
    public bool NeedsAssistance { get; set; } = false;

    /// <summary>
    /// Type of assistance needed
    /// </summary>
    [MaxLength(200)]
    public string? AssistanceNeeded { get; set; }

    /// <summary>
    /// Response platform
    /// </summary>
    [MaxLength(20)]
    public string? Platform { get; set; }
}

/// <summary>
/// Response submission result
/// </summary>
public class SubmitEmergencyResponseResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? ResponseId { get; set; }
    public string ResponseType { get; set; } = string.Empty;
    public DateTime RespondedAt { get; set; }
    public bool FollowupRequired { get; set; }
}

/// <summary>
/// Response details
/// </summary>
public class EmergencyResponseDto
{
    public Guid ResponseId { get; set; }
    public Guid AlertId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? UnitNumber { get; set; }
    public string? BuildingName { get; set; }
    public string ResponseType { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? Location { get; set; }
    public int? PeopleCount { get; set; }
    public bool NeedsAssistance { get; set; }
    public string? AssistanceNeeded { get; set; }
    public string? Platform { get; set; }
    public DateTime RespondedAt { get; set; }
    public bool FollowupRequired { get; set; }
    public bool FollowupCompleted { get; set; }
    public string? FollowupNotes { get; set; }
}

/// <summary>
/// Query for responses
/// </summary>
public class EmergencyResponseQueryDto
{
    public string? ResponseType { get; set; }
    public bool? NeedsAssistance { get; set; }
    public bool? FollowupRequired { get; set; }
    public bool? FollowupCompleted { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// Response search result
/// </summary>
public class EmergencyResponseSearchResultDto
{
    public List<EmergencyResponseDto> Responses { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public ResponseSummaryDto Summary { get; set; } = new();
}

/// <summary>
/// Response summary
/// </summary>
public class ResponseSummaryDto
{
    public int TotalResponses { get; set; }
    public int Safe { get; set; }
    public int NeedHelp { get; set; }
    public int Evacuated { get; set; }
    public int NotAffected { get; set; }
    public int Acknowledged { get; set; }
    public int NeedsAssistance { get; set; }
    public int PendingFollowup { get; set; }
}

#endregion

#region Update & Resolution DTOs

/// <summary>
/// Post an update to an ongoing emergency
/// </summary>
public class PostAlertUpdateDto
{
    /// <summary>
    /// Update type: Update, Escalation, Deescalation
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string UpdateType { get; set; } = "Update";

    /// <summary>
    /// New severity if escalating/deescalating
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
    /// Notify all recipients
    /// </summary>
    public bool NotifyAll { get; set; } = true;
}

/// <summary>
/// Update post result
/// </summary>
public class PostAlertUpdateResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? UpdateId { get; set; }
    public int Sequence { get; set; }
    public int NotifiedCount { get; set; }
}

/// <summary>
/// Resolve/cancel an alert
/// </summary>
public class ResolveAlertDto
{
    /// <summary>
    /// Resolution type: Resolved, Cancelled
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string ResolutionType { get; set; } = "Resolved";

    /// <summary>
    /// Resolution notes
    /// </summary>
    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// Send all-clear notification
    /// </summary>
    public bool SendAllClear { get; set; } = true;

    /// <summary>
    /// All-clear message
    /// </summary>
    [MaxLength(500)]
    public string? AllClearMessage { get; set; }
}

/// <summary>
/// Resolution result
/// </summary>
public class ResolveAlertResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? ResolvedAt { get; set; }
    public bool AllClearSent { get; set; }
    public int AllClearNotifiedCount { get; set; }
}

/// <summary>
/// Mark followup complete
/// </summary>
public class CompleteFollowupDto
{
    [Required]
    public Guid ResponseId { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

#endregion

#region Emergency Contacts DTOs

/// <summary>
/// Create emergency contact
/// </summary>
public class CreateEmergencyContactDto
{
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
}

/// <summary>
/// Update emergency contact
/// </summary>
public class UpdateEmergencyContactDto
{
    [MaxLength(50)]
    public string? ContactType { get; set; }

    [MaxLength(100)]
    public string? Name { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(20)]
    public string? AlternatePhone { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public int? DisplayOrder { get; set; }

    public bool? IsActive { get; set; }
}

/// <summary>
/// Emergency contact details
/// </summary>
public class EmergencyContactDto
{
    public Guid ContactId { get; set; }
    public string ContactType { get; set; } = string.Empty;
    public string ContactTypeDisplay { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? AlternatePhone { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}

#endregion

#region Statistics DTOs

/// <summary>
/// Emergency alert statistics
/// </summary>
public class EmergencyAlertStatisticsDto
{
    public Guid SocietyId { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int TotalAlerts { get; set; }
    public int ActiveAlerts { get; set; }
    public int ResolvedAlerts { get; set; }
    public int CancelledAlerts { get; set; }
    public double AverageResolutionTimeMinutes { get; set; }
    public double AverageResponseRate { get; set; }
    public double AverageAcknowledgmentRate { get; set; }
    public Dictionary<string, int> ByEmergencyType { get; set; } = [];
    public Dictionary<string, int> BySeverity { get; set; } = [];
    public Dictionary<string, int> ByStatus { get; set; } = [];
    public List<MonthlyAlertStatsDto> MonthlyStats { get; set; } = [];
    public List<EmergencyAlertSummaryDto> RecentAlerts { get; set; } = [];
}

/// <summary>
/// Monthly alert statistics
/// </summary>
public class MonthlyAlertStatsDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public int TotalAlerts { get; set; }
    public int CriticalAlerts { get; set; }
    public int AverageResponseTimeMinutes { get; set; }
}

#endregion

#region Dashboard DTOs

/// <summary>
/// Emergency dashboard for security/admin
/// </summary>
public class EmergencyDashboardDto
{
    public Guid SocietyId { get; set; }
    public List<EmergencyAlertSummaryDto> ActiveAlerts { get; set; } = [];
    public int TotalActiveAlerts { get; set; }
    public int CriticalAlerts { get; set; }
    public int PendingResponses { get; set; }
    public int NeedHelpCount { get; set; }
    public int PendingFollowups { get; set; }
    public List<EmergencyContactDto> EmergencyContacts { get; set; } = [];
    public List<RecentAlertActivityDto> RecentActivity { get; set; } = [];
}

/// <summary>
/// Recent alert activity
/// </summary>
public class RecentAlertActivityDto
{
    public Guid AlertId { get; set; }
    public string AlertNumber { get; set; } = string.Empty;
    public string ActivityType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public DateTime Timestamp { get; set; }
}

#endregion

#region User Alert DTOs

/// <summary>
/// User's view of emergency alert
/// </summary>
public class UserEmergencyAlertDto
{
    public Guid AlertId { get; set; }
    public string AlertNumber { get; set; } = string.Empty;
    public string EmergencyType { get; set; } = string.Empty;
    public string EmergencyTypeDisplay { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string SeverityColor { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Instructions { get; set; }
    public string? AffectedArea { get; set; }
    public string? ImageUrl { get; set; }
    public string? EmergencyContact { get; set; }
    public string? EmergencyPhone { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool RequireAcknowledgment { get; set; }
    public bool EnableResponse { get; set; }
    public bool HasResponded { get; set; }
    public string? MyResponse { get; set; }
    public DateTime? MyResponseAt { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public bool AllClearSent { get; set; }
    public List<EmergencyAlertUpdateDto> Updates { get; set; } = [];
}

/// <summary>
/// Active alerts for user
/// </summary>
public class UserActiveAlertsDto
{
    public List<UserEmergencyAlertDto> Alerts { get; set; } = [];
    public int TotalActive { get; set; }
    public int RequiringResponse { get; set; }
}

#endregion
