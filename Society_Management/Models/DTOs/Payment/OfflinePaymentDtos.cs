using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Payment;

#region Request DTOs

/// <summary>
/// DTO for recording an offline payment (cash/cheque/bank transfer)
/// </summary>
public class RecordOfflinePaymentDto
{
    [Required]
    public Guid BillId { get; set; }

    [Required]
    [Range(0.01, 999999999.99)]
    public decimal Amount { get; set; }

    [Required]
    public DateTime PaymentDate { get; set; }

    [Required]
    [StringLength(50)]
    public string PaymentMethod { get; set; } = string.Empty; // Cash, Cheque, BankTransfer, NEFT, RTGS, IMPS, UPI

    [StringLength(100)]
    public string? ReferenceNumber { get; set; } // Transaction ID, cheque number, receipt number

    [StringLength(500)]
    public string? Notes { get; set; }

    // Cheque Details
    [StringLength(20)]
    public string? ChequeNumber { get; set; }

    public DateTime? ChequeDate { get; set; }

    [StringLength(100)]
    public string? ChequeBankName { get; set; }

    [StringLength(50)]
    public string? ChequeBranch { get; set; }

    // Bank Transfer Details
    [StringLength(100)]
    public string? BankName { get; set; }

    [StringLength(50)]
    public string? AccountNumber { get; set; } // Last 4 digits for security

    [StringLength(20)]
    public string? TransactionId { get; set; }

    [StringLength(20)]
    public string? IfscCode { get; set; }

    // UPI Details
    [StringLength(100)]
    public string? UpiId { get; set; }

    [StringLength(100)]
    public string? UpiTransactionId { get; set; }

    // Payer Information (if different from unit owner)
    [StringLength(100)]
    public string? PayerName { get; set; }

    [StringLength(15)]
    public string? PayerPhone { get; set; }

    // Receipt Information
    public bool GenerateReceipt { get; set; } = true;

    [StringLength(50)]
    public string? ManualReceiptNumber { get; set; }

    // Post to ledger immediately
    public bool PostToLedger { get; set; } = true;
}

/// <summary>
/// DTO for updating an offline payment record
/// </summary>
public class UpdateOfflinePaymentDto
{
    [Required]
    public Guid PaymentId { get; set; }

    [Required]
    [Range(0.01, 999999999.99)]
    public decimal Amount { get; set; }

    [Required]
    public DateTime PaymentDate { get; set; }

    [Required]
    [StringLength(50)]
    public string PaymentMethod { get; set; } = string.Empty;

    [StringLength(100)]
    public string? ReferenceNumber { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [StringLength(20)]
    public string? ChequeNumber { get; set; }

    public DateTime? ChequeDate { get; set; }

    [StringLength(100)]
    public string? ChequeBankName { get; set; }

    [StringLength(50)]
    public string? ChequeBranch { get; set; }

    [StringLength(100)]
    public string? BankName { get; set; }

    [StringLength(50)]
    public string? AccountNumber { get; set; }

    [StringLength(20)]
    public string? TransactionId { get; set; }

    [StringLength(20)]
    public string? IfscCode { get; set; }

    [StringLength(100)]
    public string? UpiId { get; set; }

    [StringLength(100)]
    public string? UpiTransactionId { get; set; }

    [StringLength(100)]
    public string? PayerName { get; set; }

    [StringLength(15)]
    public string? PayerPhone { get; set; }
}

/// <summary>
/// DTO for searching offline payments
/// </summary>
public class OfflinePaymentSearchDto
{
    public string? SearchTerm { get; set; }

    public Guid? UnitId { get; set; }

    public Guid? BillId { get; set; }

    public string? PaymentMethod { get; set; }

    public string? Status { get; set; }

    public DateTime? PaymentFromDate { get; set; }

    public DateTime? PaymentToDate { get; set; }

    public decimal? MinAmount { get; set; }

    public decimal? MaxAmount { get; set; }

    public bool? IsChequeCleared { get; set; }

    public bool? IsPostedToLedger { get; set; }

    public bool? HasReceipt { get; set; }

    public Guid? RecordedBy { get; set; }

    [StringLength(50)]
    public string? SortBy { get; set; } = "PaymentDate";

    public bool SortDescending { get; set; } = true;

    [Range(1, 1000)]
    public int PageSize { get; set; } = 20;

    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;
}

/// <summary>
/// DTO for recording bulk offline payments
/// </summary>
public class BulkOfflinePaymentDto
{
    [Required]
    [MinLength(1)]
    public List<RecordOfflinePaymentDto> Payments { get; set; } = new();

    public bool GenerateReceipts { get; set; } = true;

    public bool PostToLedger { get; set; } = true;

    [StringLength(500)]
    public string? BatchNotes { get; set; }
}

/// <summary>
/// DTO for cheque clearance update
/// </summary>
public class ChequeClearanceDto
{
    [Required]
    public Guid PaymentId { get; set; }

    [Required]
    [StringLength(20)]
    public string Action { get; set; } = string.Empty; // Cleared, Bounced

    public DateTime? ClearanceDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [StringLength(200)]
    public string? BounceReason { get; set; }

    public decimal? BounceCharges { get; set; }
}

/// <summary>
/// DTO for ledger reconciliation
/// </summary>
public class LedgerReconciliationDto
{
    public Guid? UnitId { get; set; }

    public DateTime FromDate { get; set; }

    public DateTime ToDate { get; set; }

    public bool IncludeUnpostedPayments { get; set; } = true;

    public bool AutoReconcile { get; set; } = false;
}

/// <summary>
/// DTO for voiding/cancelling an offline payment
/// </summary>
public class VoidOfflinePaymentDto
{
    [Required]
    public Guid PaymentId { get; set; }

    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;

    public bool ReverseFromLedger { get; set; } = true;

    public bool VoidReceipt { get; set; } = true;
}

#endregion

#region Response DTOs

/// <summary>
/// DTO for offline payment details
/// </summary>
public class OfflinePaymentDto
{
    public Guid PaymentId { get; set; }

    public Guid BillId { get; set; }

    public string? BillNumber { get; set; }

    public Guid UnitId { get; set; }

    public string? UnitNumber { get; set; }

    public string? UnitOwnerName { get; set; }

    public Guid SocietyId { get; set; }

    public string? SocietyName { get; set; }

    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string? ReferenceNumber { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Notes { get; set; }

    // Cheque Details
    public string? ChequeNumber { get; set; }

    public DateTime? ChequeDate { get; set; }

    public string? ChequeBankName { get; set; }

    public string? ChequeBranch { get; set; }

    public string? ChequeStatus { get; set; } // Pending, Cleared, Bounced

    public DateTime? ChequeClearedAt { get; set; }

    public string? BounceReason { get; set; }

    public decimal? BounceCharges { get; set; }

    // Bank Transfer Details
    public string? BankName { get; set; }

    public string? AccountNumber { get; set; }

    public string? TransactionId { get; set; }

    public string? IfscCode { get; set; }

    // UPI Details
    public string? UpiId { get; set; }

    public string? UpiTransactionId { get; set; }

    // Payer Information
    public string? PayerName { get; set; }

    public string? PayerPhone { get; set; }

    // Receipt Information
    public Guid? ReceiptId { get; set; }

    public string? ReceiptNumber { get; set; }

    public string? ReceiptUrl { get; set; }

    // Ledger Information
    public bool IsPostedToLedger { get; set; }

    public Guid? LedgerEntryId { get; set; }

    public DateTime? LedgerPostedAt { get; set; }

    // Void Information
    public bool IsVoided { get; set; }

    public DateTime? VoidedAt { get; set; }

    public Guid? VoidedBy { get; set; }

    public string? VoidedByName { get; set; }

    public string? VoidReason { get; set; }

    // Audit Fields
    public DateTime CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public string? CreatedByName { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public string? UpdatedByName { get; set; }

    // Bill Information
    public decimal BillAmount { get; set; }

    public decimal BillTotalAmount { get; set; }

    public string? BillStatus { get; set; }

    public decimal TotalPaidOnBill { get; set; }

    public decimal OutstandingOnBill { get; set; }
}

/// <summary>
/// DTO for offline payment summary
/// </summary>
public class OfflinePaymentSummaryDto
{
    public Guid PaymentId { get; set; }

    public string? BillNumber { get; set; }

    public string? UnitNumber { get; set; }

    public string? UnitOwnerName { get; set; }

    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string? ReferenceNumber { get; set; }

    public string Status { get; set; } = string.Empty;

    public bool IsPostedToLedger { get; set; }

    public bool HasReceipt { get; set; }

    public string? ChequeStatus { get; set; }
}

/// <summary>
/// DTO for offline payment response operations
/// </summary>
public class OfflinePaymentResponseDto
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public OfflinePaymentDto? Payment { get; set; }

    public List<OfflinePaymentDto>? Payments { get; set; }

    public List<OfflinePaymentSummaryDto>? PaymentSummaries { get; set; }

    public int TotalCount { get; set; }

    public int PageNumber { get; set; }

    public int PageSize { get; set; }

    public int TotalPages { get; set; }

    public bool HasNextPage { get; set; }

    public bool HasPreviousPage { get; set; }

    public Guid? ReceiptId { get; set; }

    public string? ReceiptNumber { get; set; }

    public Guid? LedgerEntryId { get; set; }
}

/// <summary>
/// DTO for bulk operation results
/// </summary>
public class BulkOfflinePaymentResponseDto
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public int TotalRequested { get; set; }

    public int ProcessedSuccessfully { get; set; }

    public int Failed { get; set; }

    public List<BulkPaymentResultDto> Results { get; set; } = new();

    public List<string> Errors { get; set; } = new();

    public decimal TotalAmountProcessed { get; set; }
}

/// <summary>
/// DTO for individual bulk operation result
/// </summary>
public class BulkPaymentResultDto
{
    public Guid? PaymentId { get; set; }

    public Guid BillId { get; set; }

    public string? BillNumber { get; set; }

    public bool Success { get; set; }

    public string? ErrorMessage { get; set; }

    public decimal Amount { get; set; }

    public Guid? ReceiptId { get; set; }

    public string? ReceiptNumber { get; set; }
}

/// <summary>
/// DTO for ledger reconciliation result
/// </summary>
public class ReconciliationResultDto
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public DateTime FromDate { get; set; }

    public DateTime ToDate { get; set; }

    public Guid? UnitId { get; set; }

    public string? UnitNumber { get; set; }

    public int TotalPayments { get; set; }

    public int PaymentsPostedToLedger { get; set; }

    public int PaymentsNotInLedger { get; set; }

    public int LedgerEntriesWithoutPayment { get; set; }

    public decimal TotalPaymentAmount { get; set; }

    public decimal TotalLedgerAmount { get; set; }

    public decimal Variance { get; set; }

    public bool IsReconciled { get; set; }

    public List<ReconciliationDiscrepancyDto> Discrepancies { get; set; } = new();

    public List<UnpostedPaymentDto> UnpostedPayments { get; set; } = new();

    public int AutoReconciled { get; set; }
}

/// <summary>
/// DTO for reconciliation discrepancy
/// </summary>
public class ReconciliationDiscrepancyDto
{
    public string DiscrepancyType { get; set; } = string.Empty; // PaymentNotInLedger, LedgerWithoutPayment, AmountMismatch

    public Guid? PaymentId { get; set; }

    public Guid? LedgerEntryId { get; set; }

    public decimal? PaymentAmount { get; set; }

    public decimal? LedgerAmount { get; set; }

    public decimal? Variance { get; set; }

    public DateTime? PaymentDate { get; set; }

    public DateTime? LedgerDate { get; set; }

    public string? Description { get; set; }

    public string? SuggestedAction { get; set; }
}

/// <summary>
/// DTO for unposted payment
/// </summary>
public class UnpostedPaymentDto
{
    public Guid PaymentId { get; set; }

    public string? BillNumber { get; set; }

    public string? UnitNumber { get; set; }

    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string? ReferenceNumber { get; set; }

    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// DTO for offline payment statistics
/// </summary>
public class OfflinePaymentStatsDto
{
    public int TotalPayments { get; set; }

    public decimal TotalAmount { get; set; }

    public int CashPayments { get; set; }

    public decimal CashAmount { get; set; }

    public int ChequePayments { get; set; }

    public decimal ChequeAmount { get; set; }

    public int ChequesCleared { get; set; }

    public int ChequesPending { get; set; }

    public int ChequesBounced { get; set; }

    public int BankTransfers { get; set; }

    public decimal BankTransferAmount { get; set; }

    public int UpiPayments { get; set; }

    public decimal UpiAmount { get; set; }

    public int PaymentsPostedToLedger { get; set; }

    public int PaymentsNotPosted { get; set; }

    public int VoidedPayments { get; set; }

    public decimal VoidedAmount { get; set; }

    public List<PaymentMethodBreakdownDto> MethodBreakdown { get; set; } = new();

    public List<DailyCollectionDto> DailyCollections { get; set; } = new();
}

/// <summary>
/// DTO for payment method breakdown
/// </summary>
public class PaymentMethodBreakdownDto
{
    public string PaymentMethod { get; set; } = string.Empty;

    public int Count { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal Percentage { get; set; }
}

/// <summary>
/// DTO for daily collection summary
/// </summary>
public class DailyCollectionDto
{
    public DateTime Date { get; set; }

    public int PaymentCount { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal CashAmount { get; set; }

    public decimal ChequeAmount { get; set; }

    public decimal OnlineAmount { get; set; }
}

#endregion