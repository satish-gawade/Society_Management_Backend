using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.FinancialReport;

#region Query DTOs

/// <summary>
/// Query parameters for income vs expense report
/// </summary>
public class IncomeExpenseReportQueryDto
{
    /// <summary>
    /// Start date for report period
    /// </summary>
    [Required]
    public DateTime FromDate { get; set; }

    /// <summary>
    /// End date for report period
    /// </summary>
    [Required]
    public DateTime ToDate { get; set; }

    /// <summary>
    /// Period grouping: Daily, Weekly, Monthly, Quarterly, Yearly
    /// </summary>
    public string GroupBy { get; set; } = "Monthly";

    /// <summary>
    /// Filter by specific building (for income only)
    /// </summary>
    public Guid? BuildingId { get; set; }

    /// <summary>
    /// Filter expenses by category
    /// </summary>
    public Guid? ExpenseCategoryId { get; set; }

    /// <summary>
    /// Filter expenses by vendor
    /// </summary>
    public Guid? VendorId { get; set; }

    /// <summary>
    /// Include income breakdown by type
    /// </summary>
    public bool IncludeIncomeBreakdown { get; set; } = true;

    /// <summary>
    /// Include expense breakdown by category
    /// </summary>
    public bool IncludeExpenseBreakdown { get; set; } = true;

    /// <summary>
    /// Include cash flow analysis
    /// </summary>
    public bool IncludeCashFlow { get; set; } = true;

    /// <summary>
    /// Include comparison with previous period
    /// </summary>
    public bool IncludeComparison { get; set; } = true;

    /// <summary>
    /// Include building-wise breakdown
    /// </summary>
    public bool IncludeBuildingBreakdown { get; set; } = false;
}

/// <summary>
/// Export request for financial report
/// </summary>
public class FinancialReportExportRequestDto
{
    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }

    public string GroupBy { get; set; } = "Monthly";

    /// <summary>
    /// Export format: xlsx, pdf, csv
    /// </summary>
    [Required]
    public string Format { get; set; } = "xlsx";

    public bool IncludeSummary { get; set; } = true;
    public bool IncludeCharts { get; set; } = true;
    public bool IncludeIncomeDetails { get; set; } = true;
    public bool IncludeExpenseDetails { get; set; } = true;
    public bool IncludeCashFlow { get; set; } = true;
}

#endregion

#region Response DTOs

/// <summary>
/// Income vs Expense report response
/// </summary>
public class IncomeExpenseReportResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IncomeExpenseReportDto? Report { get; set; }
}

/// <summary>
/// Main Income vs Expense report
/// </summary>
public class IncomeExpenseReportDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string ReportPeriod { get; set; } = string.Empty;
    public string GroupBy { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }

    /// <summary>
    /// Overall P&L summary
    /// </summary>
    public ProfitLossSummaryDto Summary { get; set; } = new();

    /// <summary>
    /// Income breakdown by type
    /// </summary>
    public IncomeBreakdownDto IncomeBreakdown { get; set; } = new();

    /// <summary>
    /// Expense breakdown by category
    /// </summary>
    public ExpenseBreakdownDto ExpenseBreakdown { get; set; } = new();

    /// <summary>
    /// Period-wise P&L data
    /// </summary>
    public List<PeriodFinancialDto> PeriodData { get; set; } = [];

    /// <summary>
    /// Cash flow analysis
    /// </summary>
    public CashFlowAnalysisDto CashFlow { get; set; } = new();

    /// <summary>
    /// Comparison with previous period
    /// </summary>
    public PeriodComparisonDto? Comparison { get; set; }

    /// <summary>
    /// Building-wise financial breakdown
    /// </summary>
    public List<BuildingFinancialDto> BuildingBreakdown { get; set; } = [];

    /// <summary>
    /// Key financial ratios
    /// </summary>
    public FinancialRatiosDto Ratios { get; set; } = new();

    /// <summary>
    /// Alerts and insights
    /// </summary>
    public List<FinancialAlertDto> Alerts { get; set; } = [];
}

/// <summary>
/// P&L Summary
/// </summary>
public class ProfitLossSummaryDto
{
    // Income
    public decimal TotalIncome { get; set; }
    public decimal MaintenanceIncome { get; set; }
    public decimal PenaltyIncome { get; set; }
    public decimal LateFeeIncome { get; set; }
    public decimal OtherIncome { get; set; }

    // Expenses
    public decimal TotalExpenses { get; set; }
    public decimal ApprovedExpenses { get; set; }
    public decimal PendingExpenses { get; set; }
    public decimal PaidExpenses { get; set; }

    // Net
    public decimal NetIncome { get; set; }
    public decimal OperatingMargin { get; set; }

    // Counts
    public int TotalPaymentsReceived { get; set; }
    public int TotalExpenseTransactions { get; set; }

    // Averages
    public decimal AverageIncomePerDay { get; set; }
    public decimal AverageExpensePerDay { get; set; }

    // Collection stats
    public decimal TotalBilled { get; set; }
    public decimal TotalCollected { get; set; }
    public decimal CollectionEfficiency { get; set; }
}

/// <summary>
/// Income breakdown by type
/// </summary>
public class IncomeBreakdownDto
{
    public List<IncomeTypeItemDto> ByType { get; set; } = [];
    public List<IncomePaymentMethodDto> ByPaymentMethod { get; set; } = [];
    public List<IncomeTrendDto> MonthlyTrend { get; set; } = [];
}

/// <summary>
/// Income by type item
/// </summary>
public class IncomeTypeItemDto
{
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TransactionCount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Income by payment method
/// </summary>
public class IncomePaymentMethodDto
{
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TransactionCount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Income trend
/// </summary>
public class IncomeTrendDto
{
    public string Period { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public decimal? GrowthRate { get; set; }
}

/// <summary>
/// Expense breakdown by category
/// </summary>
public class ExpenseBreakdownDto
{
    public List<ExpenseCategoryItemDto> ByCategory { get; set; } = [];
    public List<ExpenseVendorItemDto> ByVendor { get; set; } = [];
    public List<ExpenseStatusItemDto> ByStatus { get; set; } = [];
    public List<ExpenseTrendDto> MonthlyTrend { get; set; } = [];
}

/// <summary>
/// Expense by category
/// </summary>
public class ExpenseCategoryItemDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? CategoryType { get; set; }
    public decimal Amount { get; set; }
    public int TransactionCount { get; set; }
    public decimal Percentage { get; set; }
    public decimal? BudgetAmount { get; set; }
    public decimal? BudgetVariance { get; set; }
}

/// <summary>
/// Expense by vendor
/// </summary>
public class ExpenseVendorItemDto
{
    public Guid? VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int TransactionCount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Expense by status
/// </summary>
public class ExpenseStatusItemDto
{
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Expense trend
/// </summary>
public class ExpenseTrendDto
{
    public string Period { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public decimal? GrowthRate { get; set; }
}

/// <summary>
/// Period-wise financial data
/// </summary>
public class PeriodFinancialDto
{
    public string Period { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    // Income
    public decimal TotalIncome { get; set; }
    public decimal MaintenanceIncome { get; set; }
    public decimal PenaltyIncome { get; set; }
    public decimal LateFeeIncome { get; set; }
    public decimal OtherIncome { get; set; }
    public int IncomeTransactions { get; set; }

    // Expenses
    public decimal TotalExpenses { get; set; }
    public int ExpenseTransactions { get; set; }

    // Net
    public decimal NetIncome { get; set; }
    public decimal OperatingMargin { get; set; }

    // Growth
    public decimal? IncomeGrowth { get; set; }
    public decimal? ExpenseGrowth { get; set; }
    public decimal? NetIncomeGrowth { get; set; }
}

/// <summary>
/// Cash flow analysis
/// </summary>
public class CashFlowAnalysisDto
{
    public decimal OpeningBalance { get; set; }
    public decimal TotalCashInflow { get; set; }
    public decimal TotalCashOutflow { get; set; }
    public decimal NetCashFlow { get; set; }
    public decimal ClosingBalance { get; set; }

    public List<CashFlowItemDto> Inflows { get; set; } = [];
    public List<CashFlowItemDto> Outflows { get; set; } = [];
    public List<CashFlowPeriodDto> PeriodWise { get; set; } = [];
}

/// <summary>
/// Cash flow item
/// </summary>
public class CashFlowItemDto
{
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Cash flow by period
/// </summary>
public class CashFlowPeriodDto
{
    public string Period { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Inflow { get; set; }
    public decimal Outflow { get; set; }
    public decimal NetFlow { get; set; }
    public decimal RunningBalance { get; set; }
}

/// <summary>
/// Period comparison
/// </summary>
public class PeriodComparisonDto
{
    public string CurrentPeriod { get; set; } = string.Empty;
    public string PreviousPeriod { get; set; } = string.Empty;

    // Current period
    public decimal CurrentIncome { get; set; }
    public decimal CurrentExpenses { get; set; }
    public decimal CurrentNetIncome { get; set; }

    // Previous period
    public decimal PreviousIncome { get; set; }
    public decimal PreviousExpenses { get; set; }
    public decimal PreviousNetIncome { get; set; }

    // Changes
    public decimal IncomeChange { get; set; }
    public decimal IncomeChangePercent { get; set; }
    public decimal ExpenseChange { get; set; }
    public decimal ExpenseChangePercent { get; set; }
    public decimal NetIncomeChange { get; set; }
    public decimal NetIncomeChangePercent { get; set; }

    // Trends
    public string IncomeTrend { get; set; } = string.Empty; // Up, Down, Stable
    public string ExpenseTrend { get; set; } = string.Empty;
    public string NetIncomeTrend { get; set; } = string.Empty;
}

/// <summary>
/// Building-wise financial breakdown
/// </summary>
public class BuildingFinancialDto
{
    public Guid BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public int TotalUnits { get; set; }

    public decimal TotalIncome { get; set; }
    public decimal MaintenanceIncome { get; set; }
    public decimal LateFeeIncome { get; set; }
    public int PaymentCount { get; set; }

    public decimal CollectionRate { get; set; }
    public decimal IncomePerUnit { get; set; }
}

/// <summary>
/// Financial ratios
/// </summary>
public class FinancialRatiosDto
{
    public decimal OperatingMargin { get; set; }
    public decimal ExpenseToIncomeRatio { get; set; }
    public decimal CollectionEfficiency { get; set; }
    public decimal AverageRevenuePerUnit { get; set; }
    public decimal AverageExpensePerUnit { get; set; }
    public decimal MaintenanceToTotalIncomeRatio { get; set; }
    public decimal LateFeeToMaintenanceRatio { get; set; }
}

/// <summary>
/// Financial alert
/// </summary>
public class FinancialAlertDto
{
    public string AlertType { get; set; } = string.Empty; // Warning, Info, Critical
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Metric { get; set; } = string.Empty;
    public decimal? Value { get; set; }
    public decimal? Threshold { get; set; }
}

#endregion

#region Export DTOs

/// <summary>
/// Export response
/// </summary>
public class FinancialReportExportResponseDto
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
public class FinancialReportDownloadDto
{
    public byte[] Content { get; set; } = [];
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}

#endregion

#region Detailed Reports

/// <summary>
/// Income details query
/// </summary>
public class IncomeDetailsQueryDto
{
    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }

    public string? IncomeType { get; set; }
    public string? PaymentMethod { get; set; }
    public Guid? BuildingId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public string SortBy { get; set; } = "Date";
    public string SortDirection { get; set; } = "desc";
}

/// <summary>
/// Income details response
/// </summary>
public class IncomeDetailsResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int TotalTransactions { get; set; }
    public List<IncomeDetailItemDto> Items { get; set; } = [];
    public PaginationInfoDto Pagination { get; set; } = new();
}

/// <summary>
/// Income detail item
/// </summary>
public class IncomeDetailItemDto
{
    public Guid PaymentId { get; set; }
    public Guid? BillId { get; set; }
    public string? BillNumber { get; set; }
    public string? UnitNumber { get; set; }
    public string? BuildingName { get; set; }
    public string? ResidentName { get; set; }
    public string IncomeType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? PaymentMethod { get; set; }
    public string? TransactionId { get; set; }
    public DateTime PaymentDate { get; set; }
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Expense details query
/// </summary>
public class ExpenseDetailsQueryDto
{
    [Required]
    public DateTime FromDate { get; set; }

    [Required]
    public DateTime ToDate { get; set; }

    public Guid? CategoryId { get; set; }
    public Guid? VendorId { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public string SortBy { get; set; } = "Date";
    public string SortDirection { get; set; } = "desc";
}

/// <summary>
/// Expense details response
/// </summary>
public class ExpenseDetailsResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int TotalTransactions { get; set; }
    public List<ExpenseDetailItemDto> Items { get; set; } = [];
    public PaginationInfoDto Pagination { get; set; } = new();
}

/// <summary>
/// Expense detail item
/// </summary>
public class ExpenseDetailItemDto
{
    public Guid ExpenseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public Guid? VendorId { get; set; }
    public string? VendorName { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string? PaymentMethod { get; set; }
    public DateTime ExpenseDate { get; set; }
    public DateTime? PaymentDate { get; set; }
    public string? InvoiceNumber { get; set; }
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
