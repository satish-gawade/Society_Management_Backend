using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Billing;

public class BillHistoryRequestDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Status { get; set; } // Pending, Paid, Overdue, Cancelled
    public string? BillType { get; set; } // Maintenance, Penalty, Other
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SortBy { get; set; } = "DueDate"; // DueDate, GeneratedAt, Amount
    public string? SortOrder { get; set; } = "desc"; // asc, desc
}

public class BillHistoryDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? LateFeeAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? LateFeeApplicableDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string BillType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime GeneratedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public int DaysOverdue { get; set; }
    public bool IsOverdue { get; set; }
    
    // PDF Information
    public bool HasPdf { get; set; }
    public string? PdfDownloadUrl { get; set; }
    public string? PdfFileName { get; set; }
    public DateTime? PdfGeneratedAt { get; set; }
    
    // Payment Information
    public List<BillPaymentSummaryDto> Payments { get; set; } = new();
    public decimal TotalPaid { get; set; }
    public decimal RemainingAmount { get; set; }
    
    // Late Fee Information
    public bool HasLateFee { get; set; }
    public string? LateFeeReason { get; set; }
}

public class BillPaymentSummaryDto
{
    public Guid PaymentId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class BillHistoryResponseDto
{
    public List<BillHistoryDto> Bills { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
    
    // Summary Information
    public BillHistorySummaryDto Summary { get; set; } = new();
}

public class BillHistorySummaryDto
{
    public int TotalBills { get; set; }
    public int PaidBills { get; set; }
    public int PendingBills { get; set; }
    public int OverdueBills { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalPending { get; set; }
    public decimal TotalLateFees { get; set; }
    public DateTime? LastPaymentDate { get; set; }
    public DateTime? NextDueDate { get; set; }
}

public class UnitBillStatsDto
{
    public Guid UnitId { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public BillHistorySummaryDto CurrentPeriodSummary { get; set; } = new();
    public BillHistorySummaryDto LastYearSummary { get; set; } = new();
    public List<MonthlyBillStatsDto> MonthlyStats { get; set; } = new();
}

public class MonthlyBillStatsDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal LateFees { get; set; }
    public int BillCount { get; set; }
    public bool AllPaid { get; set; }
}

public class BillDownloadRequestDto
{
    public Guid BillId { get; set; }
    public bool RegeneratePdf { get; set; } = false;
}

public class BillDownloadResponseDto
{
    public bool IsSuccess { get; set; } = true;
    public string? ErrorMessage { get; set; }
    public string? DownloadUrl { get; set; }
    public string? FileName { get; set; }
    public long? FileSize { get; set; }
    public DateTime? ExpiryTime { get; set; }
    public bool WasRegenerated { get; set; }
}