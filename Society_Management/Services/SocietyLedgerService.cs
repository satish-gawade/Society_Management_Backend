using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Ledger;

namespace Society_Management.Services;

/// <summary>
/// Interface for society-level ledger operations and financial reporting
/// </summary>
public interface ISocietyLedgerService
{
    // Aggregated ledger reports
    Task<SocietyLedgerResponseDto> GetSocietyLedgerSummaryAsync(Guid societyId, SocietyLedgerSearchDto searchDto, Guid? societyScope = null);
    Task<SocietyFinancialReportDto> GenerateFinancialReportAsync(Guid societyId, DateTime fromDate, DateTime toDate, Guid? societyScope = null);
    Task<CashFlowStatementDto> GenerateCashFlowStatementAsync(Guid societyId, DateTime fromDate, DateTime toDate, Guid? societyScope = null);
    Task<SocietyLedgerStatsDto> GetSocietyLedgerStatsAsync(Guid societyId, Guid? societyScope = null);
    
    // Unit aggregates and analysis
    Task<SocietyLedgerResponseDto> GetUnitLedgerAggregatesAsync(Guid societyId, SocietyLedgerSearchDto searchDto, Guid? societyScope = null);
    Task<SocietyLedgerResponseDto> BulkAnalyzeUnitsAsync(BulkLedgerAnalysisDto analysisDto, Guid? societyScope = null);
    
    // Collection and outstanding analysis
    Task<List<CollectionEfficiencyDto>> GetCollectionEfficiencyTrendsAsync(Guid societyId, int months = 12, Guid? societyScope = null);
    Task<List<UnitFinancialSummaryDto>> GetTopOutstandingUnitsAsync(Guid societyId, int count = 10, Guid? societyScope = null);
    Task<List<UnitFinancialSummaryDto>> GetTopPayingUnitsAsync(Guid societyId, int count = 10, Guid? societyScope = null);
    
    // Risk analysis
    Task<List<UnitFinancialSummaryDto>> GetHighRiskUnitsAsync(Guid societyId, Guid? societyScope = null);
    Task<decimal> CalculateCollectionRiskScoreAsync(Guid societyId, Guid? societyScope = null);
    
    // Building/Wing breakdowns
    Task<List<BuildingFinancialSummaryDto>> GetBuildingWiseFinancialSummaryAsync(Guid societyId, DateTime? fromDate = null, DateTime? toDate = null, Guid? societyScope = null);
    
    // Monthly trends and projections
    Task<List<MonthlyTrendDto>> GetMonthlyFinancialTrendsAsync(Guid societyId, int months = 12, Guid? societyScope = null);
    Task<decimal> ProjectMonthlyCollectionAsync(Guid societyId, Guid? societyScope = null);
}

/// <summary>
/// Service for society-level ledger aggregation and financial reporting
/// </summary>
public class SocietyLedgerService : ISocietyLedgerService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<SocietyLedgerService> _logger;

    public SocietyLedgerService(SocietyManagementDbContext context, ILogger<SocietyLedgerService> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region Society Ledger Summary and Aggregation

    public async Task<SocietyLedgerResponseDto> GetSocietyLedgerSummaryAsync(Guid societyId, SocietyLedgerSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            // Verify society access
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return new SocietyLedgerResponseDto
                {
                    Success = false,
                    Message = "Access denied to society data"
                };
            }

            // Build base query
            var query = _context.UnitLedgers
                .Include(l => l.Unit)
                    .ThenInclude(u => u.Building)
                .Include(l => l.Unit)
                    .ThenInclude(u => u.Wing)
                .Where(l => l.SocietyId == societyId);

            // Apply filters
            query = ApplyFilters(query, searchDto);

            // Group by specified criteria
            var summaries = await CreateGroupedSummariesAsync(query, searchDto);

            var totalRecords = summaries.Count;
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply pagination
            var pagedSummaries = summaries
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToList();

            return new SocietyLedgerResponseDto
            {
                Success = true,
                Message = $"Retrieved {pagedSummaries.Count} ledger summaries",
                Summaries = pagedSummaries,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting society ledger summary for society: {SocietyId}", societyId);
            return new SocietyLedgerResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving ledger summary"
            };
        }
    }

    public async Task<SocietyFinancialReportDto> GenerateFinancialReportAsync(Guid societyId, DateTime fromDate, DateTime toDate, Guid? societyScope = null)
    {
        try
        {
            // Verify society access
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return new SocietyFinancialReportDto();
            }

            var society = await _context.Societies.FirstOrDefaultAsync(s => s.SocietyId == societyId);
            if (society == null)
            {
                return new SocietyFinancialReportDto();
            }

            var report = new SocietyFinancialReportDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                ReportDate = DateTime.UtcNow,
                FromDate = fromDate,
                ToDate = toDate,
                ReportPeriod = $"{fromDate:MMM dd, yyyy} - {toDate:MMM dd, yyyy}"
            };

            // Get ledger data for the period
            var ledgerEntries = await _context.UnitLedgers
                .Include(l => l.Unit)
                .Where(l => l.SocietyId == societyId && 
                           l.TransactionDate >= fromDate && 
                           l.TransactionDate <= toDate &&
                           !l.IsReversed)
                .ToListAsync();

            // Calculate overall financial position
            var debits = ledgerEntries.Where(l => l.EntryType == "Debit").Sum(l => l.Amount);
            var credits = ledgerEntries.Where(l => l.EntryType == "Credit").Sum(l => l.Amount);

            report.TotalDebits = debits;
            report.TotalCredits = credits;
            report.NetCashFlow = credits - debits;
            report.FormattedTotalDebits = FormatCurrency(debits);
            report.FormattedTotalCredits = FormatCurrency(credits);
            report.FormattedNetCashFlow = FormatCurrency(report.NetCashFlow);

            // Get current outstanding
            var currentBalances = await _context.UnitLedgerBalances
                .Where(b => b.SocietyId == societyId)
                .ToListAsync();

            report.TotalOutstanding = currentBalances.Where(b => b.CurrentBalance < 0).Sum(b => Math.Abs(b.CurrentBalance));
            report.FormattedTotalOutstanding = FormatCurrency(report.TotalOutstanding);
            report.CollectionRate = debits > 0 ? Math.Round((credits / debits) * 100, 2) : 0;

            // Unit statistics
            var allUnits = await _context.Units.Where(u => u.SocietyId == societyId).ToListAsync();
            report.TotalUnits = allUnits.Count;
            report.ActiveUnits = allUnits.Count(u => u.IsActive);
            report.OccupiedUnits = allUnits.Count(u => u.OccupancyStatus != "Vacant");
            report.UnitsInDebit = currentBalances.Count(b => b.CurrentBalance < 0);
            report.UnitsInCredit = currentBalances.Count(b => b.CurrentBalance > 0);
            report.AverageOutstandingPerUnit = report.TotalUnits > 0 ? report.TotalOutstanding / report.TotalUnits : 0;

            // Transaction analysis
            report.TransactionAnalysis = await GenerateTransactionAnalysisAsync(ledgerEntries);

            // Monthly trends
            report.MonthlyTrends = await GetMonthlyFinancialTrendsAsync(societyId, 12, societyScope);

            // Building breakdown
            report.BuildingBreakdown = await GetBuildingWiseFinancialSummaryAsync(societyId, fromDate, toDate, societyScope);

            // Top performing units
            report.TopPayingUnits = await GetTopPayingUnitsAsync(societyId, 5, societyScope);
            report.HighestOutstandingUnits = await GetTopOutstandingUnitsAsync(societyId, 5, societyScope);

            // Collection efficiency trends
            report.CollectionTrends = await GetCollectionEfficiencyTrendsAsync(societyId, 6, societyScope);

            return report;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating financial report for society: {SocietyId}", societyId);
            return new SocietyFinancialReportDto();
        }
    }

    public async Task<CashFlowStatementDto> GenerateCashFlowStatementAsync(Guid societyId, DateTime fromDate, DateTime toDate, Guid? societyScope = null)
    {
        try
        {
            // Verify society access
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return new CashFlowStatementDto();
            }

            var society = await _context.Societies.FirstOrDefaultAsync(s => s.SocietyId == societyId);
            if (society == null)
            {
                return new CashFlowStatementDto();
            }

            var cashFlow = new CashFlowStatementDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                FromDate = fromDate,
                ToDate = toDate
            };

            // Get payment entries (inflows)
            var payments = await _context.UnitLedgers
                .Where(l => l.SocietyId == societyId &&
                           l.TransactionType == "Payment" &&
                           l.EntryType == "Credit" &&
                           l.TransactionDate >= fromDate &&
                           l.TransactionDate <= toDate &&
                           !l.IsReversed)
                .ToListAsync();

            // Categorize inflows
            cashFlow.MaintenanceFeeReceived = payments
                .Where(p => p.Bill != null)
                .Sum(p => p.Amount);

            cashFlow.LateFeeReceived = await _context.UnitLedgers
                .Where(l => l.SocietyId == societyId &&
                           l.TransactionType == "LateFee" &&
                           l.EntryType == "Credit" &&
                           l.TransactionDate >= fromDate &&
                           l.TransactionDate <= toDate &&
                           !l.IsReversed)
                .SumAsync(l => l.Amount);

            cashFlow.OtherIncome = payments.Sum(p => p.Amount) - cashFlow.MaintenanceFeeReceived;
            cashFlow.TotalInflows = cashFlow.MaintenanceFeeReceived + cashFlow.LateFeeReceived + cashFlow.OtherIncome;

            // Outstanding analysis
            var startOfPeriod = fromDate.Date;
            var endOfPeriod = toDate.Date.AddDays(1).AddTicks(-1);

            // Get outstanding at start of period
            var balancesAtStart = await GetOutstandingAtDateAsync(societyId, startOfPeriod);
            cashFlow.OutstandingAtStart = balancesAtStart;

            // Get new charges during period
            var newCharges = await _context.UnitLedgers
                .Where(l => l.SocietyId == societyId &&
                           l.EntryType == "Debit" &&
                           l.TransactionDate >= fromDate &&
                           l.TransactionDate <= toDate &&
                           !l.IsReversed)
                .SumAsync(l => l.Amount);

            cashFlow.NewChargesDuringPeriod = newCharges;
            cashFlow.CollectionsDuringPeriod = cashFlow.TotalInflows;

            // Get outstanding at end of period
            var balancesAtEnd = await GetOutstandingAtDateAsync(societyId, endOfPeriod);
            cashFlow.OutstandingAtEnd = balancesAtEnd;

            // Calculate key ratios
            cashFlow.CollectionEfficiencyRatio = newCharges > 0 ? Math.Round((cashFlow.CollectionsDuringPeriod / newCharges) * 100, 2) : 0;
            cashFlow.OutstandingToChargesRatio = newCharges > 0 ? Math.Round((cashFlow.OutstandingAtEnd / newCharges) * 100, 2) : 0;
            cashFlow.AverageCollectionPeriod = CalculateAverageCollectionPeriod(societyId, fromDate, toDate);

            // Generate monthly breakdown
            cashFlow.MonthlyBreakdown = await GenerateMonthlyCashFlowBreakdownAsync(societyId, fromDate, toDate);

            return cashFlow;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating cash flow statement for society: {SocietyId}", societyId);
            return new CashFlowStatementDto();
        }
    }

    public async Task<SocietyLedgerStatsDto> GetSocietyLedgerStatsAsync(Guid societyId, Guid? societyScope = null)
    {
        try
        {
            // Verify society access
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return new SocietyLedgerStatsDto();
            }

            var society = await _context.Societies.FirstOrDefaultAsync(s => s.SocietyId == societyId);
            if (society == null)
            {
                return new SocietyLedgerStatsDto();
            }

            var stats = new SocietyLedgerStatsDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                AsOfDate = DateTime.UtcNow
            };

            // Overall statistics
            var allUnits = await _context.Units.Where(u => u.SocietyId == societyId).CountAsync();
            var unitsWithLedger = await _context.UnitLedgers
                .Where(l => l.SocietyId == societyId)
                .Select(l => l.UnitId)
                .Distinct()
                .CountAsync();

            stats.TotalUnits = allUnits;
            stats.UnitsWithLedgerEntries = unitsWithLedger;

            // Get current balances
            var balances = await _context.UnitLedgerBalances
                .Where(b => b.SocietyId == societyId)
                .ToListAsync();

            stats.TotalLedgerBalance = balances.Sum(b => b.CurrentBalance);
            stats.TotalOutstanding = balances.Where(b => b.CurrentBalance < 0).Sum(b => Math.Abs(b.CurrentBalance));

            // Transaction statistics
            var ledgerEntries = await _context.UnitLedgers
                .Where(l => l.SocietyId == societyId && !l.IsReversed)
                .ToListAsync();

            stats.TotalTransactions = ledgerEntries.Count;
            stats.TotalTransactionValue = ledgerEntries.Sum(l => l.Amount);

            stats.TransactionsByType = ledgerEntries
                .GroupBy(l => l.TransactionType)
                .ToDictionary(g => g.Key, g => (long)g.Count());

            stats.AmountsByType = ledgerEntries
                .GroupBy(l => l.TransactionType)
                .ToDictionary(g => g.Key, g => g.Sum(l => l.Amount));

            // Collection metrics
            var thisMonth = DateTime.UtcNow.Date.AddDays(-DateTime.UtcNow.Day + 1);
            var previousMonth = thisMonth.AddMonths(-1);

            var currentMonthPayments = ledgerEntries
                .Where(l => l.TransactionType == "Payment" && l.TransactionDate >= thisMonth)
                .Sum(l => l.Amount);

            var previousMonthPayments = ledgerEntries
                .Where(l => l.TransactionType == "Payment" && 
                           l.TransactionDate >= previousMonth && 
                           l.TransactionDate < thisMonth)
                .Sum(l => l.Amount);

            stats.CurrentMonthCollection = currentMonthPayments;
            stats.PreviousMonthCollection = previousMonthPayments;
            stats.CollectionGrowth = previousMonthPayments > 0 
                ? Math.Round(((currentMonthPayments - previousMonthPayments) / previousMonthPayments) * 100, 2) 
                : 0;

            var last12MonthsPayments = ledgerEntries
                .Where(l => l.TransactionType == "Payment" && l.TransactionDate >= thisMonth.AddMonths(-12))
                .Sum(l => l.Amount);

            stats.AverageMonthlyCollection = last12MonthsPayments / 12;

            // Outstanding analysis
            stats.UnitsInDebit = balances.Count(b => b.CurrentBalance < 0);
            stats.UnitsInCredit = balances.Count(b => b.CurrentBalance > 0);
            stats.AverageOutstandingPerUnit = allUnits > 0 ? stats.TotalOutstanding / allUnits : 0;

            // Outstanding ranges
            stats.UnitsByOutstandingRange = new Dictionary<string, int>
            {
                ["0-5000"] = balances.Count(b => Math.Abs(b.CurrentBalance) >= 0 && Math.Abs(b.CurrentBalance) <= 5000),
                ["5001-10000"] = balances.Count(b => Math.Abs(b.CurrentBalance) > 5000 && Math.Abs(b.CurrentBalance) <= 10000),
                ["10001-25000"] = balances.Count(b => Math.Abs(b.CurrentBalance) > 10000 && Math.Abs(b.CurrentBalance) <= 25000),
                ["25001-50000"] = balances.Count(b => Math.Abs(b.CurrentBalance) > 25000 && Math.Abs(b.CurrentBalance) <= 50000),
                ["50000+"] = balances.Count(b => Math.Abs(b.CurrentBalance) > 50000)
            };

            // Risk metrics (simplified risk calculation)
            var highRiskThreshold = -15000; // Units with outstanding > 15000
            var mediumRiskThreshold = -5000; // Units with outstanding > 5000

            stats.HighRiskUnits = balances.Count(b => b.CurrentBalance < highRiskThreshold);
            stats.MediumRiskUnits = balances.Count(b => b.CurrentBalance < mediumRiskThreshold && b.CurrentBalance >= highRiskThreshold);
            stats.LowRiskUnits = balances.Count(b => b.CurrentBalance >= mediumRiskThreshold);
            stats.TotalHighRiskOutstanding = balances
                .Where(b => b.CurrentBalance < highRiskThreshold)
                .Sum(b => Math.Abs(b.CurrentBalance));

            // Recent activity (last 30 days)
            var last30Days = DateTime.UtcNow.AddDays(-30);
            var recentEntries = ledgerEntries.Where(l => l.TransactionDate >= last30Days).ToList();

            stats.TransactionsLast30Days = recentEntries.Count;
            stats.AmountLast30Days = recentEntries.Sum(l => l.Amount);
            stats.NewChargesLast30Days = recentEntries.Count(l => l.EntryType == "Debit");
            stats.PaymentsLast30Days = recentEntries.Count(l => l.TransactionType == "Payment");

            return stats;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting society ledger statistics for society: {SocietyId}", societyId);
            return new SocietyLedgerStatsDto();
        }
    }

    public async Task<SocietyLedgerResponseDto> GetUnitLedgerAggregatesAsync(Guid societyId, SocietyLedgerSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Verify society access
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return new SocietyLedgerResponseDto
                {
                    Success = false,
                    Message = "Access denied to society data"
                };
            }

            // Get all units for the society
            var unitsQuery = _context.Units
                .Include(u => u.Building)
                .Include(u => u.Wing)
                .Include(u => u.PrimaryOwner)
                .Where(u => u.SocietyId == societyId);

            // Apply unit-level filters
            if (searchDto.BuildingId.HasValue)
                unitsQuery = unitsQuery.Where(u => u.BuildingId == searchDto.BuildingId.Value);

            if (searchDto.WingId.HasValue)
                unitsQuery = unitsQuery.Where(u => u.WingId == searchDto.WingId.Value);

            if (searchDto.Floors?.Any() == true)
                unitsQuery = unitsQuery.Where(u => searchDto.Floors.Contains(u.Floor));

            if (searchDto.UnitTypes?.Any() == true)
                unitsQuery = unitsQuery.Where(u => u.UnitType != null && searchDto.UnitTypes.Contains(u.UnitType));

            if (searchDto.OccupancyStatuses?.Any() == true)
                unitsQuery = unitsQuery.Where(u => searchDto.OccupancyStatuses.Contains(u.OccupancyStatus));

            var units = await unitsQuery.ToListAsync();

            var unitAggregates = new List<UnitLedgerAggregateDto>();

            foreach (var unit in units)
            {
                var aggregate = await GenerateUnitAggregateAsync(unit, searchDto);
                unitAggregates.Add(aggregate);
            }

            // Apply pagination
            var totalRecords = unitAggregates.Count;
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            var pagedAggregates = unitAggregates
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToList();

            return new SocietyLedgerResponseDto
            {
                Success = true,
                Message = $"Retrieved {pagedAggregates.Count} unit aggregates",
                UnitAggregates = pagedAggregates,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit ledger aggregates for society: {SocietyId}", societyId);
            return new SocietyLedgerResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving unit aggregates"
            };
        }
    }

    public async Task<List<UnitFinancialSummaryDto>> GetTopOutstandingUnitsAsync(Guid societyId, int count = 10, Guid? societyScope = null)
    {
        try
        {
            // Verify society access
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return new List<UnitFinancialSummaryDto>();
            }

            var topUnits = await _context.UnitLedgerBalances
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Building)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Wing)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Where(b => b.SocietyId == societyId && b.CurrentBalance < 0)
                .OrderBy(b => b.CurrentBalance) // Most negative first
                .Take(count)
                .Select(b => new UnitFinancialSummaryDto
                {
                    UnitId = b.UnitId,
                    UnitNumber = b.Unit.UnitNumber,
                    UnitAddress = FormatUnitAddress(b.Unit),
                    BuildingName = b.Unit.Building != null ? b.Unit.Building.Name : null,
                    WingName = b.Unit.Wing != null ? b.Unit.Wing.Name : null,
                    Floor = b.Unit.Floor,
                    OwnerName = b.Unit.PrimaryOwner != null ? b.Unit.PrimaryOwner.FullName : null,
                    OccupancyStatus = b.Unit.OccupancyStatus,
                    CurrentBalance = b.CurrentBalance,
                    OutstandingAmount = Math.Abs(b.CurrentBalance),
                    TotalDebits = b.TotalDebits,
                    TotalCredits = b.TotalCredits,
                    FormattedBalance = FormatCurrency(b.CurrentBalance),
                    BalanceStatus = "Debit",
                    RiskCategory = DetermineRiskCategory(b.CurrentBalance)
                })
                .ToListAsync();

            // Get additional details for each unit
            foreach (var unit in topUnits)
            {
                var lastPayment = await _context.UnitLedgers
                    .Where(l => l.UnitId == unit.UnitId && l.TransactionType == "Payment")
                    .OrderByDescending(l => l.TransactionDate)
                    .FirstOrDefaultAsync();

                if (lastPayment != null)
                {
                    unit.LastPaymentDate = lastPayment.TransactionDate;
                    unit.LastPaymentAmount = lastPayment.Amount;
                    unit.DaysSinceLastPayment = (int)(DateTime.UtcNow - lastPayment.TransactionDate).TotalDays;
                }
                else
                {
                    unit.DaysSinceLastPayment = 9999; // Very high value for units with no payments
                }
            }

            return topUnits;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting top outstanding units for society: {SocietyId}", societyId);
            return new List<UnitFinancialSummaryDto>();
        }
    }

    public async Task<List<UnitFinancialSummaryDto>> GetTopPayingUnitsAsync(Guid societyId, int count = 10, Guid? societyScope = null)
    {
        try
        {
            // Verify society access
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return new List<UnitFinancialSummaryDto>();
            }

            var last12Months = DateTime.UtcNow.AddMonths(-12);

            var topPayingUnits = await _context.UnitLedgers
                .Include(l => l.Unit)
                    .ThenInclude(u => u.Building)
                .Include(l => l.Unit)
                    .ThenInclude(u => u.Wing)
                .Include(l => l.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Where(l => l.SocietyId == societyId && 
                           l.TransactionType == "Payment" && 
                           l.TransactionDate >= last12Months &&
                           !l.IsReversed)
                .GroupBy(l => l.UnitId)
                .Select(g => new
                {
                    UnitId = g.Key,
                    Unit = g.First().Unit,
                    TotalPayments = g.Sum(l => l.Amount),
                    PaymentCount = g.Count(),
                    LastPaymentDate = g.Max(l => l.TransactionDate),
                    LastPaymentAmount = g.OrderByDescending(l => l.TransactionDate).First().Amount
                })
                .OrderByDescending(x => x.TotalPayments)
                .Take(count)
                .ToListAsync();

            var result = new List<UnitFinancialSummaryDto>();

            foreach (var unit in topPayingUnits)
            {
                // Get current balance
                var balance = await _context.UnitLedgerBalances
                    .FirstOrDefaultAsync(b => b.UnitId == unit.UnitId);

                var summary = new UnitFinancialSummaryDto
                {
                    UnitId = unit.UnitId,
                    UnitNumber = unit.Unit.UnitNumber,
                    UnitAddress = FormatUnitAddress(unit.Unit),
                    BuildingName = unit.Unit.Building?.Name,
                    WingName = unit.Unit.Wing?.Name,
                    Floor = unit.Unit.Floor,
                    OwnerName = unit.Unit.PrimaryOwner?.FullName,
                    OccupancyStatus = unit.Unit.OccupancyStatus,
                    CurrentBalance = balance?.CurrentBalance ?? 0,
                    TotalCredits = unit.TotalPayments,
                    TotalTransactions = unit.PaymentCount,
                    LastPaymentDate = unit.LastPaymentDate,
                    LastPaymentAmount = unit.LastPaymentAmount,
                    DaysSinceLastPayment = (int)(DateTime.UtcNow - unit.LastPaymentDate).TotalDays,
                    FormattedBalance = FormatCurrency(balance?.CurrentBalance ?? 0),
                    BalanceStatus = (balance?.CurrentBalance ?? 0) >= 0 ? "Credit" : "Debit",
                    RiskCategory = "Low" // Top paying units are typically low risk
                };

                result.Add(summary);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting top paying units for society: {SocietyId}", societyId);
            return new List<UnitFinancialSummaryDto>();
        }
    }

    public async Task<List<CollectionEfficiencyDto>> GetCollectionEfficiencyTrendsAsync(Guid societyId, int months = 12, Guid? societyScope = null)
    {
        try
        {
            // Verify society access
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return new List<CollectionEfficiencyDto>();
            }

            var trends = new List<CollectionEfficiencyDto>();
            var currentDate = DateTime.UtcNow.Date;

            for (int i = months - 1; i >= 0; i--)
            {
                var monthStart = new DateTime(currentDate.Year, currentDate.Month, 1).AddMonths(-i);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);

                var billsGenerated = await _context.UnitLedgers
                    .Where(l => l.SocietyId == societyId &&
                               l.TransactionType == "Bill" &&
                               l.EntryType == "Debit" &&
                               l.TransactionDate >= monthStart &&
                               l.TransactionDate <= monthEnd &&
                               !l.IsReversed)
                    .SumAsync(l => l.Amount);

                var paymentsReceived = await _context.UnitLedgers
                    .Where(l => l.SocietyId == societyId &&
                               l.TransactionType == "Payment" &&
                               l.EntryType == "Credit" &&
                               l.TransactionDate >= monthStart &&
                               l.TransactionDate <= monthEnd &&
                               !l.IsReversed)
                    .SumAsync(l => l.Amount);

                var collectionRate = billsGenerated > 0 ? Math.Round((paymentsReceived / billsGenerated) * 100, 2) : 0;

                trends.Add(new CollectionEfficiencyDto
                {
                    PeriodStart = monthStart,
                    PeriodEnd = monthEnd,
                    PeriodName = monthStart.ToString("MMM yyyy"),
                    BillsGenerated = billsGenerated,
                    PaymentsReceived = paymentsReceived,
                    CollectionRate = collectionRate,
                    VarianceFromTarget = collectionRate - 85 // Assuming 85% is target
                });
            }

            return trends;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting collection efficiency trends for society: {SocietyId}", societyId);
            return new List<CollectionEfficiencyDto>();
        }
    }

    #region Private Helper Methods

    private IQueryable<Models.Entities.UnitLedger> ApplyFilters(IQueryable<Models.Entities.UnitLedger> query, SocietyLedgerSearchDto searchDto)
    {
        if (searchDto.FromDate.HasValue)
            query = query.Where(l => l.TransactionDate >= searchDto.FromDate.Value);

        if (searchDto.ToDate.HasValue)
            query = query.Where(l => l.TransactionDate <= searchDto.ToDate.Value);

        if (searchDto.TransactionTypes?.Any() == true)
            query = query.Where(l => searchDto.TransactionTypes.Contains(l.TransactionType));

        if (searchDto.EntryTypes?.Any() == true)
            query = query.Where(l => searchDto.EntryTypes.Contains(l.EntryType));

        if (searchDto.Modes?.Any() == true)
            query = query.Where(l => searchDto.Modes.Contains(l.Mode));

        if (searchDto.BuildingId.HasValue)
            query = query.Where(l => l.Unit.BuildingId == searchDto.BuildingId.Value);

        if (searchDto.WingId.HasValue)
            query = query.Where(l => l.Unit.WingId == searchDto.WingId.Value);

        if (searchDto.Floors?.Any() == true)
            query = query.Where(l => searchDto.Floors.Contains(l.Unit.Floor));

        if (searchDto.UnitTypes?.Any() == true)
            query = query.Where(l => l.Unit.UnitType != null && searchDto.UnitTypes.Contains(l.Unit.UnitType));

        if (searchDto.OccupancyStatuses?.Any() == true)
            query = query.Where(l => searchDto.OccupancyStatuses.Contains(l.Unit.OccupancyStatus));

        if (searchDto.MinAmount.HasValue)
            query = query.Where(l => l.Amount >= searchDto.MinAmount.Value);

        if (searchDto.MaxAmount.HasValue)
            query = query.Where(l => l.Amount <= searchDto.MaxAmount.Value);

        if (!searchDto.IncludeReversed)
            query = query.Where(l => !l.IsReversed);

        return query;
    }

    private async Task<List<SocietyLedgerSummaryDto>> CreateGroupedSummariesAsync(IQueryable<Models.Entities.UnitLedger> query, SocietyLedgerSearchDto searchDto)
    {
        var ledgerEntries = await query.ToListAsync();
        var summaries = new List<SocietyLedgerSummaryDto>();

        switch (searchDto.GroupBy?.ToLower())
        {
            case "day":
                summaries = CreateDailySummaries(ledgerEntries);
                break;
            case "week":
                summaries = CreateWeeklySummaries(ledgerEntries);
                break;
            case "quarter":
                summaries = CreateQuarterlySummaries(ledgerEntries);
                break;
            case "year":
                summaries = CreateYearlySummaries(ledgerEntries);
                break;
            case "unit":
                summaries = CreateUnitSummaries(ledgerEntries);
                break;
            case "building":
                summaries = CreateBuildingSummaries(ledgerEntries);
                break;
            case "wing":
                summaries = CreateWingSummaries(ledgerEntries);
                break;
            case "floor":
                summaries = CreateFloorSummaries(ledgerEntries);
                break;
            case "transactiontype":
                summaries = CreateTransactionTypeSummaries(ledgerEntries);
                break;
            default: // "month"
                summaries = CreateMonthlySummaries(ledgerEntries);
                break;
        }

        // Apply sorting
        if (searchDto.SortDescending)
        {
            summaries = summaries.OrderByDescending(s => s.NetAmount).ToList();
        }
        else
        {
            summaries = summaries.OrderBy(s => s.NetAmount).ToList();
        }

        return summaries;
    }

    private List<SocietyLedgerSummaryDto> CreateMonthlySummaries(List<Models.Entities.UnitLedger> entries)
    {
        return entries
            .GroupBy(e => new { e.TransactionDate.Year, e.TransactionDate.Month })
            .Select(g => CreateSummaryFromGroup(
                g.Key.Year + "-" + g.Key.Month.ToString("00"),
                $"{GetMonthName(g.Key.Month)} {g.Key.Year}",
                new DateTime(g.Key.Year, g.Key.Month, 1),
                new DateTime(g.Key.Year, g.Key.Month, 1).AddMonths(1).AddDays(-1),
                g.ToList()))
            .OrderBy(s => s.PeriodStart)
            .ToList();
    }

    private List<SocietyLedgerSummaryDto> CreateBuildingSummaries(List<Models.Entities.UnitLedger> entries)
    {
        return entries
            .GroupBy(e => e.Unit.Building?.Name ?? "Unknown Building")
            .Select(g => CreateSummaryFromGroup(
                g.Key,
                g.Key,
                null,
                null,
                g.ToList()))
            .ToList();
    }

    private SocietyLedgerSummaryDto CreateSummaryFromGroup(string groupKey, string groupName, DateTime? periodStart, DateTime? periodEnd, List<Models.Entities.UnitLedger> entries)
    {
        var debits = entries.Where(e => e.EntryType == "Debit").Sum(e => e.Amount);
        var credits = entries.Where(e => e.EntryType == "Credit").Sum(e => e.Amount);
        var netAmount = credits - debits;

        var summary = new SocietyLedgerSummaryDto
        {
            GroupKey = groupKey,
            GroupName = groupName,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            TotalDebits = debits,
            TotalCredits = credits,
            NetAmount = netAmount,
            TotalTransactions = entries.Count,
            DebitTransactions = entries.Count(e => e.EntryType == "Debit"),
            CreditTransactions = entries.Count(e => e.EntryType == "Credit"),
            FormattedNetAmount = FormatCurrency(netAmount),
            CollectionEfficiency = debits > 0 ? Math.Round((credits / debits) * 100, 2) : 0
        };

        // Transaction type breakdowns
        summary.AmountsByTransactionType = entries
            .GroupBy(e => e.TransactionType)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

        summary.CountsByTransactionType = entries
            .GroupBy(e => e.TransactionType)
            .ToDictionary(g => g.Key, g => g.Count());

        // Unit statistics for the group
        var uniqueUnits = entries.Select(e => e.UnitId).Distinct().ToList();
        summary.TotalUnits = uniqueUnits.Count;
        summary.UnitsWithTransactions = uniqueUnits.Count;

        return summary;
    }

    private async Task<Dictionary<string, TransactionTypeAnalysisDto>> GenerateTransactionAnalysisAsync(List<Models.Entities.UnitLedger> entries)
    {
        var analysis = new Dictionary<string, TransactionTypeAnalysisDto>();
        var totalAmount = entries.Sum(e => e.Amount);

        var transactionGroups = entries.GroupBy(e => e.TransactionType);

        foreach (var group in transactionGroups)
        {
            var totalForType = group.Sum(e => e.Amount);
            var count = group.Count();
            var averageAmount = count > 0 ? totalForType / count : 0;
            var percentage = totalAmount > 0 ? Math.Round((totalForType / totalAmount) * 100, 2) : 0;

            analysis[group.Key] = new TransactionTypeAnalysisDto
            {
                TransactionType = group.Key,
                TotalAmount = totalForType,
                TransactionCount = count,
                AverageAmount = averageAmount,
                PercentageOfTotal = percentage,
                MonthlyAverage = totalForType / 12, // Simplified, assuming 12-month period
                FormattedTotalAmount = FormatCurrency(totalForType)
            };
        }

        return analysis;
    }

    // Placeholder methods for other summary types
    private List<SocietyLedgerSummaryDto> CreateDailySummaries(List<Models.Entities.UnitLedger> entries) => new();
    private List<SocietyLedgerSummaryDto> CreateWeeklySummaries(List<Models.Entities.UnitLedger> entries) => new();
    private List<SocietyLedgerSummaryDto> CreateQuarterlySummaries(List<Models.Entities.UnitLedger> entries) => new();
    private List<SocietyLedgerSummaryDto> CreateYearlySummaries(List<Models.Entities.UnitLedger> entries) => new();
    private List<SocietyLedgerSummaryDto> CreateUnitSummaries(List<Models.Entities.UnitLedger> entries) => new();
    private List<SocietyLedgerSummaryDto> CreateWingSummaries(List<Models.Entities.UnitLedger> entries) => new();
    private List<SocietyLedgerSummaryDto> CreateFloorSummaries(List<Models.Entities.UnitLedger> entries) => new();
    private List<SocietyLedgerSummaryDto> CreateTransactionTypeSummaries(List<Models.Entities.UnitLedger> entries) => new();

    #region Stub Methods (implement as needed)

    public async Task<SocietyLedgerResponseDto> BulkAnalyzeUnitsAsync(BulkLedgerAnalysisDto analysisDto, Guid? societyScope = null)
    {
        // Implementation for bulk analysis
        return new SocietyLedgerResponseDto { Success = true, Message = "Bulk analysis completed" };
    }

    public async Task<List<UnitFinancialSummaryDto>> GetHighRiskUnitsAsync(Guid societyId, Guid? societyScope = null)
    {
        // Implementation for high-risk units
        return new List<UnitFinancialSummaryDto>();
    }

    public async Task<decimal> CalculateCollectionRiskScoreAsync(Guid societyId, Guid? societyScope = null)
    {
        // Implementation for risk score calculation
        return 0;
    }

    public async Task<List<BuildingFinancialSummaryDto>> GetBuildingWiseFinancialSummaryAsync(Guid societyId, DateTime? fromDate = null, DateTime? toDate = null, Guid? societyScope = null)
    {
        // Implementation for building-wise summary
        return new List<BuildingFinancialSummaryDto>();
    }

    public async Task<List<MonthlyTrendDto>> GetMonthlyFinancialTrendsAsync(Guid societyId, int months = 12, Guid? societyScope = null)
    {
        // Implementation for monthly trends
        return new List<MonthlyTrendDto>();
    }

    public async Task<decimal> ProjectMonthlyCollectionAsync(Guid societyId, Guid? societyScope = null)
    {
        // Implementation for collection projection
        return 0;
    }

    #endregion

    #region Helper Methods

    private async Task<UnitLedgerAggregateDto> GenerateUnitAggregateAsync(Models.Entities.Unit unit, SocietyLedgerSearchDto searchDto)
    {
        // Get unit's ledger entries for the period
        var query = _context.UnitLedgers.Where(l => l.UnitId == unit.UnitId);
        
        if (searchDto.FromDate.HasValue)
            query = query.Where(l => l.TransactionDate >= searchDto.FromDate.Value);
        
        if (searchDto.ToDate.HasValue)
            query = query.Where(l => l.TransactionDate <= searchDto.ToDate.Value);

        var entries = await query.ToListAsync();

        var aggregate = new UnitLedgerAggregateDto
        {
            UnitId = unit.UnitId,
            UnitNumber = unit.UnitNumber,
            UnitAddress = FormatUnitAddress(unit),
            BuildingName = unit.Building?.Name,
            WingName = unit.Wing?.Name,
            OwnerName = unit.PrimaryOwner?.FullName,
            OccupancyStatus = unit.OccupancyStatus,
            PeriodDebits = entries.Where(e => e.EntryType == "Debit").Sum(e => e.Amount),
            PeriodCredits = entries.Where(e => e.EntryType == "Credit").Sum(e => e.Amount),
            TotalTransactions = entries.Count,
            TransactionCounts = entries.GroupBy(e => e.TransactionType).ToDictionary(g => g.Key, g => g.Count()),
            TransactionAmounts = entries.GroupBy(e => e.TransactionType).ToDictionary(g => g.Key, g => g.Sum(e => e.Amount))
        };

        aggregate.PeriodNet = aggregate.PeriodCredits - aggregate.PeriodDebits;

        // Get current balance
        var balance = await _context.UnitLedgerBalances.FirstOrDefaultAsync(b => b.UnitId == unit.UnitId);
        aggregate.ClosingBalance = balance?.CurrentBalance ?? 0;

        return aggregate;
    }

    private async Task<decimal> GetOutstandingAtDateAsync(Guid societyId, DateTime date)
    {
        // Simplified calculation - in a real system, you'd calculate historical balance
        var currentOutstanding = await _context.UnitLedgerBalances
            .Where(b => b.SocietyId == societyId && b.CurrentBalance < 0)
            .SumAsync(b => Math.Abs(b.CurrentBalance));

        return currentOutstanding;
    }

    #endregion

    #region Private Methods

    private async Task<List<MonthlyCashFlowDto>> GenerateMonthlyCashFlowBreakdownAsync(Guid societyId, DateTime fromDate, DateTime toDate)
    {
        var breakdown = new List<MonthlyCashFlowDto>();
        var currentMonth = new DateTime(fromDate.Year, fromDate.Month, 1);

        while (currentMonth <= toDate)
        {
            var monthEnd = currentMonth.AddMonths(1).AddDays(-1);
            if (monthEnd > toDate) monthEnd = toDate;

            var charges = await _context.UnitLedgers
                .Where(l => l.SocietyId == societyId &&
                           l.EntryType == "Debit" &&
                           l.TransactionDate >= currentMonth &&
                           l.TransactionDate <= monthEnd &&
                           !l.IsReversed)
                .SumAsync(l => l.Amount);

            var collections = await _context.UnitLedgers
                .Where(l => l.SocietyId == societyId &&
                           l.TransactionType == "Payment" &&
                           l.TransactionDate >= currentMonth &&
                           l.TransactionDate <= monthEnd &&
                           !l.IsReversed)
                .SumAsync(l => l.Amount);

            breakdown.Add(new MonthlyCashFlowDto
            {
                Year = currentMonth.Year,
                Month = currentMonth.Month,
                MonthName = currentMonth.ToString("MMM yyyy"),
                Charges = charges,
                Collections = collections,
                NetCashFlow = collections - charges,
                EndingOutstanding = 0 // Would need historical calculation
            });

            currentMonth = currentMonth.AddMonths(1);
        }

        return breakdown;
    }

    #endregion

    #endregion

    #endregion

    #region Helper Methods

    private decimal CalculateAverageCollectionPeriod(Guid societyId, DateTime fromDate, DateTime toDate)
    {
        // Simplified calculation - would need more complex logic for actual average collection period
        return 30; // Placeholder: 30 days
    }

    private string FormatUnitAddress(Models.Entities.Unit unit)
    {
        var parts = new List<string>();
        
        if (!string.IsNullOrEmpty(unit.UnitNumber))
            parts.Add($"Unit {unit.UnitNumber}");
            
        if (unit.Wing != null)
            parts.Add(unit.Wing.Name);
            
        if (unit.Building != null)
            parts.Add(unit.Building.Name);
            
        return string.Join(", ", parts);
    }

    private string DetermineRiskCategory(decimal balance)
    {
        var outstanding = Math.Abs(balance);
        
        if (outstanding > 15000)
            return "High";
        else if (outstanding > 5000)
            return "Medium";
        else
            return "Low";
    }

    private string FormatCurrency(decimal amount)
    {
        return amount.ToString("C2");
    }

    private string GetMonthName(int month)
    {
        return new DateTime(2000, month, 1).ToString("MMM");
    }

    #endregion
}