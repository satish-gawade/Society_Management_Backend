using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.FinancialReport;
using Society_Management.Models.Entities;
using System.Globalization;
using System.Text;

namespace Society_Management.Services;

public interface IIncomeExpenseReportService
{
    // P&L Report
    Task<IncomeExpenseReportResponseDto> GetIncomeExpenseReportAsync(Guid societyId, IncomeExpenseReportQueryDto query);

    // Detailed reports
    Task<IncomeDetailsResponseDto> GetIncomeDetailsAsync(Guid societyId, IncomeDetailsQueryDto query);
    Task<ExpenseDetailsResponseDto> GetExpenseDetailsAsync(Guid societyId, ExpenseDetailsQueryDto query);

    // Export
    Task<FinancialReportExportResponseDto> ExportReportAsync(Guid societyId, FinancialReportExportRequestDto request);
    Task<FinancialReportDownloadDto?> DownloadReportAsync(Guid societyId, FinancialReportExportRequestDto request);
}

public class IncomeExpenseReportService : IIncomeExpenseReportService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<IncomeExpenseReportService> _logger;

    public IncomeExpenseReportService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        ILogger<IncomeExpenseReportService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _logger = logger;
    }

    #region P&L Report

    public async Task<IncomeExpenseReportResponseDto> GetIncomeExpenseReportAsync(
        Guid societyId, IncomeExpenseReportQueryDto query)
    {
        try
        {
            var society = await _context.Societies.FindAsync(societyId);
            if (society == null)
            {
                return new IncomeExpenseReportResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            var report = new IncomeExpenseReportDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                FromDate = query.FromDate,
                ToDate = query.ToDate,
                ReportPeriod = $"{query.FromDate:MMM dd, yyyy} - {query.ToDate:MMM dd, yyyy}",
                GroupBy = query.GroupBy,
                GeneratedAt = DateTime.UtcNow
            };

            // Get income data (from successful payments)
            var payments = await GetPaymentsAsync(societyId, query);

            // Get expense data
            var expenses = await GetExpensesAsync(societyId, query);

            // Calculate summary
            report.Summary = CalculateProfitLossSummary(payments, expenses, societyId, query);

            // Income breakdown
            if (query.IncludeIncomeBreakdown)
            {
                report.IncomeBreakdown = CalculateIncomeBreakdown(payments);
            }

            // Expense breakdown
            if (query.IncludeExpenseBreakdown)
            {
                report.ExpenseBreakdown = await CalculateExpenseBreakdownAsync(expenses, societyId);
            }

            // Period data
            report.PeriodData = CalculatePeriodData(payments, expenses, query);

            // Cash flow
            if (query.IncludeCashFlow)
            {
                report.CashFlow = CalculateCashFlow(payments, expenses, query);
            }

            // Period comparison
            if (query.IncludeComparison)
            {
                report.Comparison = await CalculatePeriodComparisonAsync(societyId, query);
            }

            // Building breakdown
            if (query.IncludeBuildingBreakdown)
            {
                report.BuildingBreakdown = await CalculateBuildingBreakdownAsync(payments, societyId);
            }

            // Calculate ratios
            report.Ratios = CalculateFinancialRatios(report.Summary, societyId);

            // Generate alerts
            report.Alerts = GenerateFinancialAlerts(report);

            return new IncomeExpenseReportResponseDto
            {
                Success = true,
                Message = "Income vs Expense report generated successfully",
                Report = report
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating income vs expense report for society {SocietyId}", societyId);
            return new IncomeExpenseReportResponseDto
            {
                Success = false,
                Message = $"Error generating report: {ex.Message}"
            };
        }
    }

    private async Task<List<Payment>> GetPaymentsAsync(Guid societyId, IncomeExpenseReportQueryDto query)
    {
        var paymentsQuery = _context.Payments
            .Include(p => p.Bill)
                .ThenInclude(b => b!.Unit)
                    .ThenInclude(u => u.Building)
            .Include(p => p.User)
            .Where(p => p.Bill != null && p.Bill.SocietyId == societyId)
            .Where(p => p.PaymentStatus == "Success" || p.PaymentStatus == "Completed")
            .Where(p => p.CreatedAt >= query.FromDate && p.CreatedAt <= query.ToDate.AddDays(1));

        if (query.BuildingId.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(p => p.Bill!.Unit.BuildingId == query.BuildingId.Value);
        }

        return await paymentsQuery.ToListAsync();
    }

    private async Task<List<Expense>> GetExpensesAsync(Guid societyId, IncomeExpenseReportQueryDto query)
    {
        var expensesQuery = _context.Expenses
            .Include(e => e.ExpenseCategory)
            .Include(e => e.Vendor)
            .Where(e => e.SocietyId == societyId)
            .Where(e => e.ExpenseDate >= query.FromDate && e.ExpenseDate <= query.ToDate.AddDays(1));

        if (query.ExpenseCategoryId.HasValue)
        {
            expensesQuery = expensesQuery.Where(e => e.ExpenseCategoryId == query.ExpenseCategoryId.Value);
        }

        if (query.VendorId.HasValue)
        {
            expensesQuery = expensesQuery.Where(e => e.VendorId == query.VendorId.Value);
        }

        return await expensesQuery.ToListAsync();
    }

    private ProfitLossSummaryDto CalculateProfitLossSummary(
        List<Payment> payments, List<Expense> expenses, Guid societyId, IncomeExpenseReportQueryDto query)
    {
        var totalIncome = payments.Sum(p => p.Amount ?? 0);

        // Group income by bill type
        var maintenanceIncome = payments
            .Where(p => p.Bill?.BillType == "Maintenance")
            .Sum(p => p.Amount ?? 0);

        var penaltyIncome = payments
            .Where(p => p.Bill?.BillType == "Penalty")
            .Sum(p => p.Amount ?? 0);

        var lateFeeIncome = payments
            .Sum(p => p.Bill?.LateFeeAmount ?? 0);

        var otherIncome = payments
            .Where(p => p.Bill?.BillType != "Maintenance" && p.Bill?.BillType != "Penalty")
            .Sum(p => p.Amount ?? 0);

        // Expenses
        var totalExpenses = expenses.Sum(e => e.Amount);
        var approvedExpenses = expenses.Where(e => e.Status == "Approved" || e.Status == "Paid").Sum(e => e.Amount);
        var pendingExpenses = expenses.Where(e => e.Status == "Pending").Sum(e => e.Amount);
        var paidExpenses = expenses.Where(e => e.PaymentStatus == "Paid").Sum(e => e.PaidAmount);

        // Calculate days in period
        var days = (query.ToDate - query.FromDate).Days + 1;

        var summary = new ProfitLossSummaryDto
        {
            TotalIncome = totalIncome,
            MaintenanceIncome = maintenanceIncome,
            PenaltyIncome = penaltyIncome,
            LateFeeIncome = lateFeeIncome,
            OtherIncome = otherIncome,

            TotalExpenses = totalExpenses,
            ApprovedExpenses = approvedExpenses,
            PendingExpenses = pendingExpenses,
            PaidExpenses = paidExpenses,

            NetIncome = totalIncome - paidExpenses,
            OperatingMargin = totalIncome > 0 ? Math.Round((totalIncome - paidExpenses) / totalIncome * 100, 2) : 0,

            TotalPaymentsReceived = payments.Count,
            TotalExpenseTransactions = expenses.Count,

            AverageIncomePerDay = days > 0 ? Math.Round(totalIncome / days, 2) : 0,
            AverageExpensePerDay = days > 0 ? Math.Round(paidExpenses / days, 2) : 0
        };

        // Collection stats - would need to query bills
        var billIds = payments.Select(p => p.BillId).Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
        summary.TotalCollected = totalIncome;

        return summary;
    }

    private IncomeBreakdownDto CalculateIncomeBreakdown(List<Payment> payments)
    {
        var totalIncome = payments.Sum(p => p.Amount ?? 0);
        if (totalIncome == 0) totalIncome = 1; // Avoid division by zero

        var breakdown = new IncomeBreakdownDto();

        // By type
        breakdown.ByType = payments
            .GroupBy(p => p.Bill?.BillType ?? "Other")
            .Select(g => new IncomeTypeItemDto
            {
                Type = g.Key,
                Amount = g.Sum(p => p.Amount ?? 0),
                TransactionCount = g.Count(),
                Percentage = Math.Round(g.Sum(p => p.Amount ?? 0) / totalIncome * 100, 2)
            })
            .OrderByDescending(t => t.Amount)
            .ToList();

        // By payment method
        breakdown.ByPaymentMethod = payments
            .GroupBy(p => p.PaymentMethod ?? "Unknown")
            .Select(g => new IncomePaymentMethodDto
            {
                PaymentMethod = g.Key,
                Amount = g.Sum(p => p.Amount ?? 0),
                TransactionCount = g.Count(),
                Percentage = Math.Round(g.Sum(p => p.Amount ?? 0) / totalIncome * 100, 2)
            })
            .OrderByDescending(m => m.Amount)
            .ToList();

        // Monthly trend
        breakdown.MonthlyTrend = payments
            .GroupBy(p => new { p.CreatedAt.Year, p.CreatedAt.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new IncomeTrendDto
            {
                Period = $"{CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(g.Key.Month)} {g.Key.Year}",
                Date = new DateTime(g.Key.Year, g.Key.Month, 1),
                Amount = g.Sum(p => p.Amount ?? 0)
            })
            .ToList();

        // Calculate growth rates
        for (int i = 1; i < breakdown.MonthlyTrend.Count; i++)
        {
            var prev = breakdown.MonthlyTrend[i - 1].Amount;
            var curr = breakdown.MonthlyTrend[i].Amount;
            if (prev > 0)
            {
                breakdown.MonthlyTrend[i].GrowthRate = Math.Round((curr - prev) / prev * 100, 2);
            }
        }

        return breakdown;
    }

    private async Task<ExpenseBreakdownDto> CalculateExpenseBreakdownAsync(List<Expense> expenses, Guid societyId)
    {
        var totalExpenses = expenses.Sum(e => e.Amount);
        if (totalExpenses == 0) totalExpenses = 1;

        var breakdown = new ExpenseBreakdownDto();

        // By category
        breakdown.ByCategory = expenses
            .GroupBy(e => new { e.ExpenseCategoryId, Name = e.ExpenseCategory?.Name ?? "Uncategorized", Type = e.ExpenseCategory?.CategoryType })
            .Select(g => new ExpenseCategoryItemDto
            {
                CategoryId = g.Key.ExpenseCategoryId ?? Guid.Empty,
                CategoryName = g.Key.Name,
                CategoryType = g.Key.Type,
                Amount = g.Sum(e => e.Amount),
                TransactionCount = g.Count(),
                Percentage = Math.Round(g.Sum(e => e.Amount) / totalExpenses * 100, 2)
            })
            .OrderByDescending(c => c.Amount)
            .ToList();

        // By vendor
        breakdown.ByVendor = expenses
            .GroupBy(e => new { e.VendorId, Name = e.VendorName ?? e.Vendor?.Name ?? "Direct/No Vendor" })
            .Select(g => new ExpenseVendorItemDto
            {
                VendorId = g.Key.VendorId,
                VendorName = g.Key.Name,
                Amount = g.Sum(e => e.Amount),
                TransactionCount = g.Count(),
                Percentage = Math.Round(g.Sum(e => e.Amount) / totalExpenses * 100, 2)
            })
            .OrderByDescending(v => v.Amount)
            .Take(10)
            .ToList();

        // By status
        breakdown.ByStatus = expenses
            .GroupBy(e => e.Status)
            .Select(g => new ExpenseStatusItemDto
            {
                Status = g.Key,
                Amount = g.Sum(e => e.Amount),
                Count = g.Count(),
                Percentage = Math.Round(g.Sum(e => e.Amount) / totalExpenses * 100, 2)
            })
            .OrderByDescending(s => s.Amount)
            .ToList();

        // Monthly trend
        breakdown.MonthlyTrend = expenses
            .GroupBy(e => new { e.ExpenseDate.Year, e.ExpenseDate.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new ExpenseTrendDto
            {
                Period = $"{CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(g.Key.Month)} {g.Key.Year}",
                Date = new DateTime(g.Key.Year, g.Key.Month, 1),
                Amount = g.Sum(e => e.Amount)
            })
            .ToList();

        // Calculate growth rates
        for (int i = 1; i < breakdown.MonthlyTrend.Count; i++)
        {
            var prev = breakdown.MonthlyTrend[i - 1].Amount;
            var curr = breakdown.MonthlyTrend[i].Amount;
            if (prev > 0)
            {
                breakdown.MonthlyTrend[i].GrowthRate = Math.Round((curr - prev) / prev * 100, 2);
            }
        }

        return breakdown;
    }

    private List<PeriodFinancialDto> CalculatePeriodData(
        List<Payment> payments, List<Expense> expenses, IncomeExpenseReportQueryDto query)
    {
        var periods = new List<PeriodFinancialDto>();
        var groupBy = query.GroupBy.ToLower();

        // Generate periods based on grouping
        var periodRanges = GetPeriodRanges(query.FromDate, query.ToDate, groupBy);

        foreach (var (start, end, label) in periodRanges)
        {
            var periodPayments = payments.Where(p => p.CreatedAt >= start && p.CreatedAt <= end).ToList();
            var periodExpenses = expenses.Where(e => e.ExpenseDate >= start && e.ExpenseDate <= end).ToList();

            var totalIncome = periodPayments.Sum(p => p.Amount ?? 0);
            var paidExpenses = periodExpenses.Where(e => e.PaymentStatus == "Paid").Sum(e => e.PaidAmount);

            periods.Add(new PeriodFinancialDto
            {
                Period = label,
                StartDate = start,
                EndDate = end,
                TotalIncome = totalIncome,
                MaintenanceIncome = periodPayments.Where(p => p.Bill?.BillType == "Maintenance").Sum(p => p.Amount ?? 0),
                PenaltyIncome = periodPayments.Where(p => p.Bill?.BillType == "Penalty").Sum(p => p.Amount ?? 0),
                LateFeeIncome = periodPayments.Sum(p => p.Bill?.LateFeeAmount ?? 0),
                OtherIncome = periodPayments.Where(p => p.Bill?.BillType != "Maintenance" && p.Bill?.BillType != "Penalty").Sum(p => p.Amount ?? 0),
                IncomeTransactions = periodPayments.Count,
                TotalExpenses = periodExpenses.Sum(e => e.Amount),
                ExpenseTransactions = periodExpenses.Count,
                NetIncome = totalIncome - paidExpenses,
                OperatingMargin = totalIncome > 0 ? Math.Round((totalIncome - paidExpenses) / totalIncome * 100, 2) : 0
            });
        }

        // Calculate growth rates
        for (int i = 1; i < periods.Count; i++)
        {
            var prev = periods[i - 1];
            var curr = periods[i];

            curr.IncomeGrowth = prev.TotalIncome > 0
                ? Math.Round((curr.TotalIncome - prev.TotalIncome) / prev.TotalIncome * 100, 2)
                : null;

            curr.ExpenseGrowth = prev.TotalExpenses > 0
                ? Math.Round((curr.TotalExpenses - prev.TotalExpenses) / prev.TotalExpenses * 100, 2)
                : null;

            curr.NetIncomeGrowth = prev.NetIncome != 0
                ? Math.Round((curr.NetIncome - prev.NetIncome) / Math.Abs(prev.NetIncome) * 100, 2)
                : null;
        }

        return periods;
    }

    private List<(DateTime Start, DateTime End, string Label)> GetPeriodRanges(DateTime from, DateTime to, string groupBy)
    {
        var ranges = new List<(DateTime, DateTime, string)>();

        switch (groupBy)
        {
            case "daily":
                for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
                {
                    ranges.Add((date, date.AddDays(1).AddTicks(-1), date.ToString("MMM dd, yyyy")));
                }
                break;

            case "weekly":
                var weekStart = from.Date;
                while (weekStart <= to.Date)
                {
                    var weekEnd = weekStart.AddDays(6);
                    if (weekEnd > to.Date) weekEnd = to.Date;
                    ranges.Add((weekStart, weekEnd.AddDays(1).AddTicks(-1), $"Week of {weekStart:MMM dd}"));
                    weekStart = weekEnd.AddDays(1);
                }
                break;

            case "quarterly":
                var quarterStart = new DateTime(from.Year, ((from.Month - 1) / 3) * 3 + 1, 1);
                while (quarterStart <= to)
                {
                    var quarterEnd = quarterStart.AddMonths(3).AddDays(-1);
                    if (quarterEnd > to) quarterEnd = to;
                    var quarter = (quarterStart.Month - 1) / 3 + 1;
                    ranges.Add((quarterStart, quarterEnd.AddDays(1).AddTicks(-1), $"Q{quarter} {quarterStart.Year}"));
                    quarterStart = quarterStart.AddMonths(3);
                }
                break;

            case "yearly":
                var yearStart = new DateTime(from.Year, 1, 1);
                while (yearStart <= to)
                {
                    var yearEnd = yearStart.AddYears(1).AddDays(-1);
                    if (yearEnd > to) yearEnd = to;
                    ranges.Add((yearStart, yearEnd.AddDays(1).AddTicks(-1), yearStart.Year.ToString()));
                    yearStart = yearStart.AddYears(1);
                }
                break;

            default: // monthly
                var monthStart = new DateTime(from.Year, from.Month, 1);
                while (monthStart <= to)
                {
                    var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                    if (monthEnd > to) monthEnd = to;
                    ranges.Add((monthStart, monthEnd.AddDays(1).AddTicks(-1), monthStart.ToString("MMM yyyy")));
                    monthStart = monthStart.AddMonths(1);
                }
                break;
        }

        return ranges;
    }

    private CashFlowAnalysisDto CalculateCashFlow(
        List<Payment> payments, List<Expense> expenses, IncomeExpenseReportQueryDto query)
    {
        var totalInflow = payments.Sum(p => p.Amount ?? 0);
        var totalOutflow = expenses.Where(e => e.PaymentStatus == "Paid").Sum(e => e.PaidAmount);

        var cashFlow = new CashFlowAnalysisDto
        {
            OpeningBalance = 0, // Would need historical data
            TotalCashInflow = totalInflow,
            TotalCashOutflow = totalOutflow,
            NetCashFlow = totalInflow - totalOutflow,
            ClosingBalance = totalInflow - totalOutflow // Simplified
        };

        // Inflows by type
        if (totalInflow > 0)
        {
            cashFlow.Inflows = payments
                .GroupBy(p => p.Bill?.BillType ?? "Other")
                .Select(g => new CashFlowItemDto
                {
                    Category = g.Key,
                    Amount = g.Sum(p => p.Amount ?? 0),
                    Percentage = Math.Round(g.Sum(p => p.Amount ?? 0) / totalInflow * 100, 2)
                })
                .OrderByDescending(i => i.Amount)
                .ToList();
        }

        // Outflows by category
        if (totalOutflow > 0)
        {
            cashFlow.Outflows = expenses
                .Where(e => e.PaymentStatus == "Paid")
                .GroupBy(e => e.ExpenseCategory?.Name ?? "Uncategorized")
                .Select(g => new CashFlowItemDto
                {
                    Category = g.Key,
                    Amount = g.Sum(e => e.PaidAmount),
                    Percentage = Math.Round(g.Sum(e => e.PaidAmount) / totalOutflow * 100, 2)
                })
                .OrderByDescending(o => o.Amount)
                .ToList();
        }

        // Period-wise cash flow
        var periodRanges = GetPeriodRanges(query.FromDate, query.ToDate, query.GroupBy.ToLower());
        decimal runningBalance = 0;

        foreach (var (start, end, label) in periodRanges)
        {
            var inflow = payments.Where(p => p.CreatedAt >= start && p.CreatedAt <= end).Sum(p => p.Amount ?? 0);
            var outflow = expenses.Where(e => e.ExpenseDate >= start && e.ExpenseDate <= end && e.PaymentStatus == "Paid").Sum(e => e.PaidAmount);
            runningBalance += inflow - outflow;

            cashFlow.PeriodWise.Add(new CashFlowPeriodDto
            {
                Period = label,
                Date = start,
                Inflow = inflow,
                Outflow = outflow,
                NetFlow = inflow - outflow,
                RunningBalance = runningBalance
            });
        }

        return cashFlow;
    }

    private async Task<PeriodComparisonDto?> CalculatePeriodComparisonAsync(
        Guid societyId, IncomeExpenseReportQueryDto query)
    {
        var periodLength = (query.ToDate - query.FromDate).Days;
        var prevFromDate = query.FromDate.AddDays(-periodLength - 1);
        var prevToDate = query.FromDate.AddDays(-1);

        // Previous period payments
        var prevPayments = await _context.Payments
            .Include(p => p.Bill)
            .Where(p => p.Bill != null && p.Bill.SocietyId == societyId)
            .Where(p => p.PaymentStatus == "Success" || p.PaymentStatus == "Completed")
            .Where(p => p.CreatedAt >= prevFromDate && p.CreatedAt <= prevToDate.AddDays(1))
            .ToListAsync();

        // Previous period expenses
        var prevExpenses = await _context.Expenses
            .Where(e => e.SocietyId == societyId)
            .Where(e => e.ExpenseDate >= prevFromDate && e.ExpenseDate <= prevToDate.AddDays(1))
            .Where(e => e.PaymentStatus == "Paid")
            .ToListAsync();

        // Current period data
        var currentPayments = await GetPaymentsAsync(societyId, query);
        var currentExpenses = await GetExpensesAsync(societyId, query);
        var currentPaidExpenses = currentExpenses.Where(e => e.PaymentStatus == "Paid").Sum(e => e.PaidAmount);

        var currentIncome = currentPayments.Sum(p => p.Amount ?? 0);
        var currentExpense = currentPaidExpenses;
        var currentNet = currentIncome - currentExpense;

        var prevIncome = prevPayments.Sum(p => p.Amount ?? 0);
        var prevExpense = prevExpenses.Sum(e => e.PaidAmount);
        var prevNet = prevIncome - prevExpense;

        return new PeriodComparisonDto
        {
            CurrentPeriod = $"{query.FromDate:MMM dd} - {query.ToDate:MMM dd, yyyy}",
            PreviousPeriod = $"{prevFromDate:MMM dd} - {prevToDate:MMM dd, yyyy}",

            CurrentIncome = currentIncome,
            CurrentExpenses = currentExpense,
            CurrentNetIncome = currentNet,

            PreviousIncome = prevIncome,
            PreviousExpenses = prevExpense,
            PreviousNetIncome = prevNet,

            IncomeChange = currentIncome - prevIncome,
            IncomeChangePercent = prevIncome > 0 ? Math.Round((currentIncome - prevIncome) / prevIncome * 100, 2) : 0,

            ExpenseChange = currentExpense - prevExpense,
            ExpenseChangePercent = prevExpense > 0 ? Math.Round((currentExpense - prevExpense) / prevExpense * 100, 2) : 0,

            NetIncomeChange = currentNet - prevNet,
            NetIncomeChangePercent = prevNet != 0 ? Math.Round((currentNet - prevNet) / Math.Abs(prevNet) * 100, 2) : 0,

            IncomeTrend = currentIncome > prevIncome ? "Up" : currentIncome < prevIncome ? "Down" : "Stable",
            ExpenseTrend = currentExpense > prevExpense ? "Up" : currentExpense < prevExpense ? "Down" : "Stable",
            NetIncomeTrend = currentNet > prevNet ? "Up" : currentNet < prevNet ? "Down" : "Stable"
        };
    }

    private async Task<List<BuildingFinancialDto>> CalculateBuildingBreakdownAsync(
        List<Payment> payments, Guid societyId)
    {
        var buildings = await _context.Buildings
            .Where(b => b.SocietyId == societyId && b.IsActive)
            .Include(b => b.Units)
            .ToListAsync();

        var result = new List<BuildingFinancialDto>();

        foreach (var building in buildings)
        {
            var buildingPayments = payments.Where(p => p.Bill?.Unit?.BuildingId == building.BuildingId).ToList();
            var totalIncome = buildingPayments.Sum(p => p.Amount ?? 0);
            var unitCount = building.Units.Count(u => u.IsActive);

            result.Add(new BuildingFinancialDto
            {
                BuildingId = building.BuildingId,
                BuildingName = building.Name,
                TotalUnits = unitCount,
                TotalIncome = totalIncome,
                MaintenanceIncome = buildingPayments.Where(p => p.Bill?.BillType == "Maintenance").Sum(p => p.Amount ?? 0),
                LateFeeIncome = buildingPayments.Sum(p => p.Bill?.LateFeeAmount ?? 0),
                PaymentCount = buildingPayments.Count,
                IncomePerUnit = unitCount > 0 ? Math.Round(totalIncome / unitCount, 2) : 0
            });
        }

        return result.OrderByDescending(b => b.TotalIncome).ToList();
    }

    private FinancialRatiosDto CalculateFinancialRatios(ProfitLossSummaryDto summary, Guid societyId)
    {
        return new FinancialRatiosDto
        {
            OperatingMargin = summary.OperatingMargin,
            ExpenseToIncomeRatio = summary.TotalIncome > 0
                ? Math.Round(summary.PaidExpenses / summary.TotalIncome * 100, 2) : 0,
            CollectionEfficiency = summary.CollectionEfficiency,
            MaintenanceToTotalIncomeRatio = summary.TotalIncome > 0
                ? Math.Round(summary.MaintenanceIncome / summary.TotalIncome * 100, 2) : 0,
            LateFeeToMaintenanceRatio = summary.MaintenanceIncome > 0
                ? Math.Round(summary.LateFeeIncome / summary.MaintenanceIncome * 100, 2) : 0
        };
    }

    private List<FinancialAlertDto> GenerateFinancialAlerts(IncomeExpenseReportDto report)
    {
        var alerts = new List<FinancialAlertDto>();

        // Low operating margin
        if (report.Summary.OperatingMargin < 20)
        {
            alerts.Add(new FinancialAlertDto
            {
                AlertType = report.Summary.OperatingMargin < 10 ? "Critical" : "Warning",
                Title = "Low Operating Margin",
                Description = $"Operating margin is {report.Summary.OperatingMargin}%, which is below the healthy threshold of 20%",
                Metric = "Operating Margin",
                Value = report.Summary.OperatingMargin,
                Threshold = 20
            });
        }

        // High expense ratio
        if (report.Ratios.ExpenseToIncomeRatio > 80)
        {
            alerts.Add(new FinancialAlertDto
            {
                AlertType = "Warning",
                Title = "High Expense to Income Ratio",
                Description = $"Expenses are {report.Ratios.ExpenseToIncomeRatio}% of income, leaving little surplus",
                Metric = "Expense to Income Ratio",
                Value = report.Ratios.ExpenseToIncomeRatio,
                Threshold = 80
            });
        }

        // Negative net income
        if (report.Summary.NetIncome < 0)
        {
            alerts.Add(new FinancialAlertDto
            {
                AlertType = "Critical",
                Title = "Negative Net Income",
                Description = $"Society is operating at a loss of ₹{Math.Abs(report.Summary.NetIncome):N2}",
                Metric = "Net Income",
                Value = report.Summary.NetIncome
            });
        }

        // Income decline
        if (report.Comparison?.IncomeChangePercent < -10)
        {
            alerts.Add(new FinancialAlertDto
            {
                AlertType = "Warning",
                Title = "Income Decline",
                Description = $"Income has declined by {Math.Abs(report.Comparison.IncomeChangePercent)}% compared to previous period",
                Metric = "Income Change",
                Value = report.Comparison.IncomeChangePercent
            });
        }

        // Expense increase
        if (report.Comparison?.ExpenseChangePercent > 20)
        {
            alerts.Add(new FinancialAlertDto
            {
                AlertType = "Info",
                Title = "Expense Increase",
                Description = $"Expenses have increased by {report.Comparison.ExpenseChangePercent}% compared to previous period",
                Metric = "Expense Change",
                Value = report.Comparison.ExpenseChangePercent
            });
        }

        return alerts;
    }

    #endregion

    #region Detailed Reports

    public async Task<IncomeDetailsResponseDto> GetIncomeDetailsAsync(Guid societyId, IncomeDetailsQueryDto query)
    {
        try
        {
            var paymentsQuery = _context.Payments
                .Include(p => p.Bill)
                    .ThenInclude(b => b!.Unit)
                        .ThenInclude(u => u.Building)
                .Include(p => p.User)
                .Where(p => p.Bill != null && p.Bill.SocietyId == societyId)
                .Where(p => p.PaymentStatus == "Success" || p.PaymentStatus == "Completed")
                .Where(p => p.CreatedAt >= query.FromDate && p.CreatedAt <= query.ToDate.AddDays(1));

            if (!string.IsNullOrEmpty(query.IncomeType))
            {
                paymentsQuery = paymentsQuery.Where(p => p.Bill!.BillType == query.IncomeType);
            }

            if (!string.IsNullOrEmpty(query.PaymentMethod))
            {
                paymentsQuery = paymentsQuery.Where(p => p.PaymentMethod == query.PaymentMethod);
            }

            if (query.BuildingId.HasValue)
            {
                paymentsQuery = paymentsQuery.Where(p => p.Bill!.Unit.BuildingId == query.BuildingId.Value);
            }

            var totalCount = await paymentsQuery.CountAsync();
            var totalAmount = await paymentsQuery.SumAsync(p => p.Amount ?? 0);

            // Sort
            paymentsQuery = (query.SortBy.ToLower(), query.SortDirection.ToLower()) switch
            {
                ("amount", "asc") => paymentsQuery.OrderBy(p => p.Amount),
                ("amount", "desc") => paymentsQuery.OrderByDescending(p => p.Amount),
                ("date", "asc") => paymentsQuery.OrderBy(p => p.CreatedAt),
                _ => paymentsQuery.OrderByDescending(p => p.CreatedAt)
            };

            var payments = await paymentsQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            var items = payments.Select(p => new IncomeDetailItemDto
            {
                PaymentId = p.PaymentId,
                BillId = p.BillId,
                BillNumber = p.Bill?.BillNumber,
                UnitNumber = p.Bill?.Unit?.UnitNumber,
                BuildingName = p.Bill?.Unit?.Building?.Name,
                ResidentName = p.User?.FullName,
                IncomeType = p.Bill?.BillType ?? "Other",
                Amount = p.Amount ?? 0,
                PaymentMethod = p.PaymentMethod,
                TransactionId = p.GatewayTransactionId ?? p.TxnId,
                PaymentDate = p.CreatedAt,
                Status = p.PaymentStatus ?? "Unknown"
            }).ToList();

            return new IncomeDetailsResponseDto
            {
                Success = true,
                Message = "Income details retrieved successfully",
                TotalAmount = totalAmount,
                TotalTransactions = totalCount,
                Items = items,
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
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting income details for society {SocietyId}", societyId);
            return new IncomeDetailsResponseDto
            {
                Success = false,
                Message = $"Error: {ex.Message}"
            };
        }
    }

    public async Task<ExpenseDetailsResponseDto> GetExpenseDetailsAsync(Guid societyId, ExpenseDetailsQueryDto query)
    {
        try
        {
            var expensesQuery = _context.Expenses
                .Include(e => e.ExpenseCategory)
                .Include(e => e.Vendor)
                .Where(e => e.SocietyId == societyId)
                .Where(e => e.ExpenseDate >= query.FromDate && e.ExpenseDate <= query.ToDate.AddDays(1));

            if (query.CategoryId.HasValue)
            {
                expensesQuery = expensesQuery.Where(e => e.ExpenseCategoryId == query.CategoryId.Value);
            }

            if (query.VendorId.HasValue)
            {
                expensesQuery = expensesQuery.Where(e => e.VendorId == query.VendorId.Value);
            }

            if (!string.IsNullOrEmpty(query.Status))
            {
                expensesQuery = expensesQuery.Where(e => e.Status == query.Status);
            }

            var totalCount = await expensesQuery.CountAsync();
            var totalAmount = await expensesQuery.SumAsync(e => e.Amount);

            // Sort
            expensesQuery = (query.SortBy.ToLower(), query.SortDirection.ToLower()) switch
            {
                ("amount", "asc") => expensesQuery.OrderBy(e => e.Amount),
                ("amount", "desc") => expensesQuery.OrderByDescending(e => e.Amount),
                ("date", "asc") => expensesQuery.OrderBy(e => e.ExpenseDate),
                _ => expensesQuery.OrderByDescending(e => e.ExpenseDate)
            };

            var expenses = await expensesQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            var items = expenses.Select(e => new ExpenseDetailItemDto
            {
                ExpenseId = e.ExpenseId,
                Title = e.Title,
                Description = e.Description,
                CategoryId = e.ExpenseCategoryId,
                CategoryName = e.ExpenseCategory?.Name,
                VendorId = e.VendorId,
                VendorName = e.VendorName ?? e.Vendor?.Name,
                Amount = e.Amount,
                PaidAmount = e.PaidAmount,
                Status = e.Status,
                PaymentStatus = e.PaymentStatus,
                PaymentMethod = e.PaymentMethod,
                ExpenseDate = e.ExpenseDate,
                PaymentDate = e.PaymentDate,
                InvoiceNumber = e.InvoiceNumber
            }).ToList();

            return new ExpenseDetailsResponseDto
            {
                Success = true,
                Message = "Expense details retrieved successfully",
                TotalAmount = totalAmount,
                TotalTransactions = totalCount,
                Items = items,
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
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting expense details for society {SocietyId}", societyId);
            return new ExpenseDetailsResponseDto
            {
                Success = false,
                Message = $"Error: {ex.Message}"
            };
        }
    }

    #endregion

    #region Export

    public async Task<FinancialReportExportResponseDto> ExportReportAsync(
        Guid societyId, FinancialReportExportRequestDto request)
    {
        try
        {
            var downloadResult = await DownloadReportAsync(societyId, request);
            if (downloadResult == null)
            {
                return new FinancialReportExportResponseDto
                {
                    Success = false,
                    Message = "Failed to generate export file"
                };
            }

            var containerName = "financial-reports";
            var blobName = $"{societyId}/{DateTime.UtcNow:yyyy/MM}/{downloadResult.FileName}";

            using var stream = new MemoryStream(downloadResult.Content);
            var uploadResult = await _blobStorageService.UploadFileAsync(
                containerName, blobName, stream, downloadResult.ContentType);

            if (!uploadResult.Success)
            {
                return new FinancialReportExportResponseDto
                {
                    Success = false,
                    Message = "Failed to upload export file to storage"
                };
            }

            return new FinancialReportExportResponseDto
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
            _logger.LogError(ex, "Error exporting financial report for society {SocietyId}", societyId);
            return new FinancialReportExportResponseDto
            {
                Success = false,
                Message = $"Error exporting report: {ex.Message}"
            };
        }
    }

    public async Task<FinancialReportDownloadDto?> DownloadReportAsync(
        Guid societyId, FinancialReportExportRequestDto request)
    {
        try
        {
            var query = new IncomeExpenseReportQueryDto
            {
                FromDate = request.FromDate,
                ToDate = request.ToDate,
                GroupBy = request.GroupBy,
                IncludeIncomeBreakdown = true,
                IncludeExpenseBreakdown = true,
                IncludeCashFlow = request.IncludeCashFlow,
                IncludeComparison = true,
                IncludeBuildingBreakdown = false
            };

            var reportResponse = await GetIncomeExpenseReportAsync(societyId, query);
            if (!reportResponse.Success || reportResponse.Report == null)
            {
                return null;
            }

            var format = request.Format.ToLower();
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var fileName = $"income_expense_report_{timestamp}.{format}";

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

            return new FinancialReportDownloadDto
            {
                Content = content,
                FileName = fileName,
                ContentType = contentType
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading financial report for society {SocietyId}", societyId);
            return null;
        }
    }

    private byte[] GenerateCsvContent(IncomeExpenseReportDto report)
    {
        var sb = new StringBuilder();

        sb.AppendLine("Period,Total Income,Maintenance,Penalty,Late Fee,Other Income,Total Expenses,Net Income,Operating Margin %");

        foreach (var period in report.PeriodData)
        {
            sb.AppendLine($"\"{period.Period}\",{period.TotalIncome},{period.MaintenanceIncome},{period.PenaltyIncome},{period.LateFeeIncome},{period.OtherIncome},{period.TotalExpenses},{period.NetIncome},{period.OperatingMargin}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private byte[] GenerateExcelContent(IncomeExpenseReportDto report, FinancialReportExportRequestDto request)
    {
        var sb = new StringBuilder();

        // Summary
        if (request.IncludeSummary)
        {
            sb.AppendLine("INCOME VS EXPENSE REPORT (P&L)");
            sb.AppendLine($"Society:,{report.SocietyName}");
            sb.AppendLine($"Period:,{report.ReportPeriod}");
            sb.AppendLine($"Generated:,{report.GeneratedAt:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            sb.AppendLine("PROFIT & LOSS SUMMARY");
            sb.AppendLine("INCOME");
            sb.AppendLine($"Total Income:,₹{report.Summary.TotalIncome:N2}");
            sb.AppendLine($"  Maintenance:,₹{report.Summary.MaintenanceIncome:N2}");
            sb.AppendLine($"  Penalty:,₹{report.Summary.PenaltyIncome:N2}");
            sb.AppendLine($"  Late Fees:,₹{report.Summary.LateFeeIncome:N2}");
            sb.AppendLine($"  Other:,₹{report.Summary.OtherIncome:N2}");
            sb.AppendLine();
            sb.AppendLine("EXPENSES");
            sb.AppendLine($"Total Expenses:,₹{report.Summary.TotalExpenses:N2}");
            sb.AppendLine($"  Paid:,₹{report.Summary.PaidExpenses:N2}");
            sb.AppendLine($"  Pending:,₹{report.Summary.PendingExpenses:N2}");
            sb.AppendLine();
            sb.AppendLine($"NET INCOME:,₹{report.Summary.NetIncome:N2}");
            sb.AppendLine($"Operating Margin:,{report.Summary.OperatingMargin}%");
            sb.AppendLine();
        }

        // Period data
        sb.AppendLine("PERIOD-WISE DATA");
        sb.AppendLine("Period,Start Date,End Date,Total Income,Maintenance,Penalty,Late Fee,Other Income,Income Txns,Total Expenses,Expense Txns,Net Income,Margin %,Income Growth %,Expense Growth %");
        foreach (var period in report.PeriodData)
        {
            sb.AppendLine($"\"{period.Period}\",{period.StartDate:yyyy-MM-dd},{period.EndDate:yyyy-MM-dd},{period.TotalIncome},{period.MaintenanceIncome},{period.PenaltyIncome},{period.LateFeeIncome},{period.OtherIncome},{period.IncomeTransactions},{period.TotalExpenses},{period.ExpenseTransactions},{period.NetIncome},{period.OperatingMargin},{period.IncomeGrowth ?? 0},{period.ExpenseGrowth ?? 0}");
        }
        sb.AppendLine();

        // Income breakdown
        if (request.IncludeIncomeDetails)
        {
            sb.AppendLine("INCOME BY TYPE");
            sb.AppendLine("Type,Amount,Transactions,Percentage");
            foreach (var item in report.IncomeBreakdown.ByType)
            {
                sb.AppendLine($"\"{item.Type}\",{item.Amount},{item.TransactionCount},{item.Percentage}%");
            }
            sb.AppendLine();

            sb.AppendLine("INCOME BY PAYMENT METHOD");
            sb.AppendLine("Method,Amount,Transactions,Percentage");
            foreach (var item in report.IncomeBreakdown.ByPaymentMethod)
            {
                sb.AppendLine($"\"{item.PaymentMethod}\",{item.Amount},{item.TransactionCount},{item.Percentage}%");
            }
            sb.AppendLine();
        }

        // Expense breakdown
        if (request.IncludeExpenseDetails)
        {
            sb.AppendLine("EXPENSES BY CATEGORY");
            sb.AppendLine("Category,Type,Amount,Transactions,Percentage");
            foreach (var item in report.ExpenseBreakdown.ByCategory)
            {
                sb.AppendLine($"\"{item.CategoryName}\",\"{item.CategoryType}\",{item.Amount},{item.TransactionCount},{item.Percentage}%");
            }
            sb.AppendLine();

            sb.AppendLine("TOP VENDORS BY EXPENSE");
            sb.AppendLine("Vendor,Amount,Transactions,Percentage");
            foreach (var item in report.ExpenseBreakdown.ByVendor)
            {
                sb.AppendLine($"\"{item.VendorName}\",{item.Amount},{item.TransactionCount},{item.Percentage}%");
            }
            sb.AppendLine();
        }

        // Cash flow
        if (request.IncludeCashFlow)
        {
            sb.AppendLine("CASH FLOW ANALYSIS");
            sb.AppendLine($"Total Cash Inflow:,₹{report.CashFlow.TotalCashInflow:N2}");
            sb.AppendLine($"Total Cash Outflow:,₹{report.CashFlow.TotalCashOutflow:N2}");
            sb.AppendLine($"Net Cash Flow:,₹{report.CashFlow.NetCashFlow:N2}");
            sb.AppendLine();

            sb.AppendLine("PERIOD-WISE CASH FLOW");
            sb.AppendLine("Period,Inflow,Outflow,Net Flow,Running Balance");
            foreach (var cf in report.CashFlow.PeriodWise)
            {
                sb.AppendLine($"\"{cf.Period}\",{cf.Inflow},{cf.Outflow},{cf.NetFlow},{cf.RunningBalance}");
            }
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private byte[] GeneratePdfContent(IncomeExpenseReportDto report, FinancialReportExportRequestDto request)
    {
        var sb = new StringBuilder();

        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine("           INCOME VS EXPENSE REPORT (PROFIT & LOSS)");
        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine();
        sb.AppendLine($"Society: {report.SocietyName}");
        sb.AppendLine($"Period: {report.ReportPeriod}");
        sb.AppendLine($"Generated: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine();

        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine("PROFIT & LOSS SUMMARY");
        sb.AppendLine("-".PadRight(80, '-'));
        sb.AppendLine();
        sb.AppendLine("INCOME");
        sb.AppendLine($"  Total Income:               ₹{report.Summary.TotalIncome,15:N2}");
        sb.AppendLine($"    Maintenance:              ₹{report.Summary.MaintenanceIncome,15:N2}");
        sb.AppendLine($"    Penalty:                  ₹{report.Summary.PenaltyIncome,15:N2}");
        sb.AppendLine($"    Late Fees:                ₹{report.Summary.LateFeeIncome,15:N2}");
        sb.AppendLine($"    Other:                    ₹{report.Summary.OtherIncome,15:N2}");
        sb.AppendLine();
        sb.AppendLine("EXPENSES");
        sb.AppendLine($"  Total Expenses:             ₹{report.Summary.TotalExpenses,15:N2}");
        sb.AppendLine($"    Paid:                     ₹{report.Summary.PaidExpenses,15:N2}");
        sb.AppendLine($"    Pending:                  ₹{report.Summary.PendingExpenses,15:N2}");
        sb.AppendLine("                              " + "-".PadRight(20, '-'));
        sb.AppendLine($"  NET INCOME:                 ₹{report.Summary.NetIncome,15:N2}");
        sb.AppendLine($"  Operating Margin:           {report.Summary.OperatingMargin,14}%");
        sb.AppendLine();

        if (report.Comparison != null)
        {
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine("PERIOD COMPARISON");
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine($"Current Period: {report.Comparison.CurrentPeriod}");
            sb.AppendLine($"Previous Period: {report.Comparison.PreviousPeriod}");
            sb.AppendLine();
            sb.AppendLine($"Income Change: ₹{report.Comparison.IncomeChange:N2} ({report.Comparison.IncomeChangePercent:+0.00;-0.00}%) {report.Comparison.IncomeTrend}");
            sb.AppendLine($"Expense Change: ₹{report.Comparison.ExpenseChange:N2} ({report.Comparison.ExpenseChangePercent:+0.00;-0.00}%) {report.Comparison.ExpenseTrend}");
            sb.AppendLine($"Net Income Change: ₹{report.Comparison.NetIncomeChange:N2} ({report.Comparison.NetIncomeChangePercent:+0.00;-0.00}%) {report.Comparison.NetIncomeTrend}");
            sb.AppendLine();
        }

        if (report.Alerts.Count > 0)
        {
            sb.AppendLine("-".PadRight(80, '-'));
            sb.AppendLine("ALERTS & INSIGHTS");
            sb.AppendLine("-".PadRight(80, '-'));
            foreach (var alert in report.Alerts)
            {
                var icon = alert.AlertType == "Critical" ? "❌" : alert.AlertType == "Warning" ? "⚠️" : "ℹ️";
                sb.AppendLine($"{icon} [{alert.AlertType}] {alert.Title}");
                sb.AppendLine($"   {alert.Description}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("=".PadRight(80, '='));
        sb.AppendLine("                         END OF REPORT");
        sb.AppendLine("=".PadRight(80, '='));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    #endregion
}
