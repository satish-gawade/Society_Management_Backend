using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.VendorReport;
using Society_Management.Models.Entities;
using System.Globalization;
using System.Text;

namespace Society_Management.Services;

public interface IVendorPerformanceReportService
{
    // Performance report
    Task<VendorPerformanceReportResponseDto> GetPerformanceReportAsync(Guid societyId, VendorPerformanceReportQueryDto query);

    // Quick metrics
    Task<VendorPerformanceSummaryDto> GetPerformanceSummaryAsync(Guid societyId);

    // Comparison
    Task<VendorComparisonResponseDto> CompareVendorsAsync(Guid societyId, VendorComparisonRequestDto request);

    // Export
    Task<VendorReportExportResponseDto> ExportReportAsync(Guid societyId, VendorReportExportRequestDto request);
    Task<VendorReportDownloadDto?> DownloadReportAsync(Guid societyId, VendorReportExportRequestDto request);
}

public class VendorPerformanceReportService : IVendorPerformanceReportService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<VendorPerformanceReportService> _logger;

    public VendorPerformanceReportService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        ILogger<VendorPerformanceReportService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _logger = logger;
    }

    #region Performance Report

    public async Task<VendorPerformanceReportResponseDto> GetPerformanceReportAsync(
        Guid societyId, VendorPerformanceReportQueryDto query)
    {
        try
        {
            var society = await _context.Societies.FindAsync(societyId);
            if (society == null)
            {
                return new VendorPerformanceReportResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            // Get vendors
            var vendorsQuery = _context.Vendors
                .Where(v => v.SocietyId == societyId);

            // Apply filters
            if (!string.IsNullOrEmpty(query.Category))
                vendorsQuery = vendorsQuery.Where(v => v.Category == query.Category);

            if (query.VendorId.HasValue)
                vendorsQuery = vendorsQuery.Where(v => v.VendorId == query.VendorId.Value);

            if (!string.IsNullOrEmpty(query.Status))
                vendorsQuery = vendorsQuery.Where(v => v.Status == query.Status);

            if (query.ActiveOnly == true)
                vendorsQuery = vendorsQuery.Where(v => v.Status == "Active");

            if (query.MinRating.HasValue)
                vendorsQuery = vendorsQuery.Where(v => v.Rating >= query.MinRating.Value);

            var vendors = await vendorsQuery.ToListAsync();

            // Get complaints handled by vendors (as a proxy for jobs)
            var vendorComplaints = await _context.Complaints
                .Where(c => c.SocietyId == societyId)
                .Where(c => c.AssignedVendorId != null)
                .Where(c => c.CreatedAt >= query.FromDate && c.CreatedAt <= query.ToDate.AddDays(1))
                .ToListAsync();

            // Get expenses for vendors (payments)
            var vendorExpenses = await _context.Expenses
                .Where(e => e.SocietyId == societyId)
                .Where(e => e.VendorId != null)
                .Where(e => e.ExpenseDate >= query.FromDate && e.ExpenseDate <= query.ToDate.AddDays(1))
                .ToListAsync();

            var report = new VendorPerformanceReportDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                FromDate = query.FromDate,
                ToDate = query.ToDate,
                ReportPeriod = $"{query.FromDate:MMM dd, yyyy} - {query.ToDate:MMM dd, yyyy}",
                GeneratedAt = DateTime.UtcNow
            };

            // Calculate summary
            report.Summary = CalculateSummary(vendors, vendorComplaints, vendorExpenses, query);

            // Calculate vendor metrics
            var vendorMetrics = vendors.Select(v => CalculateVendorMetrics(v, vendorComplaints, vendorExpenses)).ToList();

            // Sort
            vendorMetrics = SortVendorMetrics(vendorMetrics, query.SortBy, query.SortDirection);

            // Assign ranks
            for (int i = 0; i < vendorMetrics.Count; i++)
            {
                vendorMetrics[i].Rank = i + 1;
            }

            var totalCount = vendorMetrics.Count;

            // Paginate
            report.VendorMetrics = vendorMetrics
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToList();

            // Category breakdown
            if (query.IncludeCategoryBreakdown)
            {
                report.CategoryBreakdown = CalculateCategoryBreakdown(vendors, vendorComplaints, vendorExpenses);
            }

            // Rankings
            if (query.IncludeRankings)
            {
                report.Rankings = CalculateRankings(vendorMetrics);
            }

            // Monthly trends
            if (query.IncludeTrends)
            {
                report.MonthlyTrends = CalculateMonthlyTrends(vendors, vendorComplaints, query);
            }

            // Top performers
            report.TopPerformers = vendorMetrics
                .Where(v => v.PerformanceScore >= 80)
                .OrderByDescending(v => v.PerformanceScore)
                .Take(5)
                .Select(v => new TopPerformerDto
                {
                    VendorId = v.VendorId,
                    VendorName = v.VendorName,
                    Category = v.Category,
                    Rating = v.Rating,
                    JobsCompleted = v.JobsCompleted,
                    PerformanceScore = v.PerformanceScore,
                    PerformanceGrade = v.PerformanceGrade,
                    Achievements = v.Badges,
                    RecommendedFor = $"High priority {v.Category.ToLower()} work"
                })
                .ToList();

            // Underperformers
            report.Underperformers = vendorMetrics
                .Where(v => v.PerformanceScore < 60 || v.Rating < 3)
                .OrderBy(v => v.PerformanceScore)
                .Take(5)
                .Select(v => new UnderperformerDto
                {
                    VendorId = v.VendorId,
                    VendorName = v.VendorName,
                    Category = v.Category,
                    Rating = v.Rating,
                    PerformanceScore = v.PerformanceScore,
                    IssueAreas = GetIssueAreas(v),
                    RecommendedAction = GetRecommendedAction(v),
                    Priority = v.PerformanceScore < 40 ? "High" : v.PerformanceScore < 60 ? "Medium" : "Low"
                })
                .ToList();

            // Pagination
            report.Pagination = new PaginationInfoDto
            {
                CurrentPage = query.Page,
                PageSize = query.PageSize,
                TotalItems = totalCount,
                TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize),
                HasPreviousPage = query.Page > 1,
                HasNextPage = query.Page * query.PageSize < totalCount
            };

            // Recommendations
            report.Recommendations = GenerateRecommendations(vendorMetrics, report.Summary);

            return new VendorPerformanceReportResponseDto
            {
                Success = true,
                Message = "Vendor performance report generated successfully",
                Report = report
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating vendor performance report for society {SocietyId}", societyId);
            return new VendorPerformanceReportResponseDto
            {
                Success = false,
                Message = $"Error generating report: {ex.Message}"
            };
        }
    }

    private VendorPerformanceSummaryDto CalculateSummary(
        List<Vendor> vendors, List<Complaint> complaints, List<Expense> expenses,
        VendorPerformanceReportQueryDto query)
    {
        var activeVendors = vendors.Count(v => v.Status == "Active");
        var totalRatings = vendors.Sum(v => v.TotalRatings);
        var avgRating = vendors.Where(v => v.Rating.HasValue).Any()
            ? vendors.Where(v => v.Rating.HasValue).Average(v => v.Rating!.Value) : 0;

        var vendorComplaintGroups = complaints
            .Where(c => c.AssignedVendorId.HasValue)
            .GroupBy(c => c.AssignedVendorId)
            .ToList();

        var totalJobsCompleted = complaints.Count(c =>
            c.Status == "Resolved" || c.Status == "Closed");
        var totalJobsAssigned = complaints.Count(c => c.AssignedVendorId.HasValue);

        var summary = new VendorPerformanceSummaryDto
        {
            TotalVendors = vendors.Count,
            ActiveVendors = activeVendors,
            InactiveVendors = vendors.Count - activeVendors,
            NewVendorsThisPeriod = vendors.Count(v =>
                v.CreatedAt >= query.FromDate && v.CreatedAt <= query.ToDate),

            TotalJobsCompleted = totalJobsCompleted,
            TotalJobsAssigned = totalJobsAssigned,
            JobCompletionRate = totalJobsAssigned > 0
                ? Math.Round((decimal)totalJobsCompleted / totalJobsAssigned * 100, 2) : 0,
            AverageJobsPerVendor = vendors.Count > 0
                ? Math.Round((decimal)vendors.Sum(v => v.CompletedJobs) / vendors.Count, 2) : 0,

            AverageRating = Math.Round(avgRating, 2),
            TotalRatingsReceived = totalRatings,
            PositiveRatingPercentage = totalRatings > 0
                ? Math.Round((decimal)vendors.Count(v => v.Rating >= 4) / vendors.Count(v => v.Rating.HasValue) * 100, 2) : 0,

            TotalContractValue = vendors.Sum(v => v.ContractValue ?? 0),
            TotalPaymentsMade = expenses.Where(e => e.PaymentStatus == "Paid").Sum(e => e.PaidAmount),
            ActiveContracts = vendors.Count(v => v.ActiveContractId.HasValue),
            ExpiringContracts = vendors.Count(v =>
                v.ContractEndDate.HasValue &&
                v.ContractEndDate.Value <= DateTime.UtcNow.AddDays(30)),

            TotalCategories = vendors.Select(v => v.Category).Distinct().Count(),
            TopCategory = vendors.GroupBy(v => v.Category)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault()?.Key ?? "N/A"
        };

        // Estimate rating distribution
        var ratedVendors = vendors.Where(v => v.Rating.HasValue).ToList();
        summary.FiveStarRatings = ratedVendors.Count(v => v.Rating >= 4.5m);
        summary.FourStarRatings = ratedVendors.Count(v => v.Rating >= 3.5m && v.Rating < 4.5m);
        summary.ThreeStarRatings = ratedVendors.Count(v => v.Rating >= 2.5m && v.Rating < 3.5m);
        summary.TwoStarRatings = ratedVendors.Count(v => v.Rating >= 1.5m && v.Rating < 2.5m);
        summary.OneStarRatings = ratedVendors.Count(v => v.Rating < 1.5m);

        return summary;
    }

    private VendorMetricsDto CalculateVendorMetrics(
        Vendor vendor, List<Complaint> allComplaints, List<Expense> allExpenses)
    {
        var vendorComplaints = allComplaints.Where(c => c.AssignedVendorId == vendor.VendorId).ToList();
        var vendorExpenses = allExpenses.Where(e => e.VendorId == vendor.VendorId).ToList();

        var jobsCompleted = vendorComplaints.Count(c => c.Status == "Resolved" || c.Status == "Closed");
        var jobsAssigned = vendorComplaints.Count;
        var completionRate = jobsAssigned > 0 ? Math.Round((decimal)jobsCompleted / jobsAssigned * 100, 2) : 0;

        // Calculate performance score (weighted)
        var ratingScore = (vendor.Rating ?? 0) * 20; // 0-100
        var completionScore = completionRate;
        var volumeScore = Math.Min(100, vendor.CompletedJobs * 2); // Cap at 100

        var performanceScore = Math.Round(
            (ratingScore * 0.4m) + (completionScore * 0.4m) + (volumeScore * 0.2m), 2);

        var metrics = new VendorMetricsDto
        {
            VendorId = vendor.VendorId,
            VendorName = vendor.Name,
            VendorCode = vendor.VendorCode,
            Category = vendor.Category,
            SubCategory = vendor.SubCategory,
            VendorType = vendor.VendorType,
            Status = vendor.Status,
            ContactPerson = vendor.ContactPerson,
            Phone = vendor.PrimaryPhone,
            Email = vendor.Email,

            Rating = vendor.Rating ?? 0,
            TotalRatings = vendor.TotalRatings,
            RatingTrend = 0, // Would need historical data
            RatingTrendDirection = "Stable",

            JobsCompleted = jobsCompleted,
            JobsAssigned = jobsAssigned,
            JobsPending = vendorComplaints.Count(c => c.Status == "InProgress" || c.Status == "Assigned"),
            JobsCancelled = vendorComplaints.Count(c => c.Status == "Cancelled"),
            CompletionRate = completionRate,
            OnTimeRate = completionRate, // Simplified

            ComplaintsHandled = vendorComplaints.Count,
            ComplaintsResolved = jobsCompleted,
            ComplaintResolutionRate = completionRate,

            HasActiveContract = vendor.ActiveContractId.HasValue,
            ContractEndDate = vendor.ContractEndDate,
            ContractValue = vendor.ContractValue,
            DaysUntilContractExpiry = vendor.ContractEndDate.HasValue
                ? Math.Max(0, (vendor.ContractEndDate.Value - DateTime.UtcNow).Days) : 0,

            PerformanceScore = performanceScore,
            PerformanceGrade = GetGrade(performanceScore)
        };

        // Badges
        if (vendor.Rating >= 4.5m) metrics.Badges.Add("⭐ Highly Rated");
        if (vendor.CompletedJobs >= 50) metrics.Badges.Add("🏆 Experienced");
        if (completionRate >= 95) metrics.Badges.Add("✓ Reliable");
        if (vendor.IsAvailable24x7) metrics.Badges.Add("🕐 24/7 Available");

        return metrics;
    }

    private string GetGrade(decimal score)
    {
        return score switch
        {
            >= 95 => "A+",
            >= 90 => "A",
            >= 85 => "A-",
            >= 80 => "B+",
            >= 75 => "B",
            >= 70 => "B-",
            >= 65 => "C+",
            >= 60 => "C",
            >= 55 => "C-",
            >= 50 => "D",
            _ => "F"
        };
    }

    private List<string> GetIssueAreas(VendorMetricsDto vendor)
    {
        var issues = new List<string>();

        if (vendor.Rating < 3) issues.Add("Low customer rating");
        if (vendor.CompletionRate < 70) issues.Add("Poor job completion rate");
        if (vendor.JobsCompleted < 5 && vendor.JobsAssigned > 10) issues.Add("High pending jobs");

        return issues;
    }

    private string GetRecommendedAction(VendorMetricsDto vendor)
    {
        if (vendor.PerformanceScore < 40)
            return "Consider termination or service improvement plan";
        if (vendor.Rating < 3)
            return "Conduct service quality review meeting";
        if (vendor.CompletionRate < 70)
            return "Address workload management issues";

        return "Monitor closely and provide feedback";
    }

    private List<VendorMetricsDto> SortVendorMetrics(
        List<VendorMetricsDto> metrics, string sortBy, string sortDirection)
    {
        var isDesc = sortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase);

        return (sortBy.ToLower(), isDesc) switch
        {
            ("rating", true) => metrics.OrderByDescending(v => v.Rating).ToList(),
            ("rating", false) => metrics.OrderBy(v => v.Rating).ToList(),
            ("completedjobs", true) => metrics.OrderByDescending(v => v.JobsCompleted).ToList(),
            ("completedjobs", false) => metrics.OrderBy(v => v.JobsCompleted).ToList(),
            ("name", true) => metrics.OrderByDescending(v => v.VendorName).ToList(),
            ("name", false) => metrics.OrderBy(v => v.VendorName).ToList(),
            ("category", true) => metrics.OrderByDescending(v => v.Category).ToList(),
            ("category", false) => metrics.OrderBy(v => v.Category).ToList(),
            ("performancescore", true) => metrics.OrderByDescending(v => v.PerformanceScore).ToList(),
            ("performancescore", false) => metrics.OrderBy(v => v.PerformanceScore).ToList(),
            _ => metrics.OrderByDescending(v => v.PerformanceScore).ToList()
        };
    }

    private List<CategoryPerformanceDto> CalculateCategoryBreakdown(
        List<Vendor> vendors, List<Complaint> complaints, List<Expense> expenses)
    {
        return vendors
            .GroupBy(v => v.Category)
            .Select(g =>
            {
                var categoryVendors = g.ToList();
                var categoryVendorIds = categoryVendors.Select(v => v.VendorId).ToList();
                var categoryComplaints = complaints
                    .Where(c => c.AssignedVendorId.HasValue && categoryVendorIds.Contains(c.AssignedVendorId.Value))
                    .ToList();

                var topVendor = categoryVendors.OrderByDescending(v => v.Rating ?? 0).FirstOrDefault();

                return new CategoryPerformanceDto
                {
                    Category = g.Key,
                    VendorCount = categoryVendors.Count,
                    ActiveVendors = categoryVendors.Count(v => v.Status == "Active"),
                    TotalJobsCompleted = categoryComplaints.Count(c => c.Status == "Resolved" || c.Status == "Closed"),
                    AverageRating = categoryVendors.Where(v => v.Rating.HasValue).Any()
                        ? Math.Round(categoryVendors.Where(v => v.Rating.HasValue).Average(v => v.Rating!.Value), 2) : 0,
                    TotalContractValue = categoryVendors.Sum(v => v.ContractValue ?? 0),
                    TopVendorName = topVendor?.Name ?? "N/A",
                    TopVendorRating = topVendor?.Rating ?? 0
                };
            })
            .OrderByDescending(c => c.VendorCount)
            .ToList();
    }

    private VendorRankingsDto CalculateRankings(List<VendorMetricsDto> metrics)
    {
        var rankings = new VendorRankingsDto();

        // By overall score
        rankings.ByOverallScore = metrics
            .OrderByDescending(v => v.PerformanceScore)
            .Take(10)
            .Select((v, i) => CreateRankEntry(v, i + 1, "Overall Score", v.PerformanceScore))
            .ToList();

        // By rating
        rankings.ByRating = metrics
            .OrderByDescending(v => v.Rating)
            .Take(10)
            .Select((v, i) => CreateRankEntry(v, i + 1, "Rating", v.Rating))
            .ToList();

        // By jobs completed
        rankings.ByJobsCompleted = metrics
            .OrderByDescending(v => v.JobsCompleted)
            .Take(10)
            .Select((v, i) => CreateRankEntry(v, i + 1, "Jobs Completed", v.JobsCompleted))
            .ToList();

        // By on-time rate
        rankings.ByOnTimeRate = metrics
            .OrderByDescending(v => v.OnTimeRate)
            .Take(10)
            .Select((v, i) => CreateRankEntry(v, i + 1, "On-Time Rate", v.OnTimeRate))
            .ToList();

        // By category
        var categories = metrics.Select(v => v.Category).Distinct();
        foreach (var category in categories)
        {
            var categoryMetrics = metrics.Where(v => v.Category == category)
                .OrderByDescending(v => v.PerformanceScore)
                .Take(5)
                .Select((v, i) => CreateRankEntry(v, i + 1, "Category Score", v.PerformanceScore))
                .ToList();

            if (categoryMetrics.Count > 0)
            {
                rankings.ByCategory[category] = categoryMetrics;
            }
        }

        return rankings;
    }

    private VendorRankDto CreateRankEntry(VendorMetricsDto vendor, int rank, string metric, decimal score)
    {
        return new VendorRankDto
        {
            Rank = rank,
            PreviousRank = rank, // Would need historical data
            RankChange = 0,
            RankChangeIcon = "→",
            VendorId = vendor.VendorId,
            VendorName = vendor.VendorName,
            Category = vendor.Category,
            Score = score,
            Metric = metric
        };
    }

    private List<MonthlyVendorTrendDto> CalculateMonthlyTrends(
        List<Vendor> vendors, List<Complaint> complaints, VendorPerformanceReportQueryDto query)
    {
        var trends = new List<MonthlyVendorTrendDto>();

        var current = new DateTime(query.FromDate.Year, query.FromDate.Month, 1);
        while (current <= query.ToDate)
        {
            var monthEnd = current.AddMonths(1).AddDays(-1);

            var monthComplaints = complaints
                .Where(c => c.CreatedAt.Year == current.Year && c.CreatedAt.Month == current.Month)
                .ToList();

            var activeVendors = vendors.Count(v =>
                v.Status == "Active" &&
                v.CreatedAt <= monthEnd);

            var newVendors = vendors.Count(v =>
                v.CreatedAt.Year == current.Year && v.CreatedAt.Month == current.Month);

            trends.Add(new MonthlyVendorTrendDto
            {
                Year = current.Year,
                Month = current.Month,
                MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(current.Month),
                Period = $"{CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(current.Month)} {current.Year}",
                ActiveVendors = activeVendors,
                JobsCompleted = monthComplaints.Count(c => c.Status == "Resolved" || c.Status == "Closed"),
                AverageRating = vendors.Where(v => v.Rating.HasValue).Any()
                    ? Math.Round(vendors.Where(v => v.Rating.HasValue).Average(v => v.Rating!.Value), 2) : 0,
                NewVendors = newVendors
            });

            current = current.AddMonths(1);
        }

        // Calculate growth
        for (int i = 1; i < trends.Count; i++)
        {
            if (trends[i - 1].JobsCompleted > 0)
            {
                trends[i].JobsGrowth = Math.Round(
                    (decimal)(trends[i].JobsCompleted - trends[i - 1].JobsCompleted) / trends[i - 1].JobsCompleted * 100, 2);
            }
            trends[i].RatingChange = trends[i].AverageRating - trends[i - 1].AverageRating;
        }

        return trends;
    }

    private List<VendorRecommendationDto> GenerateRecommendations(
        List<VendorMetricsDto> metrics, VendorPerformanceSummaryDto summary)
    {
        var recommendations = new List<VendorRecommendationDto>();

        // Low overall rating
        if (summary.AverageRating < 3.5m)
        {
            recommendations.Add(new VendorRecommendationDto
            {
                Type = "Warning",
                Title = "Low Average Vendor Rating",
                Description = $"Average vendor rating is {summary.AverageRating}/5. Consider reviewing vendor selection criteria.",
                Category = "Quality"
            });
        }

        // Expiring contracts
        if (summary.ExpiringContracts > 0)
        {
            recommendations.Add(new VendorRecommendationDto
            {
                Type = "Action",
                Title = "Contracts Expiring Soon",
                Description = $"{summary.ExpiringContracts} vendor contract(s) expiring within 30 days. Review and renew.",
                Category = "Contracts"
            });
        }

        // Underperformers
        var underperformers = metrics.Where(v => v.PerformanceScore < 50).ToList();
        if (underperformers.Count > 0)
        {
            recommendations.Add(new VendorRecommendationDto
            {
                Type = "Warning",
                Title = "Underperforming Vendors",
                Description = $"{underperformers.Count} vendor(s) with performance score below 50. Consider service improvement plans.",
                Category = "Performance"
            });
        }

        // Category coverage
        if (summary.TotalCategories < 3)
        {
            recommendations.Add(new VendorRecommendationDto
            {
                Type = "Info",
                Title = "Limited Vendor Categories",
                Description = "Consider onboarding vendors in additional service categories for comprehensive coverage.",
                Category = "Coverage"
            });
        }

        return recommendations;
    }

    #endregion

    #region Quick Summary

    public async Task<VendorPerformanceSummaryDto> GetPerformanceSummaryAsync(Guid societyId)
    {
        var vendors = await _context.Vendors
            .Where(v => v.SocietyId == societyId)
            .ToListAsync();

        var fromDate = DateTime.UtcNow.AddMonths(-1);
        var toDate = DateTime.UtcNow;

        var complaints = await _context.Complaints
            .Where(c => c.SocietyId == societyId && c.AssignedVendorId != null)
            .Where(c => c.CreatedAt >= fromDate)
            .ToListAsync();

        var expenses = await _context.Expenses
            .Where(e => e.SocietyId == societyId && e.VendorId != null)
            .Where(e => e.ExpenseDate >= fromDate)
            .ToListAsync();

        var query = new VendorPerformanceReportQueryDto { FromDate = fromDate, ToDate = toDate };
        return CalculateSummary(vendors, complaints, expenses, query);
    }

    #endregion

    #region Comparison

    public async Task<VendorComparisonResponseDto> CompareVendorsAsync(
        Guid societyId, VendorComparisonRequestDto request)
    {
        try
        {
            var vendors = await _context.Vendors
                .Where(v => v.SocietyId == societyId)
                .Where(v => request.VendorIds.Contains(v.VendorId))
                .ToListAsync();

            if (vendors.Count < 2)
            {
                return new VendorComparisonResponseDto
                {
                    Success = false,
                    Message = "At least 2 vendors required for comparison"
                };
            }

            var complaints = await _context.Complaints
                .Where(c => c.SocietyId == societyId && c.AssignedVendorId != null)
                .Where(c => c.CreatedAt >= request.FromDate && c.CreatedAt <= request.ToDate.AddDays(1))
                .ToListAsync();

            var expenses = await _context.Expenses
                .Where(e => e.SocietyId == societyId && e.VendorId != null)
                .Where(e => e.ExpenseDate >= request.FromDate && e.ExpenseDate <= request.ToDate.AddDays(1))
                .ToListAsync();

            var vendorMetrics = vendors
                .Select(v => CalculateVendorMetrics(v, complaints, expenses))
                .OrderByDescending(v => v.PerformanceScore)
                .ToList();

            for (int i = 0; i < vendorMetrics.Count; i++)
            {
                vendorMetrics[i].Rank = i + 1;
            }

            var bestOverall = vendorMetrics.First();
            var highestRated = vendorMetrics.OrderByDescending(v => v.Rating).First();
            var mostJobs = vendorMetrics.OrderByDescending(v => v.JobsCompleted).First();

            var comparison = new VendorComparisonDto
            {
                FromDate = request.FromDate,
                ToDate = request.ToDate,
                Period = $"{request.FromDate:MMM dd, yyyy} - {request.ToDate:MMM dd, yyyy}",
                Vendors = vendorMetrics,
                ComparisonSummary = new ComparisonSummaryDto
                {
                    BestOverallVendorId = bestOverall.VendorId,
                    BestOverallVendorName = bestOverall.VendorName,
                    HighestRatedVendorId = highestRated.VendorId,
                    HighestRatedVendorName = highestRated.VendorName,
                    MostJobsVendorId = mostJobs.VendorId,
                    MostJobsVendorName = mostJobs.VendorName,
                    Winner = bestOverall.VendorName,
                    WinningCriteria = $"Highest overall performance score ({bestOverall.PerformanceScore})"
                }
            };

            return new VendorComparisonResponseDto
            {
                Success = true,
                Message = "Vendor comparison generated successfully",
                Comparison = comparison
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error comparing vendors for society {SocietyId}", societyId);
            return new VendorComparisonResponseDto
            {
                Success = false,
                Message = $"Error: {ex.Message}"
            };
        }
    }

    #endregion

    #region Export

    public async Task<VendorReportExportResponseDto> ExportReportAsync(
        Guid societyId, VendorReportExportRequestDto request)
    {
        try
        {
            var downloadResult = await DownloadReportAsync(societyId, request);
            if (downloadResult == null)
            {
                return new VendorReportExportResponseDto
                {
                    Success = false,
                    Message = "Failed to generate export file"
                };
            }

            var containerName = "vendor-reports";
            var blobName = $"{societyId}/{DateTime.UtcNow:yyyy/MM}/{downloadResult.FileName}";

            using var stream = new MemoryStream(downloadResult.Content);
            var uploadResult = await _blobStorageService.UploadFileAsync(
                containerName, blobName, stream, downloadResult.ContentType);

            if (!uploadResult.Success)
            {
                return new VendorReportExportResponseDto
                {
                    Success = false,
                    Message = "Failed to upload export file to storage"
                };
            }

            return new VendorReportExportResponseDto
            {
                Success = true,
                Message = "Report exported successfully",
                FileName = downloadResult.FileName,
                FileUrl = uploadResult.FileUrl,
                ContentType = downloadResult.ContentType,
                FileSizeBytes = downloadResult.Content.Length,
                GeneratedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting vendor report for society {SocietyId}", societyId);
            return new VendorReportExportResponseDto
            {
                Success = false,
                Message = $"Error: {ex.Message}"
            };
        }
    }

    public async Task<VendorReportDownloadDto?> DownloadReportAsync(
        Guid societyId, VendorReportExportRequestDto request)
    {
        try
        {
            var query = new VendorPerformanceReportQueryDto
            {
                FromDate = request.FromDate,
                ToDate = request.ToDate,
                Category = request.Category,
                VendorId = request.VendorId,
                IncludeDetailedMetrics = request.IncludeDetailedMetrics,
                IncludeCategoryBreakdown = request.IncludeCategoryBreakdown,
                IncludeRankings = request.IncludeRankings,
                IncludeTrends = true,
                Page = 1,
                PageSize = 10000
            };

            var reportResponse = await GetPerformanceReportAsync(societyId, query);
            if (!reportResponse.Success || reportResponse.Report == null)
            {
                return null;
            }

            var format = request.Format.ToLower();
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var fileName = $"vendor_performance_report_{timestamp}.{format}";

            byte[] content;
            string contentType;

            switch (format)
            {
                case "csv":
                    content = GenerateCsvContent(reportResponse.Report);
                    contentType = "text/csv";
                    break;

                case "xlsx":
                    content = GenerateExcelContent(reportResponse.Report, request);
                    contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    break;

                case "pdf":
                    content = GeneratePdfContent(reportResponse.Report, request);
                    contentType = "application/pdf";
                    break;

                default:
                    return null;
            }

            return new VendorReportDownloadDto
            {
                Content = content,
                FileName = fileName,
                ContentType = contentType
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading vendor report for society {SocietyId}", societyId);
            return null;
        }
    }

    private byte[] GenerateCsvContent(VendorPerformanceReportDto report)
    {
        var sb = new StringBuilder();

        sb.AppendLine("Vendor Name,Vendor Code,Category,Status,Rating,Jobs Completed,Completion Rate %,Performance Score,Grade,Contact,Phone,Email");

        foreach (var v in report.VendorMetrics)
        {
            sb.AppendLine($"\"{v.VendorName}\",\"{v.VendorCode}\",\"{v.Category}\",\"{v.Status}\",{v.Rating},{v.JobsCompleted},{v.CompletionRate},{v.PerformanceScore},{v.PerformanceGrade},\"{v.ContactPerson}\",\"{v.Phone}\",\"{v.Email}\"");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private byte[] GenerateExcelContent(VendorPerformanceReportDto report, VendorReportExportRequestDto request)
    {
        var sb = new StringBuilder();

        // Summary
        if (request.IncludeSummary)
        {
            sb.AppendLine("VENDOR PERFORMANCE REPORT");
            sb.AppendLine($"Society:,{report.SocietyName}");
            sb.AppendLine($"Period:,{report.ReportPeriod}");
            sb.AppendLine($"Generated:,{report.GeneratedAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("SUMMARY");
            sb.AppendLine($"Total Vendors:,{report.Summary.TotalVendors}");
            sb.AppendLine($"Active Vendors:,{report.Summary.ActiveVendors}");
            sb.AppendLine($"Average Rating:,{report.Summary.AverageRating}/5");
            sb.AppendLine($"Total Jobs Completed:,{report.Summary.TotalJobsCompleted}");
            sb.AppendLine($"Job Completion Rate:,{report.Summary.JobCompletionRate}%");
            sb.AppendLine($"Total Contract Value:,₹{report.Summary.TotalContractValue:N2}");
            sb.AppendLine($"Active Contracts:,{report.Summary.ActiveContracts}");
            sb.AppendLine($"Expiring Contracts:,{report.Summary.ExpiringContracts}");
            sb.AppendLine();
        }

        // Category breakdown
        if (request.IncludeCategoryBreakdown && report.CategoryBreakdown.Count > 0)
        {
            sb.AppendLine("CATEGORY BREAKDOWN");
            sb.AppendLine("Category,Vendors,Active,Jobs Completed,Avg Rating,Contract Value,Top Vendor");
            foreach (var c in report.CategoryBreakdown)
            {
                sb.AppendLine($"\"{c.Category}\",{c.VendorCount},{c.ActiveVendors},{c.TotalJobsCompleted},{c.AverageRating},{c.TotalContractValue:N2},\"{c.TopVendorName}\"");
            }
            sb.AppendLine();
        }

        // Vendor metrics
        if (request.IncludeDetailedMetrics)
        {
            sb.AppendLine("VENDOR DETAILS");
            sb.AppendLine("Rank,Vendor Name,Code,Category,Status,Rating,Ratings Count,Jobs Completed,Jobs Assigned,Completion Rate,Performance Score,Grade,Contact,Phone,Email,Contract Value,Contract End");
            foreach (var v in report.VendorMetrics)
            {
                sb.AppendLine($"{v.Rank},\"{v.VendorName}\",\"{v.VendorCode}\",\"{v.Category}\",\"{v.Status}\",{v.Rating},{v.TotalRatings},{v.JobsCompleted},{v.JobsAssigned},{v.CompletionRate}%,{v.PerformanceScore},{v.PerformanceGrade},\"{v.ContactPerson}\",\"{v.Phone}\",\"{v.Email}\",{v.ContractValue ?? 0:N2},{v.ContractEndDate?.ToString("yyyy-MM-dd") ?? "N/A"}");
            }
            sb.AppendLine();
        }

        // Rankings
        if (request.IncludeRankings && report.Rankings.ByOverallScore.Count > 0)
        {
            sb.AppendLine("TOP 10 VENDORS BY OVERALL SCORE");
            sb.AppendLine("Rank,Vendor Name,Category,Score");
            foreach (var r in report.Rankings.ByOverallScore)
            {
                sb.AppendLine($"{r.Rank},\"{r.VendorName}\",\"{r.Category}\",{r.Score}");
            }
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private byte[] GeneratePdfContent(VendorPerformanceReportDto report, VendorReportExportRequestDto request)
    {
        var sb = new StringBuilder();

        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine("              VENDOR PERFORMANCE REPORT");
        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine();
        sb.AppendLine($"Society: {report.SocietyName}");
        sb.AppendLine($"Period: {report.ReportPeriod}");
        sb.AppendLine($"Generated: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine();

        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine("SUMMARY");
        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine($"Total Vendors:              {report.Summary.TotalVendors,10}");
        sb.AppendLine($"Active Vendors:             {report.Summary.ActiveVendors,10}");
        sb.AppendLine($"Average Rating:             {report.Summary.AverageRating,10:F2}/5");
        sb.AppendLine($"Total Jobs Completed:       {report.Summary.TotalJobsCompleted,10}");
        sb.AppendLine($"Job Completion Rate:        {report.Summary.JobCompletionRate,9}%");
        sb.AppendLine($"Positive Rating %:          {report.Summary.PositiveRatingPercentage,9}%");
        sb.AppendLine($"Total Contract Value:       ₹{report.Summary.TotalContractValue,12:N0}");
        sb.AppendLine($"Active Contracts:           {report.Summary.ActiveContracts,10}");
        sb.AppendLine($"Expiring (30 days):         {report.Summary.ExpiringContracts,10}");
        sb.AppendLine();

        if (report.TopPerformers.Count > 0)
        {
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine("TOP PERFORMERS");
            sb.AppendLine("-".PadRight(80, '-'));
            foreach (var p in report.TopPerformers)
            {
                sb.AppendLine($"🏆 {p.VendorName} ({p.Category})");
                sb.AppendLine($"   Rating: {p.Rating}/5 | Jobs: {p.JobsCompleted} | Score: {p.PerformanceScore} ({p.PerformanceGrade})");
            }
            sb.AppendLine();
        }

        if (report.Underperformers.Count > 0)
        {
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine("NEEDS ATTENTION");
            sb.AppendLine("-".PadRight(80, '-'));
            foreach (var u in report.Underperformers)
            {
                sb.AppendLine($"⚠️ {u.VendorName} ({u.Category}) - Score: {u.PerformanceScore}");
                sb.AppendLine($"   Issues: {string.Join(", ", u.IssueAreas)}");
                sb.AppendLine($"   Action: {u.RecommendedAction}");
            }
            sb.AppendLine();
        }

        if (report.Recommendations.Count > 0)
        {
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine("RECOMMENDATIONS");
            sb.AppendLine("-".PadRight(80, '-'));
            foreach (var r in report.Recommendations)
            {
                var icon = r.Type == "Warning" ? "⚠️" : r.Type == "Action" ? "📋" : "ℹ️";
                sb.AppendLine($"{icon} {r.Title}");
                sb.AppendLine($"   {r.Description}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine("                       END OF REPORT");
        sb.AppendLine("=".PadRight(80, '='));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    #endregion
}
