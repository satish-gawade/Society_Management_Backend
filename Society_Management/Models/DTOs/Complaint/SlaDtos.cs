using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Complaint;

#region SLA Configuration DTOs

/// <summary>
/// Request DTO for creating SLA configuration
/// </summary>
public class CreateSlaConfigurationDto
{
    /// <summary>
    /// Optional category-specific SLA (null = society-wide default)
    /// </summary>
    public Guid? CategoryId { get; set; }

    /// <summary>
    /// SLA name for identification
    /// </summary>
    [Required(ErrorMessage = "SLA name is required")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Description of the SLA
    /// </summary>
    [StringLength(500, ErrorMessage = "Description must not exceed 500 characters")]
    public string? Description { get; set; }

    /// <summary>
    /// Urgency level: Low, Medium, High, Critical, or All
    /// </summary>
    [Required(ErrorMessage = "Urgency is required")]
    [RegularExpression("^(All|Low|Medium|High|Critical)$", ErrorMessage = "Urgency must be All, Low, Medium, High, or Critical")]
    public string Urgency { get; set; } = "All";

    /// <summary>
    /// Hours for first response
    /// </summary>
    [Range(1, 168, ErrorMessage = "First response hours must be between 1 and 168")]
    public int FirstResponseHours { get; set; } = 4;

    /// <summary>
    /// Hours for resolution
    /// </summary>
    [Range(1, 720, ErrorMessage = "Resolution hours must be between 1 and 720")]
    public int ResolutionHours { get; set; } = 48;

    /// <summary>
    /// Percentage of resolution time when warning is triggered
    /// </summary>
    [Range(50, 95, ErrorMessage = "Warning threshold must be between 50 and 95 percent")]
    public int WarningThresholdPercent { get; set; } = 75;

    /// <summary>
    /// Enable auto-escalation when SLA breached
    /// </summary>
    public bool AutoEscalate { get; set; } = true;

    /// <summary>
    /// Hours before breach to escalate
    /// </summary>
    [Range(-24, 24, ErrorMessage = "Escalation hours must be between -24 and 24")]
    public int EscalationBeforeBreachHours { get; set; } = 2;

    /// <summary>
    /// Maximum escalation levels (1-3)
    /// </summary>
    [Range(1, 3, ErrorMessage = "Max escalation levels must be between 1 and 3")]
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
    /// Whether to count only business hours
    /// </summary>
    public bool UseBusinessHours { get; set; } = false;

    /// <summary>
    /// Business hours start (e.g., "09:00")
    /// </summary>
    [RegularExpression(@"^([01]\d|2[0-3]):([0-5]\d)$", ErrorMessage = "Business hours start must be in HH:mm format")]
    public string? BusinessHoursStart { get; set; }

    /// <summary>
    /// Business hours end (e.g., "18:00")
    /// </summary>
    [RegularExpression(@"^([01]\d|2[0-3]):([0-5]\d)$", ErrorMessage = "Business hours end must be in HH:mm format")]
    public string? BusinessHoursEnd { get; set; }

    /// <summary>
    /// Exclude weekends from SLA calculation
    /// </summary>
    public bool ExcludeWeekends { get; set; } = false;
}

/// <summary>
/// Request DTO for updating SLA configuration
/// </summary>
public class UpdateSlaConfigurationDto
{
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters")]
    public string? Name { get; set; }

    [StringLength(500, ErrorMessage = "Description must not exceed 500 characters")]
    public string? Description { get; set; }

    [RegularExpression("^(All|Low|Medium|High|Critical)$", ErrorMessage = "Urgency must be All, Low, Medium, High, or Critical")]
    public string? Urgency { get; set; }

    [Range(1, 168, ErrorMessage = "First response hours must be between 1 and 168")]
    public int? FirstResponseHours { get; set; }

    [Range(1, 720, ErrorMessage = "Resolution hours must be between 1 and 720")]
    public int? ResolutionHours { get; set; }

    [Range(50, 95, ErrorMessage = "Warning threshold must be between 50 and 95 percent")]
    public int? WarningThresholdPercent { get; set; }

    public bool? AutoEscalate { get; set; }

    [Range(-24, 24, ErrorMessage = "Escalation hours must be between -24 and 24")]
    public int? EscalationBeforeBreachHours { get; set; }

    [Range(1, 3, ErrorMessage = "Max escalation levels must be between 1 and 3")]
    public int? MaxEscalationLevels { get; set; }

    public Guid? EscalationLevel1UserId { get; set; }
    public Guid? EscalationLevel2UserId { get; set; }
    public Guid? EscalationLevel3UserId { get; set; }

    public bool? EmailNotifications { get; set; }
    public bool? SmsNotifications { get; set; }
    public bool? NotifyAssigneeOnWarning { get; set; }
    public bool? NotifyRaiserOnBreach { get; set; }

    public int? Priority { get; set; }
    public bool? IsActive { get; set; }

    public bool? UseBusinessHours { get; set; }

    [RegularExpression(@"^([01]\d|2[0-3]):([0-5]\d)$", ErrorMessage = "Business hours start must be in HH:mm format")]
    public string? BusinessHoursStart { get; set; }

    [RegularExpression(@"^([01]\d|2[0-3]):([0-5]\d)$", ErrorMessage = "Business hours end must be in HH:mm format")]
    public string? BusinessHoursEnd { get; set; }

    public bool? ExcludeWeekends { get; set; }
}

/// <summary>
/// Response DTO for SLA configuration
/// </summary>
public class SlaConfigurationDto
{
    public Guid SlaConfigurationId { get; set; }
    public Guid SocietyId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Urgency { get; set; } = string.Empty;
    public int FirstResponseHours { get; set; }
    public int ResolutionHours { get; set; }
    public int WarningThresholdPercent { get; set; }
    public bool AutoEscalate { get; set; }
    public int EscalationBeforeBreachHours { get; set; }
    public int MaxEscalationLevels { get; set; }
    public Guid? EscalationLevel1UserId { get; set; }
    public string? EscalationLevel1UserName { get; set; }
    public Guid? EscalationLevel2UserId { get; set; }
    public string? EscalationLevel2UserName { get; set; }
    public Guid? EscalationLevel3UserId { get; set; }
    public string? EscalationLevel3UserName { get; set; }
    public bool EmailNotifications { get; set; }
    public bool SmsNotifications { get; set; }
    public bool NotifyAssigneeOnWarning { get; set; }
    public bool NotifyRaiserOnBreach { get; set; }
    public int Priority { get; set; }
    public bool IsActive { get; set; }
    public bool UseBusinessHours { get; set; }
    public string? BusinessHoursStart { get; set; }
    public string? BusinessHoursEnd { get; set; }
    public bool ExcludeWeekends { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

#endregion

#region SLA Breach DTOs

/// <summary>
/// Response DTO for SLA breach event
/// </summary>
public class SlaBreachEventDto
{
    public Guid BreachEventId { get; set; }
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public string ComplaintSubject { get; set; } = string.Empty;
    public Guid SlaConfigurationId { get; set; }
    public string SlaName { get; set; } = string.Empty;
    public string BreachType { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public DateTime TargetTime { get; set; }
    public double HoursOverdue { get; set; }
    public string ActionTaken { get; set; } = string.Empty;
    public int? EscalationLevelTriggered { get; set; }
    public Guid? EscalatedToUserId { get; set; }
    public string? EscalatedToUserName { get; set; }
    public bool NotificationsSent { get; set; }
    public string? NotificationDetails { get; set; }
    public bool IsAcknowledged { get; set; }
    public Guid? AcknowledgedBy { get; set; }
    public string? AcknowledgedByName { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
}

/// <summary>
/// Request DTO for acknowledging SLA breach
/// </summary>
public class AcknowledgeSlaBreachDto
{
    /// <summary>
    /// Notes about the acknowledgment
    /// </summary>
    [StringLength(500, ErrorMessage = "Notes must not exceed 500 characters")]
    public string? Notes { get; set; }
}

#endregion

#region SLA Status DTOs

/// <summary>
/// SLA status for a complaint
/// </summary>
public class ComplaintSlaStatusDto
{
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public Guid? ApplicableSlaId { get; set; }
    public string? ApplicableSlaName { get; set; }

    // First Response SLA
    public bool HasFirstResponse { get; set; }
    public DateTime? FirstResponseTarget { get; set; }
    public DateTime? FirstResponseActual { get; set; }
    public string FirstResponseStatus { get; set; } = string.Empty; // OnTrack, Warning, Breached, Met
    public double? FirstResponseRemainingHours { get; set; }

    // Resolution SLA
    public DateTime? ResolutionTarget { get; set; }
    public DateTime? ResolutionActual { get; set; }
    public string ResolutionStatus { get; set; } = string.Empty; // OnTrack, Warning, Breached, Met
    public double? ResolutionRemainingHours { get; set; }

    // Overall
    public bool IsBreached { get; set; }
    public bool IsAtRisk { get; set; }
    public int EscalationLevel { get; set; }
    public List<SlaBreachEventDto> BreachHistory { get; set; } = [];
}

/// <summary>
/// SLA dashboard metrics
/// </summary>
public class SlaDashboardDto
{
    public Guid SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public DateTime? PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }

    // Overall metrics
    public int TotalComplaints { get; set; }
    public int WithinSla { get; set; }
    public int SlaBreached { get; set; }
    public int AtRisk { get; set; }
    public double SlaComplianceRate { get; set; }

    // First response metrics
    public double FirstResponseComplianceRate { get; set; }
    public double AverageFirstResponseHours { get; set; }

    // Resolution metrics
    public double ResolutionComplianceRate { get; set; }
    public double AverageResolutionHours { get; set; }

    // Escalation metrics
    public int EscalatedCount { get; set; }
    public int Level1Escalations { get; set; }
    public int Level2Escalations { get; set; }
    public int Level3Escalations { get; set; }

    // By urgency
    public Dictionary<string, SlaUrgencyMetricsDto> ByUrgency { get; set; } = new();

    // By category
    public List<SlaCategoryMetricsDto> ByCategory { get; set; } = [];

    // Current breaches/at risk
    public List<ComplaintSlaStatusDto> CurrentBreaches { get; set; } = [];
    public List<ComplaintSlaStatusDto> CurrentAtRisk { get; set; } = [];
}

/// <summary>
/// SLA metrics by urgency
/// </summary>
public class SlaUrgencyMetricsDto
{
    public string Urgency { get; set; } = string.Empty;
    public int TotalCount { get; set; }
    public int WithinSla { get; set; }
    public int Breached { get; set; }
    public double ComplianceRate { get; set; }
    public double AverageResolutionHours { get; set; }
}

/// <summary>
/// SLA metrics by category
/// </summary>
public class SlaCategoryMetricsDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int TotalCount { get; set; }
    public int WithinSla { get; set; }
    public int Breached { get; set; }
    public double ComplianceRate { get; set; }
    public double AverageResolutionHours { get; set; }
    public int SlaTargetHours { get; set; }
}

#endregion

#region SLA Escalation DTOs

/// <summary>
/// Request for manual escalation
/// </summary>
public class ManualEscalationDto
{
    /// <summary>
    /// Target escalation level (1-3)
    /// </summary>
    [Required(ErrorMessage = "Escalation level is required")]
    [Range(1, 3, ErrorMessage = "Escalation level must be between 1 and 3")]
    public int EscalationLevel { get; set; }

    /// <summary>
    /// Reason for manual escalation
    /// </summary>
    [Required(ErrorMessage = "Reason is required")]
    [StringLength(500, MinimumLength = 10, ErrorMessage = "Reason must be between 10 and 500 characters")]
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Override escalation target user
    /// </summary>
    public Guid? EscalateToUserId { get; set; }

    /// <summary>
    /// Send notification
    /// </summary>
    public bool SendNotification { get; set; } = true;
}

/// <summary>
/// Response for escalation action
/// </summary>
public class EscalationResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public int PreviousLevel { get; set; }
    public int NewLevel { get; set; }
    public Guid? EscalatedToUserId { get; set; }
    public string? EscalatedToUserName { get; set; }
    public DateTime EscalatedAt { get; set; }
    public bool NotificationSent { get; set; }
}

#endregion
