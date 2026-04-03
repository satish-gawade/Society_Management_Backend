using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("Payment")]
public class Payment
{
    [Key]
    public Guid PaymentId { get; set; }

    // Legacy fields for backward compatibility
    public Guid? BillId { get; set; }

    [MaxLength(100)]
    public string? TxnId { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal? Amount { get; set; }

    public byte Status { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // New Payment Intent fields
    [MaxLength(100)]
    public string? PaymentIntentId { get; set; }

    [MaxLength(200)]
    public string? GatewayTransactionId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    [MaxLength(10)]
    public string Currency { get; set; } = "INR";

    [MaxLength(50)]
    public string? PaymentMethod { get; set; }

    [MaxLength(30)]
    public string? PaymentStatus { get; set; } // New status field to avoid confusion with byte Status

    [MaxLength(50)]
    public string? GatewayName { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    // Customer Information
    [MaxLength(100)]
    public string? CustomerName { get; set; }

    [MaxLength(100)]
    public string? CustomerEmail { get; set; }

    [MaxLength(15)]
    public string? CustomerPhone { get; set; }

    // Payment Method Specific Data
    [MaxLength(100)]
    public string? UpiId { get; set; }

    [MaxLength(20)]
    public string? BankCode { get; set; }

    [MaxLength(100)]
    public string? CardLastFour { get; set; }

    [MaxLength(50)]
    public string? CardType { get; set; }

    // Gateway Response
    [Column(TypeName = "nvarchar(max)")]
    public string? GatewayResponse { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? GatewayMetadata { get; set; }

    [MaxLength(500)]
    public string? FailureReason { get; set; }

    // URLs
    [MaxLength(1000)]
    public string? RedirectUrl { get; set; }

    [MaxLength(1000)]
    public string? SuccessUrl { get; set; }

    [MaxLength(1000)]
    public string? FailureUrl { get; set; }

    [MaxLength(1000)]
    public string? CancelUrl { get; set; }

    // UPI Specific
    [MaxLength(1000)]
    public string? UpiDeepLink { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? UpiQrCode { get; set; }

    // Timestamps
    public DateTime? ProcessedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime? FailedAt { get; set; }

    public DateTime ExpiryTime { get; set; } = DateTime.UtcNow.AddMinutes(30);

    public DateTime? UpdatedAt { get; set; }

    // Audit
    public Guid? CreatedBy { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Additional Metadata
    [Column(TypeName = "nvarchar(max)")]
    public string? AdditionalData { get; set; }

    // Refund Information
    [Column(TypeName = "decimal(18,2)")]
    public decimal? RefundedAmount { get; set; }

    [MaxLength(100)]
    public string? RefundTransactionId { get; set; }

    public DateTime? RefundedAt { get; set; }

    [MaxLength(500)]
    public string? RefundReason { get; set; }

    // Navigation properties
    [ForeignKey("BillId")]
    public virtual Bill? Bill { get; set; }

    public virtual User? User { get; set; }
    public virtual User? CreatedByUser { get; set; }
    public virtual User? UpdatedByUser { get; set; }

    // Related Collections
    public virtual ICollection<PaymentStatusHistory> PaymentStatusHistories { get; set; } = new List<PaymentStatusHistory>();
}

public class PaymentStatusHistory
{
    [Key]
    public Guid PaymentStatusHistoryId { get; set; }

    [Required]
    public Guid PaymentId { get; set; }

    [Required]
    [MaxLength(30)]
    public string FromStatus { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string ToStatus { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? StatusReason { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? GatewayResponse { get; set; }

    [Required]
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public Guid? ChangedBy { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    // Navigation Properties
    public virtual Payment Payment { get; set; } = null!;
    public virtual User? ChangedByUser { get; set; }
}

public class PaymentConfiguration
{
    [Key]
    public Guid ConfigurationId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [MaxLength(50)]
    public string GatewayName { get; set; } = string.Empty;

    [Required]
    public bool IsEnabled { get; set; }

    [Required]
    public bool IsTestMode { get; set; }

    // Gateway Keys (encrypted)
    [Required]
    [MaxLength(500)]
    public string MerchantId { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string ApiKey { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? SecretKey { get; set; }

    [MaxLength(500)]
    public string? WebhookSecret { get; set; }

    // Supported Payment Methods
    public bool SupportsUpi { get; set; }
    public bool SupportsCards { get; set; }
    public bool SupportsNetBanking { get; set; }
    public bool SupportsWallets { get; set; }

    // Limits
    [Column(TypeName = "decimal(18,2)")]
    public decimal MinAmount { get; set; } = 1;

    [Column(TypeName = "decimal(18,2)")]
    public decimal MaxAmount { get; set; } = 100000;

    [Column(TypeName = "decimal(18,2)")]
    public decimal DailyLimit { get; set; } = 500000;

    // URLs
    [Required]
    [MaxLength(500)]
    public string CallbackUrl { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string WebhookUrl { get; set; } = string.Empty;

    // Additional Configuration
    [Column(TypeName = "nvarchar(max)")]
    public string? AdditionalSettings { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Navigation Properties
    public virtual Society Society { get; set; } = null!;
    public virtual User? CreatedByUser { get; set; }
    public virtual User? UpdatedByUser { get; set; }
}