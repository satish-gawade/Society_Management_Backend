using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Represents a ledger entry for unit-wise financial tracking
/// </summary>
[Table("UnitLedger")]
public class UnitLedger
{
    [Key]
    public Guid LedgerId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(50)]
    public string TransactionType { get; set; } = string.Empty; // Bill, Payment, LateFee, Adjustment, Manual

    [Required]
    [MaxLength(20)]
    public string EntryType { get; set; } = string.Empty; // Debit, Credit

    [Required]
    [Column(TypeName = "decimal(12,2)")]
    public decimal Amount { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal RunningBalance { get; set; }

    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Mode { get; set; } = string.Empty; // Auto, Manual

    // Reference IDs for linking to source transactions
    public Guid? BillId { get; set; }
    public Guid? PaymentId { get; set; }
    public Guid? LateFeeHistoryId { get; set; }
    public Guid? AdjustmentId { get; set; }
    public Guid? ExpenseCategoryId { get; set; }

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; } // Bill number, payment reference, etc.

    [MaxLength(1000)]
    public string? Notes { get; set; }

    [MaxLength(100)]
    public string? CreatedByName { get; set; } // For manual entries

    public DateTime TransactionDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public bool IsReversed { get; set; } = false;

    public Guid? ReversalLedgerId { get; set; } // Points to reversal entry

    [MaxLength(200)]
    public string? ReversalReason { get; set; }

    // Navigation Properties
    public virtual Unit Unit { get; set; } = null!;
    public virtual Society Society { get; set; } = null!;
    public virtual Bill? Bill { get; set; }
    public virtual Payment? Payment { get; set; }
    public virtual LateFeeHistory? LateFeeHistory { get; set; }
    public virtual ExpenseCategory? ExpenseCategory { get; set; }
    public virtual User? CreatedByUser { get; set; }
    public virtual User? UpdatedByUser { get; set; }
    public virtual UnitLedger? ReversalEntry { get; set; }
}

/// <summary>
/// Represents manual adjustments in unit ledger
/// </summary>
[Table("UnitLedgerAdjustment")]
public class UnitLedgerAdjustment
{
    [Key]
    public Guid AdjustmentId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(20)]
    public string AdjustmentType { get; set; } = string.Empty; // Debit, Credit

    [Required]
    [Column(TypeName = "decimal(12,2)")]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(200)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(100)]
    public string? ApprovalRequired { get; set; }

    [MaxLength(100)]
    public string? ApprovedBy { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public DateTime AdjustmentDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    public Guid CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    [MaxLength(50)]
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected

    // Navigation Properties
    public virtual Unit Unit { get; set; } = null!;
    public virtual Society Society { get; set; } = null!;
    public virtual User CreatedByUser { get; set; } = null!;
    public virtual User? UpdatedByUser { get; set; }
}

/// <summary>
/// Stores ledger balance snapshots for performance
/// </summary>
[Table("UnitLedgerBalance")]
public class UnitLedgerBalance
{
    [Key]
    public Guid BalanceId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal CurrentBalance { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal TotalDebits { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal TotalCredits { get; set; }

    public int TotalTransactions { get; set; }

    public DateTime LastTransactionDate { get; set; }

    public DateTime LastCalculatedAt { get; set; } = DateTime.UtcNow;

    public Guid LastLedgerId { get; set; } // Last processed ledger entry

    // Navigation Properties
    public virtual Unit Unit { get; set; } = null!;
    public virtual Society Society { get; set; } = null!;
    public virtual UnitLedger LastLedgerEntry { get; set; } = null!;
}

/// <summary>
/// Tracks ledger recalculation history for audit
/// </summary>
[Table("UnitLedgerRecalculation")]
public class UnitLedgerRecalculation
{
    [Key]
    public Guid RecalculationId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal PreviousBalance { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal NewBalance { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal Variance { get; set; }

    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(50)]
    public string TriggerType { get; set; } = string.Empty; // Manual, Scheduled, ErrorCorrection

    public int AffectedTransactions { get; set; }

    public DateTime RecalculatedAt { get; set; } = DateTime.UtcNow;

    public Guid RecalculatedBy { get; set; }

    // Navigation Properties
    public virtual Unit Unit { get; set; } = null!;
    public virtual Society Society { get; set; } = null!;
    public virtual User RecalculatedByUser { get; set; } = null!;
}