using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.BillingReport;
using Society_Management.Models.Entities;
using System.Globalization;
using System.Text;

namespace Society_Management.Services;

public interface IBillingReportService
{
    // Monthly billing report
    Task<BillingReportResponseDto> GetBillingReportAsync(Guid societyId, BillingReportQueryDto query);

    // Collection summary
    Task<CollectionSummaryResponseDto> GetCollectionSummaryAsync(Guid societyId, CollectionSummaryQueryDto query);

    // Outstanding report
    Task<OutstandingReportResponseDto> GetOutstandingReportAsync(Guid societyId, OutstandingReportQueryDto query);

    // Export methods
    Task<BillingReportExportResponseDto> ExportReportAsync(Guid societyId, BillingReportExportRequestDto request);
    Task<BillingReportDownloadDto?> DownloadReportAsync(Guid societyId, BillingReportExportRequestDto request);
}

public class BillingReportService : IBillingReportService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<BillingReportService> _logger;

    public BillingReportService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        ILogger<BillingReportService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _logger = logger;
    }

    #region Monthly Billing Report

    public async Task<BillingReportResponseDto> GetBillingReportAsync(Guid societyId, BillingReportQueryDto query)
    {
        try
        {
            var society = await _context.Societies.FindAsync(societyId);
            if (society == null)
            {
                return new BillingReportResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            // Build base query
            var billsQuery = _context.Bills
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Building)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Wing)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Include(b => b.Payments)
                .Where(b => b.SocietyId == societyId)
                .Where(b => b.GeneratedAt >= query.FromDate && b.GeneratedAt <= query.ToDate.AddDays(1));

            // Apply filters
            if (query.BuildingId.HasValue)
                billsQuery = billsQuery.Where(b => b.Unit.BuildingId == query.BuildingId.Value);

            if (query.WingId.HasValue)
                billsQuery = billsQuery.Where(b => b.Unit.WingId == query.WingId.Value);

            if (query.UnitId.HasValue)
                billsQuery = billsQuery.Where(b => b.UnitId == query.UnitId.Value);

            if (!string.IsNullOrEmpty(query.Status))
                billsQuery = billsQuery.Where(b => b.Status == query.Status);

            if (!string.IsNullOrEmpty(query.BillType))
                billsQuery = billsQuery.Where(b => b.BillType == query.BillType);

            if (query.Floor.HasValue)
                billsQuery = billsQuery.Where(b => b.Unit.Floor == query.Floor.Value);

            if (!string.IsNullOrEmpty(query.UnitType))
                billsQuery = billsQuery.Where(b => b.Unit.UnitType == query.UnitType);

            if (query.OverdueOnly == true)
                billsQuery = billsQuery.Where(b => b.Status == "Overdue");

            var allBills = await billsQuery.ToListAsync();

            var report = new BillingReportDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                FromDate = query.FromDate,
                ToDate = query.ToDate,
                ReportPeriod = $"{query.FromDate:MMM dd, yyyy} - {query.ToDate:MMM dd, yyyy}",
                GeneratedAt = DateTime.UtcNow
            };

            // Calculate summary
            report.Summary = await CalculateBillingSummaryAsync(allBills, societyId, query.FromDate, query.ToDate);

            // Status breakdown
            report.StatusBreakdown = CalculateStatusBreakdown(allBills);

            // Type breakdown
            report.TypeBreakdown = CalculateTypeBreakdown(allBills);

            // Building breakdown
            if (query.IncludeBuildingBreakdown)
            {
                report.BuildingBreakdown = await CalculateBuildingBreakdownAsync(allBills, societyId);
            }

            // Monthly trends
            if (query.IncludeTrends)
            {
                report.MonthlyTrends = CalculateMonthlyTrends(allBills);
            }

            // Aging analysis
            report.AgingAnalysis = CalculateAgingAnalysis(allBills);

            // Top defaulters
            report.TopDefaulters = await GetTopDefaultersAsync(societyId, 10);

            // Line items with pagination
            if (query.IncludeLineItems)
            {
                var (lineItems, totalCount) = await GetPaginatedLineItemsAsync(
                    allBills, query.Page, query.PageSize, query.SortBy, query.SortDirection);

                report.LineItems = lineItems;
                report.Pagination = new PaginationInfoDto
                {
                    CurrentPage = query.Page,
                    PageSize = query.PageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize),
                    HasPreviousPage = query.Page > 1,
                    HasNextPage = query.Page * query.PageSize < totalCount
                };
            }

            return new BillingReportResponseDto
            {
                Success = true,
                Message = "Billing report generated successfully",
                Report = report
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating billing report for society {SocietyId}", societyId);
            return new BillingReportResponseDto
            {
                Success = false,
                Message = $"Error generating report: {ex.Message}"
            };
        }
    }

    private async Task<BillingSummaryDto> CalculateBillingSummaryAsync(
        List<Bill> bills, Guid societyId, DateTime fromDate, DateTime toDate)
    {
        var summary = new BillingSummaryDto
        {
            TotalBills = bills.Count,
            PaidBills = bills.Count(b => b.Status == "Paid"),
            PendingBills = bills.Count(b => b.Status == "Pending"),
            OverdueBills = bills.Count(b => b.Status == "Overdue"),
            CancelledBills = bills.Count(b => b.Status == "Cancelled"),

            TotalBilledAmount = bills.Sum(b => b.TotalAmount),
            TotalLateFeeAmount = bills.Sum(b => b.LateFeeAmount ?? 0),
            TotalCancelledAmount = bills.Where(b => b.Status == "Cancelled").Sum(b => b.TotalAmount)
        };

        // Calculate collected amount from payments
        var paidBillIds = bills.Where(b => b.Status == "Paid").Select(b => b.BillId).ToList();
        var successfulPayments = await _context.Payments
            .Where(p => p.BillId.HasValue && paidBillIds.Contains(p.BillId.Value))
            .Where(p => p.PaymentStatus == "Success" || p.PaymentStatus == "Completed")
            .SumAsync(p => p.Amount ?? 0);

        summary.TotalCollectedAmount = successfulPayments;
        summary.TotalOutstandingAmount = summary.TotalBilledAmount - summary.TotalCollectedAmount - summary.TotalCancelledAmount;

        // Rates
        if (summary.TotalBilledAmount > 0)
        {
            summary.CollectionRate = Math.Round((summary.TotalCollectedAmount / summary.TotalBilledAmount) * 100, 2);
            summary.OutstandingRate = Math.Round((summary.TotalOutstandingAmount / summary.TotalBilledAmount) * 100, 2);
        }

        if (summary.TotalBills > 0)
        {
            summary.OverdueRate = Math.Round((decimal)summary.OverdueBills / summary.TotalBills * 100, 2);
            summary.AverageBillAmount = Math.Round(summary.TotalBilledAmount / summary.TotalBills, 2);
        }

        // Unit coverage
        var unitIds = bills.Select(b => b.UnitId).Distinct().ToList();
        summary.TotalUnitsWithBills = unitIds.Count;

        var unitPaymentStatus = bills
            .GroupBy(b => b.UnitId)
            .Select(g => new
            {
                UnitId = g.Key,
                TotalBills = g.Count(),
                PaidBills = g.Count(b => b.Status == "Paid")
            })
            .ToList();

        summary.UnitsFullyPaid = unitPaymentStatus.Count(u => u.PaidBills == u.TotalBills);
        summary.UnitsNotPaid = unitPaymentStatus.Count(u => u.PaidBills == 0);
        summary.UnitsPartiallyPaid = unitPaymentStatus.Count(u => u.PaidBills > 0 && u.PaidBills < u.TotalBills);

        if (summary.TotalUnitsWithBills > 0)
        {
            summary.AverageCollectionPerUnit = Math.Round(summary.TotalCollectedAmount / summary.TotalUnitsWithBills, 2);
        }

        // Previous period comparison
        var periodLength = (toDate - fromDate).Days;
        var prevFromDate = fromDate.AddDays(-periodLength - 1);
        var prevToDate = fromDate.AddDays(-1);

        var prevPaidBillIds = await _context.Bills
            .Where(b => b.SocietyId == societyId)
            .Where(b => b.GeneratedAt >= prevFromDate && b.GeneratedAt <= prevToDate)
            .Where(b => b.Status == "Paid")
            .Select(b => b.BillId)
            .ToListAsync();

        summary.PreviousPeriodCollected = await _context.Payments
            .Where(p => p.BillId.HasValue && prevPaidBillIds.Contains(p.BillId.Value))
            .Where(p => p.PaymentStatus == "Success" || p.PaymentStatus == "Completed")
            .SumAsync(p => p.Amount ?? 0);

        if (summary.PreviousPeriodCollected > 0)
        {
            summary.CollectionGrowthRate = Math.Round(
                ((summary.TotalCollectedAmount - summary.PreviousPeriodCollected) / summary.PreviousPeriodCollected) * 100, 2);
        }

        return summary;
    }

    private BillingStatusBreakdownDto CalculateStatusBreakdown(List<Bill> bills)
    {
        var totalAmount = bills.Sum(b => b.TotalAmount);
        if (totalAmount == 0) totalAmount = 1; // Avoid division by zero

        return new BillingStatusBreakdownDto
        {
            Paid = CreateStatusItem("Paid", bills, totalAmount),
            Pending = CreateStatusItem("Pending", bills, totalAmount),
            Overdue = CreateStatusItem("Overdue", bills, totalAmount),
            Cancelled = CreateStatusItem("Cancelled", bills, totalAmount)
        };
    }

    private BillingStatusItemDto CreateStatusItem(string status, List<Bill> bills, decimal totalAmount)
    {
        var filtered = bills.Where(b => b.Status == status).ToList();
        var amount = filtered.Sum(b => b.TotalAmount);
        return new BillingStatusItemDto
        {
            Status = status,
            Count = filtered.Count,
            Amount = amount,
            Percentage = Math.Round((amount / totalAmount) * 100, 2)
        };
    }

    private BillingTypeBreakdownDto CalculateTypeBreakdown(List<Bill> bills)
    {
        var totalAmount = bills.Sum(b => b.TotalAmount);
        if (totalAmount == 0) totalAmount = 1;

        var breakdown = bills
            .GroupBy(b => b.BillType)
            .Select(g => new BillingTypeItemDto
            {
                BillType = g.Key,
                Count = g.Count(),
                TotalAmount = g.Sum(b => b.TotalAmount),
                CollectedAmount = g.Where(b => b.Status == "Paid").Sum(b => b.TotalAmount),
                OutstandingAmount = g.Where(b => b.Status != "Paid" && b.Status != "Cancelled").Sum(b => b.TotalAmount),
                Percentage = Math.Round((g.Sum(b => b.TotalAmount) / totalAmount) * 100, 2)
            })
            .OrderByDescending(t => t.TotalAmount)
            .ToList();

        return new BillingTypeBreakdownDto { Items = breakdown };
    }

    private async Task<List<BuildingBillingDto>> CalculateBuildingBreakdownAsync(List<Bill> bills, Guid societyId)
    {
        var buildings = await _context.Buildings
            .Where(b => b.SocietyId == societyId && b.IsActive)
            .Include(b => b.Wings)
            .Include(b => b.Units)
            .ToListAsync();

        var result = new List<BuildingBillingDto>();

        foreach (var building in buildings)
        {
            var buildingBills = bills.Where(b => b.Unit.BuildingId == building.BuildingId).ToList();

            var buildingDto = new BuildingBillingDto
            {
                BuildingId = building.BuildingId,
                BuildingName = building.Name,
                TotalUnits = building.Units.Count(u => u.IsActive),
                UnitsWithBills = buildingBills.Select(b => b.UnitId).Distinct().Count(),
                TotalBills = buildingBills.Count,
                PaidBills = buildingBills.Count(b => b.Status == "Paid"),
                PendingBills = buildingBills.Count(b => b.Status == "Pending"),
                OverdueBills = buildingBills.Count(b => b.Status == "Overdue"),
                TotalBilledAmount = buildingBills.Sum(b => b.TotalAmount),
                CollectedAmount = buildingBills.Where(b => b.Status == "Paid").Sum(b => b.TotalAmount),
                OutstandingAmount = buildingBills.Where(b => b.Status != "Paid" && b.Status != "Cancelled").Sum(b => b.TotalAmount),
                LateFeeAmount = buildingBills.Sum(b => b.LateFeeAmount ?? 0)
            };

            if (buildingDto.TotalBilledAmount > 0)
            {
                buildingDto.CollectionRate = Math.Round((buildingDto.CollectedAmount / buildingDto.TotalBilledAmount) * 100, 2);
            }

            // Wing breakdown
            foreach (var wing in building.Wings.Where(w => w.IsActive))
            {
                var wingBills = buildingBills.Where(b => b.Unit.WingId == wing.WingId).ToList();
                var wingDto = new WingBillingDto
                {
                    WingId = wing.WingId,
                    WingName = wing.Name,
                    TotalUnits = building.Units.Count(u => u.WingId == wing.WingId && u.IsActive),
                    TotalBills = wingBills.Count,
                    PaidBills = wingBills.Count(b => b.Status == "Paid"),
                    TotalBilledAmount = wingBills.Sum(b => b.TotalAmount),
                    CollectedAmount = wingBills.Where(b => b.Status == "Paid").Sum(b => b.TotalAmount),
                    OutstandingAmount = wingBills.Where(b => b.Status != "Paid" && b.Status != "Cancelled").Sum(b => b.TotalAmount)
                };

                if (wingDto.TotalBilledAmount > 0)
                {
                    wingDto.CollectionRate = Math.Round((wingDto.CollectedAmount / wingDto.TotalBilledAmount) * 100, 2);
                }

                buildingDto.Wings.Add(wingDto);
            }

            result.Add(buildingDto);
        }

        return result.OrderByDescending(b => b.TotalBilledAmount).ToList();
    }

    private List<MonthlyBillingTrendDto> CalculateMonthlyTrends(List<Bill> bills)
    {
        var trends = bills
            .GroupBy(b => new { b.GeneratedAt.Year, b.GeneratedAt.Month })
            .Select(g => new MonthlyBillingTrendDto
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(g.Key.Month),
                Period = $"{CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(g.Key.Month)} {g.Key.Year}",
                BillsGenerated = g.Count(),
                BillsPaid = g.Count(b => b.Status == "Paid"),
                BillsOverdue = g.Count(b => b.Status == "Overdue"),
                BilledAmount = g.Sum(b => b.TotalAmount),
                CollectedAmount = g.Where(b => b.Status == "Paid").Sum(b => b.TotalAmount),
                OutstandingAmount = g.Where(b => b.Status != "Paid" && b.Status != "Cancelled").Sum(b => b.TotalAmount),
                LateFeeAmount = g.Sum(b => b.LateFeeAmount ?? 0)
            })
            .OrderBy(t => t.Year)
            .ThenBy(t => t.Month)
            .ToList();

        // Calculate collection rates and growth
        for (int i = 0; i < trends.Count; i++)
        {
            if (trends[i].BilledAmount > 0)
            {
                trends[i].CollectionRate = Math.Round((trends[i].CollectedAmount / trends[i].BilledAmount) * 100, 2);
            }

            if (i > 0 && trends[i - 1].CollectedAmount > 0)
            {
                trends[i].GrowthFromPreviousMonth = Math.Round(
                    ((trends[i].CollectedAmount - trends[i - 1].CollectedAmount) / trends[i - 1].CollectedAmount) * 100, 2);
            }
        }

        return trends;
    }

    private record AgingBillInfo(Guid BillId, decimal TotalAmount, int DaysOverdue);

    private AgingAnalysisDto CalculateAgingAnalysis(List<Bill> bills)
    {
        var outstandingBills = bills
            .Where(b => b.Status == "Pending" || b.Status == "Overdue")
            .Select(b => new AgingBillInfo(b.BillId, b.TotalAmount, (DateTime.UtcNow - b.DueDate).Days))
            .ToList();

        var analysis = new AgingAnalysisDto
        {
            TotalOutstanding = outstandingBills.Sum(b => b.TotalAmount),
            TotalBillsOutstanding = outstandingBills.Count
        };

        if (outstandingBills.Count > 0)
        {
            analysis.AverageAgeDays = (decimal)outstandingBills.Average(b => Math.Max(0, b.DaysOverdue));
        }

        // Buckets
        analysis.Current = CreateAgingBucket("Current (0-30 days)", 0, 30, outstandingBills, analysis.TotalOutstanding);
        analysis.Days30To60 = CreateAgingBucket("31-60 days", 31, 60, outstandingBills, analysis.TotalOutstanding);
        analysis.Days60To90 = CreateAgingBucket("61-90 days", 61, 90, outstandingBills, analysis.TotalOutstanding);
        analysis.Days90To180 = CreateAgingBucket("91-180 days", 91, 180, outstandingBills, analysis.TotalOutstanding);
        analysis.Over180Days = CreateAgingBucket("Over 180 days", 181, int.MaxValue, outstandingBills, analysis.TotalOutstanding);

        return analysis;
    }

    private AgingBucketDto CreateAgingBucket(string label, int minDays, int maxDays,
        List<AgingBillInfo> bills, decimal totalOutstanding)
    {
        var filtered = bills.Where(b => b.DaysOverdue >= minDays && b.DaysOverdue <= maxDays).ToList();
        var amount = filtered.Sum(b => b.TotalAmount);

        return new AgingBucketDto
        {
            Label = label,
            MinDays = minDays,
            MaxDays = maxDays == int.MaxValue ? 999 : maxDays,
            BillCount = filtered.Count,
            Amount = amount,
            Percentage = totalOutstanding > 0 ? Math.Round((amount / totalOutstanding) * 100, 2) : 0
        };
    }

    private async Task<List<DefaulterDto>> GetTopDefaultersAsync(Guid societyId, int count)
    {
        var outstandingBills = await _context.Bills
            .Include(b => b.Unit)
                .ThenInclude(u => u.Building)
            .Include(b => b.Unit)
                .ThenInclude(u => u.Wing)
            .Include(b => b.Unit)
                .ThenInclude(u => u.PrimaryOwner)
            .Where(b => b.SocietyId == societyId)
            .Where(b => b.Status == "Pending" || b.Status == "Overdue")
            .ToListAsync();

        var defaulters = outstandingBills
            .GroupBy(b => b.UnitId)
            .Select(g =>
            {
                var unit = g.First().Unit;
                var maxOverdue = g.Max(b => (DateTime.UtcNow - b.DueDate).Days);
                var oldestDue = g.Min(b => b.DueDate);

                return new DefaulterDto
                {
                    UnitId = unit.UnitId,
                    UnitNumber = unit.UnitNumber,
                    BuildingName = unit.Building?.Name,
                    WingName = unit.Wing?.Name,
                    Floor = unit.Floor,
                    OwnerName = unit.PrimaryOwner?.FullName,
                    OwnerPhone = unit.PrimaryOwner?.Mobile,
                    OwnerEmail = unit.PrimaryOwner?.Email,
                    OutstandingBillCount = g.Count(),
                    TotalOutstandingAmount = g.Sum(b => b.TotalAmount),
                    LateFeeAmount = g.Sum(b => b.LateFeeAmount ?? 0),
                    MaxOverdueDays = Math.Max(0, maxOverdue),
                    OldestDueDate = oldestDue,
                    AgingCategory = GetAgingCategory(maxOverdue)
                };
            })
            .OrderByDescending(d => d.TotalOutstandingAmount)
            .Take(count)
            .ToList();

        return defaulters;
    }

    private string GetAgingCategory(int daysOverdue)
    {
        return daysOverdue switch
        {
            <= 0 => "Current",
            <= 30 => "0-30 days",
            <= 60 => "31-60 days",
            <= 90 => "61-90 days",
            <= 180 => "91-180 days",
            _ => "Over 180 days"
        };
    }

    private async Task<(List<BillingLineItemDto>, int)> GetPaginatedLineItemsAsync(
        List<Bill> bills, int page, int pageSize, string sortBy, string sortDirection)
    {
        var query = bills.AsQueryable();

        // Sort
        query = (sortBy.ToLower(), sortDirection.ToLower()) switch
        {
            ("billnumber", "asc") => query.OrderBy(b => b.BillNumber),
            ("billnumber", "desc") => query.OrderByDescending(b => b.BillNumber),
            ("unitnumber", "asc") => query.OrderBy(b => b.Unit.UnitNumber),
            ("unitnumber", "desc") => query.OrderByDescending(b => b.Unit.UnitNumber),
            ("amount", "asc") => query.OrderBy(b => b.TotalAmount),
            ("amount", "desc") => query.OrderByDescending(b => b.TotalAmount),
            ("duedate", "asc") => query.OrderBy(b => b.DueDate),
            ("duedate", "desc") => query.OrderByDescending(b => b.DueDate),
            ("status", "asc") => query.OrderBy(b => b.Status),
            ("status", "desc") => query.OrderByDescending(b => b.Status),
            (_, "asc") => query.OrderBy(b => b.GeneratedAt),
            _ => query.OrderByDescending(b => b.GeneratedAt)
        };

        var totalCount = bills.Count;
        var paginatedBills = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var lineItems = paginatedBills.Select(b =>
        {
            var paidAmount = b.Payments
                .Where(p => p.PaymentStatus == "Success" || p.PaymentStatus == "Completed")
                .Sum(p => p.Amount ?? 0);

            return new BillingLineItemDto
            {
                BillId = b.BillId,
                BillNumber = b.BillNumber ?? "",
                UnitId = b.UnitId,
                UnitNumber = b.Unit.UnitNumber,
                BuildingName = b.Unit.Building?.Name,
                WingName = b.Unit.Wing?.Name,
                Floor = b.Unit.Floor,
                UnitType = b.Unit.UnitType,
                OwnerName = b.Unit.PrimaryOwner?.FullName,
                OwnerPhone = b.Unit.PrimaryOwner?.Mobile,
                BillType = b.BillType,
                Status = b.Status,
                Amount = b.Amount,
                LateFeeAmount = b.LateFeeAmount,
                TotalAmount = b.TotalAmount,
                GeneratedAt = b.GeneratedAt,
                DueDate = b.DueDate,
                PaidAt = b.PaidAt,
                PaidAmount = b.Status == "Paid" ? paidAmount : null,
                OutstandingAmount = b.Status != "Paid" && b.Status != "Cancelled" ? b.TotalAmount - paidAmount : 0,
                DaysOverdue = b.Status == "Overdue" ? (int?)(DateTime.UtcNow - b.DueDate).Days : null,
                PaymentMethod = b.Payments.FirstOrDefault(p => p.PaymentStatus == "Success")?.PaymentMethod,
                Description = b.Description
            };
        }).ToList();

        return (lineItems, totalCount);
    }

    #endregion

    #region Collection Summary

    public async Task<CollectionSummaryResponseDto> GetCollectionSummaryAsync(Guid societyId, CollectionSummaryQueryDto query)
    {
        try
        {
            var society = await _context.Societies.FindAsync(societyId);
            if (society == null)
            {
                return new CollectionSummaryResponseDto { Success = false, Message = "Society not found" };
            }

            var bills = await _context.Bills
                .Include(b => b.Payments)
                .Where(b => b.SocietyId == societyId)
                .Where(b => b.GeneratedAt >= query.FromDate && b.GeneratedAt <= query.ToDate.AddDays(1))
                .ToListAsync();

            var summary = new CollectionSummaryDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                FromDate = query.FromDate,
                ToDate = query.ToDate,
                TotalBilled = bills.Sum(b => b.TotalAmount),
                TotalCollected = bills.Where(b => b.Status == "Paid").Sum(b => b.TotalAmount),
                TotalOutstanding = bills.Where(b => b.Status != "Paid" && b.Status != "Cancelled").Sum(b => b.TotalAmount),
                TotalLateFees = bills.Sum(b => b.LateFeeAmount ?? 0)
            };

            if (summary.TotalBilled > 0)
            {
                summary.CollectionEfficiency = Math.Round((summary.TotalCollected / summary.TotalBilled) * 100, 2);
            }

            // Period breakdown
            summary.Periods = CalculateCollectionPeriods(bills, query.FromDate, query.ToDate, query.GroupBy);

            // Payment method breakdown
            var payments = await _context.Payments
                .Where(p => p.BillId.HasValue)
                .Where(p => bills.Select(b => b.BillId).Contains(p.BillId!.Value))
                .Where(p => p.PaymentStatus == "Success" || p.PaymentStatus == "Completed")
                .ToListAsync();

            summary.PaymentMethods = payments
                .GroupBy(p => p.PaymentMethod ?? "Unknown")
                .Select(g => new PaymentMethodBreakdownDto
                {
                    PaymentMethod = g.Key,
                    Count = g.Count(),
                    Amount = g.Sum(p => p.Amount ?? 0),
                    Percentage = summary.TotalCollected > 0
                        ? Math.Round((g.Sum(p => p.Amount ?? 0) / summary.TotalCollected) * 100, 2)
                        : 0
                })
                .OrderByDescending(m => m.Amount)
                .ToList();

            return new CollectionSummaryResponseDto
            {
                Success = true,
                Message = "Collection summary generated successfully",
                Summary = summary
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating collection summary for society {SocietyId}", societyId);
            return new CollectionSummaryResponseDto
            {
                Success = false,
                Message = $"Error generating summary: {ex.Message}"
            };
        }
    }

    private List<CollectionPeriodDto> CalculateCollectionPeriods(List<Bill> bills, DateTime fromDate, DateTime toDate, string groupBy)
    {
        var periods = new List<CollectionPeriodDto>();

        if (groupBy.Equals("Day", StringComparison.OrdinalIgnoreCase))
        {
            for (var date = fromDate.Date; date <= toDate.Date; date = date.AddDays(1))
            {
                var dayBills = bills.Where(b => b.GeneratedAt.Date == date).ToList();
                periods.Add(CreateCollectionPeriod(date.ToString("MMM dd, yyyy"), date, date, dayBills));
            }
        }
        else if (groupBy.Equals("Week", StringComparison.OrdinalIgnoreCase))
        {
            var weekStart = fromDate.Date;
            while (weekStart <= toDate.Date)
            {
                var weekEnd = weekStart.AddDays(6);
                if (weekEnd > toDate.Date) weekEnd = toDate.Date;

                var weekBills = bills.Where(b => b.GeneratedAt.Date >= weekStart && b.GeneratedAt.Date <= weekEnd).ToList();
                periods.Add(CreateCollectionPeriod($"Week of {weekStart:MMM dd}", weekStart, weekEnd, weekBills));

                weekStart = weekEnd.AddDays(1);
            }
        }
        else // Month
        {
            var current = new DateTime(fromDate.Year, fromDate.Month, 1);
            while (current <= toDate)
            {
                var monthEnd = current.AddMonths(1).AddDays(-1);
                if (monthEnd > toDate) monthEnd = toDate;

                var monthBills = bills.Where(b =>
                    b.GeneratedAt.Year == current.Year && b.GeneratedAt.Month == current.Month).ToList();

                periods.Add(CreateCollectionPeriod(current.ToString("MMM yyyy"), current, monthEnd, monthBills));

                current = current.AddMonths(1);
            }
        }

        return periods;
    }

    private CollectionPeriodDto CreateCollectionPeriod(string period, DateTime startDate, DateTime endDate, List<Bill> bills)
    {
        var billed = bills.Sum(b => b.TotalAmount);
        var collected = bills.Where(b => b.Status == "Paid").Sum(b => b.TotalAmount);

        return new CollectionPeriodDto
        {
            Period = period,
            StartDate = startDate,
            EndDate = endDate,
            BilledAmount = billed,
            CollectedAmount = collected,
            CollectionRate = billed > 0 ? Math.Round((collected / billed) * 100, 2) : 0,
            PaymentCount = bills.Count(b => b.Status == "Paid")
        };
    }

    #endregion

    #region Outstanding Report

    public async Task<OutstandingReportResponseDto> GetOutstandingReportAsync(Guid societyId, OutstandingReportQueryDto query)
    {
        try
        {
            var society = await _context.Societies.FindAsync(societyId);
            if (society == null)
            {
                return new OutstandingReportResponseDto { Success = false, Message = "Society not found" };
            }

            var billsQuery = _context.Bills
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Building)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Wing)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Where(b => b.SocietyId == societyId)
                .Where(b => b.Status == "Pending" || b.Status == "Overdue");

            if (query.BuildingId.HasValue)
                billsQuery = billsQuery.Where(b => b.Unit.BuildingId == query.BuildingId.Value);

            if (query.WingId.HasValue)
                billsQuery = billsQuery.Where(b => b.Unit.WingId == query.WingId.Value);

            var allBills = await billsQuery.ToListAsync();

            // Filter by days overdue
            if (query.MinDaysOverdue.HasValue)
            {
                allBills = allBills.Where(b => (DateTime.UtcNow - b.DueDate).Days >= query.MinDaysOverdue.Value).ToList();
            }

            // Group by unit
            var unitGroups = allBills
                .GroupBy(b => b.UnitId)
                .Select(g =>
                {
                    var unit = g.First().Unit;
                    var totalOutstanding = g.Sum(b => b.TotalAmount);
                    var maxOverdue = g.Max(b => (DateTime.UtcNow - b.DueDate).Days);

                    return new OutstandingLineItemDto
                    {
                        UnitId = unit.UnitId,
                        UnitNumber = unit.UnitNumber,
                        BuildingName = unit.Building?.Name,
                        WingName = unit.Wing?.Name,
                        Floor = unit.Floor,
                        OwnerName = unit.PrimaryOwner?.FullName,
                        OwnerPhone = unit.PrimaryOwner?.Mobile,
                        OwnerEmail = unit.PrimaryOwner?.Email,
                        OutstandingBillCount = g.Count(),
                        PrincipalOutstanding = g.Sum(b => b.Amount),
                        LateFeeOutstanding = g.Sum(b => b.LateFeeAmount ?? 0),
                        TotalOutstanding = totalOutstanding,
                        OldestDueDate = g.Min(b => b.DueDate),
                        MaxDaysOverdue = Math.Max(0, maxOverdue),
                        AgingCategory = GetAgingCategory(maxOverdue),
                        Bills = g.Select(b => new OutstandingBillDto
                        {
                            BillId = b.BillId,
                            BillNumber = b.BillNumber ?? "",
                            BillType = b.BillType,
                            Amount = b.Amount,
                            LateFee = b.LateFeeAmount,
                            TotalAmount = b.TotalAmount,
                            DueDate = b.DueDate,
                            DaysOverdue = Math.Max(0, (int)(DateTime.UtcNow - b.DueDate).Days)
                        }).OrderBy(b => b.DueDate).ToList()
                    };
                })
                .ToList();

            // Filter by minimum amount
            if (query.MinAmount.HasValue)
            {
                unitGroups = unitGroups.Where(u => u.TotalOutstanding >= query.MinAmount.Value).ToList();
            }

            // Sort
            unitGroups = (query.SortBy.ToLower(), query.SortDirection.ToLower()) switch
            {
                ("unitnumber", "asc") => unitGroups.OrderBy(u => u.UnitNumber).ToList(),
                ("unitnumber", "desc") => unitGroups.OrderByDescending(u => u.UnitNumber).ToList(),
                ("daysoverdue", "asc") => unitGroups.OrderBy(u => u.MaxDaysOverdue).ToList(),
                ("daysoverdue", "desc") => unitGroups.OrderByDescending(u => u.MaxDaysOverdue).ToList(),
                ("amount", "asc") => unitGroups.OrderBy(u => u.TotalOutstanding).ToList(),
                _ => unitGroups.OrderByDescending(u => u.TotalOutstanding).ToList()
            };

            var totalCount = unitGroups.Count;
            var paginatedItems = unitGroups
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToList();

            var report = new OutstandingReportDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                GeneratedAt = DateTime.UtcNow,
                TotalOutstanding = unitGroups.Sum(u => u.TotalOutstanding),
                TotalUnitsWithOutstanding = unitGroups.Count,
                AverageOutstandingPerUnit = unitGroups.Count > 0 ? Math.Round(unitGroups.Sum(u => u.TotalOutstanding) / unitGroups.Count, 2) : 0,
                AgingAnalysis = CalculateAgingAnalysis(allBills),
                LineItems = paginatedItems,
                Pagination = new PaginationInfoDto
                {
                    CurrentPage = query.Page,
                    PageSize = query.PageSize,
                    TotalItems = totalCount,
                    TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize),
                    HasPreviousPage = query.Page > 1,
                    HasNextPage = query.Page * query.PageSize < totalCount
                }
            };

            return new OutstandingReportResponseDto
            {
                Success = true,
                Message = "Outstanding report generated successfully",
                Report = report
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating outstanding report for society {SocietyId}", societyId);
            return new OutstandingReportResponseDto
            {
                Success = false,
                Message = $"Error generating report: {ex.Message}"
            };
        }
    }

    #endregion

    #region Export

    public async Task<BillingReportExportResponseDto> ExportReportAsync(Guid societyId, BillingReportExportRequestDto request)
    {
        try
        {
            var downloadResult = await DownloadReportAsync(societyId, request);
            if (downloadResult == null)
            {
                return new BillingReportExportResponseDto
                {
                    Success = false,
                    Message = "Failed to generate export file"
                };
            }

            // Upload to blob storage
            var containerName = "billing-reports";
            var blobName = $"{societyId}/{DateTime.UtcNow:yyyy/MM}/{downloadResult.FileName}";

            using var stream = new MemoryStream(downloadResult.Content);
            var uploadResult = await _blobStorageService.UploadFileAsync(containerName, blobName, stream, downloadResult.ContentType);

            if (!uploadResult.Success)
            {
                return new BillingReportExportResponseDto
                {
                    Success = false,
                    Message = "Failed to upload export file to storage"
                };
            }

            return new BillingReportExportResponseDto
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
            _logger.LogError(ex, "Error exporting billing report for society {SocietyId}", societyId);
            return new BillingReportExportResponseDto
            {
                Success = false,
                Message = $"Error exporting report: {ex.Message}"
            };
        }
    }

    public async Task<BillingReportDownloadDto?> DownloadReportAsync(Guid societyId, BillingReportExportRequestDto request)
    {
        try
        {
            var query = new BillingReportQueryDto
            {
                FromDate = request.FromDate,
                ToDate = request.ToDate,
                BuildingId = request.BuildingId,
                WingId = request.WingId,
                UnitId = request.UnitId,
                Status = request.Status,
                BillType = request.BillType,
                IncludeLineItems = request.IncludeLineItems,
                IncludeBuildingBreakdown = request.IncludeBuildingBreakdown,
                IncludeTrends = true,
                Page = 1,
                PageSize = 10000 // Get all for export
            };

            var reportResponse = await GetBillingReportAsync(societyId, query);
            if (!reportResponse.Success || reportResponse.Report == null)
            {
                return null;
            }

            var format = request.Format.ToLower();
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var fileName = $"billing_report_{timestamp}.{format}";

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

            return new BillingReportDownloadDto
            {
                Content = content,
                FileName = fileName,
                ContentType = contentType
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading billing report for society {SocietyId}", societyId);
            return null;
        }
    }

    private byte[] GenerateCsvContent(BillingReportDto report)
    {
        var sb = new StringBuilder();

        // Header row
        sb.AppendLine("Bill Number,Unit Number,Building,Wing,Floor,Owner Name,Bill Type,Status,Amount,Late Fee,Total Amount,Generated Date,Due Date,Paid Date,Outstanding");

        // Data rows
        foreach (var item in report.LineItems)
        {
            sb.AppendLine($"\"{item.BillNumber}\",\"{item.UnitNumber}\",\"{item.BuildingName}\",\"{item.WingName}\",{item.Floor},\"{item.OwnerName}\",\"{item.BillType}\",\"{item.Status}\",{item.Amount},{item.LateFeeAmount ?? 0},{item.TotalAmount},{item.GeneratedAt:yyyy-MM-dd},{item.DueDate:yyyy-MM-dd},{item.PaidAt?.ToString("yyyy-MM-dd") ?? ""},{item.OutstandingAmount}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private byte[] GenerateExcelContent(BillingReportDto report, BillingReportExportRequestDto request)
    {
        // Note: For full Excel support, add a package like ClosedXML or EPPlus
        // This is a simplified CSV-based approach that Excel can open

        var sb = new StringBuilder();

        // Summary section
        if (request.IncludeSummary)
        {
            sb.AppendLine("BILLING REPORT SUMMARY");
            sb.AppendLine($"Society:,{report.SocietyName}");
            sb.AppendLine($"Period:,{report.ReportPeriod}");
            sb.AppendLine($"Generated:,{report.GeneratedAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("SUMMARY METRICS");
            sb.AppendLine($"Total Bills:,{report.Summary.TotalBills}");
            sb.AppendLine($"Total Billed Amount:,{report.Summary.TotalBilledAmount:N2}");
            sb.AppendLine($"Total Collected:,{report.Summary.TotalCollectedAmount:N2}");
            sb.AppendLine($"Total Outstanding:,{report.Summary.TotalOutstandingAmount:N2}");
            sb.AppendLine($"Collection Rate:,{report.Summary.CollectionRate}%");
            sb.AppendLine();
        }

        // Building breakdown
        if (request.IncludeBuildingBreakdown && report.BuildingBreakdown.Any())
        {
            sb.AppendLine("BUILDING BREAKDOWN");
            sb.AppendLine("Building,Total Units,Bills,Paid,Pending,Overdue,Billed Amount,Collected,Outstanding,Collection Rate");
            foreach (var building in report.BuildingBreakdown)
            {
                sb.AppendLine($"\"{building.BuildingName}\",{building.TotalUnits},{building.TotalBills},{building.PaidBills},{building.PendingBills},{building.OverdueBills},{building.TotalBilledAmount:N2},{building.CollectedAmount:N2},{building.OutstandingAmount:N2},{building.CollectionRate}%");
            }
            sb.AppendLine();
        }

        // Aging analysis
        if (request.IncludeAgingAnalysis)
        {
            sb.AppendLine("AGING ANALYSIS");
            sb.AppendLine("Category,Bills,Amount,Percentage");
            sb.AppendLine($"\"{report.AgingAnalysis.Current.Label}\",{report.AgingAnalysis.Current.BillCount},{report.AgingAnalysis.Current.Amount:N2},{report.AgingAnalysis.Current.Percentage}%");
            sb.AppendLine($"\"{report.AgingAnalysis.Days30To60.Label}\",{report.AgingAnalysis.Days30To60.BillCount},{report.AgingAnalysis.Days30To60.Amount:N2},{report.AgingAnalysis.Days30To60.Percentage}%");
            sb.AppendLine($"\"{report.AgingAnalysis.Days60To90.Label}\",{report.AgingAnalysis.Days60To90.BillCount},{report.AgingAnalysis.Days60To90.Amount:N2},{report.AgingAnalysis.Days60To90.Percentage}%");
            sb.AppendLine($"\"{report.AgingAnalysis.Days90To180.Label}\",{report.AgingAnalysis.Days90To180.BillCount},{report.AgingAnalysis.Days90To180.Amount:N2},{report.AgingAnalysis.Days90To180.Percentage}%");
            sb.AppendLine($"\"{report.AgingAnalysis.Over180Days.Label}\",{report.AgingAnalysis.Over180Days.BillCount},{report.AgingAnalysis.Over180Days.Amount:N2},{report.AgingAnalysis.Over180Days.Percentage}%");
            sb.AppendLine();
        }

        // Line items
        if (request.IncludeLineItems)
        {
            sb.AppendLine("BILL DETAILS");
            sb.AppendLine("Bill Number,Unit Number,Building,Wing,Floor,Owner Name,Phone,Bill Type,Status,Amount,Late Fee,Total Amount,Generated Date,Due Date,Paid Date,Outstanding,Days Overdue");
            foreach (var item in report.LineItems)
            {
                sb.AppendLine($"\"{item.BillNumber}\",\"{item.UnitNumber}\",\"{item.BuildingName}\",\"{item.WingName}\",{item.Floor},\"{item.OwnerName}\",\"{item.OwnerPhone}\",\"{item.BillType}\",\"{item.Status}\",{item.Amount},{item.LateFeeAmount ?? 0},{item.TotalAmount},{item.GeneratedAt:yyyy-MM-dd},{item.DueDate:yyyy-MM-dd},{item.PaidAt?.ToString("yyyy-MM-dd") ?? ""},{item.OutstandingAmount},{item.DaysOverdue ?? 0}");
            }
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private byte[] GeneratePdfContent(BillingReportDto report, BillingReportExportRequestDto request)
    {
        // Note: For full PDF support, add a package like QuestPDF, iTextSharp, or PdfSharp
        // This generates a text-based representation that could be converted to PDF

        var sb = new StringBuilder();

        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine("                    MONTHLY BILLING REPORT");
        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine();
        sb.AppendLine($"Society: {report.SocietyName}");
        sb.AppendLine($"Period: {report.ReportPeriod}");
        sb.AppendLine($"Generated: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine();

        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine("SUMMARY");
        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine($"Total Bills Generated: {report.Summary.TotalBills}");
        sb.AppendLine($"  - Paid: {report.Summary.PaidBills}");
        sb.AppendLine($"  - Pending: {report.Summary.PendingBills}");
        sb.AppendLine($"  - Overdue: {report.Summary.OverdueBills}");
        sb.AppendLine($"  - Cancelled: {report.Summary.CancelledBills}");
        sb.AppendLine();
        sb.AppendLine($"Total Billed Amount: ₹{report.Summary.TotalBilledAmount:N2}");
        sb.AppendLine($"Total Collected: ₹{report.Summary.TotalCollectedAmount:N2}");
        sb.AppendLine($"Total Outstanding: ₹{report.Summary.TotalOutstandingAmount:N2}");
        sb.AppendLine($"Total Late Fees: ₹{report.Summary.TotalLateFeeAmount:N2}");
        sb.AppendLine();
        sb.AppendLine($"Collection Rate: {report.Summary.CollectionRate}%");
        sb.AppendLine($"Outstanding Rate: {report.Summary.OutstandingRate}%");
        sb.AppendLine();

        if (request.IncludeBuildingBreakdown && report.BuildingBreakdown.Any())
        {
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine("BUILDING-WISE BREAKDOWN");
            sb.AppendLine("-".PadRight(80, '-'));
            foreach (var building in report.BuildingBreakdown)
            {
                sb.AppendLine($"\n{building.BuildingName}");
                sb.AppendLine($"  Units: {building.TotalUnits} | Bills: {building.TotalBills}");
                sb.AppendLine($"  Billed: ₹{building.TotalBilledAmount:N2} | Collected: ₹{building.CollectedAmount:N2}");
                sb.AppendLine($"  Outstanding: ₹{building.OutstandingAmount:N2} | Rate: {building.CollectionRate}%");
            }
            sb.AppendLine();
        }

        if (request.IncludeAgingAnalysis)
        {
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine("AGING ANALYSIS");
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine($"Current (0-30 days): {report.AgingAnalysis.Current.BillCount} bills, ₹{report.AgingAnalysis.Current.Amount:N2}");
            sb.AppendLine($"31-60 days: {report.AgingAnalysis.Days30To60.BillCount} bills, ₹{report.AgingAnalysis.Days30To60.Amount:N2}");
            sb.AppendLine($"61-90 days: {report.AgingAnalysis.Days60To90.BillCount} bills, ₹{report.AgingAnalysis.Days60To90.Amount:N2}");
            sb.AppendLine($"91-180 days: {report.AgingAnalysis.Days90To180.BillCount} bills, ₹{report.AgingAnalysis.Days90To180.Amount:N2}");
            sb.AppendLine($"Over 180 days: {report.AgingAnalysis.Over180Days.BillCount} bills, ₹{report.AgingAnalysis.Over180Days.Amount:N2}");
            sb.AppendLine();
        }

        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine("                    END OF REPORT");
        sb.AppendLine("=".PadRight(80, '='));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    #endregion
}
