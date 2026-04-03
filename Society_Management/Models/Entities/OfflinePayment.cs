using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Represents an offline payment record (cash, cheque, bank transfer)
/// </summary>
[Table("OfflinePayment")]
public class OfflinePayment
{
    [Key]
    public Guid OfflinePaymentId { get; set; }

    [Required]
    public Guid BillId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [Column(TypeName = "decimal(12,2)")]
    public decimal Amount { get; set; }

    [Required]
    public DateTime PaymentDate { get; set; }

    [Required]
    [MaxLength(50)]
    public string PaymentMethod { get; set; } = string.Empty; // Cash, Cheque, BankTransfer, NEFT, RTGS, IMPS, UPI

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Completed"; // Completed, Pending, Voided, Bounced

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; } // Receipt number, transaction ID

    [MaxLength(500)]
    public string? Notes { get; set; }

    // Cheque Details
    [MaxLength(20)]
    public string? ChequeNumber { get; set; }

    public DateTime? ChequeDate { get; set; }

    [MaxLength(100)]
    public string? ChequeBankName { get; set; }

    [MaxLength(50)]
    public string? ChequeBranch { get; set; }

    [MaxLength(20)]
    public string? ChequeStatus { get; set; } // Pending, Cleared, Bounced

    public DateTime? ChequeClearedAt { get; set; }

    [MaxLength(200)]
    public string? BounceReason { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal? BounceCharges { get; set; }

    // Bank Transfer Details
    [MaxLength(100)]
    public string? BankName { get; set; }

    [MaxLength(50)]
    public string? AccountNumber { get; set; } // Last 4 digits for security

    [MaxLength(20)]
    public string? TransactionId { get; set; }

    [MaxLength(20)]
    public string? IfscCode { get; set; }

    // UPI Details
    [MaxLength(100)]
    public string? UpiId { get; set; }

    [MaxLength(100)]
    public string? UpiTransactionId { get; set; }

    // Payer Information (if different from unit owner)
    [MaxLength(100)]
    public string? PayerName { get; set; }

    [MaxLength(15)]
    public string? PayerPhone { get; set; }

    // Receipt Information
    public Guid? ReceiptId { get; set; }

    [MaxLength(50)]
    public string? ManualReceiptNumber { get; set; }

    // Ledger Integration
    public bool IsPostedToLedger { get; set; } = false;

    public Guid? LedgerEntryId { get; set; }

    public DateTime? LedgerPostedAt { get; set; }

    // Void Information
    public bool IsVoided { get; set; } = false;

    public DateTime? VoidedAt { get; set; }

    public Guid? VoidedBy { get; set; }

    [MaxLength(500)]
    public string? VoidReason { get; set; }

    public bool IsLedgerReversed { get; set; } = false;

    public Guid? ReversalLedgerEntryId { get; set; }

    // Audit Fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Batch Processing
    [MaxLength(50)]
    public string? BatchId { get; set; }

    // Navigation Properties
    public virtual Bill Bill { get; set; } = null!;

    public virtual Unit Unit { get; set; } = null!;

    public virtual Society Society { get; set; } = null!;

    public virtual Receipt? Receipt { get; set; }

    public virtual UnitLedger? LedgerEntry { get; set; }

    public virtual UnitLedger? ReversalLedgerEntry { get; set; }

    public virtual User? CreatedByUser { get; set; }

    public virtual User? UpdatedByUser { get; set; }

    public virtual User? VoidedByUser { get; set; }
}

/// <summary>
/// Represents cheque tracking information for offline payments
/// </summary>
[Table("ChequeTracking")]
public class ChequeTracking
{
    [Key]
    public Guid ChequeTrackingId { get; set; }

    [Required]
    public Guid OfflinePaymentId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(20)]
    public string ChequeNumber { get; set; } = string.Empty;

    [Required]
    public DateTime ChequeDate { get; set; }

    [Required]
    [Column(TypeName = "decimal(12,2)")]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(100)]
    public string BankName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Branch { get; set; }

    [MaxLength(20)]
    public string? IfscCode { get; set; }

    [MaxLength(50)]
    public string? AccountNumber { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Deposited"; // Deposited, InClearing, Cleared, Bounced, Cancelled

    public DateTime? DepositedAt { get; set; }

    public DateTime? ClearedAt { get; set; }

    public DateTime? BouncedAt { get; set; }

    [MaxLength(200)]
    public string? BounceReason { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal? BounceCharges { get; set; }

    public int BounceCount { get; set; } = 0;

    [MaxLength(100)]
    public string? DepositBankName { get; set; }

    [MaxLength(50)]
    public string? DepositAccountNumber { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    // Redeposit tracking
    public Guid? OriginalChequeTrackingId { get; set; }

    public bool IsRedeposit { get; set; } = false;

    // Audit Fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Navigation Properties
    public virtual OfflinePayment OfflinePayment { get; set; } = null!;

    public virtual Society Society { get; set; } = null!;

    public virtual User? CreatedByUser { get; set; }

    public virtual User? UpdatedByUser { get; set; }

    public virtual ChequeTracking? OriginalCheque { get; set; }

    public virtual ICollection<ChequeTracking> Redeposits { get; set; } = new List<ChequeTracking>();
}

/// <summary>
/// Represents daily collection summary for offline payments
/// </summary>
[Table("DailyCollectionSummary")]
public class DailyCollectionSummary
{
    [Key]
    public Guid SummaryId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    public DateTime CollectionDate { get; set; }

    public int CashCount { get; set; } = 0;

    [Column(TypeName = "decimal(14,2)")]
    public decimal CashAmount { get; set; } = 0;

    public int ChequeCount { get; set; } = 0;

    [Column(TypeName = "decimal(14,2)")]
    public decimal ChequeAmount { get; set; } = 0;

    public int BankTransferCount { get; set; } = 0;

    [Column(TypeName = "decimal(14,2)")]
    public decimal BankTransferAmount { get; set; } = 0;

    public int UpiCount { get; set; } = 0;

    [Column(TypeName = "decimal(14,2)")]
    public decimal UpiAmount { get; set; } = 0;

    public int OnlinePaymentCount { get; set; } = 0;

    [Column(TypeName = "decimal(14,2)")]
    public decimal OnlinePaymentAmount { get; set; } = 0;

    public int TotalCount { get; set; } = 0;

    [Column(TypeName = "decimal(14,2)")]
    public decimal TotalAmount { get; set; } = 0;

    public bool IsReconciled { get; set; } = false;

    public DateTime? ReconciledAt { get; set; }

    public Guid? ReconciledBy { get; set; }

    [MaxLength(500)]
    public string? ReconciliationNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation Properties
    public virtual Society Society { get; set; } = null!;

    public virtual User? ReconciledByUser { get; set; }
}