using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Receipt;

/// <summary>
/// DTO for receipt generation request
/// </summary>
public class GenerateReceiptDto
{
    /// <summary>
    /// Payment ID for which to generate receipt
    /// </summary>
    [Required]
    public Guid PaymentId { get; set; }

    /// <summary>
    /// Whether to force regenerate receipt if it already exists
    /// </summary>
    public bool ForceRegenerate { get; set; } = false;

    /// <summary>
    /// Custom receipt number (if not provided, will be auto-generated)
    /// </summary>
    [StringLength(50)]
    public string? CustomReceiptNumber { get; set; }

    /// <summary>
    /// Additional notes to include in receipt
    /// </summary>
    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>
    /// Whether to send receipt via email
    /// </summary>
    public bool SendEmail { get; set; } = true;

    /// <summary>
    /// Whether to send receipt via SMS
    /// </summary>
    public bool SendSms { get; set; } = false;
}

/// <summary>
/// DTO for receipt information
/// </summary>
public class ReceiptDto
{
    public Guid ReceiptId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public Guid PaymentId { get; set; }
    public Guid BillId { get; set; }
    public Guid SocietyId { get; set; }
    public Guid UserId { get; set; }
    public Guid UnitId { get; set; }
    public DateTime GeneratedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PdfUrl { get; set; } = string.Empty;
    public string PdfFileName { get; set; } = string.Empty;
    public long? PdfFileSize { get; set; }
    public bool EmailSent { get; set; }
    public bool SmsSent { get; set; }
    public DateTime? EmailSentAt { get; set; }
    public DateTime? SmsSentAt { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties data
    public string SocietyName { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string UserMobile { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal PaymentAmount { get; set; }
    public string BillDescription { get; set; } = string.Empty;
    public string FormattedAddress { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;

    // Receipt details
    public ReceiptDetailsDto? ReceiptDetails { get; set; }
}

/// <summary>
/// DTO for detailed receipt information
/// </summary>
public class ReceiptDetailsDto
{
    public string ReceiptNumber { get; set; } = string.Empty;
    public DateTime ReceiptDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string GatewayTransactionId { get; set; } = string.Empty;
    public decimal AmountPaid { get; set; }
    public string Currency { get; set; } = string.Empty;
    
    // Payer information
    public string PayerName { get; set; } = string.Empty;
    public string PayerEmail { get; set; } = string.Empty;
    public string PayerMobile { get; set; } = string.Empty;
    
    // Property information
    public string SocietyName { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string WingName { get; set; } = string.Empty;
    public string FullAddress { get; set; } = string.Empty;
    
    // Bill information
    public string BillNumber { get; set; } = string.Empty;
    public DateTime BillDate { get; set; }
    public DateTime BillDueDate { get; set; }
    public string BillType { get; set; } = string.Empty;
    public string BillDescription { get; set; } = string.Empty;
    public decimal BillAmount { get; set; }
    public decimal? LateFeeAmount { get; set; }
    public decimal TotalBillAmount { get; set; }
    
    // Payment breakdown
    public List<PaymentBreakdownItemDto> PaymentBreakdown { get; set; } = new();
}

/// <summary>
/// DTO for payment breakdown items
/// </summary>
public class PaymentBreakdownItemDto
{
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty; // MaintenanceFee, LateFee, etc.
}

/// <summary>
/// DTO for receipt search parameters
/// </summary>
public class ReceiptSearchDto
{
    public Guid? SocietyId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? UnitId { get; set; }
    public Guid? PaymentId { get; set; }
    public string? ReceiptNumber { get; set; }
    public string? Status { get; set; }
    public string? PaymentMethod { get; set; }
    public DateTime? GeneratedAfter { get; set; }
    public DateTime? GeneratedBefore { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public bool? EmailSent { get; set; }
    public bool? SmsSent { get; set; }
    public string SortBy { get; set; } = "GeneratedAt";
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// DTO for bulk receipt generation
/// </summary>
public class BulkReceiptGenerationDto
{
    /// <summary>
    /// Payment IDs for which to generate receipts
    /// </summary>
    [Required]
    public List<Guid> PaymentIds { get; set; } = new();

    /// <summary>
    /// Whether to force regenerate receipts if they already exist
    /// </summary>
    public bool ForceRegenerate { get; set; } = false;

    /// <summary>
    /// Whether to send receipts via email
    /// </summary>
    public bool SendEmail { get; set; } = true;

    /// <summary>
    /// Whether to send receipts via SMS
    /// </summary>
    public bool SendSms { get; set; } = false;

    /// <summary>
    /// Whether to continue processing other receipts if one fails
    /// </summary>
    public bool ContinueOnError { get; set; } = true;

    /// <summary>
    /// Maximum number of receipts to process in parallel
    /// </summary>
    public int MaxConcurrency { get; set; } = 5;
}

/// <summary>
/// DTO for receipt response
/// </summary>
public class ReceiptResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public ReceiptDto? Receipt { get; set; }
    public List<ReceiptDto>? Receipts { get; set; }
    public int? Page { get; set; }
    public int? PageSize { get; set; }
    public int? TotalRecords { get; set; }
    public int? TotalPages { get; set; }
    public string? ErrorCode { get; set; }
    public List<string>? ValidationErrors { get; set; }
}

/// <summary>
/// DTO for bulk receipt generation response
/// </summary>
public class BulkReceiptResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalRequested { get; set; }
    public int GeneratedSuccessfully { get; set; }
    public int Failed { get; set; }
    public int Skipped { get; set; }
    public TimeSpan TotalProcessingTime { get; set; }
    public List<BulkReceiptResultDto> Results { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// DTO for individual bulk receipt result
/// </summary>
public class BulkReceiptResultDto
{
    public Guid PaymentId { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public ReceiptDto? Receipt { get; set; }
    public string? ErrorDetails { get; set; }
}

/// <summary>
/// DTO for receipt download information
/// </summary>
public class ReceiptDownloadDto
{
    public Guid ReceiptId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
    public string DownloadUrl { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public long FileSizeBytes { get; set; }
}

/// <summary>
/// DTO for receipt statistics
/// </summary>
public class ReceiptStatsDto
{
    public int TotalReceipts { get; set; }
    public int ReceiptsThisMonth { get; set; }
    public int ReceiptsThisYear { get; set; }
    public decimal TotalReceiptAmount { get; set; }
    public decimal AmountThisMonth { get; set; }
    public decimal AmountThisYear { get; set; }
    public Dictionary<string, int> ReceiptsByPaymentMethod { get; set; } = new();
    public Dictionary<string, int> ReceiptsByStatus { get; set; } = new();
    public Dictionary<string, decimal> AmountByPaymentMethod { get; set; } = new();
    public List<ReceiptDto> RecentReceipts { get; set; } = new();
    public List<ReceiptDto> LargestReceipts { get; set; } = new();
    public int EmailsSent { get; set; }
    public int SmssSent { get; set; }
    public double EmailDeliveryRate { get; set; }
    public double SmsDeliveryRate { get; set; }
}

/// <summary>
/// DTO for receipt email/SMS sending
/// </summary>
public class SendReceiptDto
{
    /// <summary>
    /// Receipt ID to send
    /// </summary>
    [Required]
    public Guid ReceiptId { get; set; }

    /// <summary>
    /// Whether to send via email
    /// </summary>
    public bool SendEmail { get; set; } = true;

    /// <summary>
    /// Whether to send via SMS
    /// </summary>
    public bool SendSms { get; set; } = false;

    /// <summary>
    /// Custom email address (if different from payment user's email)
    /// </summary>
    [EmailAddress]
    public string? CustomEmail { get; set; }

    /// <summary>
    /// Custom mobile number (if different from payment user's mobile)
    /// </summary>
    [Phone]
    public string? CustomMobile { get; set; }

    /// <summary>
    /// Custom message to include
    /// </summary>
    [StringLength(500)]
    public string? CustomMessage { get; set; }
}

/// <summary>
/// DTO for receipt template configuration
/// </summary>
public class ReceiptTemplateDto
{
    public string TemplateName { get; set; } = "Default";
    public string LogoUrl { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string CompanyAddress { get; set; } = string.Empty;
    public string CompanyPhone { get; set; } = string.Empty;
    public string CompanyEmail { get; set; } = string.Empty;
    public string CompanyWebsite { get; set; } = string.Empty;
    public string HeaderColor { get; set; } = "#2563eb";
    public string AccentColor { get; set; } = "#1e40af";
    public string FooterText { get; set; } = "Thank you for your payment!";
    public bool IncludeBillDetails { get; set; } = true;
    public bool IncludePaymentBreakdown { get; set; } = true;
    public bool IncludeQrCode { get; set; } = false;
    public Dictionary<string, string> CustomFields { get; set; } = new();
}