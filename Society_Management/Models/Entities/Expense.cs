using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Represents a society expense record with invoice management and vendor tracking
/// </summary>
[Table("Expense")]
public class Expense
{
    [Key]
    public Guid ExpenseId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    public Guid? ExpenseCategoryId { get; set; }

    public Guid? VendorId { get; set; }

    [Required]
    [Column(TypeName = "decimal(12,2)")]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime ExpenseDate { get; set; }

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected, Paid

    [MaxLength(50)]
    public string PaymentMethod { get; set; } = string.Empty; // Cash, Cheque, Online Transfer, UPI, Card

    [MaxLength(100)]
    public string ReferenceNumber { get; set; } = string.Empty; // Cheque number, transaction ID, etc.

    [MaxLength(50)]
    public string PaymentStatus { get; set; } = "Unpaid"; // Unpaid, Paid, Partially Paid

    [Column(TypeName = "decimal(12,2)")]
    public decimal PaidAmount { get; set; } = 0;

    public DateTime? PaymentDate { get; set; }

    // Invoice and Document Management
    [MaxLength(500)]
    public string? InvoiceNumber { get; set; }

    public DateTime? InvoiceDate { get; set; }

    [MaxLength(1000)]
    public string? InvoiceFileUrl { get; set; } // Blob storage URL

    [MaxLength(100)]
    public string? InvoiceFileName { get; set; }

    [MaxLength(20)]
    public string? InvoiceFileType { get; set; } // pdf, jpg, png, etc.

    public long? InvoiceFileSize { get; set; } // File size in bytes

    [MaxLength(1000)]
    public string? ReceiptFileUrl { get; set; } // Payment receipt URL

    [MaxLength(100)]
    public string? ReceiptFileName { get; set; }

    // Vendor Information (for quick access, duplicated from Vendor entity)
    [MaxLength(200)]
    public string? VendorName { get; set; }

    [MaxLength(15)]
    public string? VendorPhone { get; set; }

    [MaxLength(100)]
    public string? VendorEmail { get; set; }

    // Tax Information
    [Column(TypeName = "decimal(5,2)")]
    public decimal? TaxRate { get; set; } // Tax percentage

    [Column(TypeName = "decimal(10,2)")]
    public decimal? TaxAmount { get; set; }

    [MaxLength(50)]
    public string? TaxType { get; set; } // GST, VAT, etc.

    [MaxLength(50)]
    public string? TaxNumber { get; set; } // GST number, etc.

    // Approval Workflow
    public bool RequiresApproval { get; set; } = true;

    public Guid? ApprovedBy { get; set; }

    public DateTime? ApprovedAt { get; set; }

    [MaxLength(500)]
    public string? ApprovalNotes { get; set; }

    [MaxLength(500)]
    public string? RejectionReason { get; set; }

    // Budget and Department Information
    [MaxLength(100)]
    public string? Department { get; set; }

    [MaxLength(100)]
    public string? BudgetCode { get; set; }

    public bool IsRecurring { get; set; } = false;

    [MaxLength(20)]
    public string? RecurrencePattern { get; set; } // Monthly, Quarterly, Yearly

    public DateTime? NextRecurrenceDate { get; set; }

    // Priority and Urgency
    [MaxLength(20)]
    public string Priority { get; set; } = "Medium"; // Low, Medium, High, Critical

    public bool IsUrgent { get; set; } = false;

    public DateTime? DueDate { get; set; }

    // Additional Information
    [MaxLength(1000)]
    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? Tags { get; set; } // Comma-separated tags for categorization

    // Integration with Ledger
    public Guid? LedgerEntryId { get; set; } // Link to UnitLedger entry if applicable

    public bool IsLedgerPosted { get; set; } = false;

    public DateTime? LedgerPostedAt { get; set; }

    // Audit Fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Soft Delete
    public bool IsDeleted { get; set; } = false;

    public DateTime? DeletedAt { get; set; }

    public Guid? DeletedBy { get; set; }

    // Navigation Properties
    public virtual Society Society { get; set; } = null!;

    public virtual ExpenseCategory? ExpenseCategory { get; set; }

    public virtual Vendor? Vendor { get; set; }

    public virtual User? CreatedByUser { get; set; }

    public virtual User? UpdatedByUser { get; set; }

    public virtual User? ApprovedByUser { get; set; }

    public virtual User? DeletedByUser { get; set; }

    public virtual UnitLedger? LedgerEntry { get; set; }

    // Collection Navigation Properties
    public virtual ICollection<ExpenseApproval> ExpenseApprovals { get; set; } = new List<ExpenseApproval>();

    public virtual ICollection<ExpenseAttachment> ExpenseAttachments { get; set; } = new List<ExpenseAttachment>();

    public virtual ICollection<ExpensePayment> ExpensePayments { get; set; } = new List<ExpensePayment>();
}

/// <summary>
/// Represents expense approval workflow tracking
/// </summary>
[Table("ExpenseApproval")]
public class ExpenseApproval
{
    [Key]
    public Guid ExpenseApprovalId { get; set; }

    [Required]
    public Guid ExpenseId { get; set; }

    [Required]
    public Guid ApproverId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime? ReviewedAt { get; set; }

    [Required]
    public int ApprovalLevel { get; set; } // 1, 2, 3, etc. for multi-level approval

    [MaxLength(100)]
    public string? ApprovalRole { get; set; } // Manager, Admin, Finance, etc.

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public virtual Expense Expense { get; set; } = null!;

    public virtual User Approver { get; set; } = null!;
}

/// <summary>
/// Represents additional attachments for expenses (beyond invoice)
/// </summary>
[Table("ExpenseAttachment")]
public class ExpenseAttachment
{
    [Key]
    public Guid ExpenseAttachmentId { get; set; }

    [Required]
    public Guid ExpenseId { get; set; }

    [Required]
    [MaxLength(200)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string FileUrl { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? FileType { get; set; }

    public long? FileSize { get; set; }

    [MaxLength(100)]
    public string? AttachmentType { get; set; } // Invoice, Receipt, Quote, Contract, etc.

    [MaxLength(500)]
    public string? Description { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Guid? UploadedBy { get; set; }

    // Navigation Properties
    public virtual Expense Expense { get; set; } = null!;

    public virtual User? UploadedByUser { get; set; }
}

/// <summary>
/// Represents payment records for expenses
/// </summary>
[Table("ExpensePayment")]
public class ExpensePayment
{
    [Key]
    public Guid ExpensePaymentId { get; set; }

    [Required]
    public Guid ExpenseId { get; set; }

    [Required]
    [Column(TypeName = "decimal(12,2)")]
    public decimal Amount { get; set; }

    [Required]
    public DateTime PaymentDate { get; set; }

    [Required]
    [MaxLength(50)]
    public string PaymentMethod { get; set; } = string.Empty; // Cash, Cheque, Online Transfer, UPI, Card

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [MaxLength(1000)]
    public string? ReceiptFileUrl { get; set; }

    [MaxLength(100)]
    public string? ReceiptFileName { get; set; }

    // Bank/Transaction Details
    [MaxLength(100)]
    public string? BankName { get; set; }

    [MaxLength(50)]
    public string? AccountNumber { get; set; } // Last 4 digits for security

    [MaxLength(20)]
    public string? TransactionId { get; set; }

    // Cheque Details
    [MaxLength(20)]
    public string? ChequeNumber { get; set; }

    public DateTime? ChequeDate { get; set; }

    [MaxLength(100)]
    public string? ChequeBankName { get; set; }

    // Status Tracking
    [MaxLength(20)]
    public string Status { get; set; } = "Pending"; // Pending, Cleared, Bounced, Cancelled

    public DateTime? ClearedAt { get; set; }

    // Audit Fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Navigation Properties
    public virtual Expense Expense { get; set; } = null!;

    public virtual User? CreatedByUser { get; set; }

    public virtual User? UpdatedByUser { get; set; }
}