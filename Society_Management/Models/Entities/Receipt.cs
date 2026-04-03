using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

/// <summary>
/// Entity representing a payment receipt
/// </summary>
[Table("Receipts")]
public class Receipt
{
    /// <summary>
    /// Primary key
    /// </summary>
    [Key]
    public Guid ReceiptId { get; set; }

    /// <summary>
    /// Unique receipt number
    /// </summary>
    [Required]
    [StringLength(50)]
    public string ReceiptNumber { get; set; } = string.Empty;

    /// <summary>
    /// Payment ID this receipt is for
    /// </summary>
    [Required]
    public Guid PaymentId { get; set; }

    /// <summary>
    /// Bill ID this receipt is for
    /// </summary>
    [Required]
    public Guid BillId { get; set; }

    /// <summary>
    /// Society ID
    /// </summary>
    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// User ID (payer)
    /// </summary>
    [Required]
    public Guid UserId { get; set; }

    /// <summary>
    /// Unit ID
    /// </summary>
    [Required]
    public Guid UnitId { get; set; }

    /// <summary>
    /// When the receipt was generated
    /// </summary>
    [Required]
    public DateTime GeneratedAt { get; set; }

    /// <summary>
    /// Receipt status (Generated, Sent, Failed, etc.)
    /// </summary>
    [Required]
    [StringLength(30)]
    public string Status { get; set; } = "Generated";

    /// <summary>
    /// PDF file URL in blob storage
    /// </summary>
    [StringLength(1000)]
    public string? PdfUrl { get; set; }

    /// <summary>
    /// PDF file name
    /// </summary>
    [StringLength(200)]
    public string? PdfFileName { get; set; }

    /// <summary>
    /// PDF file size in bytes
    /// </summary>
    public long? PdfFileSize { get; set; }

    /// <summary>
    /// PDF generation date
    /// </summary>
    public DateTime? PdfGeneratedAt { get; set; }

    /// <summary>
    /// Whether receipt email was sent
    /// </summary>
    public bool EmailSent { get; set; } = false;

    /// <summary>
    /// Whether receipt SMS was sent
    /// </summary>
    public bool SmsSent { get; set; } = false;

    /// <summary>
    /// When receipt email was sent
    /// </summary>
    public DateTime? EmailSentAt { get; set; }

    /// <summary>
    /// When receipt SMS was sent
    /// </summary>
    public DateTime? SmsSentAt { get; set; }

    /// <summary>
    /// Email delivery status
    /// </summary>
    [StringLength(30)]
    public string? EmailStatus { get; set; }

    /// <summary>
    /// SMS delivery status
    /// </summary>
    [StringLength(30)]
    public string? SmsStatus { get; set; }

    /// <summary>
    /// Additional notes
    /// </summary>
    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>
    /// Template used for generation
    /// </summary>
    [StringLength(50)]
    public string? TemplateName { get; set; }

    /// <summary>
    /// Receipt metadata (JSON)
    /// </summary>
    [Column(TypeName = "nvarchar(max)")]
    public string? Metadata { get; set; }

    /// <summary>
    /// Error message if generation failed
    /// </summary>
    [StringLength(1000)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Number of generation attempts
    /// </summary>
    public int GenerationAttempts { get; set; } = 0;

    /// <summary>
    /// Who generated the receipt
    /// </summary>
    public Guid? GeneratedBy { get; set; }

    /// <summary>
    /// Creation timestamp
    /// </summary>
    [Required]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Last update timestamp
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Whether the receipt is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    // Navigation properties
    /// <summary>
    /// Payment this receipt is for
    /// </summary>
    [ForeignKey(nameof(PaymentId))]
    public virtual Payment Payment { get; set; } = null!;

    /// <summary>
    /// Bill this receipt is for
    /// </summary>
    [ForeignKey(nameof(BillId))]
    public virtual Bill Bill { get; set; } = null!;

    /// <summary>
    /// Society this receipt belongs to
    /// </summary>
    [ForeignKey(nameof(SocietyId))]
    public virtual Society Society { get; set; } = null!;

    /// <summary>
    /// User (payer) this receipt is for
    /// </summary>
    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;

    /// <summary>
    /// Unit this receipt is for
    /// </summary>
    [ForeignKey(nameof(UnitId))]
    public virtual Unit Unit { get; set; } = null!;

    /// <summary>
    /// User who generated the receipt
    /// </summary>
    [ForeignKey(nameof(GeneratedBy))]
    public virtual User? GeneratedByUser { get; set; }

    /// <summary>
    /// Receipt delivery attempts
    /// </summary>
    public virtual ICollection<ReceiptDeliveryAttempt> DeliveryAttempts { get; set; } = new List<ReceiptDeliveryAttempt>();
}

/// <summary>
/// Entity representing receipt delivery attempts (email/SMS)
/// </summary>
[Table("ReceiptDeliveryAttempts")]
public class ReceiptDeliveryAttempt
{
    /// <summary>
    /// Primary key
    /// </summary>
    [Key]
    public Guid DeliveryAttemptId { get; set; }

    /// <summary>
    /// Receipt ID
    /// </summary>
    [Required]
    public Guid ReceiptId { get; set; }

    /// <summary>
    /// Delivery method (Email, SMS)
    /// </summary>
    [Required]
    [StringLength(20)]
    public string DeliveryMethod { get; set; } = string.Empty;

    /// <summary>
    /// Recipient address (email or mobile)
    /// </summary>
    [Required]
    [StringLength(200)]
    public string RecipientAddress { get; set; } = string.Empty;

    /// <summary>
    /// Attempt timestamp
    /// </summary>
    [Required]
    public DateTime AttemptedAt { get; set; }

    /// <summary>
    /// Whether delivery was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Delivery status
    /// </summary>
    [StringLength(50)]
    public string? Status { get; set; }

    /// <summary>
    /// Error message if delivery failed
    /// </summary>
    [StringLength(1000)]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Provider response (JSON)
    /// </summary>
    [Column(TypeName = "nvarchar(max)")]
    public string? ProviderResponse { get; set; }

    /// <summary>
    /// Delivery confirmed timestamp
    /// </summary>
    public DateTime? DeliveredAt { get; set; }

    /// <summary>
    /// Navigation property
    /// </summary>
    [ForeignKey(nameof(ReceiptId))]
    public virtual Receipt Receipt { get; set; } = null!;
}

/// <summary>
/// Entity for receipt template configuration per society
/// </summary>
[Table("ReceiptTemplateConfigurations")]
public class ReceiptTemplateConfiguration
{
    /// <summary>
    /// Primary key
    /// </summary>
    [Key]
    public Guid ConfigurationId { get; set; }

    /// <summary>
    /// Society ID
    /// </summary>
    [Required]
    public Guid SocietyId { get; set; }

    /// <summary>
    /// Template name
    /// </summary>
    [Required]
    [StringLength(50)]
    public string TemplateName { get; set; } = "Default";

    /// <summary>
    /// Whether this is the default template for the society
    /// </summary>
    public bool IsDefault { get; set; } = true;

    /// <summary>
    /// Company/Society logo URL
    /// </summary>
    [StringLength(1000)]
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Company name to display
    /// </summary>
    [StringLength(200)]
    public string? CompanyName { get; set; }

    /// <summary>
    /// Company address
    /// </summary>
    [StringLength(500)]
    public string? CompanyAddress { get; set; }

    /// <summary>
    /// Company phone
    /// </summary>
    [StringLength(20)]
    public string? CompanyPhone { get; set; }

    /// <summary>
    /// Company email
    /// </summary>
    [StringLength(100)]
    public string? CompanyEmail { get; set; }

    /// <summary>
    /// Company website
    /// </summary>
    [StringLength(200)]
    public string? CompanyWebsite { get; set; }

    /// <summary>
    /// Header color (hex code)
    /// </summary>
    [StringLength(10)]
    public string HeaderColor { get; set; } = "#2563eb";

    /// <summary>
    /// Accent color (hex code)
    /// </summary>
    [StringLength(10)]
    public string AccentColor { get; set; } = "#1e40af";

    /// <summary>
    /// Footer text
    /// </summary>
    [StringLength(500)]
    public string? FooterText { get; set; }

    /// <summary>
    /// Whether to include bill details
    /// </summary>
    public bool IncludeBillDetails { get; set; } = true;

    /// <summary>
    /// Whether to include payment breakdown
    /// </summary>
    public bool IncludePaymentBreakdown { get; set; } = true;

    /// <summary>
    /// Whether to include QR code
    /// </summary>
    public bool IncludeQrCode { get; set; } = false;

    /// <summary>
    /// Custom CSS styles (JSON)
    /// </summary>
    [Column(TypeName = "nvarchar(max)")]
    public string? CustomStyles { get; set; }

    /// <summary>
    /// Custom fields configuration (JSON)
    /// </summary>
    [Column(TypeName = "nvarchar(max)")]
    public string? CustomFields { get; set; }

    /// <summary>
    /// Whether template is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Who created the template
    /// </summary>
    public Guid? CreatedBy { get; set; }

    /// <summary>
    /// Who last updated the template
    /// </summary>
    public Guid? UpdatedBy { get; set; }

    /// <summary>
    /// Creation timestamp
    /// </summary>
    [Required]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Last update timestamp
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    /// <summary>
    /// Society this template belongs to
    /// </summary>
    [ForeignKey(nameof(SocietyId))]
    public virtual Society Society { get; set; } = null!;

    /// <summary>
    /// User who created the template
    /// </summary>
    [ForeignKey(nameof(CreatedBy))]
    public virtual User? CreatedByUser { get; set; }

    /// <summary>
    /// User who last updated the template
    /// </summary>
    [ForeignKey(nameof(UpdatedBy))]
    public virtual User? UpdatedByUser { get; set; }
}