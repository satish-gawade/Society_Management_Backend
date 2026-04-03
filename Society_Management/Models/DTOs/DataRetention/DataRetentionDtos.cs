using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.DataRetention;

#region Policy DTOs

/// <summary>
/// Create a new data retention policy
/// </summary>
public class CreateDataRetentionPolicyRequest
{
    public Guid? SocietyId { get; set; }

    [Required]
    [MaxLength(100)]
    public string PolicyName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(100)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Category: Financial, Compliance, Operational, Personal, Audit, Document
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = "Operational";

    /// <summary>
    /// Retention period in days
    /// </summary>
    [Range(1, 36500)]
    public int RetentionDays { get; set; }

    [MaxLength(200)]
    public string? RegulatoryReference { get; set; }

    /// <summary>
    /// Action: Delete, Archive, Anonymize
    /// </summary>
    [Required]
    [MaxLength(30)]
    public string ActionAfterRetention { get; set; } = "Archive";

    [MaxLength(500)]
    public string? ArchiveLocation { get; set; }

    public bool CreateBackupBeforeAction { get; set; } = true;

    [Range(0, 365)]
    public int NotificationDaysBeforeAction { get; set; } = 30;

    [MaxLength(1000)]
    public string? NotificationRecipients { get; set; }

    public string? FilterCriteria { get; set; }

    [MaxLength(100)]
    public string DateFieldName { get; set; } = "CreatedAt";

    [Range(1, 1000)]
    public int Priority { get; set; } = 100;
}

/// <summary>
/// Update an existing policy
/// </summary>
public class UpdateDataRetentionPolicyRequest
{
    [MaxLength(100)]
    public string? PolicyName { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(1, 36500)]
    public int? RetentionDays { get; set; }

    [MaxLength(200)]
    public string? RegulatoryReference { get; set; }

    [MaxLength(30)]
    public string? ActionAfterRetention { get; set; }

    [MaxLength(500)]
    public string? ArchiveLocation { get; set; }

    public bool? CreateBackupBeforeAction { get; set; }

    [Range(0, 365)]
    public int? NotificationDaysBeforeAction { get; set; }

    [MaxLength(1000)]
    public string? NotificationRecipients { get; set; }

    public string? FilterCriteria { get; set; }

    [MaxLength(100)]
    public string? DateFieldName { get; set; }

    [Range(1, 1000)]
    public int? Priority { get; set; }

    public bool? IsActive { get; set; }
}

/// <summary>
/// Policy response DTO
/// </summary>
public class DataRetentionPolicyResponse
{
    public Guid PolicyId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int RetentionDays { get; set; }
    public decimal RetentionYears { get; set; }
    public string? RegulatoryReference { get; set; }
    public string ActionAfterRetention { get; set; } = string.Empty;
    public string? ArchiveLocation { get; set; }
    public bool CreateBackupBeforeAction { get; set; }
    public int NotificationDaysBeforeAction { get; set; }
    public string? NotificationRecipients { get; set; }
    public string? FilterCriteria { get; set; }
    public string DateFieldName { get; set; } = string.Empty;
    public int Priority { get; set; }
    public bool IsActive { get; set; }
    public bool IsSystemDefault { get; set; }
    public DateTime? LastExecutedAt { get; set; }
    public int LastExecutionRecordCount { get; set; }
    public DateTime? NextScheduledExecution { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Query policies
/// </summary>
public class DataRetentionPolicyQuery
{
    public Guid? SocietyId { get; set; }
    public string? EntityType { get; set; }
    public string? Category { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsSystemDefault { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "Priority";
    public bool SortDescending { get; set; } = false;
}

/// <summary>
/// Policy list response
/// </summary>
public class DataRetentionPolicyListResponse
{
    public List<DataRetentionPolicyResponse> Policies { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

#endregion

#region Execution Log DTOs

/// <summary>
/// Execution log response
/// </summary>
public class DataRetentionExecutionLogResponse
{
    public Guid ExecutionId { get; set; }
    public Guid PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public TimeSpan? Duration { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TotalRecordsProcessed { get; set; }
    public int RecordsDeleted { get; set; }
    public int RecordsArchived { get; set; }
    public int RecordsAnonymized { get; set; }
    public int RecordsFailed { get; set; }
    public long BytesProcessed { get; set; }
    public string BytesProcessedFormatted { get; set; } = string.Empty;
    public string? BackupLocation { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ExecutionDetails { get; set; }
    public string? InitiatedByName { get; set; }
    public bool IsManualExecution { get; set; }
}

/// <summary>
/// Query execution logs
/// </summary>
public class ExecutionLogQuery
{
    public Guid? PolicyId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? Status { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool? IsManualExecution { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Execution log list response
/// </summary>
public class ExecutionLogListResponse
{
    public List<DataRetentionExecutionLogResponse> Logs { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public ExecutionSummary Summary { get; set; } = new();
}

/// <summary>
/// Execution summary statistics
/// </summary>
public class ExecutionSummary
{
    public int TotalExecutions { get; set; }
    public int SuccessfulExecutions { get; set; }
    public int FailedExecutions { get; set; }
    public int TotalRecordsProcessed { get; set; }
    public int TotalRecordsDeleted { get; set; }
    public int TotalRecordsArchived { get; set; }
    public long TotalBytesProcessed { get; set; }
}

#endregion

#region Blob Lifecycle DTOs

/// <summary>
/// Create blob lifecycle rule
/// </summary>
public class CreateBlobLifecycleRuleRequest
{
    public Guid? SocietyId { get; set; }

    [Required]
    [MaxLength(100)]
    public string RuleName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ContainerName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? BlobPrefix { get; set; }

    [Range(1, 36500)]
    public int? MoveToCoolAfterDays { get; set; }

    [Range(1, 36500)]
    public int? MoveToArchiveAfterDays { get; set; }

    [Range(1, 36500)]
    public int? DeleteAfterDays { get; set; }

    public bool EnableVersioning { get; set; } = true;

    [Range(1, 36500)]
    public int? DeleteVersionsAfterDays { get; set; }

    public bool EnableSoftDelete { get; set; } = true;

    [Range(1, 365)]
    public int SoftDeleteRetentionDays { get; set; } = 30;
}

/// <summary>
/// Update blob lifecycle rule
/// </summary>
public class UpdateBlobLifecycleRuleRequest
{
    [MaxLength(100)]
    public string? RuleName { get; set; }

    [MaxLength(500)]
    public string? BlobPrefix { get; set; }

    [Range(1, 36500)]
    public int? MoveToCoolAfterDays { get; set; }

    [Range(1, 36500)]
    public int? MoveToArchiveAfterDays { get; set; }

    [Range(1, 36500)]
    public int? DeleteAfterDays { get; set; }

    public bool? EnableVersioning { get; set; }

    [Range(1, 36500)]
    public int? DeleteVersionsAfterDays { get; set; }

    public bool? EnableSoftDelete { get; set; }

    [Range(1, 365)]
    public int? SoftDeleteRetentionDays { get; set; }

    public bool? IsActive { get; set; }
}

/// <summary>
/// Blob lifecycle rule response
/// </summary>
public class BlobLifecycleRuleResponse
{
    public Guid RuleId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public string ContainerName { get; set; } = string.Empty;
    public string? BlobPrefix { get; set; }
    public int? MoveToCoolAfterDays { get; set; }
    public int? MoveToArchiveAfterDays { get; set; }
    public int? DeleteAfterDays { get; set; }
    public bool EnableVersioning { get; set; }
    public int? DeleteVersionsAfterDays { get; set; }
    public bool EnableSoftDelete { get; set; }
    public int SoftDeleteRetentionDays { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

#endregion

#region Legal Hold DTOs

/// <summary>
/// Create legal hold request
/// </summary>
public class CreateDataRetentionHoldRequest
{
    public Guid? SocietyId { get; set; }

    [Required]
    [MaxLength(100)]
    public string HoldName { get; set; } = string.Empty;

    /// <summary>
    /// Hold type: Legal, Compliance, Investigation, Audit
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string HoldType { get; set; } = "Legal";

    [Required]
    [MaxLength(100)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Specific entity IDs to hold (JSON array)
    /// </summary>
    public string? EntityIds { get; set; }

    public string? FilterCriteria { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? CaseReference { get; set; }

    public DateTime? EndDate { get; set; }
}

/// <summary>
/// Release hold request
/// </summary>
public class ReleaseDataRetentionHoldRequest
{
    [Required]
    [MaxLength(500)]
    public string ReleaseReason { get; set; } = string.Empty;
}

/// <summary>
/// Hold response
/// </summary>
public class DataRetentionHoldResponse
{
    public Guid HoldId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public string HoldName { get; set; } = string.Empty;
    public string HoldType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityIds { get; set; }
    public int? EntityCount { get; set; }
    public string? FilterCriteria { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? CaseReference { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; }
    public string PlacedByName { get; set; } = string.Empty;
    public string? ReleasedByName { get; set; }
    public string? ReleaseReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public int DaysActive { get; set; }
}

/// <summary>
/// Query holds
/// </summary>
public class DataRetentionHoldQuery
{
    public Guid? SocietyId { get; set; }
    public string? HoldType { get; set; }
    public string? EntityType { get; set; }
    public bool? IsActive { get; set; }
    public string? CaseReference { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Hold list response
/// </summary>
public class DataRetentionHoldListResponse
{
    public List<DataRetentionHoldResponse> Holds { get; set; } = [];
    public int TotalCount { get; set; }
    public int ActiveCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

#endregion

#region Dashboard & Analytics DTOs

/// <summary>
/// Retention dashboard overview
/// </summary>
public class RetentionDashboardResponse
{
    public int TotalPolicies { get; set; }
    public int ActivePolicies { get; set; }
    public int ActiveHolds { get; set; }
    public int BlobLifecycleRules { get; set; }
    public RetentionCategorySummary CategorySummary { get; set; } = new();
    public List<UpcomingRetentionAction> UpcomingActions { get; set; } = [];
    public List<RecentExecutionSummary> RecentExecutions { get; set; } = [];
    public StorageAnalytics StorageAnalytics { get; set; } = new();
    public ComplianceStatus ComplianceStatus { get; set; } = new();
}

/// <summary>
/// Summary by category
/// </summary>
public class RetentionCategorySummary
{
    public int FinancialPolicies { get; set; }
    public int CompliancePolicies { get; set; }
    public int OperationalPolicies { get; set; }
    public int AuditPolicies { get; set; }
    public int PersonalDataPolicies { get; set; }
    public int DocumentPolicies { get; set; }
}

/// <summary>
/// Upcoming retention actions
/// </summary>
public class UpcomingRetentionAction
{
    public Guid PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public int EstimatedRecordCount { get; set; }
    public long EstimatedBytes { get; set; }
    public int DaysUntilAction { get; set; }
}

/// <summary>
/// Recent execution summary
/// </summary>
public class RecentExecutionSummary
{
    public Guid ExecutionId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public DateTime ExecutedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public int RecordsProcessed { get; set; }
}

/// <summary>
/// Storage analytics
/// </summary>
public class StorageAnalytics
{
    public long TotalStorageBytes { get; set; }
    public string TotalStorageFormatted { get; set; } = string.Empty;
    public long HotTierBytes { get; set; }
    public long CoolTierBytes { get; set; }
    public long ArchiveTierBytes { get; set; }
    public decimal EstimatedMonthlyCost { get; set; }
    public decimal PotentialSavings { get; set; }
}

/// <summary>
/// Compliance status
/// </summary>
public class ComplianceStatus
{
    public bool IsCompliant { get; set; }
    public int TotalRequirements { get; set; }
    public int MetRequirements { get; set; }
    public List<ComplianceIssue> Issues { get; set; } = [];
}

/// <summary>
/// Compliance issue
/// </summary>
public class ComplianceIssue
{
    public string Severity { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
}

#endregion

#region Manual Execution DTOs

/// <summary>
/// Manual execution request
/// </summary>
public class ManualExecutionRequest
{
    [Required]
    public Guid PolicyId { get; set; }

    /// <summary>
    /// Preview only, don't actually delete/archive
    /// </summary>
    public bool PreviewOnly { get; set; } = true;

    /// <summary>
    /// Maximum records to process (0 = no limit)
    /// </summary>
    [Range(0, 100000)]
    public int MaxRecords { get; set; } = 0;

    /// <summary>
    /// Custom date cutoff (override policy retention period)
    /// </summary>
    public DateTime? CustomCutoffDate { get; set; }
}

/// <summary>
/// Manual execution response
/// </summary>
public class ManualExecutionResponse
{
    public Guid ExecutionId { get; set; }
    public Guid PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public bool IsPreview { get; set; }
    public DateTime StartedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public int RecordsFound { get; set; }
    public int RecordsProcessed { get; set; }
    public long BytesProcessed { get; set; }
    public string? BackupLocation { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<RetentionPreviewRecord> PreviewRecords { get; set; } = [];
}

/// <summary>
/// Preview record for manual execution
/// </summary>
public class RetentionPreviewRecord
{
    public string EntityId { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public DateTime RecordDate { get; set; }
    public int AgeInDays { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Description { get; set; }
}

#endregion

#region Configuration DTOs

/// <summary>
/// Data retention settings from configuration
/// </summary>
public class DataRetentionSettings
{
    public bool EnableAutomaticEnforcement { get; set; } = true;
    public string EnforcementSchedule { get; set; } = "0 2 * * *"; // 2 AM daily
    public int BatchSize { get; set; } = 1000;
    public int MaxConcurrentPolicies { get; set; } = 3;
    public bool EnableNotifications { get; set; } = true;
    public string DefaultArchiveContainer { get; set; } = "retention-archive";
    public bool EnableAuditLogging { get; set; } = true;
    public DefaultRetentionPeriods DefaultPeriods { get; set; } = new();
}

/// <summary>
/// Default retention periods
/// </summary>
public class DefaultRetentionPeriods
{
    public int FinancialRecordsDays { get; set; } = 5475; // 15 years
    public int ComplianceRecordsDays { get; set; } = 5475; // 15 years
    public int AuditLogsDays { get; set; } = 2555; // 7 years
    public int OperationalRecordsDays { get; set; } = 1095; // 3 years
    public int VisitorRecordsDays { get; set; } = 730; // 2 years
    public int SessionDataDays { get; set; } = 90;
    public int TemporaryFilesDays { get; set; } = 7;
}

/// <summary>
/// Entity retention info
/// </summary>
public class EntityRetentionInfo
{
    public string EntityType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DefaultRetentionDays { get; set; }
    public string? RegulatoryRequirement { get; set; }
    public bool HasActivePolicy { get; set; }
    public DataRetentionPolicyResponse? ActivePolicy { get; set; }
    public bool IsOnHold { get; set; }
    public int TotalRecords { get; set; }
    public int RecordsEligibleForRetention { get; set; }
}

/// <summary>
/// Supported entity types for retention
/// </summary>
public class SupportedEntityTypesResponse
{
    public List<EntityRetentionInfo> EntityTypes { get; set; } = [];
}

#endregion

#region Report DTOs

/// <summary>
/// Retention compliance report request
/// </summary>
public class RetentionComplianceReportRequest
{
    public Guid? SocietyId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Category { get; set; }
    public bool IncludeDetails { get; set; } = true;
}

/// <summary>
/// Retention compliance report
/// </summary>
public class RetentionComplianceReport
{
    public DateTime GeneratedAt { get; set; }
    public DateTime ReportPeriodStart { get; set; }
    public DateTime ReportPeriodEnd { get; set; }
    public Guid? SocietyId { get; set; }
    public string? SocietyName { get; set; }
    public ComplianceOverview Overview { get; set; } = new();
    public List<PolicyComplianceDetail> PolicyDetails { get; set; } = [];
    public List<HoldSummary> ActiveHolds { get; set; } = [];
    public List<ExecutionHistory> ExecutionHistory { get; set; } = [];
    public List<string> Recommendations { get; set; } = [];
}

/// <summary>
/// Compliance overview
/// </summary>
public class ComplianceOverview
{
    public int TotalPolicies { get; set; }
    public int CompliantPolicies { get; set; }
    public int NonCompliantPolicies { get; set; }
    public decimal CompliancePercentage { get; set; }
    public int TotalExecutions { get; set; }
    public int SuccessfulExecutions { get; set; }
    public int FailedExecutions { get; set; }
    public long TotalRecordsProcessed { get; set; }
    public long TotalBytesReclaimed { get; set; }
}

/// <summary>
/// Policy compliance detail
/// </summary>
public class PolicyComplianceDetail
{
    public Guid PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int RetentionDays { get; set; }
    public bool IsCompliant { get; set; }
    public string ComplianceStatus { get; set; } = string.Empty;
    public DateTime? LastExecution { get; set; }
    public DateTime? NextScheduledExecution { get; set; }
    public int RecordsPendingAction { get; set; }
    public List<string> Issues { get; set; } = [];
}

/// <summary>
/// Hold summary for report
/// </summary>
public class HoldSummary
{
    public Guid HoldId { get; set; }
    public string HoldName { get; set; } = string.Empty;
    public string HoldType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int RecordsOnHold { get; set; }
    public DateTime StartDate { get; set; }
    public int DaysActive { get; set; }
}

/// <summary>
/// Execution history for report
/// </summary>
public class ExecutionHistory
{
    public DateTime ExecutedAt { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int RecordsProcessed { get; set; }
    public long BytesProcessed { get; set; }
}

#endregion
