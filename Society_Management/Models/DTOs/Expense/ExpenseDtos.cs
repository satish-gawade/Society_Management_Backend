using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Expense;

#region Request DTOs

/// <summary>
/// DTO for creating a new expense
/// </summary>
public class CreateExpenseDto
{
    [Required]
    public Guid ExpenseCategoryId { get; set; }

    public Guid? VendorId { get; set; }

    [Required]
    [Range(0.01, 999999999.99)]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime ExpenseDate { get; set; }

    [StringLength(50)]
    public string PaymentMethod { get; set; } = string.Empty;

    [StringLength(100)]
    public string ReferenceNumber { get; set; } = string.Empty;

    [StringLength(500)]
    public string? InvoiceNumber { get; set; }

    public DateTime? InvoiceDate { get; set; }

    [StringLength(200)]
    public string? VendorName { get; set; }

    [StringLength(15)]
    public string? VendorPhone { get; set; }

    [StringLength(100)]
    public string? VendorEmail { get; set; }

    [Range(0, 100)]
    public decimal? TaxRate { get; set; }

    public decimal? TaxAmount { get; set; }

    [StringLength(50)]
    public string? TaxType { get; set; }

    [StringLength(50)]
    public string? TaxNumber { get; set; }

    [StringLength(100)]
    public string? Department { get; set; }

    [StringLength(100)]
    public string? BudgetCode { get; set; }

    public bool IsRecurring { get; set; } = false;

    [StringLength(20)]
    public string? RecurrencePattern { get; set; }

    public DateTime? NextRecurrenceDate { get; set; }

    [StringLength(20)]
    public string Priority { get; set; } = "Medium";

    public bool IsUrgent { get; set; } = false;

    public DateTime? DueDate { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [StringLength(500)]
    public string? Tags { get; set; }

    public bool RequiresApproval { get; set; } = true;
}

/// <summary>
/// DTO for updating an existing expense
/// </summary>
public class UpdateExpenseDto
{
    [Required]
    public Guid ExpenseId { get; set; }

    [Required]
    public Guid ExpenseCategoryId { get; set; }

    public Guid? VendorId { get; set; }

    [Required]
    [Range(0.01, 999999999.99)]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime ExpenseDate { get; set; }

    [StringLength(50)]
    public string PaymentMethod { get; set; } = string.Empty;

    [StringLength(100)]
    public string ReferenceNumber { get; set; } = string.Empty;

    [StringLength(500)]
    public string? InvoiceNumber { get; set; }

    public DateTime? InvoiceDate { get; set; }

    [StringLength(200)]
    public string? VendorName { get; set; }

    [StringLength(15)]
    public string? VendorPhone { get; set; }

    [StringLength(100)]
    public string? VendorEmail { get; set; }

    [Range(0, 100)]
    public decimal? TaxRate { get; set; }

    public decimal? TaxAmount { get; set; }

    [StringLength(50)]
    public string? TaxType { get; set; }

    [StringLength(50)]
    public string? TaxNumber { get; set; }

    [StringLength(100)]
    public string? Department { get; set; }

    [StringLength(100)]
    public string? BudgetCode { get; set; }

    public bool IsRecurring { get; set; } = false;

    [StringLength(20)]
    public string? RecurrencePattern { get; set; }

    public DateTime? NextRecurrenceDate { get; set; }

    [StringLength(20)]
    public string Priority { get; set; } = "Medium";

    public bool IsUrgent { get; set; } = false;

    public DateTime? DueDate { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [StringLength(500)]
    public string? Tags { get; set; }

    public bool RequiresApproval { get; set; } = true;
}

/// <summary>
/// DTO for expense approval/rejection
/// </summary>
public class ExpenseApprovalDto
{
    [Required]
    public Guid ExpenseId { get; set; }

    [Required]
    [StringLength(20)]
    public string Action { get; set; } = string.Empty; // Approve, Reject

    [StringLength(500)]
    public string? Notes { get; set; }

    public int ApprovalLevel { get; set; } = 1;

    [StringLength(100)]
    public string? ApprovalRole { get; set; }
}

/// <summary>
/// DTO for recording expense payments
/// </summary>
public class CreateExpensePaymentDto
{
    [Required]
    public Guid ExpenseId { get; set; }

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

    [StringLength(100)]
    public string? BankName { get; set; }

    [StringLength(50)]
    public string? AccountNumber { get; set; }

    [StringLength(20)]
    public string? TransactionId { get; set; }

    [StringLength(20)]
    public string? ChequeNumber { get; set; }

    public DateTime? ChequeDate { get; set; }

    [StringLength(100)]
    public string? ChequeBankName { get; set; }
}

/// <summary>
/// DTO for expense search and filtering
/// </summary>
public class ExpenseSearchDto
{
    public string? SearchTerm { get; set; }

    public Guid? ExpenseCategoryId { get; set; }

    public Guid? VendorId { get; set; }

    public string? Status { get; set; }

    public string? PaymentStatus { get; set; }

    public string? Priority { get; set; }

    public string? Department { get; set; }

    public decimal? MinAmount { get; set; }

    public decimal? MaxAmount { get; set; }

    public DateTime? ExpenseFromDate { get; set; }

    public DateTime? ExpenseToDate { get; set; }

    public DateTime? PaymentFromDate { get; set; }

    public DateTime? PaymentToDate { get; set; }

    public bool? RequiresApproval { get; set; }

    public bool? IsRecurring { get; set; }

    public bool? IsUrgent { get; set; }

    public bool? HasInvoice { get; set; }

    public bool? IsOverdue { get; set; }

    public Guid? CreatedBy { get; set; }

    public Guid? ApprovedBy { get; set; }

    [StringLength(50)]
    public string? SortBy { get; set; } = "ExpenseDate";

    public bool SortDescending { get; set; } = true;

    [Range(1, 1000)]
    public int PageSize { get; set; } = 20;

    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;
}

/// <summary>
/// DTO for bulk operations on expenses
/// </summary>
public class BulkExpenseOperationDto
{
    [Required]
    [MinLength(1)]
    public List<Guid> ExpenseIds { get; set; } = new();

    [Required]
    public string OperationType { get; set; } = string.Empty; // approve, reject, delete, update_status, update_priority

    public string? Status { get; set; }

    public string? Priority { get; set; }

    public string? Notes { get; set; }

    public string? Reason { get; set; }
}

/// <summary>
/// DTO for invoice file upload
/// </summary>
public class InvoiceUploadDto
{
    [Required]
    public Guid ExpenseId { get; set; }

    [Required]
    public IFormFile InvoiceFile { get; set; } = null!;

    public string? InvoiceNumber { get; set; }

    public DateTime? InvoiceDate { get; set; }

    public string? Description { get; set; }
}

/// <summary>
/// DTO for expense attachment upload
/// </summary>
public class ExpenseAttachmentUploadDto
{
    [Required]
    public Guid ExpenseId { get; set; }

    [Required]
    public IFormFile AttachmentFile { get; set; } = null!;

    [Required]
    [StringLength(100)]
    public string AttachmentType { get; set; } = string.Empty; // Invoice, Receipt, Quote, Contract, etc.

    [StringLength(500)]
    public string? Description { get; set; }
}

#endregion

#region Response DTOs

/// <summary>
/// DTO for expense details
/// </summary>
public class ExpenseDto
{
    public Guid ExpenseId { get; set; }

    public Guid SocietyId { get; set; }

    public Guid? ExpenseCategoryId { get; set; }

    public string? ExpenseCategoryName { get; set; }

    public string? ExpenseCategoryCode { get; set; }

    public Guid? VendorId { get; set; }

    public string? VendorName { get; set; }

    public string? VendorPhone { get; set; }

    public string? VendorEmail { get; set; }

    public decimal Amount { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime ExpenseDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public string PaymentMethod { get; set; } = string.Empty;

    public string ReferenceNumber { get; set; } = string.Empty;

    public string PaymentStatus { get; set; } = string.Empty;

    public decimal PaidAmount { get; set; }

    public DateTime? PaymentDate { get; set; }

    public string? InvoiceNumber { get; set; }

    public DateTime? InvoiceDate { get; set; }

    public string? InvoiceFileUrl { get; set; }

    public string? InvoiceFileName { get; set; }

    public string? InvoiceFileType { get; set; }

    public long? InvoiceFileSize { get; set; }

    public string? ReceiptFileUrl { get; set; }

    public string? ReceiptFileName { get; set; }

    public decimal? TaxRate { get; set; }

    public decimal? TaxAmount { get; set; }

    public string? TaxType { get; set; }

    public string? TaxNumber { get; set; }

    public bool RequiresApproval { get; set; }

    public Guid? ApprovedBy { get; set; }

    public string? ApprovedByName { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string? ApprovalNotes { get; set; }

    public string? RejectionReason { get; set; }

    public string? Department { get; set; }

    public string? BudgetCode { get; set; }

    public bool IsRecurring { get; set; }

    public string? RecurrencePattern { get; set; }

    public DateTime? NextRecurrenceDate { get; set; }

    public string Priority { get; set; } = string.Empty;

    public bool IsUrgent { get; set; }

    public DateTime? DueDate { get; set; }

    public bool IsOverdue { get; set; }

    public string? Notes { get; set; }

    public string? Tags { get; set; }

    public Guid? LedgerEntryId { get; set; }

    public bool IsLedgerPosted { get; set; }

    public DateTime? LedgerPostedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public string? CreatedByName { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public string? UpdatedByName { get; set; }

    public string? SocietyName { get; set; }

    public decimal OutstandingAmount { get; set; }

    public List<ExpenseApprovalDto> Approvals { get; set; } = new();

    public List<ExpenseAttachmentDto> Attachments { get; set; } = new();

    public List<ExpensePaymentDto> Payments { get; set; } = new();
}

/// <summary>
/// DTO for expense summary
/// </summary>
public class ExpenseSummaryDto
{
    public Guid ExpenseId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? ExpenseCategoryName { get; set; }

    public string? VendorName { get; set; }

    public decimal Amount { get; set; }

    public DateTime ExpenseDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public string PaymentStatus { get; set; } = string.Empty;

    public string Priority { get; set; } = string.Empty;

    public bool IsUrgent { get; set; }

    public bool IsOverdue { get; set; }

    public DateTime? DueDate { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal OutstandingAmount { get; set; }

    public bool HasInvoice { get; set; }
}

/// <summary>
/// DTO for expense approval details
/// </summary>
public class ExpenseApprovalDetailDto
{
    public Guid ExpenseApprovalId { get; set; }

    public Guid ExpenseId { get; set; }

    public Guid ApproverId { get; set; }

    public string? ApproverName { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public int ApprovalLevel { get; set; }

    public string? ApprovalRole { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO for expense attachment details
/// </summary>
public class ExpenseAttachmentDto
{
    public Guid ExpenseAttachmentId { get; set; }

    public Guid ExpenseId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FileUrl { get; set; } = string.Empty;

    public string? FileType { get; set; }

    public long? FileSize { get; set; }

    public string? AttachmentType { get; set; }

    public string? Description { get; set; }

    public DateTime UploadedAt { get; set; }

    public Guid? UploadedBy { get; set; }

    public string? UploadedByName { get; set; }
}

/// <summary>
/// DTO for expense payment details
/// </summary>
public class ExpensePaymentDto
{
    public Guid ExpensePaymentId { get; set; }

    public Guid ExpenseId { get; set; }

    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string? ReferenceNumber { get; set; }

    public string? Notes { get; set; }

    public string? ReceiptFileUrl { get; set; }

    public string? ReceiptFileName { get; set; }

    public string? BankName { get; set; }

    public string? AccountNumber { get; set; }

    public string? TransactionId { get; set; }

    public string? ChequeNumber { get; set; }

    public DateTime? ChequeDate { get; set; }

    public string? ChequeBankName { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime? ClearedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public string? CreatedByName { get; set; }
}

/// <summary>
/// DTO for expense response operations
/// </summary>
public class ExpenseResponseDto
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public ExpenseDto? Expense { get; set; }

    public List<ExpenseDto>? Expenses { get; set; }

    public List<ExpenseSummaryDto>? ExpenseSummaries { get; set; }

    public int TotalCount { get; set; }

    public int PageNumber { get; set; }

    public int PageSize { get; set; }

    public int TotalPages { get; set; }

    public bool HasNextPage { get; set; }

    public bool HasPreviousPage { get; set; }

    public ExpenseStatisticsDto? Statistics { get; set; }
}

/// <summary>
/// DTO for bulk operation results
/// </summary>
public class BulkExpenseResponseDto
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public int TotalRequested { get; set; }

    public int ProcessedSuccessfully { get; set; }

    public int Failed { get; set; }

    public List<BulkExpenseResultDto> Results { get; set; } = new();

    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// DTO for individual bulk operation result
/// </summary>
public class BulkExpenseResultDto
{
    public Guid ExpenseId { get; set; }

    public bool Success { get; set; }

    public string? ErrorMessage { get; set; }

    public string? ExpenseTitle { get; set; }
}

/// <summary>
/// DTO for expense statistics
/// </summary>
public class ExpenseStatisticsDto
{
    public int TotalExpenses { get; set; }

    public int PendingExpenses { get; set; }

    public int ApprovedExpenses { get; set; }

    public int RejectedExpenses { get; set; }

    public int PaidExpenses { get; set; }

    public int OverdueExpenses { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal OutstandingAmount { get; set; }

    public decimal MonthlyAverage { get; set; }

    public List<ExpenseCategoryBreakdownDto> CategoryBreakdown { get; set; } = new();

    public List<ExpenseVendorBreakdownDto> VendorBreakdown { get; set; } = new();

    public List<ExpenseMonthlyTrendDto> MonthlyTrend { get; set; } = new();

    public List<ExpensePriorityBreakdownDto> PriorityBreakdown { get; set; } = new();
}

/// <summary>
/// DTO for expense category breakdown
/// </summary>
public class ExpenseCategoryBreakdownDto
{
    public Guid? ExpenseCategoryId { get; set; }

    public string? CategoryName { get; set; }

    public int Count { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal Percentage { get; set; }
}

/// <summary>
/// DTO for expense vendor breakdown
/// </summary>
public class ExpenseVendorBreakdownDto
{
    public Guid? VendorId { get; set; }

    public string? VendorName { get; set; }

    public int Count { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal Percentage { get; set; }
}

/// <summary>
/// DTO for monthly expense trends
/// </summary>
public class ExpenseMonthlyTrendDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    public string MonthName { get; set; } = string.Empty;

    public int Count { get; set; }

    public decimal TotalAmount { get; set; }
}

/// <summary>
/// DTO for expense priority breakdown
/// </summary>
public class ExpensePriorityBreakdownDto
{
    public string Priority { get; set; } = string.Empty;

    public int Count { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal Percentage { get; set; }
}

/// <summary>
/// DTO for file upload response
/// </summary>
public class FileUploadResponseDto
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public string? FileUrl { get; set; }

    public string? FileName { get; set; }

    public string? FileType { get; set; }

    public long? FileSize { get; set; }

    public Guid? AttachmentId { get; set; }
}

#endregion