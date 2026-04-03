using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Ledger;

/// <summary>
/// Base response DTO for ledger operations
/// </summary>
public class LedgerResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public LedgerEntryDto? Entry { get; set; }
    public List<LedgerEntryDto>? Entries { get; set; }
    public int? Page { get; set; }
    public int? PageSize { get; set; }
    public int? TotalRecords { get; set; }
    public int? TotalPages { get; set; }
}

/// <summary>
/// DTO for ledger entry display
/// </summary>
public class LedgerEntryDto
{
    public Guid LedgerId { get; set; }
    public Guid UnitId { get; set; }
    public Guid SocietyId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string SocietyName { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public string EntryType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal RunningBalance { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public Guid? BillId { get; set; }
    public Guid? PaymentId { get; set; }
    public Guid? LateFeeHistoryId { get; set; }
    public Guid? AdjustmentId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime TransactionDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsReversed { get; set; }
    public Guid? ReversalLedgerId { get; set; }
    public string? ReversalReason { get; set; }
    public string FormattedAmount => $"{(EntryType == "Debit" ? "-" : "+")}{Amount:N2}";
    public string TimeAgo { get; set; } = string.Empty;
    public string TransactionTypeDisplay { get; set; } = string.Empty;
}

/// <summary>
/// DTO for creating manual ledger entries
/// </summary>
public class CreateLedgerEntryDto
{
    [Required]
    public Guid UnitId { get; set; }

    [Required]
    [StringLength(20)]
    public string EntryType { get; set; } = string.Empty; // Debit, Credit

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [StringLength(100)]
    public string? ReferenceNumber { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public DateTime? TransactionDate { get; set; }

    public bool RequireApproval { get; set; } = false;
}

/// <summary>
/// DTO for creating adjustment entries
/// </summary>
public class CreateAdjustmentDto
{
    [Required]
    public Guid UnitId { get; set; }

    [Required]
    [StringLength(20)]
    public string AdjustmentType { get; set; } = string.Empty; // Debit, Credit

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(200)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public DateTime? AdjustmentDate { get; set; }

    public bool RequireApproval { get; set; } = true;
}

/// <summary>
/// DTO for ledger search and filtering
/// </summary>
public class LedgerSearchDto
{
    public Guid? UnitId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? TransactionType { get; set; }
    public string? EntryType { get; set; }
    public string? Mode { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public Guid? BillId { get; set; }
    public Guid? PaymentId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? SearchText { get; set; }
    public bool IncludeReversed { get; set; } = false;
    public string SortBy { get; set; } = "TransactionDate";
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// DTO for unit ledger statement
/// </summary>
public class UnitLedgerStatementDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string SocietyName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public DateTime StatementDate { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal ClosingBalance { get; set; }
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public int TotalTransactions { get; set; }
    public List<LedgerEntryDto> Transactions { get; set; } = new();
    public LedgerSummaryDto Summary { get; set; } = new();
}

/// <summary>
/// DTO for ledger summary and statistics
/// </summary>
public class LedgerSummaryDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public decimal CurrentBalance { get; set; }
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public int TotalTransactions { get; set; }
    public DateTime LastTransactionDate { get; set; }
    public DateTime LastCalculatedAt { get; set; }

    // Transaction counts by type
    public int BillTransactions { get; set; }
    public int PaymentTransactions { get; set; }
    public int LateFeeTransactions { get; set; }
    public int AdjustmentTransactions { get; set; }
    public int ManualTransactions { get; set; }

    // Amount breakdowns
    public decimal TotalBillAmount { get; set; }
    public decimal TotalPaymentAmount { get; set; }
    public decimal TotalLateFeeAmount { get; set; }
    public decimal TotalAdjustmentAmount { get; set; }
    public decimal TotalManualAmount { get; set; }

    // Recent activity
    public List<LedgerEntryDto> RecentTransactions { get; set; } = new();

    // Monthly summaries
    public List<MonthlyLedgerSummaryDto> MonthlySummaries { get; set; } = new();

    public string BalanceStatus => CurrentBalance >= 0 ? "Credit" : "Debit";
    public string FormattedBalance => $"{(CurrentBalance >= 0 ? "" : "-")}{Math.Abs(CurrentBalance):N2}";
}

/// <summary>
/// DTO for monthly ledger summary
/// </summary>
public class MonthlyLedgerSummaryDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public decimal OpeningBalance { get; set; }
    public decimal ClosingBalance { get; set; }
    public decimal TotalDebits { get; set; }
    public decimal TotalCredits { get; set; }
    public int TransactionCount { get; set; }
    public decimal NetMovement => TotalCredits - TotalDebits;
}

/// <summary>
/// DTO for bulk ledger operations
/// </summary>
public class BulkLedgerOperationDto
{
    public List<CreateLedgerEntryDto> Entries { get; set; } = new();
    public bool ContinueOnError { get; set; } = true;
    public string? BatchDescription { get; set; }
}

/// <summary>
/// Response DTO for bulk ledger operations
/// </summary>
public class BulkLedgerResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalRequested { get; set; }
    public int ProcessedSuccessfully { get; set; }
    public int Failed { get; set; }
    public TimeSpan ProcessingTime { get; set; }
    public List<BulkLedgerResultDto> Results { get; set; } = new();
}

/// <summary>
/// Individual result for bulk operations
/// </summary>
public class BulkLedgerResultDto
{
    public int Index { get; set; }
    public Guid? UnitId { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? LedgerId { get; set; }
}

/// <summary>
/// DTO for ledger adjustment operations
/// </summary>
public class AdjustmentResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public AdjustmentDto? Adjustment { get; set; }
    public List<AdjustmentDto>? Adjustments { get; set; }
}

/// <summary>
/// DTO for adjustment display
/// </summary>
public class AdjustmentDto
{
    public Guid AdjustmentId { get; set; }
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string AdjustmentType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ApprovalRequired { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime AdjustmentDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
    public string FormattedAmount => $"{(AdjustmentType == "Debit" ? "-" : "+")}{Amount:N2}";
    public string TimeAgo { get; set; } = string.Empty;
}

/// <summary>
/// DTO for approving adjustments
/// </summary>
public class ApproveAdjustmentDto
{
    [Required]
    public Guid AdjustmentId { get; set; }

    [Required]
    [StringLength(50)]
    public string Action { get; set; } = string.Empty; // Approve, Reject

    [StringLength(500)]
    public string? Comments { get; set; }
}

/// <summary>
/// DTO for ledger balance calculation
/// </summary>
public class LedgerBalanceDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public decimal CurrentBalance { get; set; }
    public decimal PendingDebits { get; set; }
    public decimal PendingCredits { get; set; }
    public decimal AvailableBalance { get; set; }
    public DateTime LastCalculated { get; set; }
    public bool IsReconciled { get; set; }
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// DTO for ledger reconciliation
/// </summary>
public class LedgerReconciliationDto
{
    public Guid UnitId { get; set; }
    public decimal CalculatedBalance { get; set; }
    public decimal RecordedBalance { get; set; }
    public decimal Variance { get; set; }
    public bool IsReconciled => Math.Abs(Variance) < 0.01m;
    public List<string> DiscrepancyReasons { get; set; } = new();
    public DateTime ReconciliationDate { get; set; }
}

/// <summary>
/// DTO for ledger statistics
/// </summary>
public class LedgerStatsDto
{
    public int TotalUnitsWithLedger { get; set; }
    public decimal TotalLedgerBalance { get; set; }
    public decimal TotalDebitsThisMonth { get; set; }
    public decimal TotalCreditsThisMonth { get; set; }
    public int TotalTransactionsThisMonth { get; set; }
    public int UnreconciledUnits { get; set; }
    public int PendingAdjustments { get; set; }
    
    public Dictionary<string, int> TransactionsByType { get; set; } = new();
    public Dictionary<string, decimal> AmountsByType { get; set; } = new();
    public Dictionary<int, decimal> MonthlyBalancesByFloor { get; set; } = new();
    
    public List<LedgerSummaryDto> TopDebitUnits { get; set; } = new();
    public List<LedgerSummaryDto> TopCreditUnits { get; set; } = new();
    public List<LedgerEntryDto> RecentTransactions { get; set; } = new();
}