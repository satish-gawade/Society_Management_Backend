using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.DefaulterReport;
using Society_Management.Models.Entities;
using System.Text;

namespace Society_Management.Services;

public interface IDefaulterReportService
{
    // Defaulter report
    Task<DefaulterReportResponseDto> GetDefaulterReportAsync(Guid societyId, DefaulterReportQueryDto query);

    // Quick stats
    Task<DefaulterSummaryDto> GetDefaulterSummaryAsync(Guid societyId);

    // Aging analysis
    Task<DefaulterAgingAnalysisDto> GetAgingAnalysisAsync(Guid societyId, Guid? buildingId = null);

    // Export
    Task<DefaulterReportExportResponseDto> ExportReportAsync(Guid societyId, DefaulterReportExportRequestDto request);
    Task<DefaulterReportDownloadDto?> DownloadReportAsync(Guid societyId, DefaulterReportExportRequestDto request);

    // Communication
    Task<SendReminderResponseDto> SendRemindersAsync(Guid societyId, SendDefaulterReminderDto request);
}

public class DefaulterReportService : IDefaulterReportService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IEmailService _emailService;
    private readonly ISmsService _smsService;
    private readonly ILogger<DefaulterReportService> _logger;

    public DefaulterReportService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        IEmailService emailService,
        ISmsService smsService,
        ILogger<DefaulterReportService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _emailService = emailService;
        _smsService = smsService;
        _logger = logger;
    }

    #region Defaulter Report

    public async Task<DefaulterReportResponseDto> GetDefaulterReportAsync(
        Guid societyId, DefaulterReportQueryDto query)
    {
        try
        {
            var society = await _context.Societies.FindAsync(societyId);
            if (society == null)
            {
                return new DefaulterReportResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            // Get all overdue bills
            var overdueBillsQuery = _context.Bills
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Building)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Wing)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.CurrentTenant)
                .Where(b => b.SocietyId == societyId)
                .Where(b => b.Status == "Pending" || b.Status == "Overdue");

            // Apply filters
            if (query.BuildingId.HasValue)
                overdueBillsQuery = overdueBillsQuery.Where(b => b.Unit.BuildingId == query.BuildingId.Value);

            if (query.WingId.HasValue)
                overdueBillsQuery = overdueBillsQuery.Where(b => b.Unit.WingId == query.WingId.Value);

            if (query.Floor.HasValue)
                overdueBillsQuery = overdueBillsQuery.Where(b => b.Unit.Floor == query.Floor.Value);

            var allOverdueBills = await overdueBillsQuery.ToListAsync();

            // Group by unit
            var unitGroups = allOverdueBills
                .GroupBy(b => b.UnitId)
                .Select(g => CreateDefaulterDetail(g.ToList(), query.IncludeBillDetails))
                .ToList();

            // Apply additional filters
            if (query.MinOutstandingAmount.HasValue)
                unitGroups = unitGroups.Where(d => d.TotalOutstanding >= query.MinOutstandingAmount.Value).ToList();

            if (query.MinDaysOverdue.HasValue)
                unitGroups = unitGroups.Where(d => d.MaxDaysOverdue >= query.MinDaysOverdue.Value).ToList();

            if (!string.IsNullOrEmpty(query.AgingBucket))
                unitGroups = FilterByAgingBucket(unitGroups, query.AgingBucket);

            if (query.ChronicDefaultersOnly == true)
                unitGroups = unitGroups.Where(d => d.OverdueBillCount >= 3).ToList();

            // Sort
            unitGroups = SortDefaulters(unitGroups, query.SortBy, query.SortDirection);

            var totalCount = unitGroups.Count;

            // Paginate
            var paginatedDefaulters = unitGroups
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToList();

            // Build report
            var report = new DefaulterReportDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                GeneratedAt = DateTime.UtcNow,
                ReportTitle = "Defaulter Report - Collections Focus"
            };

            // Calculate summary
            report.Summary = await CalculateSummaryAsync(unitGroups, societyId);

            // Aging analysis
            report.AgingAnalysis = CalculateAgingAnalysis(unitGroups);

            // Building breakdown
            report.BuildingBreakdown = await CalculateBuildingBreakdownAsync(unitGroups, societyId);

            // Defaulter list
            report.Defaulters = paginatedDefaulters;

            // Chronic defaulters
            report.ChronicDefaulters = await GetChronicDefaultersAsync(unitGroups);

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

            // Collection priorities
            report.CollectionPriorities = GenerateCollectionPriorities(unitGroups);

            return new DefaulterReportResponseDto
            {
                Success = true,
                Message = "Defaulter report generated successfully",
                Report = report
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating defaulter report for society {SocietyId}", societyId);
            return new DefaulterReportResponseDto
            {
                Success = false,
                Message = $"Error generating report: {ex.Message}"
            };
        }
    }

    private DefaulterDetailDto CreateDefaulterDetail(List<Bill> bills, bool includeBillDetails)
    {
        var unit = bills.First().Unit;
        var maxOverdue = bills.Max(b => (DateTime.UtcNow - b.DueDate).Days);
        var oldestDue = bills.Min(b => b.DueDate);

        var detail = new DefaulterDetailDto
        {
            UnitId = unit.UnitId,
            UnitNumber = unit.UnitNumber,
            BuildingName = unit.Building?.Name,
            WingName = unit.Wing?.Name,
            Floor = unit.Floor,
            UnitType = unit.UnitType,
            OwnerId = unit.PrimaryOwnerId,
            OwnerName = unit.PrimaryOwner?.FullName,
            OwnerPhone = unit.PrimaryOwner?.Mobile,
            OwnerEmail = unit.PrimaryOwner?.Email,
            TenantName = unit.CurrentTenant?.FullName,
            TenantPhone = unit.CurrentTenant?.Mobile,
            OverdueBillCount = bills.Count,
            PrincipalOutstanding = bills.Sum(b => b.Amount),
            LateFeeOutstanding = bills.Sum(b => b.LateFeeAmount ?? 0),
            TotalOutstanding = bills.Sum(b => b.TotalAmount),
            OldestDueDate = oldestDue,
            MaxDaysOverdue = Math.Max(0, maxOverdue),
            AgingCategory = GetAgingCategory(maxOverdue),
            RiskLevel = GetRiskLevel(maxOverdue, bills.Sum(b => b.TotalAmount)),
            IsChronicDefaulter = bills.Count >= 3
        };

        // Tags
        if (detail.IsChronicDefaulter) detail.Tags.Add("Chronic Defaulter");
        if (maxOverdue > 180) detail.Tags.Add("Long Overdue");
        if (detail.TotalOutstanding > 50000) detail.Tags.Add("High Value");

        if (includeBillDetails)
        {
            detail.OverdueBills = bills.Select(b => new OverdueBillDetailDto
            {
                BillId = b.BillId,
                BillNumber = b.BillNumber ?? "",
                BillType = b.BillType,
                Description = b.Description,
                Amount = b.Amount,
                LateFee = b.LateFeeAmount,
                TotalAmount = b.TotalAmount,
                GeneratedDate = b.GeneratedAt,
                DueDate = b.DueDate,
                DaysOverdue = Math.Max(0, (int)(DateTime.UtcNow - b.DueDate).Days),
                Status = b.Status
            }).OrderBy(b => b.DueDate).ToList();
        }

        return detail;
    }

    private string GetAgingCategory(int daysOverdue)
    {
        return daysOverdue switch
        {
            <= 0 => "Current",
            <= 30 => "1-30 days",
            <= 60 => "31-60 days",
            <= 90 => "61-90 days",
            <= 180 => "91-180 days",
            _ => "Over 180 days"
        };
    }

    private string GetRiskLevel(int daysOverdue, decimal amount)
    {
        if (daysOverdue > 90 || amount > 50000) return "High";
        if (daysOverdue > 30 || amount > 10000) return "Medium";
        return "Low";
    }

    private List<DefaulterDetailDto> FilterByAgingBucket(List<DefaulterDetailDto> defaulters, string bucket)
    {
        return bucket.ToLower() switch
        {
            "current" => defaulters.Where(d => d.MaxDaysOverdue <= 0).ToList(),
            "1-30" => defaulters.Where(d => d.MaxDaysOverdue >= 1 && d.MaxDaysOverdue <= 30).ToList(),
            "31-60" => defaulters.Where(d => d.MaxDaysOverdue >= 31 && d.MaxDaysOverdue <= 60).ToList(),
            "61-90" => defaulters.Where(d => d.MaxDaysOverdue >= 61 && d.MaxDaysOverdue <= 90).ToList(),
            "91-180" => defaulters.Where(d => d.MaxDaysOverdue >= 91 && d.MaxDaysOverdue <= 180).ToList(),
            "over180" => defaulters.Where(d => d.MaxDaysOverdue > 180).ToList(),
            _ => defaulters
        };
    }

    private List<DefaulterDetailDto> SortDefaulters(
        List<DefaulterDetailDto> defaulters, string sortBy, string sortDirection)
    {
        var isDesc = sortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase);

        return (sortBy.ToLower(), isDesc) switch
        {
            ("outstandingamount", true) => defaulters.OrderByDescending(d => d.TotalOutstanding).ToList(),
            ("outstandingamount", false) => defaulters.OrderBy(d => d.TotalOutstanding).ToList(),
            ("daysoverdue", true) => defaulters.OrderByDescending(d => d.MaxDaysOverdue).ToList(),
            ("daysoverdue", false) => defaulters.OrderBy(d => d.MaxDaysOverdue).ToList(),
            ("unitnumber", true) => defaulters.OrderByDescending(d => d.UnitNumber).ToList(),
            ("unitnumber", false) => defaulters.OrderBy(d => d.UnitNumber).ToList(),
            ("billcount", true) => defaulters.OrderByDescending(d => d.OverdueBillCount).ToList(),
            ("billcount", false) => defaulters.OrderBy(d => d.OverdueBillCount).ToList(),
            _ => defaulters.OrderByDescending(d => d.TotalOutstanding).ToList()
        };
    }

    private async Task<DefaulterSummaryDto> CalculateSummaryAsync(
        List<DefaulterDetailDto> defaulters, Guid societyId)
    {
        var totalUnits = await _context.Units
            .CountAsync(u => u.SocietyId == societyId && u.IsActive);

        var summary = new DefaulterSummaryDto
        {
            TotalDefaulters = defaulters.Count,
            TotalUnitsInSociety = totalUnits,
            DefaulterPercentage = totalUnits > 0
                ? Math.Round((decimal)defaulters.Count / totalUnits * 100, 2) : 0,
            TotalOutstandingAmount = defaulters.Sum(d => d.TotalOutstanding),
            TotalPrincipalOutstanding = defaulters.Sum(d => d.PrincipalOutstanding),
            TotalLateFeeOutstanding = defaulters.Sum(d => d.LateFeeOutstanding),
            TotalOverdueBills = defaulters.Sum(d => d.OverdueBillCount),
            AverageOutstandingPerDefaulter = defaulters.Count > 0
                ? Math.Round(defaulters.Sum(d => d.TotalOutstanding) / defaulters.Count, 2) : 0,
            AverageDaysOverdue = defaulters.Count > 0
                ? Math.Round((decimal)defaulters.Average(d => d.MaxDaysOverdue), 2) : 0,
            HighRiskDefaulters = defaulters.Count(d => d.RiskLevel == "High"),
            MediumRiskDefaulters = defaulters.Count(d => d.RiskLevel == "Medium"),
            LowRiskDefaulters = defaulters.Count(d => d.RiskLevel == "Low")
        };

        return summary;
    }

    private DefaulterAgingAnalysisDto CalculateAgingAnalysis(List<DefaulterDetailDto> defaulters)
    {
        var totalOutstanding = defaulters.Sum(d => d.TotalOutstanding);
        if (totalOutstanding == 0) totalOutstanding = 1;

        return new DefaulterAgingAnalysisDto
        {
            Current = CreateAgingBucket("Current (Not Due)", -999, 0, defaulters, totalOutstanding, "Low"),
            Days1To30 = CreateAgingBucket("1-30 Days", 1, 30, defaulters, totalOutstanding, "Low"),
            Days31To60 = CreateAgingBucket("31-60 Days", 31, 60, defaulters, totalOutstanding, "Medium"),
            Days61To90 = CreateAgingBucket("61-90 Days", 61, 90, defaulters, totalOutstanding, "Medium"),
            Days91To180 = CreateAgingBucket("91-180 Days", 91, 180, defaulters, totalOutstanding, "High"),
            Over180Days = CreateAgingBucket("Over 180 Days", 181, 9999, defaulters, totalOutstanding, "Critical"),
            TotalOutstanding = defaulters.Sum(d => d.TotalOutstanding),
            WeightedAverageDaysOverdue = defaulters.Count > 0
                ? Math.Round((decimal)defaulters.Average(d => d.MaxDaysOverdue), 2) : 0
        };
    }

    private AgingBucketDetailDto CreateAgingBucket(
        string name, int minDays, int maxDays, List<DefaulterDetailDto> defaulters,
        decimal totalOutstanding, string riskLevel)
    {
        var filtered = defaulters.Where(d => d.MaxDaysOverdue >= minDays && d.MaxDaysOverdue <= maxDays).ToList();
        var amount = filtered.Sum(d => d.TotalOutstanding);

        return new AgingBucketDetailDto
        {
            BucketName = name,
            MinDays = Math.Max(0, minDays),
            MaxDays = maxDays == 9999 ? 999 : maxDays,
            UnitCount = filtered.Count,
            BillCount = filtered.Sum(d => d.OverdueBillCount),
            Amount = amount,
            Percentage = Math.Round(amount / totalOutstanding * 100, 2),
            RiskLevel = riskLevel
        };
    }

    private async Task<List<BuildingDefaulterSummaryDto>> CalculateBuildingBreakdownAsync(
        List<DefaulterDetailDto> defaulters, Guid societyId)
    {
        var buildings = await _context.Buildings
            .Where(b => b.SocietyId == societyId && b.IsActive)
            .Include(b => b.Wings)
            .Include(b => b.Units)
            .ToListAsync();

        return buildings.Select(building =>
        {
            var buildingDefaulters = defaulters
                .Where(d => d.BuildingName == building.Name).ToList();

            var summary = new BuildingDefaulterSummaryDto
            {
                BuildingId = building.BuildingId,
                BuildingName = building.Name,
                TotalUnits = building.Units.Count(u => u.IsActive),
                DefaulterUnits = buildingDefaulters.Count,
                DefaulterPercentage = building.Units.Count(u => u.IsActive) > 0
                    ? Math.Round((decimal)buildingDefaulters.Count / building.Units.Count(u => u.IsActive) * 100, 2) : 0,
                TotalOutstanding = buildingDefaulters.Sum(d => d.TotalOutstanding),
                OverdueBillCount = buildingDefaulters.Sum(d => d.OverdueBillCount),
                AverageDaysOverdue = buildingDefaulters.Count > 0
                    ? Math.Round((decimal)buildingDefaulters.Average(d => d.MaxDaysOverdue), 2) : 0
            };

            // Wing breakdown
            foreach (var wing in building.Wings.Where(w => w.IsActive))
            {
                var wingDefaulters = buildingDefaulters.Where(d => d.WingName == wing.Name).ToList();
                if (wingDefaulters.Count > 0)
                {
                    summary.Wings.Add(new WingDefaulterSummaryDto
                    {
                        WingId = wing.WingId,
                        WingName = wing.Name,
                        TotalUnits = building.Units.Count(u => u.WingId == wing.WingId && u.IsActive),
                        DefaulterUnits = wingDefaulters.Count,
                        TotalOutstanding = wingDefaulters.Sum(d => d.TotalOutstanding)
                    });
                }
            }

            return summary;
        })
        .Where(b => b.DefaulterUnits > 0)
        .OrderByDescending(b => b.TotalOutstanding)
        .ToList();
    }

    private async Task<List<ChronicDefaulterDto>> GetChronicDefaultersAsync(List<DefaulterDetailDto> defaulters)
    {
        return defaulters
            .Where(d => d.OverdueBillCount >= 3)
            .Select(d => new ChronicDefaulterDto
            {
                UnitId = d.UnitId,
                UnitNumber = d.UnitNumber,
                BuildingName = d.BuildingName,
                OwnerName = d.OwnerName,
                OwnerPhone = d.OwnerPhone,
                TotalDefaultInstances = d.OverdueBillCount,
                ConsecutiveDefaultMonths = d.OverdueBillCount, // Simplified
                TotalOutstanding = d.TotalOutstanding,
                DefaultPattern = d.OverdueBillCount >= 6 ? "Regular" : "Sporadic",
                RecommendedAction = d.MaxDaysOverdue > 180
                    ? "Legal Notice"
                    : d.MaxDaysOverdue > 90
                        ? "Personal Visit"
                        : "Follow-up Call"
            })
            .OrderByDescending(c => c.TotalOutstanding)
            .Take(20)
            .ToList();
    }

    private List<CollectionPriorityDto> GenerateCollectionPriorities(List<DefaulterDetailDto> defaulters)
    {
        var priorities = new List<CollectionPriorityDto>();

        // Priority 1: High value, recent overdue (most likely to pay)
        var priority1 = defaulters.Where(d => d.TotalOutstanding > 20000 && d.MaxDaysOverdue <= 30).ToList();
        if (priority1.Count > 0)
        {
            priorities.Add(new CollectionPriorityDto
            {
                Priority = 1,
                Category = "Quick Wins",
                Description = "High value, recently overdue - most likely to pay with gentle reminder",
                UnitCount = priority1.Count,
                TotalAmount = priority1.Sum(d => d.TotalOutstanding),
                RecommendedAction = "Send friendly reminder via SMS/Email",
                ExpectedRecoveryRate = "80-90%"
            });
        }

        // Priority 2: Medium value, 31-60 days
        var priority2 = defaulters.Where(d => d.MaxDaysOverdue >= 31 && d.MaxDaysOverdue <= 60).ToList();
        if (priority2.Count > 0)
        {
            priorities.Add(new CollectionPriorityDto
            {
                Priority = 2,
                Category = "Follow-up Required",
                Description = "31-60 days overdue - needs active follow-up",
                UnitCount = priority2.Count,
                TotalAmount = priority2.Sum(d => d.TotalOutstanding),
                RecommendedAction = "Phone call and formal notice",
                ExpectedRecoveryRate = "60-70%"
            });
        }

        // Priority 3: 61-90 days
        var priority3 = defaulters.Where(d => d.MaxDaysOverdue >= 61 && d.MaxDaysOverdue <= 90).ToList();
        if (priority3.Count > 0)
        {
            priorities.Add(new CollectionPriorityDto
            {
                Priority = 3,
                Category = "Escalation Required",
                Description = "61-90 days overdue - needs escalation and personal visit",
                UnitCount = priority3.Count,
                TotalAmount = priority3.Sum(d => d.TotalOutstanding),
                RecommendedAction = "Personal visit by committee member",
                ExpectedRecoveryRate = "40-50%"
            });
        }

        // Priority 4: Over 90 days
        var priority4 = defaulters.Where(d => d.MaxDaysOverdue > 90).ToList();
        if (priority4.Count > 0)
        {
            priorities.Add(new CollectionPriorityDto
            {
                Priority = 4,
                Category = "Legal Action Consideration",
                Description = "Over 90 days - consider legal notice or facility restriction",
                UnitCount = priority4.Count,
                TotalAmount = priority4.Sum(d => d.TotalOutstanding),
                RecommendedAction = "Issue legal notice, restrict common facilities",
                ExpectedRecoveryRate = "20-30%"
            });
        }

        return priorities;
    }

    #endregion

    #region Quick Stats

    public async Task<DefaulterSummaryDto> GetDefaulterSummaryAsync(Guid societyId)
    {
        var overdueBills = await _context.Bills
            .Include(b => b.Unit)
            .Where(b => b.SocietyId == societyId)
            .Where(b => b.Status == "Pending" || b.Status == "Overdue")
            .ToListAsync();

        var unitGroups = overdueBills
            .GroupBy(b => b.UnitId)
            .Select(g => CreateDefaulterDetail(g.ToList(), false))
            .ToList();

        return await CalculateSummaryAsync(unitGroups, societyId);
    }

    public async Task<DefaulterAgingAnalysisDto> GetAgingAnalysisAsync(Guid societyId, Guid? buildingId = null)
    {
        var overdueBillsQuery = _context.Bills
            .Include(b => b.Unit)
            .Where(b => b.SocietyId == societyId)
            .Where(b => b.Status == "Pending" || b.Status == "Overdue");

        if (buildingId.HasValue)
        {
            overdueBillsQuery = overdueBillsQuery.Where(b => b.Unit.BuildingId == buildingId.Value);
        }

        var overdueBills = await overdueBillsQuery.ToListAsync();

        var unitGroups = overdueBills
            .GroupBy(b => b.UnitId)
            .Select(g => CreateDefaulterDetail(g.ToList(), false))
            .ToList();

        return CalculateAgingAnalysis(unitGroups);
    }

    #endregion

    #region Export

    public async Task<DefaulterReportExportResponseDto> ExportReportAsync(
        Guid societyId, DefaulterReportExportRequestDto request)
    {
        try
        {
            var downloadResult = await DownloadReportAsync(societyId, request);
            if (downloadResult == null)
            {
                return new DefaulterReportExportResponseDto
                {
                    Success = false,
                    Message = "Failed to generate export file"
                };
            }

            var containerName = "defaulter-reports";
            var blobName = $"{societyId}/{DateTime.UtcNow:yyyy/MM}/{downloadResult.FileName}";

            using var stream = new MemoryStream(downloadResult.Content);
            var uploadResult = await _blobStorageService.UploadFileAsync(
                containerName, blobName, stream, downloadResult.ContentType);

            if (!uploadResult.Success)
            {
                return new DefaulterReportExportResponseDto
                {
                    Success = false,
                    Message = "Failed to upload export file to storage"
                };
            }

            return new DefaulterReportExportResponseDto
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
            _logger.LogError(ex, "Error exporting defaulter report for society {SocietyId}", societyId);
            return new DefaulterReportExportResponseDto
            {
                Success = false,
                Message = $"Error exporting report: {ex.Message}"
            };
        }
    }

    public async Task<DefaulterReportDownloadDto?> DownloadReportAsync(
        Guid societyId, DefaulterReportExportRequestDto request)
    {
        try
        {
            var query = new DefaulterReportQueryDto
            {
                BuildingId = request.BuildingId,
                WingId = request.WingId,
                MinOutstandingAmount = request.MinOutstandingAmount,
                MinDaysOverdue = request.MinDaysOverdue,
                AgingBucket = request.AgingBucket,
                IncludeContactDetails = request.IncludeContactDetails,
                IncludeBillDetails = request.IncludeBillDetails,
                Page = 1,
                PageSize = 10000
            };

            var reportResponse = await GetDefaulterReportAsync(societyId, query);
            if (!reportResponse.Success || reportResponse.Report == null)
            {
                return null;
            }

            var format = request.Format.ToLower();
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var fileName = $"defaulter_report_{timestamp}.{format}";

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

            return new DefaulterReportDownloadDto
            {
                Content = content,
                FileName = fileName,
                ContentType = contentType
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading defaulter report for society {SocietyId}", societyId);
            return null;
        }
    }

    private byte[] GenerateCsvContent(DefaulterReportDto report)
    {
        var sb = new StringBuilder();

        // Header
        sb.AppendLine("Unit Number,Building,Wing,Floor,Owner Name,Phone,Email,Bills Overdue,Principal Outstanding,Late Fee,Total Outstanding,Oldest Due Date,Days Overdue,Risk Level");

        // Data
        foreach (var d in report.Defaulters)
        {
            sb.AppendLine($"\"{d.UnitNumber}\",\"{d.BuildingName}\",\"{d.WingName}\",{d.Floor},\"{d.OwnerName}\",\"{d.OwnerPhone}\",\"{d.OwnerEmail}\",{d.OverdueBillCount},{d.PrincipalOutstanding},{d.LateFeeOutstanding},{d.TotalOutstanding},{d.OldestDueDate?.ToString("yyyy-MM-dd") ?? ""},{d.MaxDaysOverdue},{d.RiskLevel}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private byte[] GenerateExcelContent(DefaulterReportDto report, DefaulterReportExportRequestDto request)
    {
        var sb = new StringBuilder();

        // Summary
        if (request.IncludeSummary)
        {
            sb.AppendLine("DEFAULTER REPORT");
            sb.AppendLine($"Society:,{report.SocietyName}");
            sb.AppendLine($"Generated:,{report.GeneratedAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("SUMMARY");
            sb.AppendLine($"Total Defaulters:,{report.Summary.TotalDefaulters}");
            sb.AppendLine($"Total Outstanding:,₹{report.Summary.TotalOutstandingAmount:N2}");
            sb.AppendLine($"Principal Outstanding:,₹{report.Summary.TotalPrincipalOutstanding:N2}");
            sb.AppendLine($"Late Fee Outstanding:,₹{report.Summary.TotalLateFeeOutstanding:N2}");
            sb.AppendLine($"Total Overdue Bills:,{report.Summary.TotalOverdueBills}");
            sb.AppendLine($"Average Days Overdue:,{report.Summary.AverageDaysOverdue}");
            sb.AppendLine($"High Risk Defaulters:,{report.Summary.HighRiskDefaulters}");
            sb.AppendLine($"Medium Risk Defaulters:,{report.Summary.MediumRiskDefaulters}");
            sb.AppendLine($"Low Risk Defaulters:,{report.Summary.LowRiskDefaulters}");
            sb.AppendLine();
        }

        // Aging analysis
        if (request.IncludeAgingAnalysis)
        {
            sb.AppendLine("AGING ANALYSIS");
            sb.AppendLine("Bucket,Units,Bills,Amount,Percentage,Risk Level");
            sb.AppendLine($"\"{report.AgingAnalysis.Current.BucketName}\",{report.AgingAnalysis.Current.UnitCount},{report.AgingAnalysis.Current.BillCount},{report.AgingAnalysis.Current.Amount:N2},{report.AgingAnalysis.Current.Percentage}%,{report.AgingAnalysis.Current.RiskLevel}");
            sb.AppendLine($"\"{report.AgingAnalysis.Days1To30.BucketName}\",{report.AgingAnalysis.Days1To30.UnitCount},{report.AgingAnalysis.Days1To30.BillCount},{report.AgingAnalysis.Days1To30.Amount:N2},{report.AgingAnalysis.Days1To30.Percentage}%,{report.AgingAnalysis.Days1To30.RiskLevel}");
            sb.AppendLine($"\"{report.AgingAnalysis.Days31To60.BucketName}\",{report.AgingAnalysis.Days31To60.UnitCount},{report.AgingAnalysis.Days31To60.BillCount},{report.AgingAnalysis.Days31To60.Amount:N2},{report.AgingAnalysis.Days31To60.Percentage}%,{report.AgingAnalysis.Days31To60.RiskLevel}");
            sb.AppendLine($"\"{report.AgingAnalysis.Days61To90.BucketName}\",{report.AgingAnalysis.Days61To90.UnitCount},{report.AgingAnalysis.Days61To90.BillCount},{report.AgingAnalysis.Days61To90.Amount:N2},{report.AgingAnalysis.Days61To90.Percentage}%,{report.AgingAnalysis.Days61To90.RiskLevel}");
            sb.AppendLine($"\"{report.AgingAnalysis.Days91To180.BucketName}\",{report.AgingAnalysis.Days91To180.UnitCount},{report.AgingAnalysis.Days91To180.BillCount},{report.AgingAnalysis.Days91To180.Amount:N2},{report.AgingAnalysis.Days91To180.Percentage}%,{report.AgingAnalysis.Days91To180.RiskLevel}");
            sb.AppendLine($"\"{report.AgingAnalysis.Over180Days.BucketName}\",{report.AgingAnalysis.Over180Days.UnitCount},{report.AgingAnalysis.Over180Days.BillCount},{report.AgingAnalysis.Over180Days.Amount:N2},{report.AgingAnalysis.Over180Days.Percentage}%,{report.AgingAnalysis.Over180Days.RiskLevel}");
            sb.AppendLine();
        }

        // Defaulter list
        sb.AppendLine("DEFAULTER LIST");
        var headers = "Unit Number,Building,Wing,Floor,Owner Name";
        if (request.IncludeContactDetails) headers += ",Phone,Email";
        headers += ",Bills Overdue,Principal,Late Fee,Total Outstanding,Oldest Due Date,Days Overdue,Risk Level,Tags";
        sb.AppendLine(headers);

        foreach (var d in report.Defaulters)
        {
            var row = $"\"{d.UnitNumber}\",\"{d.BuildingName}\",\"{d.WingName}\",{d.Floor},\"{d.OwnerName}\"";
            if (request.IncludeContactDetails) row += $",\"{d.OwnerPhone}\",\"{d.OwnerEmail}\"";
            row += $",{d.OverdueBillCount},{d.PrincipalOutstanding},{d.LateFeeOutstanding},{d.TotalOutstanding},{d.OldestDueDate?.ToString("yyyy-MM-dd") ?? ""},{d.MaxDaysOverdue},{d.RiskLevel},\"{string.Join("; ", d.Tags)}\"";
            sb.AppendLine(row);
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private byte[] GeneratePdfContent(DefaulterReportDto report, DefaulterReportExportRequestDto request)
    {
        var sb = new StringBuilder();

        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine("              DEFAULTER REPORT - COLLECTIONS FOCUS");
        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine();
        sb.AppendLine($"Society: {report.SocietyName}");
        sb.AppendLine($"Generated: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine();

        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine("SUMMARY");
        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine($"Total Defaulters:           {report.Summary.TotalDefaulters,10}");
        sb.AppendLine($"Total Outstanding:          ₹{report.Summary.TotalOutstandingAmount,15:N2}");
        sb.AppendLine($"  Principal:                ₹{report.Summary.TotalPrincipalOutstanding,15:N2}");
        sb.AppendLine($"  Late Fees:                ₹{report.Summary.TotalLateFeeOutstanding,15:N2}");
        sb.AppendLine($"Total Overdue Bills:        {report.Summary.TotalOverdueBills,10}");
        sb.AppendLine($"Average Days Overdue:       {report.Summary.AverageDaysOverdue,10}");
        sb.AppendLine();
        sb.AppendLine($"Risk Distribution:");
        sb.AppendLine($"  🔴 High Risk:             {report.Summary.HighRiskDefaulters,10}");
        sb.AppendLine($"  🟡 Medium Risk:           {report.Summary.MediumRiskDefaulters,10}");
        sb.AppendLine($"  🟢 Low Risk:              {report.Summary.LowRiskDefaulters,10}");
        sb.AppendLine();

        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine("AGING ANALYSIS");
        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine($"{"Bucket",-20} {"Units",8} {"Bills",8} {"Amount",15} {"%",8}");
        sb.AppendLine($"{report.AgingAnalysis.Current.BucketName,-20} {report.AgingAnalysis.Current.UnitCount,8} {report.AgingAnalysis.Current.BillCount,8} {report.AgingAnalysis.Current.Amount,15:N2} {report.AgingAnalysis.Current.Percentage,7}%");
        sb.AppendLine($"{report.AgingAnalysis.Days1To30.BucketName,-20} {report.AgingAnalysis.Days1To30.UnitCount,8} {report.AgingAnalysis.Days1To30.BillCount,8} {report.AgingAnalysis.Days1To30.Amount,15:N2} {report.AgingAnalysis.Days1To30.Percentage,7}%");
        sb.AppendLine($"{report.AgingAnalysis.Days31To60.BucketName,-20} {report.AgingAnalysis.Days31To60.UnitCount,8} {report.AgingAnalysis.Days31To60.BillCount,8} {report.AgingAnalysis.Days31To60.Amount,15:N2} {report.AgingAnalysis.Days31To60.Percentage,7}%");
        sb.AppendLine($"{report.AgingAnalysis.Days61To90.BucketName,-20} {report.AgingAnalysis.Days61To90.UnitCount,8} {report.AgingAnalysis.Days61To90.BillCount,8} {report.AgingAnalysis.Days61To90.Amount,15:N2} {report.AgingAnalysis.Days61To90.Percentage,7}%");
        sb.AppendLine($"{report.AgingAnalysis.Days91To180.BucketName,-20} {report.AgingAnalysis.Days91To180.UnitCount,8} {report.AgingAnalysis.Days91To180.BillCount,8} {report.AgingAnalysis.Days91To180.Amount,15:N2} {report.AgingAnalysis.Days91To180.Percentage,7}%");
        sb.AppendLine($"{report.AgingAnalysis.Over180Days.BucketName,-20} {report.AgingAnalysis.Over180Days.UnitCount,8} {report.AgingAnalysis.Over180Days.BillCount,8} {report.AgingAnalysis.Over180Days.Amount,15:N2} {report.AgingAnalysis.Over180Days.Percentage,7}%");
        sb.AppendLine();

        if (report.CollectionPriorities.Count > 0)
        {
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine("COLLECTION PRIORITIES");
            sb.AppendLine("-".PadRight(80, '-'));
            foreach (var p in report.CollectionPriorities)
            {
                sb.AppendLine($"\nPriority {p.Priority}: {p.Category}");
                sb.AppendLine($"  Units: {p.UnitCount} | Amount: ₹{p.TotalAmount:N2}");
                sb.AppendLine($"  Action: {p.RecommendedAction}");
                sb.AppendLine($"  Expected Recovery: {p.ExpectedRecoveryRate}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine("                       END OF REPORT");
        sb.AppendLine("=".PadRight(80, '='));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    #endregion

    #region Communication

    public async Task<SendReminderResponseDto> SendRemindersAsync(
        Guid societyId, SendDefaulterReminderDto request)
    {
        try
        {
            var query = new DefaulterReportQueryDto
            {
                MinOutstandingAmount = request.MinOutstandingAmount,
                MinDaysOverdue = request.MinDaysOverdue,
                IncludeContactDetails = true,
                IncludeBillDetails = false,
                Page = 1,
                PageSize = 10000
            };

            var reportResponse = await GetDefaulterReportAsync(societyId, query);
            if (!reportResponse.Success || reportResponse.Report == null)
            {
                return new SendReminderResponseDto
                {
                    Success = false,
                    Message = "Failed to get defaulter list"
                };
            }

            var defaulters = reportResponse.Report.Defaulters;

            // Filter by specific unit IDs if provided
            if (request.UnitIds?.Count > 0)
            {
                defaulters = defaulters.Where(d => request.UnitIds.Contains(d.UnitId)).ToList();
            }

            var results = new List<ReminderResultDto>();
            var emailsSent = 0;
            var smsSent = 0;
            var failed = 0;

            foreach (var defaulter in defaulters)
            {
                var result = new ReminderResultDto
                {
                    UnitId = defaulter.UnitId,
                    UnitNumber = defaulter.UnitNumber
                };

                try
                {
                    var message = request.CustomMessage ?? GetDefaultReminderMessage(defaulter);

                    // Send email
                    if ((request.Channel == "Email" || request.Channel == "Both") &&
                        !string.IsNullOrEmpty(defaulter.OwnerEmail))
                    {
                        try
                        {
                            await _emailService.SendEmailAsync(
                                defaulter.OwnerEmail,
                                "Payment Reminder - Outstanding Dues",
                                message);
                            result.EmailSent = true;
                            emailsSent++;
                        }
                        catch
                        {
                            result.EmailSent = false;
                        }
                    }

                    // Send SMS
                    if ((request.Channel == "SMS" || request.Channel == "Both") &&
                        !string.IsNullOrEmpty(defaulter.OwnerPhone))
                    {
                        try
                        {
                            await _smsService.SendSmsAsync(
                                defaulter.OwnerPhone,
                                message.Length > 160 ? message[..157] + "..." : message);
                            result.SmsSent = true;
                            smsSent++;
                        }
                        catch
                        {
                            result.SmsSent = false;
                        }
                    }
                }
                catch (Exception ex)
                {
                    result.Error = ex.Message;
                    failed++;
                    _logger.LogError(ex, "Failed to send reminder to unit {UnitId}", defaulter.UnitId);
                }

                results.Add(result);
            }

            return new SendReminderResponseDto
            {
                Success = true,
                Message = $"Reminders sent: {emailsSent} emails, {smsSent} SMS",
                TotalTargeted = defaulters.Count,
                EmailsSent = emailsSent,
                SmsSent = smsSent,
                Failed = failed,
                Results = results
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending defaulter reminders for society {SocietyId}", societyId);
            return new SendReminderResponseDto
            {
                Success = false,
                Message = $"Error: {ex.Message}"
            };
        }
    }

    private string GetDefaultReminderMessage(DefaulterDetailDto defaulter)
    {
        return $"Dear Resident of {defaulter.UnitNumber}, " +
               $"Your maintenance dues of ₹{defaulter.TotalOutstanding:N2} are overdue by {defaulter.MaxDaysOverdue} days. " +
               $"Please make the payment at your earliest convenience to avoid late fee accumulation. " +
               $"Thank you for your cooperation.";
    }

    #endregion
}
