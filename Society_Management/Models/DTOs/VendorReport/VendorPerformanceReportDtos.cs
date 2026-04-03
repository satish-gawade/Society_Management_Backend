using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.VendorReport;

#region Query DTOs

/// <summary>
/// Query parameters for vendor performance report
/// </summary>
public class VendorPerformanceReportQueryDto
{
    /// <summary>
    /// Start date for performance period
    /// </summary>
    [Required]
    public DateTime FromDate { get; set; }

    /// <summary>
    /// End date for performance period
    /// </summary>
    [Required]
    public DateTime ToDate { get; set; }

    /// <summary>
    /// Filter by vendor category
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Filter by specific vendor
    /// </summary>
    public Guid? VendorId { get; set; }

    /// <summary>
    /// Filter by vendor status
    /// </summary>
    public string? Status { get; set; }

    /// <summary>
    /// Include only active vendors
    /// </summary>
    public bool? ActiveOnly { get; set; }

    /// <summary>
    /// Minimum rating filter (1-5)
    /// </summary>
    public decimal? MinRating { get; set; }

    /// <summary>
    /// Include detailed metrics
    /// </summary>
    public bool IncludeDetailedMetrics { get; set; } = true;

    /// <summary>
    /// Include category breakdown
    /// </summary>
    public bool IncludeCategoryBreakdown { get; set; } = true;

    /// <summary>
    /// Include rankings
    /// </summary>
    public bool IncludeRankings { get; set; } = true;

    /// <summary>
    /// Include trends
    /// </summary>
    public bool IncludeTrends { get; set; } = true;

    /// <summary>
    /// Sort by: Rating, CompletedJobs, Name, Category
    /// </summary>
    public string SortBy { get; set; } = "Rating";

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
/// Export request for vendor performance report
/// </summary>
public class VendorReportExportRequestDto
{
    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }

    public string? Category { get; set; }

    public Guid? VendorId { get; set; }

    /// <summary>
    /// Export format: xlsx, pdf, csv
    /// </summary>
    [Required]
    public string Format { get; set; } = "xlsx";

    public bool IncludeSummary { get; set; } = true;
    public bool IncludeDetailedMetrics { get; set; } = true;
    public bool IncludeCategoryBreakdown { get; set; } = true;
    public bool IncludeRankings { get; set; } = true;
}

#endregion

#region Response DTOs

/// <summary>
/// Vendor performance report response
/// </summary>
public class VendorPerformanceReportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public VendorPerformanceReportDto? Report { get; set; }
}

/// <summary>
/// Main vendor performance report
/// </summary>
public class VendorPerformanceReportDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string ReportPeriod { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }

    /// <summary>
    /// Overall summary
    /// </summary>
    public VendorPerformanceSummaryDto Summary { get; set; } = new();

    /// <summary>
    /// Category-wise breakdown
    /// </summary>
    public List<CategoryPerformanceDto> CategoryBreakdown { get; set; } = [];

    /// <summary>
    /// Individual vendor performance
    /// </summary>
    public List<VendorMetricsDto> VendorMetrics { get; set; } = [];

    /// <summary>
    /// Performance rankings
    /// </summary>
    public VendorRankingsDto Rankings { get; set; } = new();

    /// <summary>
    /// Monthly trends
    /// </summary>
    public List<MonthlyVendorTrendDto> MonthlyTrends { get; set; } = [];

    /// <summary>
    /// Top performers
    /// </summary>
    public List<TopPerformerDto> TopPerformers { get; set; } = [];

    /// <summary>
    /// Underperformers needing attention
    /// </summary>
    public List<UnderperformerDto> Underperformers { get; set; } = [];

    /// <summary>
    /// Pagination info
    /// </summary>
    public PaginationInfoDto Pagination { get; set; } = new();

    /// <summary>
    /// Recommendations
    /// </summary>
    public List<VendorRecommendationDto> Recommendations { get; set; } = [];
}

/// <summary>
/// Vendor performance summary
/// </summary>
public class VendorPerformanceSummaryDto
{
    // Vendor counts
    public int TotalVendors { get; set; }
    public int ActiveVendors { get; set; }
    public int InactiveVendors { get; set; }
    public int NewVendorsThisPeriod { get; set; }

    // Job metrics
    public int TotalJobsCompleted { get; set; }
    public int TotalJobsAssigned { get; set; }
    public decimal JobCompletionRate { get; set; }
    public decimal AverageJobsPerVendor { get; set; }

    // Rating metrics
    public decimal AverageRating { get; set; }
    public int TotalRatingsReceived { get; set; }
    public int FiveStarRatings { get; set; }
    public int FourStarRatings { get; set; }
    public int ThreeStarRatings { get; set; }
    public int TwoStarRatings { get; set; }
    public int OneStarRatings { get; set; }
    public decimal PositiveRatingPercentage { get; set; }

    // Time metrics
    public decimal AverageCompletionTimeHours { get; set; }
    public decimal AverageResponseTimeHours { get; set; }
    public decimal OnTimeCompletionRate { get; set; }

    // Financial metrics
    public decimal TotalContractValue { get; set; }
    public decimal TotalPaymentsMade { get; set; }
    public int ActiveContracts { get; set; }
    public int ExpiringContracts { get; set; }

    // Category distribution
    public int TotalCategories { get; set; }
    public string TopCategory { get; set; } = string.Empty;
}

/// <summary>
/// Category-wise performance
/// </summary>
public class CategoryPerformanceDto
{
    public string Category { get; set; } = string.Empty;
    public int VendorCount { get; set; }
    public int ActiveVendors { get; set; }
    public int TotalJobsCompleted { get; set; }
    public decimal AverageRating { get; set; }
    public decimal AverageCompletionTimeHours { get; set; }
    public decimal OnTimeCompletionRate { get; set; }
    public decimal TotalContractValue { get; set; }
    public string TopVendorName { get; set; } = string.Empty;
    public decimal TopVendorRating { get; set; }
}

/// <summary>
/// Individual vendor metrics
/// </summary>
public class VendorMetricsDto
{
    // Basic info
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string? VendorCode { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? SubCategory { get; set; }
    public string VendorType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    // Contact
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }

    // Rating metrics
    public decimal Rating { get; set; }
    public int TotalRatings { get; set; }
    public decimal RatingTrend { get; set; } // Change from last period
    public string RatingTrendDirection { get; set; } = string.Empty; // Up, Down, Stable

    // Job metrics
    public int JobsCompleted { get; set; }
    public int JobsAssigned { get; set; }
    public int JobsPending { get; set; }
    public int JobsCancelled { get; set; }
    public decimal CompletionRate { get; set; }
    public decimal OnTimeRate { get; set; }

    // Time metrics
    public decimal AverageCompletionTimeHours { get; set; }
    public decimal AverageResponseTimeHours { get; set; }
    public decimal FastestCompletionHours { get; set; }
    public decimal SlowestCompletionHours { get; set; }

    // Complaint metrics (if handled via complaints)
    public int ComplaintsHandled { get; set; }
    public int ComplaintsResolved { get; set; }
    public decimal ComplaintResolutionRate { get; set; }

    // Contract info
    public bool HasActiveContract { get; set; }
    public DateTime? ContractEndDate { get; set; }
    public decimal? ContractValue { get; set; }
    public int DaysUntilContractExpiry { get; set; }

    // Performance score (calculated)
    public decimal PerformanceScore { get; set; }
    public string PerformanceGrade { get; set; } = string.Empty; // A+, A, B+, B, C, D, F
    public int Rank { get; set; }

    // Tags/Badges
    public List<string> Badges { get; set; } = [];
}

/// <summary>
/// Vendor rankings
/// </summary>
public class VendorRankingsDto
{
    public List<VendorRankDto> ByOverallScore { get; set; } = [];
    public List<VendorRankDto> ByRating { get; set; } = [];
    public List<VendorRankDto> ByJobsCompleted { get; set; } = [];
    public List<VendorRankDto> ByCompletionTime { get; set; } = [];
    public List<VendorRankDto> ByOnTimeRate { get; set; } = [];
    public Dictionary<string, List<VendorRankDto>> ByCategory { get; set; } = [];
}

/// <summary>
/// Vendor rank entry
/// </summary>
public class VendorRankDto
{
    public int Rank { get; set; }
    public int PreviousRank { get; set; }
    public int RankChange { get; set; }
    public string RankChangeIcon { get; set; } = string.Empty;
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public string Metric { get; set; } = string.Empty;
}

/// <summary>
/// Monthly vendor trend
/// </summary>
public class MonthlyVendorTrendDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;

    public int ActiveVendors { get; set; }
    public int JobsCompleted { get; set; }
    public decimal AverageRating { get; set; }
    public decimal AverageCompletionTimeHours { get; set; }
    public decimal OnTimeRate { get; set; }
    public int NewVendors { get; set; }

    // Growth
    public decimal? JobsGrowth { get; set; }
    public decimal? RatingChange { get; set; }
}

/// <summary>
/// Top performer
/// </summary>
public class TopPerformerDto
{
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Rating { get; set; }
    public int JobsCompleted { get; set; }
    public decimal PerformanceScore { get; set; }
    public string PerformanceGrade { get; set; } = string.Empty;
    public List<string> Achievements { get; set; } = [];
    public string RecommendedFor { get; set; } = string.Empty;
}

/// <summary>
/// Underperformer needing attention
/// </summary>
public class UnderperformerDto
{
    public Guid VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Rating { get; set; }
    public decimal PerformanceScore { get; set; }
    public List<string> IssueAreas { get; set; } = [];
    public string RecommendedAction { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty; // High, Medium, Low
}

/// <summary>
/// Vendor recommendation
/// </summary>
public class VendorRecommendationDto
{
    public string Type { get; set; } = string.Empty; // Action, Info, Warning
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid? VendorId { get; set; }
    public string? VendorName { get; set; }
    public string Category { get; set; } = string.Empty;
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
public class VendorReportExportResponseDto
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
public class VendorReportDownloadDto
{
    public byte[] Content { get; set; } = [];
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}

#endregion

#region Comparison DTOs

/// <summary>
/// Vendor comparison request
/// </summary>
public class VendorComparisonRequestDto
{
    [Required]
    public List<Guid> VendorIds { get; set; } = [];

    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }
}

/// <summary>
/// Vendor comparison response
/// </summary>
public class VendorComparisonResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public VendorComparisonDto? Comparison { get; set; }
}

/// <summary>
/// Vendor comparison data
/// </summary>
public class VendorComparisonDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string Period { get; set; } = string.Empty;
    public List<VendorMetricsDto> Vendors { get; set; } = [];
    public ComparisonSummaryDto ComparisonSummary { get; set; } = new();
}

/// <summary>
/// Comparison summary
/// </summary>
public class ComparisonSummaryDto
{
    public Guid BestOverallVendorId { get; set; }
    public string BestOverallVendorName { get; set; } = string.Empty;
    public Guid HighestRatedVendorId { get; set; }
    public string HighestRatedVendorName { get; set; } = string.Empty;
    public Guid MostJobsVendorId { get; set; }
    public string MostJobsVendorName { get; set; } = string.Empty;
    public Guid FastestVendorId { get; set; }
    public string FastestVendorName { get; set; } = string.Empty;
    public string Winner { get; set; } = string.Empty;
    public string WinningCriteria { get; set; } = string.Empty;
}

#endregion
