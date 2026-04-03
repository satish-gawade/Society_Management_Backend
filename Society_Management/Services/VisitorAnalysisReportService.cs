using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.VisitorReport;
using Society_Management.Models.Entities;
using System.Text;

namespace Society_Management.Services;

/// <summary>
/// Visitor analysis report service interface
/// </summary>
public interface IVisitorAnalysisReportService
{
    Task<VisitorAnalysisReportResponseDto> GetAnalysisReportAsync(Guid societyId, VisitorAnalysisQueryDto query);
    Task<VisitorAnalysisSummaryDto> GetSummaryAsync(Guid societyId, DateTime? startDate = null, DateTime? endDate = null);
    Task<PeakTimeAnalysisDto> GetPeakTimeAnalysisAsync(Guid societyId, DateTime? startDate = null, DateTime? endDate = null);
    Task<VehicleAnalysisDto> GetVehicleAnalysisAsync(Guid societyId, DateTime? startDate = null, DateTime? endDate = null);
    Task<List<UnitVisitorStatsDto>> GetUnitVisitorStatsAsync(Guid societyId, int topCount = 20, DateTime? startDate = null, DateTime? endDate = null);
    Task<List<VisitorTrendDto>> GetTrendsAsync(Guid societyId, int months = 12);
    Task<VisitorHeatmapDto> GetHeatmapAsync(Guid societyId, DateTime? startDate = null, DateTime? endDate = null);
    Task<FrequentVisitorAnalysisDto> GetFrequentVisitorAnalysisAsync(Guid societyId, DateTime? startDate = null, DateTime? endDate = null);
    Task<SecurityInsightsDto> GetSecurityInsightsAsync(Guid societyId, DateTime? startDate = null, DateTime? endDate = null);
    Task<VisitorReportExportResponseDto> ExportReportAsync(Guid societyId, VisitorReportExportRequestDto request);
    Task<VisitorReportDownloadDto?> DownloadReportAsync(Guid societyId, VisitorReportExportRequestDto request);
}

/// <summary>
/// Visitor analysis report service implementation
/// </summary>
public class VisitorAnalysisReportService : IVisitorAnalysisReportService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<VisitorAnalysisReportService> _logger;
    private readonly IBlobStorageService _blobStorageService;

    public VisitorAnalysisReportService(
        SocietyManagementDbContext context,
        ILogger<VisitorAnalysisReportService> logger,
        IBlobStorageService blobStorageService)
    {
        _context = context;
        _logger = logger;
        _blobStorageService = blobStorageService;
    }

    public async Task<VisitorAnalysisReportResponseDto> GetAnalysisReportAsync(
        Guid societyId, VisitorAnalysisQueryDto query)
    {
        var response = new VisitorAnalysisReportResponseDto();

        var startDate = query.StartDate ?? DateTime.UtcNow.AddMonths(-1);
        var endDate = query.EndDate ?? DateTime.UtcNow;

        // Get base query
        var visitorsQuery = GetFilteredQuery(societyId, query, startDate, endDate);

        // Get total count for pagination
        var totalCount = await visitorsQuery.CountAsync();
        response.TotalCount = totalCount;
        response.PageNumber = query.PageNumber;
        response.PageSize = query.PageSize;
        response.TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        // Get summary
        response.Summary = await GetSummaryAsync(societyId, startDate, endDate);

        // Get daily traffic
        response.DailyTraffic = await GetDailyTrafficAsync(societyId, startDate, endDate);

        // Get hourly traffic
        response.HourlyTraffic = await GetHourlyTrafficAsync(societyId, startDate, endDate);

        // Get peak time analysis
        response.PeakTimeAnalysis = await GetPeakTimeAnalysisAsync(societyId, startDate, endDate);

        // Get top visited units
        response.TopVisitedUnits = await GetUnitVisitorStatsAsync(societyId, 10, startDate, endDate);

        // Get purpose breakdown
        response.PurposeBreakdown = await GetPurposeBreakdownAsync(societyId, startDate, endDate);

        // Get vehicle analysis
        response.VehicleAnalysis = await GetVehicleAnalysisAsync(societyId, startDate, endDate);

        // Get gate traffic
        response.GateTraffic = await GetGateTrafficAsync(societyId, startDate, endDate);

        // Get top companies
        response.TopCompanies = await GetTopCompaniesAsync(societyId, startDate, endDate);

        // Get security insights
        response.SecurityInsights = await GetSecurityInsightsAsync(societyId, startDate, endDate);

        // Get recent visitors with pagination
        response.RecentVisitors = await GetRecentVisitorsAsync(visitorsQuery, query);

        response.GeneratedAt = DateTime.UtcNow;

        return response;
    }

    public async Task<VisitorAnalysisSummaryDto> GetSummaryAsync(
        Guid societyId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;

        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= start && v.EntryTime <= end)
            .ToListAsync();

        var totalDays = (end - start).Days;
        if (totalDays <= 0) totalDays = 1;

        var uniqueVisitors = visitors.Select(v => v.Mobile).Distinct().Count();
        var unitsWithVisitors = visitors.Select(v => v.UnitId).Distinct().Count();

        // Calculate average visit duration
        var completedVisits = visitors.Where(v => v.ExitTime.HasValue).ToList();
        var avgDuration = completedVisits.Any()
            ? (decimal)completedVisits.Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes)
            : 0;

        // Find peak day
        var dailyGroups = visitors.GroupBy(v => v.EntryTime.Date)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();
        var peakDay = dailyGroups?.Key.ToString("dddd, MMM dd") ?? "N/A";

        // Find peak hour
        var hourlyGroups = visitors.GroupBy(v => v.EntryTime.Hour)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();
        var peakHour = hourlyGroups != null ? $"{hourlyGroups.Key:00}:00 - {hourlyGroups.Key + 1:00}:00" : "N/A";

        // Most common purpose
        var purposeGroups = visitors.GroupBy(v => v.Purpose)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();
        var mostCommonPurpose = purposeGroups?.Key ?? "N/A";

        return new VisitorAnalysisSummaryDto
        {
            TotalVisitors = visitors.Count,
            TotalVisits = visitors.Count,
            UniqueVisitors = uniqueVisitors,
            TotalPersonCount = visitors.Sum(v => v.NumberOfVisitors),
            CurrentlyInside = visitors.Count(v => v.Status == "CheckedIn"),
            CheckedOutCount = visitors.Count(v => v.Status == "CheckedOut"),
            DeniedCount = visitors.Count(v => v.Status == "Denied"),
            CancelledCount = visitors.Count(v => v.Status == "Cancelled"),
            VisitorsWithVehicles = visitors.Count(v => v.HasVehicle),
            PreApprovedVisits = visitors.Count(v => v.IsPreApproved),
            FrequentVisitors = visitors.Count(v => v.IsFrequentVisitor),
            BlacklistedAttempts = visitors.Count(v => v.IsBlacklisted),
            AverageVisitDurationMinutes = Math.Round(avgDuration, 1),
            AverageVisitorsPerDay = Math.Round((decimal)visitors.Count / totalDays, 1),
            AverageVisitorsPerUnit = unitsWithVisitors > 0 ? Math.Round((decimal)visitors.Count / unitsWithVisitors, 1) : 0,
            PeakDay = peakDay,
            PeakHour = peakHour,
            MostCommonPurpose = mostCommonPurpose,
            UnitsWithVisitors = unitsWithVisitors,
            ReportPeriod = $"{start:yyyy-MM-dd} to {end:yyyy-MM-dd}",
            PeriodStart = start,
            PeriodEnd = end
        };
    }

    public async Task<PeakTimeAnalysisDto> GetPeakTimeAnalysisAsync(
        Guid societyId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;

        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= start && v.EntryTime <= end)
            .ToListAsync();

        var totalVisitors = visitors.Count;

        // Hourly analysis
        var hourlyGroups = visitors.GroupBy(v => v.EntryTime.Hour)
            .Select(g => new { Hour = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        var peakHours = hourlyGroups.Take(3).Select(h => new PeakPeriodDto
        {
            Period = h.Hour.ToString(),
            DisplayName = $"{h.Hour:00}:00 - {h.Hour + 1:00}:00",
            VisitorCount = h.Count,
            PercentageOfTotal = totalVisitors > 0 ? Math.Round((decimal)h.Count / totalVisitors * 100, 1) : 0,
            TrafficLevel = GetTrafficLevel(h.Count, hourlyGroups.Max(x => x.Count))
        }).ToList();

        var lowTrafficHours = hourlyGroups.TakeLast(3).Select(h => new PeakPeriodDto
        {
            Period = h.Hour.ToString(),
            DisplayName = $"{h.Hour:00}:00 - {h.Hour + 1:00}:00",
            VisitorCount = h.Count,
            PercentageOfTotal = totalVisitors > 0 ? Math.Round((decimal)h.Count / totalVisitors * 100, 1) : 0,
            TrafficLevel = "Low"
        }).ToList();

        // Daily analysis
        var dailyGroups = visitors.GroupBy(v => v.EntryTime.DayOfWeek)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        var peakDays = dailyGroups.Take(3).Select(d => new PeakPeriodDto
        {
            Period = ((int)d.Day).ToString(),
            DisplayName = d.Day.ToString(),
            VisitorCount = d.Count,
            PercentageOfTotal = totalVisitors > 0 ? Math.Round((decimal)d.Count / totalVisitors * 100, 1) : 0,
            TrafficLevel = GetTrafficLevel(d.Count, dailyGroups.Max(x => x.Count))
        }).ToList();

        // Morning rush (7-10 AM) and Evening rush (5-8 PM)
        var morningRush = visitors.Count(v => v.EntryTime.Hour >= 7 && v.EntryTime.Hour < 10);
        var eveningRush = visitors.Count(v => v.EntryTime.Hour >= 17 && v.EntryTime.Hour < 20);

        // Weekday vs Weekend
        var weekdayVisitors = visitors.Where(v => v.EntryTime.DayOfWeek != DayOfWeek.Saturday && v.EntryTime.DayOfWeek != DayOfWeek.Sunday).ToList();
        var weekendVisitors = visitors.Where(v => v.EntryTime.DayOfWeek == DayOfWeek.Saturday || v.EntryTime.DayOfWeek == DayOfWeek.Sunday).ToList();

        var weekdayDays = Enumerable.Range(0, (end - start).Days + 1)
            .Select(d => start.AddDays(d))
            .Count(d => d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday);
        var weekendDays = Enumerable.Range(0, (end - start).Days + 1)
            .Select(d => start.AddDays(d))
            .Count(d => d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday);

        return new PeakTimeAnalysisDto
        {
            PeakHours = peakHours,
            PeakDays = peakDays,
            LowTrafficHours = lowTrafficHours,
            BusiestDayOfWeek = dailyGroups.FirstOrDefault()?.Day.ToString() ?? "N/A",
            QuietestDayOfWeek = dailyGroups.LastOrDefault()?.Day.ToString() ?? "N/A",
            BusiestTimeSlot = peakHours.FirstOrDefault()?.DisplayName ?? "N/A",
            QuietestTimeSlot = lowTrafficHours.FirstOrDefault()?.DisplayName ?? "N/A",
            MorningRushCount = morningRush,
            EveningRushCount = eveningRush,
            WeekdayAverage = weekdayDays > 0 ? Math.Round((decimal)weekdayVisitors.Count / weekdayDays, 1) : 0,
            WeekendAverage = weekendDays > 0 ? Math.Round((decimal)weekendVisitors.Count / weekendDays, 1) : 0,
            Recommendations = GeneratePeakTimeRecommendations(peakHours, morningRush, eveningRush, totalVisitors)
        };
    }

    public async Task<VehicleAnalysisDto> GetVehicleAnalysisAsync(
        Guid societyId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;

        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= start && v.EntryTime <= end)
            .ToListAsync();

        var vehicleVisitors = visitors.Where(v => v.HasVehicle).ToList();
        var totalVisitors = visitors.Count;

        // Vehicle type breakdown
        var vehicleTypeGroups = vehicleVisitors
            .GroupBy(v => v.VehicleType ?? "Unknown")
            .Select(g => new VehicleTypeStatsDto
            {
                VehicleType = g.Key,
                Count = g.Count(),
                Percentage = vehicleVisitors.Count > 0 ? Math.Round((decimal)g.Count() / vehicleVisitors.Count * 100, 1) : 0,
                UniqueVehicles = g.Select(v => v.VehicleNumber).Distinct().Count(),
                PeakTime = GetPeakHour(g.ToList())
            })
            .OrderByDescending(v => v.Count)
            .ToList();

        // Hourly vehicle traffic
        var hourlyVehicleTraffic = Enumerable.Range(0, 24)
            .Select(hour =>
            {
                var count = vehicleVisitors.Count(v => v.EntryTime.Hour == hour);
                return new HourlyVehicleTrafficDto
                {
                    Hour = hour,
                    TimeSlot = $"{hour:00}:00 - {hour + 1:00}:00",
                    VehicleCount = count,
                    PercentageOfTotal = vehicleVisitors.Count > 0 ? Math.Round((decimal)count / vehicleVisitors.Count * 100, 1) : 0
                };
            }).ToList();

        // Peak vehicle hour
        var peakVehicleHour = hourlyVehicleTraffic.OrderByDescending(h => h.VehicleCount).FirstOrDefault();

        // Parking slots used
        var parkingSlotsUsed = vehicleVisitors.Count(v => !string.IsNullOrEmpty(v.ParkingSlot));

        // Repeat vehicles
        var repeatVehicles = vehicleVisitors
            .Where(v => !string.IsNullOrEmpty(v.VehicleNumber))
            .GroupBy(v => v.VehicleNumber)
            .Count(g => g.Count() > 1);

        return new VehicleAnalysisDto
        {
            TotalVehicleVisits = vehicleVisitors.Count,
            VehiclePercentage = totalVisitors > 0 ? Math.Round((decimal)vehicleVisitors.Count / totalVisitors * 100, 1) : 0,
            ByVehicleType = vehicleTypeGroups,
            ParkingSlotsUsed = parkingSlotsUsed,
            PeakVehicleHour = peakVehicleHour?.TimeSlot ?? "N/A",
            PeakVehicleHourCount = peakVehicleHour?.VehicleCount ?? 0,
            HourlyVehicleTraffic = hourlyVehicleTraffic,
            MostCommonVehicleType = vehicleTypeGroups.FirstOrDefault()?.VehicleType ?? "N/A",
            RepeatVehicles = repeatVehicles
        };
    }

    public async Task<List<UnitVisitorStatsDto>> GetUnitVisitorStatsAsync(
        Guid societyId, int topCount = 20, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;
        var totalDays = Math.Max(1, (end - start).Days);

        var unitStats = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= start && v.EntryTime <= end)
            .GroupBy(v => v.UnitId)
            .Select(g => new
            {
                UnitId = g.Key,
                TotalVisits = g.Count(),
                TotalPersonCount = g.Sum(v => v.NumberOfVisitors),
                UniqueVisitors = g.Select(v => v.Mobile).Distinct().Count(),
                FrequentVisitors = g.Count(v => v.IsFrequentVisitor),
                VisitsWithVehicles = g.Count(v => v.HasVehicle),
                DeniedVisits = g.Count(v => v.Status == "Denied"),
                Purposes = g.Select(v => v.Purpose).ToList(),
                LastVisit = g.Max(v => v.EntryTime),
                AvgDuration = g.Where(v => v.ExitTime.HasValue)
                    .Select(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes)
                    .DefaultIfEmpty(0)
                    .Average()
            })
            .OrderByDescending(x => x.TotalVisits)
            .Take(topCount)
            .ToListAsync();

        var unitIds = unitStats.Select(s => s.UnitId).ToList();
        var units = await _context.Units
            .Include(u => u.Building)
            .Include(u => u.Wing)
            .Include(u => u.PrimaryOwner)
            .Where(u => unitIds.Contains(u.UnitId))
            .ToDictionaryAsync(u => u.UnitId);

        var rank = 1;
        return unitStats.Select(s =>
        {
            units.TryGetValue(s.UnitId, out var unit);
            var mostCommonPurpose = s.Purposes.GroupBy(p => p).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key ?? "N/A";

            return new UnitVisitorStatsDto
            {
                UnitId = s.UnitId,
                UnitNumber = unit?.UnitNumber ?? "Unknown",
                BuildingName = unit?.Building?.Name ?? "Unknown",
                WingName = unit?.Wing?.Name ?? "",
                FloorNumber = unit?.Floor.ToString() ?? "",
                OwnerName = unit?.PrimaryOwner?.FullName ?? "Unknown",
                TotalVisits = s.TotalVisits,
                TotalPersonCount = s.TotalPersonCount,
                UniqueVisitors = s.UniqueVisitors,
                FrequentVisitors = s.FrequentVisitors,
                VisitsWithVehicles = s.VisitsWithVehicles,
                DeniedVisits = s.DeniedVisits,
                MostCommonPurpose = mostCommonPurpose,
                AverageVisitsPerDay = Math.Round((decimal)s.TotalVisits / totalDays, 2),
                AverageVisitDurationMinutes = Math.Round((decimal)s.AvgDuration, 1),
                LastVisit = s.LastVisit,
                Rank = rank++
            };
        }).ToList();
    }

    public async Task<List<VisitorTrendDto>> GetTrendsAsync(Guid societyId, int months = 12)
    {
        var endDate = DateTime.UtcNow;
        var startDate = endDate.AddMonths(-months);

        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= startDate && v.EntryTime <= endDate)
            .ToListAsync();

        var monthlyGroups = visitors
            .GroupBy(v => new { v.EntryTime.Year, v.EntryTime.Month })
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Month)
            .ToList();

        var trends = new List<VisitorTrendDto>();
        int? previousCount = null;

        foreach (var group in monthlyGroups)
        {
            var groupList = group.ToList();
            var totalVisitors = groupList.Count;
            var changeFromPrevious = previousCount.HasValue && previousCount.Value > 0
                ? Math.Round((decimal)(totalVisitors - previousCount.Value) / previousCount.Value * 100, 1)
                : 0;

            var peakHour = groupList.GroupBy(v => v.EntryTime.Hour)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            trends.Add(new VisitorTrendDto
            {
                Period = $"{group.Key.Year}-{group.Key.Month:00}",
                PeriodLabel = new DateTime(group.Key.Year, group.Key.Month, 1).ToString("MMM yyyy"),
                TotalVisitors = totalVisitors,
                TotalPersonCount = groupList.Sum(v => v.NumberOfVisitors),
                UniqueVisitors = groupList.Select(v => v.Mobile).Distinct().Count(),
                WithVehicles = groupList.Count(v => v.HasVehicle),
                Denied = groupList.Count(v => v.Status == "Denied"),
                AverageDurationMinutes = Math.Round((decimal)groupList
                    .Where(v => v.ExitTime.HasValue)
                    .Select(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes)
                    .DefaultIfEmpty(0)
                    .Average(), 1),
                PeakHour = peakHour != null ? $"{peakHour.Key:00}:00" : "N/A",
                ChangeFromPrevious = changeFromPrevious,
                Trend = changeFromPrevious > 5 ? "Increasing" : changeFromPrevious < -5 ? "Decreasing" : "Stable"
            });

            previousCount = totalVisitors;
        }

        return trends;
    }

    public async Task<VisitorHeatmapDto> GetHeatmapAsync(
        Guid societyId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;

        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= start && v.EntryTime <= end)
            .Select(v => new { v.EntryTime.DayOfWeek, v.EntryTime.Hour })
            .ToListAsync();

        var heatmapData = new List<HeatmapCellDto>();
        var dayNames = new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };

        for (int day = 0; day < 7; day++)
        {
            for (int hour = 0; hour < 24; hour++)
            {
                var count = visitors.Count(v => (int)v.DayOfWeek == day && v.Hour == hour);
                heatmapData.Add(new HeatmapCellDto
                {
                    DayOfWeek = day,
                    DayName = dayNames[day],
                    Hour = hour,
                    TimeSlot = $"{hour:00}:00",
                    VisitorCount = count,
                    Intensity = GetIntensity(count, visitors.Count)
                });
            }
        }

        var counts = heatmapData.Select(h => h.VisitorCount).ToList();

        return new VisitorHeatmapDto
        {
            Data = heatmapData,
            MaxValue = counts.Max(),
            MinValue = counts.Min(),
            AverageValue = (decimal)counts.Average()
        };
    }

    public async Task<FrequentVisitorAnalysisDto> GetFrequentVisitorAnalysisAsync(
        Guid societyId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;

        var visitors = await _context.Visitors
            .Include(v => v.Unit)
            .Where(v => v.SocietyId == societyId && v.EntryTime >= start && v.EntryTime <= end)
            .ToListAsync();

        var frequentVisitors = visitors.Where(v => v.IsFrequentVisitor).ToList();
        var totalVisitors = visitors.Count;

        // Group by mobile to find frequent visitors
        var visitorGroups = visitors
            .GroupBy(v => v.Mobile)
            .Where(g => g.Count() >= 3)
            .OrderByDescending(g => g.Count())
            .Take(20)
            .Select(g =>
            {
                var visits = g.ToList();
                var primaryPurpose = visits.GroupBy(v => v.Purpose).OrderByDescending(pg => pg.Count()).First().Key;

                return new FrequentVisitorDto
                {
                    Name = visits.First().Name,
                    Mobile = g.Key,
                    CompanyName = visits.FirstOrDefault(v => !string.IsNullOrEmpty(v.CompanyName))?.CompanyName,
                    VisitCount = visits.Count,
                    UnitsVisited = visits.Select(v => v.Unit?.UnitNumber ?? "Unknown").Distinct().ToList(),
                    PrimaryPurpose = primaryPurpose,
                    FirstVisit = visits.Min(v => v.EntryTime),
                    LastVisit = visits.Max(v => v.EntryTime),
                    AverageVisitDurationMinutes = Math.Round((decimal)visits
                        .Where(v => v.ExitTime.HasValue)
                        .Select(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes)
                        .DefaultIfEmpty(0)
                        .Average(), 1)
                };
            })
            .ToList();

        // New frequent visitors (registered in this period)
        var newFrequent = visitors
            .Where(v => v.IsFrequentVisitor && v.CreatedAt >= start)
            .Select(v => v.Mobile)
            .Distinct()
            .Count();

        return new FrequentVisitorAnalysisDto
        {
            TotalFrequentVisitors = frequentVisitors.Select(v => v.Mobile).Distinct().Count(),
            NewFrequentVisitors = newFrequent,
            TopFrequentVisitors = visitorGroups,
            FrequentVisitorPercentage = totalVisitors > 0
                ? Math.Round((decimal)frequentVisitors.Count / totalVisitors * 100, 1)
                : 0,
            AverageVisitsPerFrequent = visitorGroups.Any()
                ? Math.Round((decimal)visitorGroups.Average(v => v.VisitCount), 1)
                : 0
        };
    }

    public async Task<SecurityInsightsDto> GetSecurityInsightsAsync(
        Guid societyId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;

        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= start && v.EntryTime <= end)
            .ToListAsync();

        var deniedVisitors = visitors.Where(v => v.Status == "Denied").ToList();

        // Denial reasons
        var denialReasons = deniedVisitors
            .GroupBy(v => v.DenialReason ?? "Not specified")
            .Select(g => new DenialReasonDto
            {
                Reason = g.Key,
                Count = g.Count(),
                Percentage = deniedVisitors.Count > 0 ? Math.Round((decimal)g.Count() / deniedVisitors.Count * 100, 1) : 0
            })
            .OrderByDescending(r => r.Count)
            .ToList();

        // Late night visits (10 PM - 6 AM)
        var lateNightVisits = visitors.Count(v => v.EntryTime.Hour >= 22 || v.EntryTime.Hour < 6);
        var earlyMorningVisits = visitors.Count(v => v.EntryTime.Hour >= 5 && v.EntryTime.Hour < 7);

        // Long duration visits (> 4 hours)
        var longDurationVisits = visitors.Count(v =>
            v.ExitTime.HasValue && (v.ExitTime.Value - v.EntryTime).TotalHours > 4);

        // Quick in-out (< 5 minutes)
        var quickVisits = visitors.Count(v =>
            v.ExitTime.HasValue && (v.ExitTime.Value - v.EntryTime).TotalMinutes < 5);

        // High temperature flags
        var highTempFlags = visitors.Count(v => v.BodyTemperature.HasValue && v.BodyTemperature > 99.5m);

        // No ID proof
        var noIdProof = visitors.Count(v => string.IsNullOrEmpty(v.IdProofType));

        // Group visits
        var groupVisits = visitors.Count(v => v.NumberOfVisitors > 1);

        // Carrying items
        var carryingItems = visitors.Count(v => v.CarryingItems);

        // Generate alerts
        var alerts = GenerateSecurityAlerts(visitors, deniedVisitors, lateNightVisits, highTempFlags);

        // Generate recommendations
        var recommendations = GenerateSecurityRecommendations(visitors, deniedVisitors, lateNightVisits, noIdProof);

        return new SecurityInsightsDto
        {
            TotalDeniedEntries = deniedVisitors.Count,
            DenialReasons = denialReasons,
            BlacklistedAttempts = visitors.Count(v => v.IsBlacklisted),
            UnverifiedOtpEntries = visitors.Count(v => v.OtpSent && !v.OtpVerified),
            LateNightVisits = lateNightVisits,
            EarlyMorningVisits = earlyMorningVisits,
            LongDurationVisits = longDurationVisits,
            QuickInOutVisits = quickVisits,
            HighTemperatureFlags = highTempFlags,
            NoIdProofEntries = noIdProof,
            GroupVisits = groupVisits,
            CarryingItemsCount = carryingItems,
            Alerts = alerts,
            Recommendations = recommendations
        };
    }

    public async Task<VisitorReportExportResponseDto> ExportReportAsync(
        Guid societyId, VisitorReportExportRequestDto request)
    {
        var downloadResult = await DownloadReportAsync(societyId, request);
        if (downloadResult == null)
        {
            throw new InvalidOperationException("Failed to generate report");
        }

        var fileName = $"VisitorAnalysis_{DateTime.UtcNow:yyyyMMdd_HHmmss}.{request.Format.ToLower()}";
        using var stream = new MemoryStream(downloadResult.FileContent);
        var uploadResult = await _blobStorageService.UploadFileAsync(
            "visitor-reports",
            fileName,
            stream,
            downloadResult.ContentType);

        return new VisitorReportExportResponseDto
        {
            ExportId = Guid.NewGuid(),
            FileName = fileName,
            Format = request.Format,
            FileUrl = uploadResult.FileUrl ?? "",
            FileSizeBytes = downloadResult.FileContent.Length,
            GeneratedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            TotalVisitors = (await GetSummaryAsync(societyId, request.StartDate, request.EndDate)).TotalVisitors,
            ReportPeriod = $"{request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}"
        };
    }

    public async Task<VisitorReportDownloadDto?> DownloadReportAsync(
        Guid societyId, VisitorReportExportRequestDto request)
    {
        var query = new VisitorAnalysisQueryDto
        {
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            PageSize = 10000
        };

        var report = await GetAnalysisReportAsync(societyId, query);

        return request.Format.ToUpper() switch
        {
            "CSV" => GenerateCsvReport(report),
            "XLSX" => GenerateExcelReport(report, request),
            "PDF" => GeneratePdfReport(report, request),
            _ => GenerateCsvReport(report)
        };
    }

    #region Private Helper Methods

    private IQueryable<Visitor> GetFilteredQuery(
        Guid societyId, VisitorAnalysisQueryDto query, DateTime startDate, DateTime endDate)
    {
        var visitorsQuery = _context.Visitors
            .Include(v => v.Unit)
                .ThenInclude(u => u!.Building)
            .Include(v => v.CheckedInByUser)
            .Where(v => v.SocietyId == societyId && v.EntryTime >= startDate && v.EntryTime <= endDate);

        if (query.UnitId.HasValue)
            visitorsQuery = visitorsQuery.Where(v => v.UnitId == query.UnitId.Value);

        if (query.BuildingId.HasValue)
            visitorsQuery = visitorsQuery.Where(v => v.Unit != null && v.Unit.BuildingId == query.BuildingId.Value);

        if (!string.IsNullOrEmpty(query.Purpose))
            visitorsQuery = visitorsQuery.Where(v => v.Purpose == query.Purpose);

        if (!string.IsNullOrEmpty(query.VehicleType))
            visitorsQuery = visitorsQuery.Where(v => v.VehicleType == query.VehicleType);

        if (query.HasVehicle.HasValue)
            visitorsQuery = visitorsQuery.Where(v => v.HasVehicle == query.HasVehicle.Value);

        if (!string.IsNullOrEmpty(query.Status))
            visitorsQuery = visitorsQuery.Where(v => v.Status == query.Status);

        if (!string.IsNullOrEmpty(query.EntryGate))
            visitorsQuery = visitorsQuery.Where(v => v.EntryGate == query.EntryGate);

        if (query.IsPreApproved.HasValue)
            visitorsQuery = visitorsQuery.Where(v => v.IsPreApproved == query.IsPreApproved.Value);

        if (query.IsFrequentVisitor.HasValue)
            visitorsQuery = visitorsQuery.Where(v => v.IsFrequentVisitor == query.IsFrequentVisitor.Value);

        if (!string.IsNullOrEmpty(query.CompanyName))
            visitorsQuery = visitorsQuery.Where(v => v.CompanyName != null && v.CompanyName.Contains(query.CompanyName));

        return visitorsQuery;
    }

    private async Task<List<DailyTrafficDto>> GetDailyTrafficAsync(
        Guid societyId, DateTime startDate, DateTime endDate)
    {
        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= startDate && v.EntryTime <= endDate)
            .ToListAsync();

        var dailyGroups = visitors
            .GroupBy(v => v.EntryTime.Date)
            .OrderBy(g => g.Key)
            .ToList();

        var result = new List<DailyTrafficDto>();
        int? previousCount = null;

        foreach (var group in dailyGroups)
        {
            var dayVisitors = group.ToList();
            var peakHour = dayVisitors.GroupBy(v => v.EntryTime.Hour)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            var changeFromPrevious = previousCount.HasValue && previousCount.Value > 0
                ? Math.Round((decimal)(dayVisitors.Count - previousCount.Value) / previousCount.Value * 100, 1)
                : 0;

            result.Add(new DailyTrafficDto
            {
                Date = group.Key,
                DayName = group.Key.DayOfWeek.ToString(),
                TotalVisitors = dayVisitors.Count,
                TotalPersonCount = dayVisitors.Sum(v => v.NumberOfVisitors),
                CheckedIn = dayVisitors.Count(v => v.Status == "CheckedIn"),
                CheckedOut = dayVisitors.Count(v => v.Status == "CheckedOut"),
                Denied = dayVisitors.Count(v => v.Status == "Denied"),
                WithVehicles = dayVisitors.Count(v => v.HasVehicle),
                PreApproved = dayVisitors.Count(v => v.IsPreApproved),
                PeakHour = peakHour != null ? $"{peakHour.Key:00}:00" : "N/A",
                PeakHourCount = peakHour?.Count() ?? 0,
                ChangeFromPreviousDay = changeFromPrevious
            });

            previousCount = dayVisitors.Count;
        }

        return result;
    }

    private async Task<List<HourlyTrafficDto>> GetHourlyTrafficAsync(
        Guid societyId, DateTime startDate, DateTime endDate)
    {
        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= startDate && v.EntryTime <= endDate)
            .ToListAsync();

        var totalDays = Math.Max(1, (endDate - startDate).Days);
        var totalVisitors = visitors.Count;

        var hourlyGroups = visitors.GroupBy(v => v.EntryTime.Hour).ToDictionary(g => g.Key, g => g.ToList());
        var maxCount = hourlyGroups.Any() ? hourlyGroups.Values.Max(v => v.Count) : 0;

        return Enumerable.Range(0, 24).Select(hour =>
        {
            hourlyGroups.TryGetValue(hour, out var hourVisitors);
            var count = hourVisitors?.Count ?? 0;
            var avgCount = count / totalDays;

            return new HourlyTrafficDto
            {
                Hour = hour,
                TimeSlot = $"{hour:00}:00 - {hour + 1:00}:00",
                TotalVisitors = count,
                AverageVisitors = avgCount,
                PeakDayCount = hourVisitors?.GroupBy(v => v.EntryTime.Date).Max(g => g.Count()) ?? 0,
                PercentageOfTotal = totalVisitors > 0 ? Math.Round((decimal)count / totalVisitors * 100, 1) : 0,
                TrafficLevel = GetTrafficLevel(count, maxCount),
                IsPeakHour = count >= maxCount * 0.8m
            };
        }).ToList();
    }

    private async Task<List<PurposeBreakdownDto>> GetPurposeBreakdownAsync(
        Guid societyId, DateTime startDate, DateTime endDate)
    {
        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= startDate && v.EntryTime <= endDate)
            .ToListAsync();

        var totalVisitors = visitors.Count;

        return visitors
            .GroupBy(v => v.Purpose)
            .Select(g =>
            {
                var purposeVisitors = g.ToList();
                var peakHour = purposeVisitors.GroupBy(v => v.EntryTime.Hour)
                    .OrderByDescending(hg => hg.Count())
                    .FirstOrDefault();
                var topCompanies = purposeVisitors
                    .Where(v => !string.IsNullOrEmpty(v.CompanyName))
                    .GroupBy(v => v.CompanyName)
                    .OrderByDescending(cg => cg.Count())
                    .Take(3)
                    .Select(cg => cg.Key!)
                    .ToList();

                return new PurposeBreakdownDto
                {
                    Purpose = g.Key,
                    VisitCount = purposeVisitors.Count,
                    TotalPersonCount = purposeVisitors.Sum(v => v.NumberOfVisitors),
                    Percentage = totalVisitors > 0 ? Math.Round((decimal)purposeVisitors.Count / totalVisitors * 100, 1) : 0,
                    AverageDurationMinutes = Math.Round((decimal)purposeVisitors
                        .Where(v => v.ExitTime.HasValue)
                        .Select(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes)
                        .DefaultIfEmpty(0)
                        .Average(), 1),
                    WithVehicles = purposeVisitors.Count(v => v.HasVehicle),
                    PeakTime = peakHour != null ? $"{peakHour.Key:00}:00" : "N/A",
                    TopCompanies = topCompanies
                };
            })
            .OrderByDescending(p => p.VisitCount)
            .ToList();
    }

    private async Task<List<GateTrafficDto>> GetGateTrafficAsync(
        Guid societyId, DateTime startDate, DateTime endDate)
    {
        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= startDate && v.EntryTime <= endDate)
            .ToListAsync();

        var totalTraffic = visitors.Count;

        // Entry gates
        var entryGates = visitors
            .Where(v => !string.IsNullOrEmpty(v.EntryGate))
            .GroupBy(v => v.EntryGate)
            .ToDictionary(g => g.Key!, g => g.ToList());

        // Exit gates
        var exitGates = visitors
            .Where(v => !string.IsNullOrEmpty(v.ExitGate))
            .GroupBy(v => v.ExitGate)
            .ToDictionary(g => g.Key!, g => g.ToList());

        var allGates = entryGates.Keys.Union(exitGates.Keys).Distinct();

        return allGates.Select(gate =>
        {
            entryGates.TryGetValue(gate, out var entries);
            exitGates.TryGetValue(gate, out var exits);
            var entryCount = entries?.Count ?? 0;
            var exitCount = exits?.Count ?? 0;
            var total = entryCount + exitCount;

            var peakHour = entries?
                .GroupBy(v => v.EntryTime.Hour)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            return new GateTrafficDto
            {
                GateName = gate,
                TotalEntries = entryCount,
                TotalExits = exitCount,
                TotalTraffic = total,
                PercentageOfTotal = totalTraffic > 0 ? Math.Round((decimal)entryCount / totalTraffic * 100, 1) : 0,
                PeakHour = peakHour != null ? $"{peakHour.Key:00}:00" : "N/A",
                VehicleEntries = entries?.Count(v => v.HasVehicle) ?? 0,
                AverageProcessingTimeSeconds = 30 // Placeholder
            };
        }).OrderByDescending(g => g.TotalTraffic).ToList();
    }

    private async Task<List<CompanyVisitStatsDto>> GetTopCompaniesAsync(
        Guid societyId, DateTime startDate, DateTime endDate)
    {
        var visitors = await _context.Visitors
            .Include(v => v.Unit)
            .Where(v => v.SocietyId == societyId &&
                       v.EntryTime >= startDate &&
                       v.EntryTime <= endDate &&
                       !string.IsNullOrEmpty(v.CompanyName))
            .ToListAsync();

        var rank = 1;
        return visitors
            .GroupBy(v => v.CompanyName)
            .Select(g =>
            {
                var companyVisitors = g.ToList();
                var primaryPurpose = companyVisitors
                    .GroupBy(v => v.Purpose)
                    .OrderByDescending(pg => pg.Count())
                    .First().Key;

                return new CompanyVisitStatsDto
                {
                    CompanyName = g.Key!,
                    VisitCount = companyVisitors.Count,
                    PrimaryPurpose = primaryPurpose,
                    UniqueVisitors = companyVisitors.Select(v => v.Mobile).Distinct().Count(),
                    UnitsVisited = companyVisitors.Select(v => v.UnitId).Distinct().Count(),
                    AverageDurationMinutes = Math.Round((decimal)companyVisitors
                        .Where(v => v.ExitTime.HasValue)
                        .Select(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes)
                        .DefaultIfEmpty(0)
                        .Average(), 1),
                    LastVisit = companyVisitors.Max(v => v.EntryTime),
                    Rank = rank++
                };
            })
            .OrderByDescending(c => c.VisitCount)
            .Take(20)
            .ToList();
    }

    private async Task<List<VisitorLogEntryDto>> GetRecentVisitorsAsync(
        IQueryable<Visitor> query, VisitorAnalysisQueryDto queryParams)
    {
        var sortedQuery = queryParams.SortBy?.ToLower() switch
        {
            "name" => queryParams.SortOrder?.ToLower() == "asc"
                ? query.OrderBy(v => v.Name)
                : query.OrderByDescending(v => v.Name),
            "purpose" => queryParams.SortOrder?.ToLower() == "asc"
                ? query.OrderBy(v => v.Purpose)
                : query.OrderByDescending(v => v.Purpose),
            "unit" => queryParams.SortOrder?.ToLower() == "asc"
                ? query.OrderBy(v => v.Unit!.UnitNumber)
                : query.OrderByDescending(v => v.Unit!.UnitNumber),
            _ => queryParams.SortOrder?.ToLower() == "asc"
                ? query.OrderBy(v => v.EntryTime)
                : query.OrderByDescending(v => v.EntryTime)
        };

        var visitors = await sortedQuery
            .Skip((queryParams.PageNumber - 1) * queryParams.PageSize)
            .Take(queryParams.PageSize)
            .ToListAsync();

        return visitors.Select(v => new VisitorLogEntryDto
        {
            VisitorId = v.VisitorId,
            PassNumber = v.PassNumber,
            Name = v.Name,
            Mobile = v.Mobile,
            Purpose = v.Purpose,
            CompanyName = v.CompanyName,
            UnitNumber = v.Unit?.UnitNumber ?? "Unknown",
            BuildingName = v.Unit?.Building?.Name ?? "Unknown",
            EntryTime = v.EntryTime,
            ExitTime = v.ExitTime,
            Status = v.Status,
            HasVehicle = v.HasVehicle,
            VehicleType = v.VehicleType,
            VehicleNumber = v.VehicleNumber,
            NumberOfVisitors = v.NumberOfVisitors,
            IsPreApproved = v.IsPreApproved,
            IsFrequentVisitor = v.IsFrequentVisitor,
            EntryGate = v.EntryGate,
            ExitGate = v.ExitGate,
            DurationMinutes = v.ExitTime.HasValue
                ? (decimal)(v.ExitTime.Value - v.EntryTime).TotalMinutes
                : null,
            CheckedInByName = v.CheckedInByUser?.FullName ?? "Unknown"
        }).ToList();
    }

    private static string GetTrafficLevel(int count, int maxCount)
    {
        if (maxCount == 0) return "Low";
        var percentage = (decimal)count / maxCount;
        return percentage switch
        {
            >= 0.8m => "High",
            >= 0.5m => "Medium",
            _ => "Low"
        };
    }

    private static string GetIntensity(int count, int totalCount)
    {
        if (totalCount == 0) return "Low";
        var avgPerCell = (decimal)totalCount / 168; // 24 hours * 7 days
        var ratio = count / avgPerCell;
        return ratio switch
        {
            >= 2.0m => "VeryHigh",
            >= 1.5m => "High",
            >= 0.5m => "Medium",
            _ => "Low"
        };
    }

    private static string GetPeakHour(List<Visitor> visitors)
    {
        var peakHour = visitors.GroupBy(v => v.EntryTime.Hour)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();
        return peakHour != null ? $"{peakHour.Key:00}:00" : "N/A";
    }

    private static List<SecurityRecommendationDto> GeneratePeakTimeRecommendations(
        List<PeakPeriodDto> peakHours, int morningRush, int eveningRush, int totalVisitors)
    {
        var recommendations = new List<SecurityRecommendationDto>();

        if (peakHours.Any(p => p.PercentageOfTotal > 15))
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Staffing",
                Priority = "High",
                Title = "Peak Hour Staffing",
                Description = $"High traffic concentration during {peakHours.First().DisplayName}",
                ActionRequired = "Ensure additional security personnel during peak hours",
                Impact = "Improved visitor processing and reduced wait times"
            });
        }

        if (morningRush > totalVisitors * 0.2m)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Staffing",
                Priority = "Medium",
                Title = "Morning Rush Coverage",
                Description = $"Significant morning rush traffic: {morningRush} visitors (7-10 AM)",
                ActionRequired = "Schedule shift change after morning rush, not during",
                Impact = "Better service during high-traffic morning hours"
            });
        }

        if (eveningRush > totalVisitors * 0.2m)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Staffing",
                Priority = "Medium",
                Title = "Evening Rush Coverage",
                Description = $"Significant evening rush traffic: {eveningRush} visitors (5-8 PM)",
                ActionRequired = "Ensure adequate staffing for evening peak",
                Impact = "Efficient visitor management during evening hours"
            });
        }

        return recommendations;
    }

    private static List<SecurityAlertDto> GenerateSecurityAlerts(
        List<Visitor> visitors, List<Visitor> deniedVisitors, int lateNightVisits, int highTempFlags)
    {
        var alerts = new List<SecurityAlertDto>();

        if (deniedVisitors.Count > visitors.Count * 0.1m)
        {
            alerts.Add(new SecurityAlertDto
            {
                AlertType = "HighDenialRate",
                Severity = "Medium",
                Message = $"High denial rate: {deniedVisitors.Count} denied entries ({Math.Round((decimal)deniedVisitors.Count / visitors.Count * 100, 1)}%)",
                AffectedCount = deniedVisitors.Count,
                SuggestedAction = "Review denial reasons and update visitor policies if needed"
            });
        }

        if (lateNightVisits > 10)
        {
            alerts.Add(new SecurityAlertDto
            {
                AlertType = "LateNightActivity",
                Severity = "Low",
                Message = $"{lateNightVisits} late night/early morning visits detected (10 PM - 6 AM)",
                AffectedCount = lateNightVisits,
                SuggestedAction = "Review late-night visitor patterns and security protocols"
            });
        }

        if (highTempFlags > 0)
        {
            alerts.Add(new SecurityAlertDto
            {
                AlertType = "HealthFlag",
                Severity = "High",
                Message = $"{highTempFlags} visitors flagged with elevated temperature",
                AffectedCount = highTempFlags,
                SuggestedAction = "Review health screening protocols"
            });
        }

        var blacklistedAttempts = visitors.Count(v => v.IsBlacklisted);
        if (blacklistedAttempts > 0)
        {
            alerts.Add(new SecurityAlertDto
            {
                AlertType = "BlacklistAttempt",
                Severity = "High",
                Message = $"{blacklistedAttempts} entry attempts by blacklisted individuals",
                AffectedCount = blacklistedAttempts,
                SuggestedAction = "Review blacklist and alert security team"
            });
        }

        return alerts;
    }

    private static List<SecurityRecommendationDto> GenerateSecurityRecommendations(
        List<Visitor> visitors, List<Visitor> deniedVisitors, int lateNightVisits, int noIdProof)
    {
        var recommendations = new List<SecurityRecommendationDto>();
        var totalVisitors = visitors.Count;

        if (noIdProof > totalVisitors * 0.3m)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Verification",
                Priority = "High",
                Title = "ID Verification Compliance",
                Description = $"{noIdProof} visitors ({Math.Round((decimal)noIdProof / totalVisitors * 100, 1)}%) entered without ID proof",
                ActionRequired = "Enforce mandatory ID verification for all visitors",
                Impact = "Enhanced security and visitor accountability"
            });
        }

        var unverifiedOtp = visitors.Count(v => v.OtpSent && !v.OtpVerified);
        if (unverifiedOtp > totalVisitors * 0.1m)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Verification",
                Priority = "Medium",
                Title = "OTP Verification Rate",
                Description = $"{unverifiedOtp} visitors entered without OTP verification",
                ActionRequired = "Review OTP bypass policies and resident notification",
                Impact = "Better resident control over visitor access"
            });
        }

        if (lateNightVisits > 20)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Policy",
                Priority = "Medium",
                Title = "Late Night Visitor Policy",
                Description = $"Significant late-night visitor activity: {lateNightVisits} visits",
                ActionRequired = "Consider implementing stricter late-night visitor protocols",
                Impact = "Enhanced nighttime security"
            });
        }

        var groupVisits = visitors.Count(v => v.NumberOfVisitors > 3);
        if (groupVisits > 10)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Policy",
                Priority = "Low",
                Title = "Large Group Management",
                Description = $"{groupVisits} visits with more than 3 people",
                ActionRequired = "Consider advance notification requirement for large groups",
                Impact = "Better crowd management and security planning"
            });
        }

        return recommendations;
    }

    private VisitorReportDownloadDto GenerateCsvReport(VisitorAnalysisReportResponseDto report)
    {
        var sb = new StringBuilder();

        // Summary section
        sb.AppendLine("VISITOR ANALYSIS REPORT");
        sb.AppendLine($"Generated: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Period: {report.Summary.ReportPeriod}");
        sb.AppendLine();

        sb.AppendLine("SUMMARY");
        sb.AppendLine($"Total Visits,{report.Summary.TotalVisits}");
        sb.AppendLine($"Unique Visitors,{report.Summary.UniqueVisitors}");
        sb.AppendLine($"Total Person Count,{report.Summary.TotalPersonCount}");
        sb.AppendLine($"Visitors with Vehicles,{report.Summary.VisitorsWithVehicles}");
        sb.AppendLine($"Pre-Approved Visits,{report.Summary.PreApprovedVisits}");
        sb.AppendLine($"Average Visit Duration (min),{report.Summary.AverageVisitDurationMinutes}");
        sb.AppendLine($"Peak Day,{report.Summary.PeakDay}");
        sb.AppendLine($"Peak Hour,{report.Summary.PeakHour}");
        sb.AppendLine();

        // Daily traffic
        sb.AppendLine("DAILY TRAFFIC");
        sb.AppendLine("Date,Day,Total Visitors,Person Count,Checked In,Checked Out,Denied,With Vehicles,Peak Hour");
        foreach (var day in report.DailyTraffic)
        {
            sb.AppendLine($"{day.Date:yyyy-MM-dd},{day.DayName},{day.TotalVisitors},{day.TotalPersonCount},{day.CheckedIn},{day.CheckedOut},{day.Denied},{day.WithVehicles},{day.PeakHour}");
        }
        sb.AppendLine();

        // Hourly traffic
        sb.AppendLine("HOURLY TRAFFIC");
        sb.AppendLine("Hour,Time Slot,Total Visitors,Average,Traffic Level,Peak Hour");
        foreach (var hour in report.HourlyTraffic)
        {
            sb.AppendLine($"{hour.Hour},{hour.TimeSlot},{hour.TotalVisitors},{hour.AverageVisitors},{hour.TrafficLevel},{hour.IsPeakHour}");
        }
        sb.AppendLine();

        // Purpose breakdown
        sb.AppendLine("PURPOSE BREAKDOWN");
        sb.AppendLine("Purpose,Visit Count,Person Count,Percentage,Avg Duration (min),With Vehicles");
        foreach (var purpose in report.PurposeBreakdown)
        {
            sb.AppendLine($"{purpose.Purpose},{purpose.VisitCount},{purpose.TotalPersonCount},{purpose.Percentage}%,{purpose.AverageDurationMinutes},{purpose.WithVehicles}");
        }
        sb.AppendLine();

        // Top visited units
        sb.AppendLine("TOP VISITED UNITS");
        sb.AppendLine("Rank,Unit,Building,Total Visits,Unique Visitors,Most Common Purpose");
        foreach (var unit in report.TopVisitedUnits)
        {
            sb.AppendLine($"{unit.Rank},{unit.UnitNumber},{unit.BuildingName},{unit.TotalVisits},{unit.UniqueVisitors},{unit.MostCommonPurpose}");
        }
        sb.AppendLine();

        // Recent visitors
        sb.AppendLine("RECENT VISITORS");
        sb.AppendLine("Pass No,Name,Mobile,Purpose,Unit,Entry Time,Exit Time,Status,Vehicle");
        foreach (var visitor in report.RecentVisitors)
        {
            sb.AppendLine($"{visitor.PassNumber},{visitor.Name},{visitor.Mobile},{visitor.Purpose},{visitor.UnitNumber},{visitor.EntryTime:yyyy-MM-dd HH:mm},{visitor.ExitTime:yyyy-MM-dd HH:mm},{visitor.Status},{visitor.VehicleNumber ?? "N/A"}");
        }

        return new VisitorReportDownloadDto
        {
            FileContent = Encoding.UTF8.GetBytes(sb.ToString()),
            FileName = $"VisitorAnalysis_{DateTime.UtcNow:yyyyMMdd}.csv",
            ContentType = "text/csv"
        };
    }

    private VisitorReportDownloadDto GenerateExcelReport(
        VisitorAnalysisReportResponseDto report, VisitorReportExportRequestDto request)
    {
        // Excel generation would use a library like EPPlus or ClosedXML
        // For now, return CSV format
        _logger.LogInformation("Excel export requested - using CSV format as fallback");
        return GenerateCsvReport(report);
    }

    private VisitorReportDownloadDto GeneratePdfReport(
        VisitorAnalysisReportResponseDto report, VisitorReportExportRequestDto request)
    {
        // PDF generation would use a library like QuestPDF or iTextSharp
        // For now, return CSV format
        _logger.LogInformation("PDF export requested - using CSV format as fallback");
        return GenerateCsvReport(report);
    }

    #endregion
}
