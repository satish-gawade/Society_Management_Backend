namespace Society_Management.Models.DTOs.Ledger;

/// <summary>
/// Response DTO for society-level ledger operations
/// </summary>
public class SocietyLedgerResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<SocietyLedgerSummaryDto>? Summaries { get; set; }
    public SocietyFinancialReportDto? Report { get; set; }
    public List<UnitLedgerAggregateDto>? UnitAggregates { get; set; }
    public int? Page { get; set; }
    public int? PageSize { get; set; }
    public int? TotalRecords { get; set; }
    public int? TotalPages { get; set; }
}

/// <summary>
/// Search and filter criteria for society ledger
/// </summary>
public class SocietyLedgerSearchDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public List<string>? TransactionTypes { get; set; } // Bill, Payment, LateFee, Manual, Adjustment
    public List<string>? EntryTypes { get; set; } // Debit, Credit
    public List<string>? Modes { get; set; } // Auto, Manual
    public Guid? BuildingId { get; set; }
    public Guid? WingId { get; set; }
    public List<int>? Floors { get; set; }
    public List<string>? UnitTypes { get; set; }
    public List<string>? OccupancyStatuses { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public bool IncludeReversed { get; set; } = false;
    public string? GroupBy { get; set; } = "Month"; // Day, Week, Month, Quarter, Year, Unit, Building, Wing, Floor, TransactionType
    public string? SortBy { get; set; } = "Date";
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Society ledger summary aggregated by specified criteria
/// </summary>
public class SocietyLedgerSummaryDto
{
    public string GroupKey { get; set; } = string.Empty; // The grouping identifier (e.g., "2024-01", "Building A")
    public string GroupName { get; set; } = string.Empty; // Human-readable group name
    public DateTime? PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }
    
    // Financial Totals
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public decimal NetAmount { get; set; }
    public decimal RunningBalance { get; set; }
    
    // Transaction Counts
    public int TotalTransactions { get; set; }
    public int DebitTransactions { get; set; }
    public int CreditTransactions { get; set; }
    
    // Transaction Type Breakdowns
    public Dictionary<string, decimal> AmountsByTransactionType { get; set; } = new();
    public Dictionary<string, int> CountsByTransactionType { get; set; } = new();
    
    // Unit Statistics
    public int TotalUnits { get; set; }
    public int UnitsWithTransactions { get; set; }
    public int UnitsWithPositiveBalance { get; set; }
    public int UnitsWithNegativeBalance { get; set; }
    public decimal AverageBalancePerUnit { get; set; }
    
    // Additional Metrics
    public decimal CollectionEfficiency { get; set; } // Credits / Debits * 100
    public decimal OutstandingAmount { get; set; }
    public string FormattedNetAmount { get; set; } = string.Empty;
    public string FormattedRunningBalance { get; set; } = string.Empty;
}

/// <summary>
/// Comprehensive financial report for society
/// </summary>
public class SocietyFinancialReportDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime ReportDate { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string ReportPeriod { get; set; } = string.Empty;
    
    // Overall Financial Position
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public decimal NetCashFlow { get; set; }
    public decimal TotalOutstanding { get; set; }
    public decimal CollectionRate { get; set; }
    
    // Unit Statistics
    public int TotalUnits { get; set; }
    public int ActiveUnits { get; set; }
    public int OccupiedUnits { get; set; }
    public int UnitsInDebit { get; set; }
    public int UnitsInCredit { get; set; }
    public decimal AverageOutstandingPerUnit { get; set; }
    
    // Transaction Analysis
    public Dictionary<string, TransactionTypeAnalysisDto> TransactionAnalysis { get; set; } = new();
    
    // Monthly Trends (last 12 months)
    public List<MonthlyTrendDto> MonthlyTrends { get; set; } = new();
    
    // Building/Wing Breakdown
    public List<BuildingFinancialSummaryDto> BuildingBreakdown { get; set; } = new();
    
    // Top Performing Units (highest payments)
    public List<UnitFinancialSummaryDto> TopPayingUnits { get; set; } = new();
    
    // Units with Highest Outstanding
    public List<UnitFinancialSummaryDto> HighestOutstandingUnits { get; set; } = new();
    
    // Collection Efficiency by Period
    public List<CollectionEfficiencyDto> CollectionTrends { get; set; } = new();
    
    // Formatted Values
    public string FormattedTotalDebits { get; set; } = string.Empty;
    public string FormattedTotalCredits { get; set; } = string.Empty;
    public string FormattedNetCashFlow { get; set; } = string.Empty;
    public string FormattedTotalOutstanding { get; set; } = string.Empty;
}

/// <summary>
/// Transaction type analysis details
/// </summary>
public class TransactionTypeAnalysisDto
{
    public string TransactionType { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int TransactionCount { get; set; }
    public decimal AverageAmount { get; set; }
    public decimal PercentageOfTotal { get; set; }
    public decimal MonthlyAverage { get; set; }
    public string FormattedTotalAmount { get; set; } = string.Empty;
}

/// <summary>
/// Monthly trend data
/// </summary>
public class MonthlyTrendDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public decimal NetAmount { get; set; }
    public decimal OutstandingAtEnd { get; set; }
    public decimal CollectionRate { get; set; }
    
    public int TotalTransactions { get; set; }
    public int BillsGenerated { get; set; }
    public int PaymentsReceived { get; set; }
    public int LateFeeApplied { get; set; }
    
    public string FormattedNetAmount { get; set; } = string.Empty;
    public string FormattedOutstanding { get; set; } = string.Empty;
}

/// <summary>
/// Building-wise financial summary
/// </summary>
public class BuildingFinancialSummaryDto
{
    public Guid? BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public int TotalUnits { get; set; }
    public int ActiveUnits { get; set; }
    
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public decimal NetAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public decimal CollectionRate { get; set; }
    
    public int TransactionCount { get; set; }
    public decimal AverageOutstandingPerUnit { get; set; }
    public string FormattedOutstanding { get; set; } = string.Empty;
    public string FormattedNetAmount { get; set; } = string.Empty;
}

/// <summary>
/// Unit-wise financial summary
/// </summary>
public class UnitFinancialSummaryDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string UnitAddress { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public int Floor { get; set; }
    public string? OwnerName { get; set; }
    public string OccupancyStatus { get; set; } = string.Empty;
    
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public decimal CurrentBalance { get; set; }
    public decimal OutstandingAmount { get; set; }
    
    public int TotalTransactions { get; set; }
    public DateTime? LastPaymentDate { get; set; }
    public decimal? LastPaymentAmount { get; set; }
    public int DaysSinceLastPayment { get; set; }
    
    public string FormattedBalance { get; set; } = string.Empty;
    public string BalanceStatus { get; set; } = string.Empty; // "Credit", "Debit", "Zero"
    public string RiskCategory { get; set; } = string.Empty; // "Low", "Medium", "High"
}

/// <summary>
/// Collection efficiency tracking
/// </summary>
public class CollectionEfficiencyDto
{
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public string PeriodName { get; set; } = string.Empty;
    
    public decimal BillsGenerated { get; set; }
    public decimal PaymentsReceived { get; set; }
    public decimal CollectionRate { get; set; }
    public decimal OutstandingAtStart { get; set; }
    public decimal OutstandingAtEnd { get; set; }
    public decimal VarianceFromTarget { get; set; }
}

/// <summary>
/// Unit ledger aggregate for detailed analysis
/// </summary>
public class UnitLedgerAggregateDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string UnitAddress { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public string? OwnerName { get; set; }
    public string OccupancyStatus { get; set; } = string.Empty;
    
    // Period Totals
    public decimal PeriodDebits { get; set; }
    public decimal PeriodCredits { get; set; }
    public decimal PeriodNet { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal ClosingBalance { get; set; }
    
    // Transaction Counts
    public int TotalTransactions { get; set; }
    public Dictionary<string, int> TransactionCounts { get; set; } = new();
    public Dictionary<string, decimal> TransactionAmounts { get; set; } = new();
    
    // Payment Analysis
    public DateTime? LastPaymentDate { get; set; }
    public decimal? LastPaymentAmount { get; set; }
    public int DaysSinceLastPayment { get; set; }
    public decimal PaymentFrequency { get; set; } // Average days between payments
    
    // Risk Indicators
    public string RiskLevel { get; set; } = string.Empty; // Low, Medium, High
    public List<string> RiskFactors { get; set; } = new();
    public decimal CollectionScore { get; set; } // 0-100
    
    // Recent Activity Summary
    public List<RecentTransactionSummaryDto> RecentTransactions { get; set; } = new();
}

/// <summary>
/// Recent transaction summary
/// </summary>
public class RecentTransactionSummaryDto
{
    public DateTime TransactionDate { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public string EntryType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal RunningBalance { get; set; }
    public string Description { get; set; } = string.Empty;
    public string FormattedAmount { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
}

/// <summary>
/// Cash flow statement DTO
/// </summary>
public class CashFlowStatementDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    
    // Operating Activities
    public decimal MaintenanceFeeReceived { get; set; }
    public decimal LateFeeReceived { get; set; }
    public decimal OtherIncome { get; set; }
    public decimal TotalInflows { get; set; }
    
    // Outstanding Analysis
    public decimal OutstandingAtStart { get; set; }
    public decimal NewChargesDuringPeriod { get; set; }
    public decimal CollectionsDuringPeriod { get; set; }
    public decimal OutstandingAtEnd { get; set; }
    
    // Monthly Breakdown
    public List<MonthlyCashFlowDto> MonthlyBreakdown { get; set; } = new();
    
    // Key Ratios
    public decimal CollectionEfficiencyRatio { get; set; }
    public decimal OutstandingToChargesRatio { get; set; }
    public decimal AverageCollectionPeriod { get; set; } // Days
}

/// <summary>
/// Monthly cash flow breakdown
/// </summary>
public class MonthlyCashFlowDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public decimal Charges { get; set; }
    public decimal Collections { get; set; }
    public decimal NetCashFlow { get; set; }
    public decimal EndingOutstanding { get; set; }
}

/// <summary>
/// Bulk ledger analysis request
/// </summary>
public class BulkLedgerAnalysisDto
{
    public List<Guid> UnitIds { get; set; } = new();
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool IncludeTransactionDetails { get; set; } = false;
    public bool IncludeRiskAnalysis { get; set; } = true;
    public string? GroupBy { get; set; } // Building, Wing, Floor, OccupancyStatus
}

/// <summary>
/// Society ledger statistics
/// </summary>
public class SocietyLedgerStatsDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime AsOfDate { get; set; }
    
    // Overall Statistics
    public int TotalUnits { get; set; }
    public int UnitsWithLedgerEntries { get; set; }
    public decimal TotalLedgerBalance { get; set; }
    public decimal TotalOutstanding { get; set; }
    
    // Transaction Statistics
    public long TotalTransactions { get; set; }
    public decimal TotalTransactionValue { get; set; }
    public Dictionary<string, long> TransactionsByType { get; set; } = new();
    public Dictionary<string, decimal> AmountsByType { get; set; } = new();
    
    // Collection Metrics
    public decimal CurrentMonthCollection { get; set; }
    public decimal PreviousMonthCollection { get; set; }
    public decimal CollectionGrowth { get; set; }
    public decimal AverageMonthlyCollection { get; set; }
    
    // Outstanding Analysis
    public int UnitsInDebit { get; set; }
    public int UnitsInCredit { get; set; }
    public decimal AverageOutstandingPerUnit { get; set; }
    public Dictionary<string, int> UnitsByOutstandingRange { get; set; } = new();
    
    // Risk Metrics
    public int HighRiskUnits { get; set; }
    public int MediumRiskUnits { get; set; }
    public int LowRiskUnits { get; set; }
    public decimal TotalHighRiskOutstanding { get; set; }
    
    // Recent Activity
    public int TransactionsLast30Days { get; set; }
    public decimal AmountLast30Days { get; set; }
    public int NewChargesLast30Days { get; set; }
    public int PaymentsLast30Days { get; set; }
}