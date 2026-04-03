using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.BillingReport;

#region Query DTOs

/// <summary>
/// Query parameters for billing report generation
/// </summary>
public class BillingReportQueryDto
{
    /// <summary>
    /// Start date for the report period (required)
    /// </summary>
    [Required]
    public DateTime FromDate { get; set; }

    /// <summary>
    /// End date for the report period (required)
    /// </summary>
    [Required]
    public DateTime ToDate { get; set; }

    /// <summary>
    /// Filter by specific building
    /// </summary>
    public Guid? BuildingId { get; set; }

    /// <summary>
    /// Filter by specific wing
    /// </summary>
    public Guid? WingId { get; set; }

    /// <summary>
    /// Filter by specific unit
    /// </summary>
    public Guid? UnitId { get; set; }

    /// <summary>
    /// Filter by bill status (Pending, Paid, Overdue, Cancelled)
    /// </summary>
    public string? Status { get; set; }

    /// <summary>
    /// Filter by bill type (Maintenance, Penalty, Other)
    /// </summary>
    public string? BillType { get; set; }

    /// <summary>
    /// Filter by floor number
    /// </summary>
    public int? Floor { get; set; }

    /// <summary>
    /// Filter by unit type (1BHK, 2BHK, etc.)
    /// </summary>
    public string? UnitType { get; set; }

    /// <summary>
    /// Include only overdue bills
    /// </summary>
    public bool? OverdueOnly { get; set; }

    /// <summary>
    /// Include detailed line items
    /// </summary>
    public bool IncludeLineItems { get; set; } = true;

    /// <summary>
    /// Include building-wise breakdown
    /// </summary>
    public bool IncludeBuildingBreakdown { get; set; } = true;

    /// <summary>
    /// Include monthly trends
    /// </summary>
    public bool IncludeTrends { get; set; } = true;

    /// <summary>
    /// Page number for paginated results
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size for paginated results
    /// </summary>
    public int PageSize { get; set; } = 50;

    /// <summary>
    /// Sort field (BillNumber, UnitNumber, Amount, DueDate, Status, GeneratedAt)
    /// </summary>
    public string SortBy { get; set; } = "GeneratedAt";

    /// <summary>
    /// Sort direction (asc, desc)
    /// </summary>
    public string SortDirection { get; set; } = "desc";
}

/// <summary>
/// Request for exporting billing report
/// </summary>
public class BillingReportExportRequestDto
{
    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }

    public Guid? BuildingId { get; set; }

    public Guid? WingId { get; set; }

    public Guid? UnitId { get; set; }

    public string? Status { get; set; }

    public string? BillType { get; set; }

    /// <summary>
    /// Export format: xlsx, pdf, csv
    /// </summary>
    [Required]
    public string Format { get; set; } = "xlsx";

    /// <summary>
    /// Include summary section in export
    /// </summary>
    public bool IncludeSummary { get; set; } = true;

    /// <summary>
    /// Include charts in PDF export
    /// </summary>
    public bool IncludeCharts { get; set; } = true;

    /// <summary>
    /// Include building-wise breakdown
    /// </summary>
    public bool IncludeBuildingBreakdown { get; set; } = true;

    /// <summary>
    /// Include detailed line items
    /// </summary>
    public bool IncludeLineItems { get; set; } = true;

    /// <summary>
    /// Include aging analysis
    /// </summary>
    public bool IncludeAgingAnalysis { get; set; } = true;
}

#endregion

#region Response DTOs

/// <summary>
/// Complete billing report response
/// </summary>
public class BillingReportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public BillingReportDto? Report { get; set; }
}

/// <summary>
/// Main billing report DTO
/// </summary>
public class BillingReportDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string ReportPeriod { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }

    /// <summary>
    /// Overall billing summary
    /// </summary>
    public BillingSummaryDto Summary { get; set; } = new();

    /// <summary>
    /// Status-wise breakdown
    /// </summary>
    public BillingStatusBreakdownDto StatusBreakdown { get; set; } = new();

    /// <summary>
    /// Bill type-wise breakdown
    /// </summary>
    public BillingTypeBreakdownDto TypeBreakdown { get; set; } = new();

    /// <summary>
    /// Building-wise breakdown
    /// </summary>
    public List<BuildingBillingDto> BuildingBreakdown { get; set; } = [];

    /// <summary>
    /// Monthly billing trends
    /// </summary>
    public List<MonthlyBillingTrendDto> MonthlyTrends { get; set; } = [];

    /// <summary>
    /// Aging analysis for outstanding bills
    /// </summary>
    public AgingAnalysisDto AgingAnalysis { get; set; } = new();

    /// <summary>
    /// Top defaulters list
    /// </summary>
    public List<DefaulterDto> TopDefaulters { get; set; } = [];

    /// <summary>
    /// Detailed bill line items
    /// </summary>
    public List<BillingLineItemDto> LineItems { get; set; } = [];

    /// <summary>
    /// Pagination info
    /// </summary>
    public PaginationInfoDto Pagination { get; set; } = new();
}

/// <summary>
/// Overall billing summary
/// </summary>
public class BillingSummaryDto
{
    // Bill counts
    public int TotalBills { get; set; }
    public int PaidBills { get; set; }
    public int PendingBills { get; set; }
    public int OverdueBills { get; set; }
    public int CancelledBills { get; set; }

    // Amount summary
    public decimal TotalBilledAmount { get; set; }
    public decimal TotalCollectedAmount { get; set; }
    public decimal TotalOutstandingAmount { get; set; }
    public decimal TotalLateFeeAmount { get; set; }
    public decimal TotalCancelledAmount { get; set; }

    // Rates
    public decimal CollectionRate { get; set; }
    public decimal OutstandingRate { get; set; }
    public decimal OverdueRate { get; set; }

    // Averages
    public decimal AverageBillAmount { get; set; }
    public decimal AverageCollectionPerUnit { get; set; }

    // Unit coverage
    public int TotalUnitsWithBills { get; set; }
    public int UnitsFullyPaid { get; set; }
    public int UnitsPartiallyPaid { get; set; }
    public int UnitsNotPaid { get; set; }

    // Period comparison
    public decimal PreviousPeriodCollected { get; set; }
    public decimal CollectionGrowthRate { get; set; }
}

/// <summary>
/// Status-wise billing breakdown
/// </summary>
public class BillingStatusBreakdownDto
{
    public BillingStatusItemDto Paid { get; set; } = new();
    public BillingStatusItemDto Pending { get; set; } = new();
    public BillingStatusItemDto Overdue { get; set; } = new();
    public BillingStatusItemDto Cancelled { get; set; } = new();
}

/// <summary>
/// Single status item
/// </summary>
public class BillingStatusItemDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Bill type-wise breakdown
/// </summary>
public class BillingTypeBreakdownDto
{
    public List<BillingTypeItemDto> Items { get; set; } = [];
}

/// <summary>
/// Single bill type item
/// </summary>
public class BillingTypeItemDto
{
    public string BillType { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Building-wise billing breakdown
/// </summary>
public class BuildingBillingDto
{
    public Guid BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public int TotalUnits { get; set; }
    public int UnitsWithBills { get; set; }

    // Bill counts
    public int TotalBills { get; set; }
    public int PaidBills { get; set; }
    public int PendingBills { get; set; }
    public int OverdueBills { get; set; }

    // Amounts
    public decimal TotalBilledAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public decimal LateFeeAmount { get; set; }

    // Rates
    public decimal CollectionRate { get; set; }

    /// <summary>
    /// Wing-wise breakdown within building
    /// </summary>
    public List<WingBillingDto> Wings { get; set; } = [];
}

/// <summary>
/// Wing-wise billing breakdown
/// </summary>
public class WingBillingDto
{
    public Guid WingId { get; set; }
    public string WingName { get; set; } = string.Empty;
    public int TotalUnits { get; set; }
    public int TotalBills { get; set; }
    public int PaidBills { get; set; }
    public decimal TotalBilledAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public decimal CollectionRate { get; set; }
}

/// <summary>
/// Monthly billing trend
/// </summary>
public class MonthlyBillingTrendDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;

    // Counts
    public int BillsGenerated { get; set; }
    public int BillsPaid { get; set; }
    public int BillsOverdue { get; set; }

    // Amounts
    public decimal BilledAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public decimal LateFeeAmount { get; set; }

    // Rates
    public decimal CollectionRate { get; set; }

    // Growth
    public decimal? GrowthFromPreviousMonth { get; set; }
}

/// <summary>
/// Aging analysis for outstanding bills
/// </summary>
public class AgingAnalysisDto
{
    public AgingBucketDto Current { get; set; } = new(); // 0-30 days
    public AgingBucketDto Days30To60 { get; set; } = new();
    public AgingBucketDto Days60To90 { get; set; } = new();
    public AgingBucketDto Days90To180 { get; set; } = new();
    public AgingBucketDto Over180Days { get; set; } = new();

    public decimal TotalOutstanding { get; set; }
    public int TotalBillsOutstanding { get; set; }
    public decimal AverageAgeDays { get; set; }
}

/// <summary>
/// Single aging bucket
/// </summary>
public class AgingBucketDto
{
    public string Label { get; set; } = string.Empty;
    public int MinDays { get; set; }
    public int MaxDays { get; set; }
    public int BillCount { get; set; }
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Defaulter information
/// </summary>
public class DefaulterDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public int Floor { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerPhone { get; set; }
    public string? OwnerEmail { get; set; }

    public int OutstandingBillCount { get; set; }
    public decimal TotalOutstandingAmount { get; set; }
    public decimal LateFeeAmount { get; set; }
    public int MaxOverdueDays { get; set; }
    public DateTime? OldestDueDate { get; set; }
    public string AgingCategory { get; set; } = string.Empty;
}

/// <summary>
/// Detailed bill line item
/// </summary>
public class BillingLineItemDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;

    // Unit info
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public int Floor { get; set; }
    public string? UnitType { get; set; }

    // Owner info
    public string? OwnerName { get; set; }
    public string? OwnerPhone { get; set; }

    // Bill details
    public string BillType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? LateFeeAmount { get; set; }
    public decimal TotalAmount { get; set; }

    // Dates
    public DateTime GeneratedAt { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? PaidAt { get; set; }

    // Payment info
    public decimal? PaidAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public int? DaysOverdue { get; set; }
    public string? PaymentMethod { get; set; }

    public string? Description { get; set; }
}

/// <summary>
/// Pagination information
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

#region Export Response DTOs

/// <summary>
/// Export response
/// </summary>
public class BillingReportExportResponseDto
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
/// Download response for direct file download
/// </summary>
public class BillingReportDownloadDto
{
    public byte[] Content { get; set; } = [];
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}

#endregion

#region Collection Summary DTOs

/// <summary>
/// Collection summary query
/// </summary>
public class CollectionSummaryQueryDto
{
    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }

    public Guid? BuildingId { get; set; }

    /// <summary>
    /// Group by: Day, Week, Month
    /// </summary>
    public string GroupBy { get; set; } = "Month";
}

/// <summary>
/// Collection summary response
/// </summary>
public class CollectionSummaryResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public CollectionSummaryDto? Summary { get; set; }
}

/// <summary>
/// Collection summary
/// </summary>
public class CollectionSummaryDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }

    // Totals
    public decimal TotalBilled { get; set; }
    public decimal TotalCollected { get; set; }
    public decimal TotalOutstanding { get; set; }
    public decimal TotalLateFees { get; set; }

    // Rates
    public decimal CollectionEfficiency { get; set; }

    // Breakdown
    public List<CollectionPeriodDto> Periods { get; set; } = [];

    // Payment method breakdown
    public List<PaymentMethodBreakdownDto> PaymentMethods { get; set; } = [];
}

/// <summary>
/// Collection for a specific period
/// </summary>
public class CollectionPeriodDto
{
    public string Period { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal BilledAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal CollectionRate { get; set; }
    public int PaymentCount { get; set; }
}

/// <summary>
/// Payment method breakdown
/// </summary>
public class PaymentMethodBreakdownDto
{
    public string PaymentMethod { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
}

#endregion

#region Outstanding Report DTOs

/// <summary>
/// Outstanding report query
/// </summary>
public class OutstandingReportQueryDto
{
    public Guid? BuildingId { get; set; }
    public Guid? WingId { get; set; }
    public int? MinDaysOverdue { get; set; }
    public decimal? MinAmount { get; set; }
    public string SortBy { get; set; } = "Amount";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// Outstanding report response
/// </summary>
public class OutstandingReportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public OutstandingReportDto? Report { get; set; }
}

/// <summary>
/// Outstanding report
/// </summary>
public class OutstandingReportDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }

    // Summary
    public decimal TotalOutstanding { get; set; }
    public int TotalUnitsWithOutstanding { get; set; }
    public decimal AverageOutstandingPerUnit { get; set; }

    // Aging
    public AgingAnalysisDto AgingAnalysis { get; set; } = new();

    // Line items
    public List<OutstandingLineItemDto> LineItems { get; set; } = [];

    // Pagination
    public PaginationInfoDto Pagination { get; set; } = new();
}

/// <summary>
/// Outstanding line item
/// </summary>
public class OutstandingLineItemDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public int Floor { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerPhone { get; set; }
    public string? OwnerEmail { get; set; }

    public int OutstandingBillCount { get; set; }
    public decimal PrincipalOutstanding { get; set; }
    public decimal LateFeeOutstanding { get; set; }
    public decimal TotalOutstanding { get; set; }
    public DateTime? OldestDueDate { get; set; }
    public int MaxDaysOverdue { get; set; }
    public string AgingCategory { get; set; } = string.Empty;

    // List of outstanding bills for this unit
    public List<OutstandingBillDto> Bills { get; set; } = [];
}

/// <summary>
/// Outstanding bill detail
/// </summary>
public class OutstandingBillDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public string BillType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? LateFee { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime DueDate { get; set; }
    public int DaysOverdue { get; set; }
}

#endregion
