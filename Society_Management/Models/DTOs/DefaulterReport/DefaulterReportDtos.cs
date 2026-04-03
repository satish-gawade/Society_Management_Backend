using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.DefaulterReport;

#region Query DTOs

/// <summary>
/// Query parameters for defaulter report
/// </summary>
public class DefaulterReportQueryDto
{
    /// <summary>
    /// Filter by specific building
    /// </summary>
    public Guid? BuildingId { get; set; }

    /// <summary>
    /// Filter by specific wing
    /// </summary>
    public Guid? WingId { get; set; }

    /// <summary>
    /// Filter by floor
    /// </summary>
    public int? Floor { get; set; }

    /// <summary>
    /// Minimum outstanding amount filter
    /// </summary>
    public decimal? MinOutstandingAmount { get; set; }

    /// <summary>
    /// Minimum days overdue filter
    /// </summary>
    public int? MinDaysOverdue { get; set; }

    /// <summary>
    /// Filter by aging bucket: Current, 1-30, 31-60, 61-90, 91-180, Over180
    /// </summary>
    public string? AgingBucket { get; set; }

    /// <summary>
    /// Include only chronic defaulters (3+ overdue bills)
    /// </summary>
    public bool? ChronicDefaultersOnly { get; set; }

    /// <summary>
    /// Include contact details
    /// </summary>
    public bool IncludeContactDetails { get; set; } = true;

    /// <summary>
    /// Include bill details for each defaulter
    /// </summary>
    public bool IncludeBillDetails { get; set; } = true;

    /// <summary>
    /// Include payment history
    /// </summary>
    public bool IncludePaymentHistory { get; set; } = false;

    /// <summary>
    /// Sort by: OutstandingAmount, DaysOverdue, UnitNumber, BillCount
    /// </summary>
    public string SortBy { get; set; } = "OutstandingAmount";

    /// <summary>
    /// Sort direction: asc, desc
    /// </summary>
    public string SortDirection { get; set; } = "desc";

    /// <summary>
    /// Page number
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size
    /// </summary>
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// Export request for defaulter report
/// </summary>
public class DefaulterReportExportRequestDto
{
    public Guid? BuildingId { get; set; }
    public Guid? WingId { get; set; }
    public decimal? MinOutstandingAmount { get; set; }
    public int? MinDaysOverdue { get; set; }
    public string? AgingBucket { get; set; }

    /// <summary>
    /// Export format: xlsx, pdf, csv
    /// </summary>
    [Required]
    public string Format { get; set; } = "xlsx";

    public bool IncludeSummary { get; set; } = true;
    public bool IncludeAgingAnalysis { get; set; } = true;
    public bool IncludeContactDetails { get; set; } = true;
    public bool IncludeBillDetails { get; set; } = false;
}

#endregion

#region Response DTOs

/// <summary>
/// Defaulter report response
/// </summary>
public class DefaulterReportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public DefaulterReportDto? Report { get; set; }
}

/// <summary>
/// Main defaulter report
/// </summary>
public class DefaulterReportDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public string ReportTitle { get; set; } = "Defaulter Report";

    /// <summary>
    /// Overall summary
    /// </summary>
    public DefaulterSummaryDto Summary { get; set; } = new();

    /// <summary>
    /// Aging analysis
    /// </summary>
    public DefaulterAgingAnalysisDto AgingAnalysis { get; set; } = new();

    /// <summary>
    /// Building-wise breakdown
    /// </summary>
    public List<BuildingDefaulterSummaryDto> BuildingBreakdown { get; set; } = [];

    /// <summary>
    /// Defaulter list
    /// </summary>
    public List<DefaulterDetailDto> Defaulters { get; set; } = [];

    /// <summary>
    /// Chronic defaulters (repeated defaulters)
    /// </summary>
    public List<ChronicDefaulterDto> ChronicDefaulters { get; set; } = [];

    /// <summary>
    /// Pagination info
    /// </summary>
    public PaginationInfoDto Pagination { get; set; } = new();

    /// <summary>
    /// Collection priority recommendations
    /// </summary>
    public List<CollectionPriorityDto> CollectionPriorities { get; set; } = [];
}

/// <summary>
/// Defaulter summary
/// </summary>
public class DefaulterSummaryDto
{
    // Counts
    public int TotalDefaulters { get; set; }
    public int TotalUnitsInSociety { get; set; }
    public decimal DefaulterPercentage { get; set; }

    // Outstanding amounts
    public decimal TotalOutstandingAmount { get; set; }
    public decimal TotalPrincipalOutstanding { get; set; }
    public decimal TotalLateFeeOutstanding { get; set; }

    // Bills
    public int TotalOverdueBills { get; set; }
    public decimal AverageOutstandingPerDefaulter { get; set; }
    public decimal AverageDaysOverdue { get; set; }

    // Risk categories
    public int HighRiskDefaulters { get; set; }      // > 90 days or > 50K
    public int MediumRiskDefaulters { get; set; }    // 31-90 days or 10K-50K
    public int LowRiskDefaulters { get; set; }       // < 30 days and < 10K

    // Trends
    public decimal? OutstandingChangeFromLastMonth { get; set; }
    public int? NewDefaultersThisMonth { get; set; }
    public int? ResolvedDefaultersThisMonth { get; set; }
}

/// <summary>
/// Aging analysis for defaulters
/// </summary>
public class DefaulterAgingAnalysisDto
{
    public AgingBucketDetailDto Current { get; set; } = new();      // Not yet due
    public AgingBucketDetailDto Days1To30 { get; set; } = new();    // 1-30 days overdue
    public AgingBucketDetailDto Days31To60 { get; set; } = new();   // 31-60 days
    public AgingBucketDetailDto Days61To90 { get; set; } = new();   // 61-90 days
    public AgingBucketDetailDto Days91To180 { get; set; } = new();  // 91-180 days
    public AgingBucketDetailDto Over180Days { get; set; } = new();  // 180+ days

    public decimal TotalOutstanding { get; set; }
    public decimal WeightedAverageDaysOverdue { get; set; }
}

/// <summary>
/// Aging bucket detail
/// </summary>
public class AgingBucketDetailDto
{
    public string BucketName { get; set; } = string.Empty;
    public int MinDays { get; set; }
    public int MaxDays { get; set; }
    public int UnitCount { get; set; }
    public int BillCount { get; set; }
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
    public string RiskLevel { get; set; } = string.Empty; // Low, Medium, High, Critical
}

/// <summary>
/// Building-wise defaulter summary
/// </summary>
public class BuildingDefaulterSummaryDto
{
    public Guid BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public int TotalUnits { get; set; }
    public int DefaulterUnits { get; set; }
    public decimal DefaulterPercentage { get; set; }
    public decimal TotalOutstanding { get; set; }
    public int OverdueBillCount { get; set; }
    public decimal AverageDaysOverdue { get; set; }

    /// <summary>
    /// Wing-wise breakdown
    /// </summary>
    public List<WingDefaulterSummaryDto> Wings { get; set; } = [];
}

/// <summary>
/// Wing-wise defaulter summary
/// </summary>
public class WingDefaulterSummaryDto
{
    public Guid WingId { get; set; }
    public string WingName { get; set; } = string.Empty;
    public int TotalUnits { get; set; }
    public int DefaulterUnits { get; set; }
    public decimal TotalOutstanding { get; set; }
}

/// <summary>
/// Detailed defaulter information
/// </summary>
public class DefaulterDetailDto
{
    // Unit info
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public int Floor { get; set; }
    public string? UnitType { get; set; }

    // Owner/Resident info
    public Guid? OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerPhone { get; set; }
    public string? OwnerEmail { get; set; }
    public string? TenantName { get; set; }
    public string? TenantPhone { get; set; }

    // Outstanding summary
    public int OverdueBillCount { get; set; }
    public decimal PrincipalOutstanding { get; set; }
    public decimal LateFeeOutstanding { get; set; }
    public decimal TotalOutstanding { get; set; }

    // Aging info
    public DateTime? OldestDueDate { get; set; }
    public int MaxDaysOverdue { get; set; }
    public string AgingCategory { get; set; } = string.Empty;
    public string RiskLevel { get; set; } = string.Empty;

    // Payment behavior
    public DateTime? LastPaymentDate { get; set; }
    public decimal? LastPaymentAmount { get; set; }
    public int MonthsSinceLastPayment { get; set; }
    public bool IsChronicDefaulter { get; set; }

    // Bill details (if requested)
    public List<OverdueBillDetailDto> OverdueBills { get; set; } = [];

    // Notes/Tags
    public string? Notes { get; set; }
    public List<string> Tags { get; set; } = [];
}

/// <summary>
/// Overdue bill detail
/// </summary>
public class OverdueBillDetailDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public string BillType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public decimal? LateFee { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime GeneratedDate { get; set; }
    public DateTime DueDate { get; set; }
    public int DaysOverdue { get; set; }
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Chronic defaulter (repeated defaults)
/// </summary>
public class ChronicDefaulterDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerPhone { get; set; }

    public int TotalDefaultInstances { get; set; }
    public int ConsecutiveDefaultMonths { get; set; }
    public decimal TotalOutstanding { get; set; }
    public decimal TotalPaidLate { get; set; }
    public decimal TotalLateFeesPaid { get; set; }
    public DateTime FirstDefaultDate { get; set; }
    public string DefaultPattern { get; set; } = string.Empty; // Regular, Sporadic, Increasing

    public string RecommendedAction { get; set; } = string.Empty;
}

/// <summary>
/// Collection priority recommendation
/// </summary>
public class CollectionPriorityDto
{
    public int Priority { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int UnitCount { get; set; }
    public decimal TotalAmount { get; set; }
    public string RecommendedAction { get; set; } = string.Empty;
    public string ExpectedRecoveryRate { get; set; } = string.Empty;
}

/// <summary>
/// Pagination info
/// </summary>
public class PaginationInfoDto
{
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }
}

#endregion

#region Export DTOs

/// <summary>
/// Export response
/// </summary>
public class DefaulterReportExportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeBytes { get; set; }
    public DateTime GeneratedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

/// <summary>
/// Download response
/// </summary>
public class DefaulterReportDownloadDto
{
    public byte[] Content { get; set; } = [];
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}

#endregion

#region Communication DTOs

/// <summary>
/// Send reminder request
/// </summary>
public class SendDefaulterReminderDto
{
    /// <summary>
    /// Send to specific unit IDs, or all defaulters if empty
    /// </summary>
    public List<Guid>? UnitIds { get; set; }

    /// <summary>
    /// Filter by minimum outstanding amount
    /// </summary>
    public decimal? MinOutstandingAmount { get; set; }

    /// <summary>
    /// Filter by minimum days overdue
    /// </summary>
    public int? MinDaysOverdue { get; set; }

    /// <summary>
    /// Communication channels: Email, SMS, Both
    /// </summary>
    [Required]
    public string Channel { get; set; } = "Both";

    /// <summary>
    /// Custom message (optional)
    /// </summary>
    public string? CustomMessage { get; set; }

    /// <summary>
    /// Include payment link
    /// </summary>
    public bool IncludePaymentLink { get; set; } = true;
}

/// <summary>
/// Reminder response
/// </summary>
public class SendReminderResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalTargeted { get; set; }
    public int EmailsSent { get; set; }
    public int SmsSent { get; set; }
    public int Failed { get; set; }
    public List<ReminderResultDto> Results { get; set; } = [];
}

/// <summary>
/// Individual reminder result
/// </summary>
public class ReminderResultDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public bool EmailSent { get; set; }
    public bool SmsSent { get; set; }
    public string? Error { get; set; }
}

#endregion

#region Follow-up DTOs

/// <summary>
/// Follow-up action
/// </summary>
public class DefaulterFollowUpDto
{
    public Guid FollowUpId { get; set; }
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty; // Call, Visit, Notice, LegalNotice
    public string Status { get; set; } = string.Empty; // Pending, Completed, Escalated
    public DateTime ScheduledDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string? Notes { get; set; }
    public string? Outcome { get; set; }
    public Guid? AssignedTo { get; set; }
    public string? AssignedToName { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Create follow-up request
/// </summary>
public class CreateFollowUpDto
{
    [Required]
    public Guid UnitId { get; set; }

    [Required]
    public string ActionType { get; set; } = string.Empty;

    [Required]
    public DateTime ScheduledDate { get; set; }

    public string? Notes { get; set; }

    public Guid? AssignedTo { get; set; }
}

#endregion
