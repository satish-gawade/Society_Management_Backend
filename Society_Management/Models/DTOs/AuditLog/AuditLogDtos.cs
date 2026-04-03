namespace Society_Management.Models.DTOs.AuditLog;

#region Query DTOs

/// <summary>
/// Query parameters for audit log search
/// </summary>
public class AuditLogQueryDto
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Guid? UserId { get; set; }
    public string? UserEmail { get; set; }
    public string? ActionType { get; set; }
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? HttpMethod { get; set; }
    public string? RequestPath { get; set; }
    public int? ResponseStatusCode { get; set; }
    public bool? IsSuccess { get; set; }
    public string? RiskLevel { get; set; }
    public string? Category { get; set; }
    public string? IpAddress { get; set; }
    public string? CorrelationId { get; set; }
    public bool? RequiresReview { get; set; }
    public string? ReviewStatus { get; set; }
    public string? SearchTerm { get; set; }
    public string? Tags { get; set; }
    public string? SortBy { get; set; } = "Timestamp";
    public string? SortOrder { get; set; } = "Desc";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// Request for reviewing audit logs
/// </summary>
public class AuditLogReviewRequestDto
{
    public List<Guid> AuditLogIds { get; set; } = [];
    public string ReviewStatus { get; set; } = "Reviewed";
    public string? ReviewNotes { get; set; }
}

/// <summary>
/// Request for exporting audit logs
/// </summary>
public class AuditLogExportRequestDto
{
    public string Format { get; set; } = "CSV";
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public AuditLogQueryDto? Filters { get; set; }
    public bool IncludeRequestBody { get; set; } = false;
    public bool IncludeResponseSummary { get; set; } = false;
    public bool IncludeChangeTracking { get; set; } = true;
    public List<string> Columns { get; set; } = [];
}

#endregion

#region Response DTOs

/// <summary>
/// Audit log entry response
/// </summary>
public class AuditLogDto
{
    public Guid AuditLogId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }
    public string? UserRole { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string HttpMethod { get; set; } = string.Empty;
    public string RequestPath { get; set; } = string.Empty;
    public string? QueryString { get; set; }
    public int? ResponseStatusCode { get; set; }
    public long DurationMs { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceType { get; set; }
    public string? ClientName { get; set; }
    public string? OperatingSystem { get; set; }
    public string? CorrelationId { get; set; }
    public string? GeoLocation { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public string RiskLevel { get; set; } = "Low";
    public bool RequiresReview { get; set; }
    public string? ReviewStatus { get; set; }
    public string? ReviewedByName { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNotes { get; set; }
    public string Category { get; set; } = "General";
    public string? SubCategory { get; set; }
    public List<string> Tags { get; set; } = [];
    public DateTime Timestamp { get; set; }
}

/// <summary>
/// Detailed audit log with change tracking
/// </summary>
public class AuditLogDetailDto : AuditLogDto
{
    public string? RequestBody { get; set; }
    public string? ResponseSummary { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public List<string> ChangedProperties { get; set; } = [];
    public string? AdditionalData { get; set; }
    public string? ExceptionDetails { get; set; }
    public string? SessionId { get; set; }
    public string? ServerInstance { get; set; }
    public string? AppVersion { get; set; }
}

/// <summary>
/// Audit log search response
/// </summary>
public class AuditLogSearchResponseDto
{
    public List<AuditLogDto> Logs { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public AuditLogSummaryDto Summary { get; set; } = new();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Audit log summary statistics
/// </summary>
public class AuditLogSummaryDto
{
    public int TotalLogs { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public int HighRiskCount { get; set; }
    public int CriticalRiskCount { get; set; }
    public int PendingReviewCount { get; set; }
    public int UniqueUsers { get; set; }
    public int UniqueIpAddresses { get; set; }
    public decimal AverageResponseTimeMs { get; set; }
    public Dictionary<string, int> ByActionType { get; set; } = new();
    public Dictionary<string, int> ByCategory { get; set; } = new();
    public Dictionary<string, int> ByHttpMethod { get; set; } = new();
    public Dictionary<string, int> ByStatusCode { get; set; } = new();
    public DateTime? FirstLogTimestamp { get; set; }
    public DateTime? LastLogTimestamp { get; set; }
}

/// <summary>
/// User activity summary
/// </summary>
public class UserActivitySummaryDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public int TotalActions { get; set; }
    public int SuccessfulActions { get; set; }
    public int FailedActions { get; set; }
    public int HighRiskActions { get; set; }
    public DateTime? FirstActivity { get; set; }
    public DateTime? LastActivity { get; set; }
    public List<string> UniqueIpAddresses { get; set; } = [];
    public List<string> DeviceTypes { get; set; } = [];
    public Dictionary<string, int> ActionBreakdown { get; set; } = new();
    public List<AuditLogDto> RecentActions { get; set; } = [];
}

/// <summary>
/// Entity audit trail
/// </summary>
public class EntityAuditTrailDto
{
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public int TotalChanges { get; set; }
    public DateTime? CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAt { get; set; }
    public string? LastModifiedBy { get; set; }
    public List<EntityChangeDto> Changes { get; set; } = [];
}

/// <summary>
/// Entity change record
/// </summary>
public class EntityChangeDto
{
    public Guid AuditLogId { get; set; }
    public DateTime Timestamp { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }
    public string? IpAddress { get; set; }
    public List<PropertyChangeDto> PropertyChanges { get; set; } = [];
}

/// <summary>
/// Property change detail
/// </summary>
public class PropertyChangeDto
{
    public string PropertyName { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
}

/// <summary>
/// Security event summary
/// </summary>
public class SecurityEventSummaryDto
{
    public int FailedLoginAttempts { get; set; }
    public int SuspiciousActivities { get; set; }
    public int UnauthorizedAccessAttempts { get; set; }
    public int HighRiskActions { get; set; }
    public int CriticalRiskActions { get; set; }
    public int BulkDataExports { get; set; }
    public int ConfigurationChanges { get; set; }
    public int PrivilegeEscalations { get; set; }
    public List<SecurityAlertDto> RecentAlerts { get; set; } = [];
    public List<SuspiciousIpDto> SuspiciousIps { get; set; } = [];
    public List<AuditLogDto> CriticalEvents { get; set; } = [];
}

/// <summary>
/// Security alert
/// </summary>
public class SecurityAlertDto
{
    public Guid AlertId { get; set; }
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = "Warning";
    public string Message { get; set; } = string.Empty;
    public int AffectedCount { get; set; }
    public DateTime DetectedAt { get; set; }
    public string? RecommendedAction { get; set; }
    public bool IsResolved { get; set; }
}

/// <summary>
/// Suspicious IP address
/// </summary>
public class SuspiciousIpDto
{
    public string IpAddress { get; set; } = string.Empty;
    public int FailedAttempts { get; set; }
    public int TotalRequests { get; set; }
    public List<string> AssociatedUsers { get; set; } = [];
    public string? GeoLocation { get; set; }
    public DateTime FirstSeen { get; set; }
    public DateTime LastSeen { get; set; }
    public string RiskLevel { get; set; } = "Medium";
}

/// <summary>
/// Audit log analytics
/// </summary>
public class AuditLogAnalyticsDto
{
    public List<HourlyActivityDto> HourlyActivity { get; set; } = [];
    public List<DailyActivityDto> DailyActivity { get; set; } = [];
    public List<TopEndpointDto> TopEndpoints { get; set; } = [];
    public List<TopUserDto> TopUsers { get; set; } = [];
    public List<ErrorBreakdownDto> ErrorBreakdown { get; set; } = [];
    public PerformanceMetricsDto PerformanceMetrics { get; set; } = new();
}

/// <summary>
/// Hourly activity
/// </summary>
public class HourlyActivityDto
{
    public int Hour { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    public int TotalRequests { get; set; }
    public int SuccessfulRequests { get; set; }
    public int FailedRequests { get; set; }
    public decimal AverageResponseTimeMs { get; set; }
}

/// <summary>
/// Daily activity
/// </summary>
public class DailyActivityDto
{
    public DateTime Date { get; set; }
    public string DayName { get; set; } = string.Empty;
    public int TotalRequests { get; set; }
    public int UniqueUsers { get; set; }
    public int SuccessRate { get; set; }
    public decimal AverageResponseTimeMs { get; set; }
    public int HighRiskEvents { get; set; }
}

/// <summary>
/// Top endpoint statistics
/// </summary>
public class TopEndpointDto
{
    public string Endpoint { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = string.Empty;
    public int RequestCount { get; set; }
    public decimal AverageResponseTimeMs { get; set; }
    public int ErrorCount { get; set; }
    public decimal ErrorRate { get; set; }
}

/// <summary>
/// Top user activity
/// </summary>
public class TopUserDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public int ActionCount { get; set; }
    public int UniqueEndpoints { get; set; }
    public string MostCommonAction { get; set; } = string.Empty;
}

/// <summary>
/// Error breakdown
/// </summary>
public class ErrorBreakdownDto
{
    public int StatusCode { get; set; }
    public string StatusDescription { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
    public string? MostCommonEndpoint { get; set; }
}

/// <summary>
/// Performance metrics
/// </summary>
public class PerformanceMetricsDto
{
    public decimal AverageResponseTimeMs { get; set; }
    public decimal MedianResponseTimeMs { get; set; }
    public decimal P95ResponseTimeMs { get; set; }
    public decimal P99ResponseTimeMs { get; set; }
    public int RequestsUnder100Ms { get; set; }
    public int RequestsUnder500Ms { get; set; }
    public int RequestsOver1000Ms { get; set; }
    public int SlowRequestsCount { get; set; }
}

#endregion

#region Export DTOs

/// <summary>
/// Export response
/// </summary>
public class AuditLogExportResponseDto
{
    public Guid ExportId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public int RecordCount { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public string DateRange { get; set; } = string.Empty;
}

/// <summary>
/// Download response
/// </summary>
public class AuditLogDownloadDto
{
    public byte[] FileContent { get; set; } = [];
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}

#endregion

#region Configuration DTOs

/// <summary>
/// Audit log settings
/// </summary>
public class AuditLogSettingsDto
{
    public bool IsEnabled { get; set; } = true;
    public bool LogRequestBody { get; set; } = false;
    public bool LogResponseBody { get; set; } = false;
    public bool LogQueryStrings { get; set; } = true;
    public List<string> ExcludedPaths { get; set; } = [];
    public List<string> ExcludedHttpMethods { get; set; } = [];
    public List<string> SensitiveFields { get; set; } = [];
    public int MaxRequestBodyLength { get; set; } = 10000;
    public int MaxResponseBodyLength { get; set; } = 5000;
    public int RetentionDays { get; set; } = 365;
    public bool EnableAppInsights { get; set; } = true;
    public bool EnableAlerts { get; set; } = true;
}

/// <summary>
/// Alert configuration
/// </summary>
public class AuditAlertConfigDto
{
    public Guid AlertId { get; set; }
    public string AlertName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ConditionType { get; set; } = string.Empty;
    public string? ConditionValue { get; set; }
    public int? ThresholdCount { get; set; }
    public int? TimeWindowMinutes { get; set; }
    public string Severity { get; set; } = "Warning";
    public List<string> NotificationChannels { get; set; } = [];
    public List<string> EmailRecipients { get; set; } = [];
    public string? WebhookUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastTriggeredAt { get; set; }
    public int TriggerCount { get; set; }
}

/// <summary>
/// Create/Update alert request
/// </summary>
public class CreateAuditAlertDto
{
    public string AlertName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ConditionType { get; set; } = string.Empty;
    public string? ConditionValue { get; set; }
    public int? ThresholdCount { get; set; }
    public int? TimeWindowMinutes { get; set; }
    public string Severity { get; set; } = "Warning";
    public List<string> NotificationChannels { get; set; } = ["Email"];
    public List<string> EmailRecipients { get; set; } = [];
    public string? WebhookUrl { get; set; }
}

#endregion
