namespace Society_Management.Models.DTOs.VisitorReport;

#region Query DTOs

/// <summary>
/// Query parameters for visitor analysis report
/// </summary>
public class VisitorAnalysisQueryDto
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Guid? UnitId { get; set; }
    public Guid? BuildingId { get; set; }
    public string? Purpose { get; set; }
    public string? VehicleType { get; set; }
    public bool? HasVehicle { get; set; }
    public string? Status { get; set; }
    public string? EntryGate { get; set; }
    public bool? IsPreApproved { get; set; }
    public bool? IsFrequentVisitor { get; set; }
    public string? CompanyName { get; set; }
    public string? SortBy { get; set; } = "EntryTime";
    public string? SortOrder { get; set; } = "Desc";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Request for exporting visitor analysis report
/// </summary>
public class VisitorReportExportRequestDto
{
    public string Format { get; set; } = "XLSX";
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IncludeCharts { get; set; } = true;
    public bool IncludeDetailedLog { get; set; } = true;
    public bool IncludePeakTimeAnalysis { get; set; } = true;
    public bool IncludeVehicleAnalysis { get; set; } = true;
    public List<string> Sections { get; set; } = ["Summary", "Traffic", "PeakTimes", "Vehicles", "Units"];
    public VisitorAnalysisQueryDto? Filters { get; set; }
}

#endregion

#region Response DTOs

/// <summary>
/// Complete visitor analysis report response
/// </summary>
public class VisitorAnalysisReportResponseDto
{
    public VisitorAnalysisSummaryDto Summary { get; set; } = new();
    public List<DailyTrafficDto> DailyTraffic { get; set; } = [];
    public List<HourlyTrafficDto> HourlyTraffic { get; set; } = [];
    public PeakTimeAnalysisDto PeakTimeAnalysis { get; set; } = new();
    public List<UnitVisitorStatsDto> TopVisitedUnits { get; set; } = [];
    public List<PurposeBreakdownDto> PurposeBreakdown { get; set; } = [];
    public VehicleAnalysisDto VehicleAnalysis { get; set; } = new();
    public List<GateTrafficDto> GateTraffic { get; set; } = [];
    public List<CompanyVisitStatsDto> TopCompanies { get; set; } = [];
    public SecurityInsightsDto SecurityInsights { get; set; } = new();
    public List<VisitorLogEntryDto> RecentVisitors { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Summary of visitor analysis metrics
/// </summary>
public class VisitorAnalysisSummaryDto
{
    public int TotalVisitors { get; set; }
    public int TotalVisits { get; set; }
    public int UniqueVisitors { get; set; }
    public int TotalPersonCount { get; set; }
    public int CurrentlyInside { get; set; }
    public int CheckedOutCount { get; set; }
    public int DeniedCount { get; set; }
    public int CancelledCount { get; set; }
    public int VisitorsWithVehicles { get; set; }
    public int PreApprovedVisits { get; set; }
    public int FrequentVisitors { get; set; }
    public int BlacklistedAttempts { get; set; }
    public decimal AverageVisitDurationMinutes { get; set; }
    public decimal AverageVisitorsPerDay { get; set; }
    public decimal AverageVisitorsPerUnit { get; set; }
    public string PeakDay { get; set; } = string.Empty;
    public string PeakHour { get; set; } = string.Empty;
    public string MostCommonPurpose { get; set; } = string.Empty;
    public int UnitsWithVisitors { get; set; }
    public string ReportPeriod { get; set; } = string.Empty;
    public DateTime? PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }
}

/// <summary>
/// Daily visitor traffic data
/// </summary>
public class DailyTrafficDto
{
    public DateTime Date { get; set; }
    public string DayName { get; set; } = string.Empty;
    public int TotalVisitors { get; set; }
    public int TotalPersonCount { get; set; }
    public int CheckedIn { get; set; }
    public int CheckedOut { get; set; }
    public int Denied { get; set; }
    public int WithVehicles { get; set; }
    public int PreApproved { get; set; }
    public string PeakHour { get; set; } = string.Empty;
    public int PeakHourCount { get; set; }
    public decimal ChangeFromPreviousDay { get; set; }
}

/// <summary>
/// Hourly visitor traffic pattern
/// </summary>
public class HourlyTrafficDto
{
    public int Hour { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    public int TotalVisitors { get; set; }
    public int AverageVisitors { get; set; }
    public int PeakDayCount { get; set; }
    public decimal PercentageOfTotal { get; set; }
    public string TrafficLevel { get; set; } = "Normal";
    public bool IsPeakHour { get; set; }
}

/// <summary>
/// Peak time analysis for security planning
/// </summary>
public class PeakTimeAnalysisDto
{
    public List<PeakPeriodDto> PeakHours { get; set; } = [];
    public List<PeakPeriodDto> PeakDays { get; set; } = [];
    public List<PeakPeriodDto> LowTrafficHours { get; set; } = [];
    public string BusiestDayOfWeek { get; set; } = string.Empty;
    public string QuietestDayOfWeek { get; set; } = string.Empty;
    public string BusiestTimeSlot { get; set; } = string.Empty;
    public string QuietestTimeSlot { get; set; } = string.Empty;
    public int MorningRushCount { get; set; }
    public int EveningRushCount { get; set; }
    public decimal WeekdayAverage { get; set; }
    public decimal WeekendAverage { get; set; }
    public List<SecurityRecommendationDto> Recommendations { get; set; } = [];
}

/// <summary>
/// Peak period details
/// </summary>
public class PeakPeriodDto
{
    public string Period { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int VisitorCount { get; set; }
    public decimal PercentageOfTotal { get; set; }
    public string TrafficLevel { get; set; } = "Normal";
}

/// <summary>
/// Unit-wise visitor statistics
/// </summary>
public class UnitVisitorStatsDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string WingName { get; set; } = string.Empty;
    public string FloorNumber { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int TotalVisits { get; set; }
    public int TotalPersonCount { get; set; }
    public int UniqueVisitors { get; set; }
    public int FrequentVisitors { get; set; }
    public int VisitsWithVehicles { get; set; }
    public int DeniedVisits { get; set; }
    public string MostCommonPurpose { get; set; } = string.Empty;
    public decimal AverageVisitsPerDay { get; set; }
    public decimal AverageVisitDurationMinutes { get; set; }
    public DateTime? LastVisit { get; set; }
    public int Rank { get; set; }
}

/// <summary>
/// Visit purpose breakdown
/// </summary>
public class PurposeBreakdownDto
{
    public string Purpose { get; set; } = string.Empty;
    public int VisitCount { get; set; }
    public int TotalPersonCount { get; set; }
    public decimal Percentage { get; set; }
    public decimal AverageDurationMinutes { get; set; }
    public int WithVehicles { get; set; }
    public string PeakTime { get; set; } = string.Empty;
    public List<string> TopCompanies { get; set; } = [];
}

/// <summary>
/// Vehicle analysis data
/// </summary>
public class VehicleAnalysisDto
{
    public int TotalVehicleVisits { get; set; }
    public decimal VehiclePercentage { get; set; }
    public List<VehicleTypeStatsDto> ByVehicleType { get; set; } = [];
    public int ParkingSlotsUsed { get; set; }
    public string PeakVehicleHour { get; set; } = string.Empty;
    public int PeakVehicleHourCount { get; set; }
    public List<HourlyVehicleTrafficDto> HourlyVehicleTraffic { get; set; } = [];
    public string MostCommonVehicleType { get; set; } = string.Empty;
    public int RepeatVehicles { get; set; }
}

/// <summary>
/// Vehicle type statistics
/// </summary>
public class VehicleTypeStatsDto
{
    public string VehicleType { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
    public int UniqueVehicles { get; set; }
    public string PeakTime { get; set; } = string.Empty;
}

/// <summary>
/// Hourly vehicle traffic
/// </summary>
public class HourlyVehicleTrafficDto
{
    public int Hour { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    public int VehicleCount { get; set; }
    public decimal PercentageOfTotal { get; set; }
}

/// <summary>
/// Gate-wise traffic analysis
/// </summary>
public class GateTrafficDto
{
    public string GateName { get; set; } = string.Empty;
    public int TotalEntries { get; set; }
    public int TotalExits { get; set; }
    public int TotalTraffic { get; set; }
    public decimal PercentageOfTotal { get; set; }
    public string PeakHour { get; set; } = string.Empty;
    public int VehicleEntries { get; set; }
    public decimal AverageProcessingTimeSeconds { get; set; }
}

/// <summary>
/// Company/Organization visit statistics
/// </summary>
public class CompanyVisitStatsDto
{
    public string CompanyName { get; set; } = string.Empty;
    public int VisitCount { get; set; }
    public string PrimaryPurpose { get; set; } = string.Empty;
    public int UniqueVisitors { get; set; }
    public int UnitsVisited { get; set; }
    public decimal AverageDurationMinutes { get; set; }
    public DateTime? LastVisit { get; set; }
    public int Rank { get; set; }
}

/// <summary>
/// Security-related insights
/// </summary>
public class SecurityInsightsDto
{
    public int TotalDeniedEntries { get; set; }
    public List<DenialReasonDto> DenialReasons { get; set; } = [];
    public int BlacklistedAttempts { get; set; }
    public int UnverifiedOtpEntries { get; set; }
    public int LateNightVisits { get; set; }
    public int EarlyMorningVisits { get; set; }
    public int LongDurationVisits { get; set; }
    public int QuickInOutVisits { get; set; }
    public int HighTemperatureFlags { get; set; }
    public int NoIdProofEntries { get; set; }
    public int GroupVisits { get; set; }
    public int CarryingItemsCount { get; set; }
    public List<SecurityAlertDto> Alerts { get; set; } = [];
    public List<SecurityRecommendationDto> Recommendations { get; set; } = [];
}

/// <summary>
/// Denial reason statistics
/// </summary>
public class DenialReasonDto
{
    public string Reason { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Security alert
/// </summary>
public class SecurityAlertDto
{
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = "Low";
    public string Message { get; set; } = string.Empty;
    public int AffectedCount { get; set; }
    public string SuggestedAction { get; set; } = string.Empty;
}

/// <summary>
/// Security planning recommendation
/// </summary>
public class SecurityRecommendationDto
{
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = "Medium";
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ActionRequired { get; set; } = string.Empty;
    public string Impact { get; set; } = string.Empty;
}

/// <summary>
/// Visitor log entry
/// </summary>
public class VisitorLogEntryDto
{
    public Guid VisitorId { get; set; }
    public string PassNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool HasVehicle { get; set; }
    public string? VehicleType { get; set; }
    public string? VehicleNumber { get; set; }
    public int NumberOfVisitors { get; set; }
    public bool IsPreApproved { get; set; }
    public bool IsFrequentVisitor { get; set; }
    public string? EntryGate { get; set; }
    public string? ExitGate { get; set; }
    public decimal? DurationMinutes { get; set; }
    public string CheckedInByName { get; set; } = string.Empty;
}

/// <summary>
/// Visitor trends over time
/// </summary>
public class VisitorTrendDto
{
    public string Period { get; set; } = string.Empty;
    public string PeriodLabel { get; set; } = string.Empty;
    public int TotalVisitors { get; set; }
    public int TotalPersonCount { get; set; }
    public int UniqueVisitors { get; set; }
    public int WithVehicles { get; set; }
    public int Denied { get; set; }
    public decimal AverageDurationMinutes { get; set; }
    public string PeakHour { get; set; } = string.Empty;
    public decimal ChangeFromPrevious { get; set; }
    public string Trend { get; set; } = "Stable";
}

/// <summary>
/// Visitor heatmap data
/// </summary>
public class VisitorHeatmapDto
{
    public List<HeatmapCellDto> Data { get; set; } = [];
    public int MaxValue { get; set; }
    public int MinValue { get; set; }
    public decimal AverageValue { get; set; }
}

/// <summary>
/// Heatmap cell for day/hour matrix
/// </summary>
public class HeatmapCellDto
{
    public int DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public int Hour { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    public int VisitorCount { get; set; }
    public string Intensity { get; set; } = "Low";
}

/// <summary>
/// Frequent visitor analysis
/// </summary>
public class FrequentVisitorAnalysisDto
{
    public int TotalFrequentVisitors { get; set; }
    public int NewFrequentVisitors { get; set; }
    public List<FrequentVisitorDto> TopFrequentVisitors { get; set; } = [];
    public decimal FrequentVisitorPercentage { get; set; }
    public decimal AverageVisitsPerFrequent { get; set; }
}

/// <summary>
/// Frequent visitor details
/// </summary>
public class FrequentVisitorDto
{
    public string Name { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public int VisitCount { get; set; }
    public List<string> UnitsVisited { get; set; } = [];
    public string PrimaryPurpose { get; set; } = string.Empty;
    public DateTime FirstVisit { get; set; }
    public DateTime LastVisit { get; set; }
    public decimal AverageVisitDurationMinutes { get; set; }
}

#endregion

#region Export DTOs

/// <summary>
/// Export response
/// </summary>
public class VisitorReportExportResponseDto
{
    public Guid ExportId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public int TotalVisitors { get; set; }
    public string ReportPeriod { get; set; } = string.Empty;
}

/// <summary>
/// Download response
/// </summary>
public class VisitorReportDownloadDto
{
    public byte[] FileContent { get; set; } = [];
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}

#endregion
