using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Dashboard;

#region Summary KPI DTOs

/// <summary>
/// Overall admin dashboard KPIs
/// </summary>
public class AdminDashboardDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string Period { get; set; } = string.Empty;
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }

    // Collection Summary
    public CollectionKpiDto Collection { get; set; } = new();

    // Outstanding Summary
    public OutstandingKpiDto Outstanding { get; set; } = new();

    // Complaint Summary
    public ComplaintKpiDto Complaints { get; set; } = new();

    // Visitor Summary
    public VisitorKpiDto Visitors { get; set; } = new();

    // Amenity Summary
    public AmenityKpiDto Amenities { get; set; } = new();

    // Property Summary
    public PropertyKpiDto Property { get; set; } = new();

    // Quick Stats
    public QuickStatsDto QuickStats { get; set; } = new();

    // Trends
    public TrendsDto Trends { get; set; } = new();

    // Recent Activity
    public List<RecentActivityItemDto> RecentActivity { get; set; } = [];

    // Alerts
    public List<DashboardAlertDto> Alerts { get; set; } = [];
}

/// <summary>
/// Collection (payment) KPIs
/// </summary>
public class CollectionKpiDto
{
    // Totals
    public decimal TotalCollected { get; set; }
    public decimal TotalCollectedThisMonth { get; set; }
    public decimal TotalCollectedThisYear { get; set; }
    public decimal TotalCollectedToday { get; set; }

    // Counts
    public int PaymentsThisMonth { get; set; }
    public int PaymentsThisYear { get; set; }
    public int PaymentsToday { get; set; }

    // Collection Rate
    public decimal CollectionRateThisMonth { get; set; }
    public decimal CollectionRateOverall { get; set; }

    // By Method
    public Dictionary<string, decimal> CollectionByMethod { get; set; } = new();
    public Dictionary<string, int> CountByMethod { get; set; } = new();

    // Average
    public decimal AveragePaymentAmount { get; set; }

    // Late Fee Collected
    public decimal LateFeeCollectedThisMonth { get; set; }
    public decimal LateFeeCollectedThisYear { get; set; }

    // Comparison
    public decimal ChangeFromLastMonth { get; set; }
    public decimal ChangePercentage { get; set; }
    public string ChangeDirection { get; set; } = string.Empty; // Up, Down, Stable

    // Monthly Trend
    public List<MonthlyCollectionDto> MonthlyTrend { get; set; } = [];
}

/// <summary>
/// Monthly collection data
/// </summary>
public class MonthlyCollectionDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public decimal AmountCollected { get; set; }
    public int PaymentCount { get; set; }
    public decimal CollectionRate { get; set; }
}

/// <summary>
/// Outstanding (dues) KPIs
/// </summary>
public class OutstandingKpiDto
{
    // Total Outstanding
    public decimal TotalOutstanding { get; set; }
    public int OutstandingBillCount { get; set; }
    public int UnitsWithDues { get; set; }
    public decimal AverageOutstandingPerUnit { get; set; }

    // By Age
    public decimal Current { get; set; } // 0-30 days
    public decimal ThirtyToSixty { get; set; } // 30-60 days
    public decimal SixtyToNinety { get; set; } // 60-90 days
    public decimal OverNinety { get; set; } // 90+ days

    public int CurrentCount { get; set; }
    public int ThirtyToSixtyCount { get; set; }
    public int SixtyToNinetyCount { get; set; }
    public int OverNinetyCount { get; set; }

    // Aging Distribution
    public List<AgingBucketDto> AgingDistribution { get; set; } = [];

    // Top Defaulters
    public List<DefaulterDto> TopDefaulters { get; set; } = [];

    // By Building
    public List<BuildingOutstandingDto> ByBuilding { get; set; } = [];

    // Comparison
    public decimal ChangeFromLastMonth { get; set; }
    public decimal ChangePercentage { get; set; }
    public string ChangeDirection { get; set; } = string.Empty;
}

/// <summary>
/// Aging bucket data
/// </summary>
public class AgingBucketDto
{
    public string Bucket { get; set; } = string.Empty;
    public int DaysMin { get; set; }
    public int DaysMax { get; set; }
    public decimal Amount { get; set; }
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Defaulter information
/// </summary>
public class DefaulterDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string? WingName { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public decimal TotalOutstanding { get; set; }
    public int OverdueDays { get; set; }
    public int PendingBillCount { get; set; }
    public DateTime? LastPaymentDate { get; set; }
    public decimal? LastPaymentAmount { get; set; }
}

/// <summary>
/// Building outstanding summary
/// </summary>
public class BuildingOutstandingDto
{
    public Guid BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public decimal TotalOutstanding { get; set; }
    public int UnitsWithDues { get; set; }
    public int TotalUnits { get; set; }
    public decimal CollectionRate { get; set; }
}

/// <summary>
/// Complaint KPIs
/// </summary>
public class ComplaintKpiDto
{
    // Counts
    public int TotalComplaints { get; set; }
    public int OpenComplaints { get; set; }
    public int InProgressComplaints { get; set; }
    public int ResolvedComplaints { get; set; }
    public int ClosedComplaints { get; set; }
    public int EscalatedComplaints { get; set; }
    public int ReopenedComplaints { get; set; }

    // This Period
    public int ComplaintsThisMonth { get; set; }
    public int ComplaintsThisWeek { get; set; }
    public int ComplaintsToday { get; set; }
    public int ResolvedThisMonth { get; set; }

    // Resolution Metrics
    public decimal ResolutionRateThisMonth { get; set; }
    public decimal ResolutionRateOverall { get; set; }
    public double AverageResolutionTimeHours { get; set; }
    public double AverageFirstResponseTimeHours { get; set; }

    // SLA Compliance
    public decimal SlaComplianceRate { get; set; }
    public int SlaBreachedCount { get; set; }
    public int SlaAtRiskCount { get; set; }

    // By Status
    public Dictionary<string, int> ByStatus { get; set; } = new();

    // By Category
    public Dictionary<string, int> ByCategory { get; set; } = new();

    // By Urgency
    public Dictionary<string, int> ByUrgency { get; set; } = new();

    // Monthly Trend
    public List<MonthlyComplaintDto> MonthlyTrend { get; set; } = [];

    // Recent Complaints
    public List<ComplaintSummaryDto> RecentComplaints { get; set; } = [];
}

/// <summary>
/// Monthly complaint data
/// </summary>
public class MonthlyComplaintDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Resolved { get; set; }
    public decimal ResolutionRate { get; set; }
    public double AvgResolutionHours { get; set; }
}

/// <summary>
/// Complaint summary for dashboard
/// </summary>
public class ComplaintSummaryDto
{
    public Guid ComplaintId { get; set; }
    public string ComplaintNumber { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Urgency { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string RaisedBy { get; set; } = string.Empty;
    public DateTime RaisedAt { get; set; }
    public int AgeInDays { get; set; }
    public bool IsEscalated { get; set; }
    public bool SlaAtRisk { get; set; }
}

/// <summary>
/// Visitor KPIs
/// </summary>
public class VisitorKpiDto
{
    // Counts
    public int TotalVisitorsToday { get; set; }
    public int TotalVisitorsThisWeek { get; set; }
    public int TotalVisitorsThisMonth { get; set; }
    public int CurrentlyInside { get; set; }

    // By Status
    public int CheckedIn { get; set; }
    public int CheckedOut { get; set; }
    public int PreApproved { get; set; }
    public int Rejected { get; set; }
    public int Expired { get; set; }

    // By Purpose
    public Dictionary<string, int> ByPurpose { get; set; } = new();

    // Vehicle Stats
    public int VehiclesParkedToday { get; set; }
    public int TwoWheelers { get; set; }
    public int FourWheelers { get; set; }

    // Average Duration
    public double AverageVisitDurationMinutes { get; set; }

    // Peak Hours
    public List<HourlyVisitorDto> HourlyDistribution { get; set; } = [];
    public int PeakHour { get; set; }
    public string PeakHourRange { get; set; } = string.Empty;

    // Comparison
    public decimal ChangeFromLastWeek { get; set; }
    public string ChangeDirection { get; set; } = string.Empty;

    // Top Visited Units
    public List<UnitVisitorCountDto> TopVisitedUnits { get; set; } = [];
}

/// <summary>
/// Hourly visitor distribution
/// </summary>
public class HourlyVisitorDto
{
    public int Hour { get; set; }
    public string TimeRange { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Unit visitor count
/// </summary>
public class UnitVisitorCountDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public int VisitorCount { get; set; }
}

/// <summary>
/// Amenity KPIs
/// </summary>
public class AmenityKpiDto
{
    // Total Stats
    public int TotalAmenities { get; set; }
    public int ActiveAmenities { get; set; }

    // Booking Stats
    public int TotalBookingsThisMonth { get; set; }
    public int TotalBookingsToday { get; set; }
    public int PendingBookings { get; set; }
    public int CompletedBookings { get; set; }
    public int CancelledBookings { get; set; }

    // Revenue
    public decimal RevenueThisMonth { get; set; }
    public decimal RevenueThisYear { get; set; }
    public decimal AverageBookingValue { get; set; }

    // Popular Amenities
    public List<AmenityUsageDto> PopularAmenities { get; set; } = [];

    // Utilization Rate
    public decimal OverallUtilizationRate { get; set; }

    // Monthly Trend
    public List<MonthlyAmenityDto> MonthlyTrend { get; set; } = [];
}

/// <summary>
/// Amenity usage data
/// </summary>
public class AmenityUsageDto
{
    public Guid AmenityId { get; set; }
    public string AmenityName { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public decimal Revenue { get; set; }
    public decimal UtilizationRate { get; set; }
}

/// <summary>
/// Monthly amenity data
/// </summary>
public class MonthlyAmenityDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public decimal Revenue { get; set; }
}

/// <summary>
/// Property KPIs
/// </summary>
public class PropertyKpiDto
{
    // Unit Stats
    public int TotalUnits { get; set; }
    public int OccupiedUnits { get; set; }
    public int VacantUnits { get; set; }
    public decimal OccupancyRate { get; set; }

    // By Type
    public Dictionary<string, int> UnitsByType { get; set; } = new();

    // By Status
    public Dictionary<string, int> UnitsByStatus { get; set; } = new();

    // Building Stats
    public int TotalBuildings { get; set; }
    public int TotalWings { get; set; }
    public int TotalFloors { get; set; }

    // Resident Stats
    public int TotalResidents { get; set; }
    public int TotalOwners { get; set; }
    public int TotalTenants { get; set; }
    public int TotalFamilyMembers { get; set; }
}

/// <summary>
/// Quick stats for dashboard
/// </summary>
public class QuickStatsDto
{
    public int PendingApprovals { get; set; }
    public int UpcomingEvents { get; set; }
    public int ExpiringDocuments { get; set; }
    public int ExpiringContracts { get; set; }
    public int UnassignedComplaints { get; set; }
    public int OverdueWorkOrders { get; set; }
    public int PendingDeliveries { get; set; }
    public int StoredParcels { get; set; }
}

/// <summary>
/// Trends data
/// </summary>
public class TrendsDto
{
    public decimal CollectionGrowth { get; set; }
    public decimal OccupancyGrowth { get; set; }
    public decimal ComplaintReductionRate { get; set; }
    public decimal VisitorGrowth { get; set; }
    public string OverallHealthScore { get; set; } = string.Empty; // Excellent, Good, Fair, Poor
    public int HealthScoreValue { get; set; } // 0-100
}

/// <summary>
/// Recent activity item
/// </summary>
public class RecentActivityItemDto
{
    public string ActivityType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string TimeAgo { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? EntityType { get; set; }
}

/// <summary>
/// Dashboard alert
/// </summary>
public class DashboardAlertDto
{
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty; // Critical, Warning, Info
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int Count { get; set; }
    public string ActionUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

#endregion

#region Query DTOs

/// <summary>
/// Dashboard query parameters
/// </summary>
public class DashboardQueryDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Period { get; set; } // Today, ThisWeek, ThisMonth, ThisQuarter, ThisYear, Custom
    public Guid? BuildingId { get; set; }
    public bool IncludeCollectionKpis { get; set; } = true;
    public bool IncludeOutstandingKpis { get; set; } = true;
    public bool IncludeComplaintKpis { get; set; } = true;
    public bool IncludeVisitorKpis { get; set; } = true;
    public bool IncludeAmenityKpis { get; set; } = true;
    public bool IncludePropertyKpis { get; set; } = true;
    public bool IncludeTrends { get; set; } = true;
    public bool IncludeRecentActivity { get; set; } = true;
    public bool IncludeAlerts { get; set; } = true;
    public int RecentActivityLimit { get; set; } = 10;
    public int TopDefaultersLimit { get; set; } = 10;
}

/// <summary>
/// Collection details query
/// </summary>
public class CollectionDetailsQueryDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? PaymentMethod { get; set; }
    public Guid? BuildingId { get; set; }
    public string? SortBy { get; set; } = "Date";
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Outstanding details query
/// </summary>
public class OutstandingDetailsQueryDto
{
    public int? MinAgeDays { get; set; }
    public int? MaxAgeDays { get; set; }
    public decimal? MinAmount { get; set; }
    public Guid? BuildingId { get; set; }
    public string? SortBy { get; set; } = "Amount";
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

#endregion

#region Response DTOs

/// <summary>
/// Dashboard response
/// </summary>
public class DashboardResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public AdminDashboardDto? Dashboard { get; set; }
}

/// <summary>
/// Collection KPI response
/// </summary>
public class CollectionKpiResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public CollectionKpiDto? Collection { get; set; }
}

/// <summary>
/// Outstanding KPI response
/// </summary>
public class OutstandingKpiResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public OutstandingKpiDto? Outstanding { get; set; }
}

/// <summary>
/// Complaint KPI response
/// </summary>
public class ComplaintKpiResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public ComplaintKpiDto? Complaints { get; set; }
}

/// <summary>
/// Visitor KPI response
/// </summary>
public class VisitorKpiResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public VisitorKpiDto? Visitors { get; set; }
}

/// <summary>
/// Amenity KPI response
/// </summary>
public class AmenityKpiResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public AmenityKpiDto? Amenities { get; set; }
}

/// <summary>
/// Defaulters list response
/// </summary>
public class DefaultersListResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<DefaulterDto> Defaulters { get; set; } = [];
    public int TotalCount { get; set; }
    public decimal TotalOutstanding { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

/// <summary>
/// Health score response
/// </summary>
public class HealthScoreResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int Score { get; set; }
    public string Rating { get; set; } = string.Empty;
    public HealthScoreBreakdownDto Breakdown { get; set; } = new();
    public List<string> Recommendations { get; set; } = [];
}

/// <summary>
/// Health score breakdown
/// </summary>
public class HealthScoreBreakdownDto
{
    public int CollectionScore { get; set; }
    public int OccupancyScore { get; set; }
    public int ComplaintScore { get; set; }
    public int MaintenanceScore { get; set; }
    public int ComplianceScore { get; set; }

    public int CollectionWeight { get; set; } = 30;
    public int OccupancyWeight { get; set; } = 20;
    public int ComplaintWeight { get; set; } = 20;
    public int MaintenanceWeight { get; set; } = 15;
    public int ComplianceWeight { get; set; } = 15;
}

#endregion

#region Widget DTOs

/// <summary>
/// Dashboard widget configuration
/// </summary>
public class DashboardWidgetDto
{
    public string WidgetId { get; set; } = string.Empty;
    public string WidgetType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int RowSpan { get; set; } = 1;
    public int ColSpan { get; set; } = 1;
    public int Order { get; set; }
    public bool IsVisible { get; set; } = true;
    public Dictionary<string, object> Settings { get; set; } = new();
}

/// <summary>
/// Mini KPI card
/// </summary>
public class MiniKpiCardDto
{
    public string Title { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? ChangeText { get; set; }
    public decimal? ChangeValue { get; set; }
    public string? ChangeDirection { get; set; } // Up, Down, Stable
    public string? Icon { get; set; }
    public string? Color { get; set; }
}

/// <summary>
/// Chart data
/// </summary>
public class ChartDataDto
{
    public string ChartType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<string> Labels { get; set; } = [];
    public List<ChartDatasetDto> Datasets { get; set; } = [];
}

/// <summary>
/// Chart dataset
/// </summary>
public class ChartDatasetDto
{
    public string Label { get; set; } = string.Empty;
    public List<decimal> Data { get; set; } = [];
    public string? BackgroundColor { get; set; }
    public string? BorderColor { get; set; }
}

#endregion

#region Export DTOs

/// <summary>
/// Dashboard export request
/// </summary>
public class DashboardExportRequestDto
{
    [Required]
    public string Format { get; set; } = "pdf"; // pdf, xlsx, csv

    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    public bool IncludeCollectionReport { get; set; } = true;
    public bool IncludeOutstandingReport { get; set; } = true;
    public bool IncludeComplaintReport { get; set; } = true;
    public bool IncludeVisitorReport { get; set; } = true;
    public bool IncludeAmenityReport { get; set; } = true;
    public bool IncludeCharts { get; set; } = true;
}

/// <summary>
/// Dashboard export response
/// </summary>
public class DashboardExportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeBytes { get; set; }
    public DateTime? GeneratedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

#endregion
