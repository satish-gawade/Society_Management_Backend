using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Payment;

public class PaymentIntentRequestDto
{
    [Required]
    public Guid BillId { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    public decimal Amount { get; set; }

    [Required]
    public string PaymentMethod { get; set; } = string.Empty; // UPI, Card, NetBanking, Wallet

    public string? Currency { get; set; } = "INR";

    public string? Description { get; set; }

    // UPI specific fields
    public string? UpiId { get; set; } // For UPI payments

    // Card specific fields
    public bool? SaveCard { get; set; } // For saving card for future use

    // NetBanking specific fields
    public string? BankCode { get; set; } // Bank selection for NetBanking

    // Customer information
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;

    // Additional metadata
    public Dictionary<string, string>? Metadata { get; set; }

    // Return URLs
    public string? SuccessUrl { get; set; }
    public string? FailureUrl { get; set; }
    public string? CancelUrl { get; set; }
}

public class PaymentIntentResponseDto
{
    public bool IsSuccess { get; set; } = true;
    public string? ErrorMessage { get; set; }
    
    // Payment Intent Details
    public string PaymentIntentId { get; set; } = string.Empty;
    public string GatewayTransactionId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public string Status { get; set; } = string.Empty; // Created, Pending, Processing, Success, Failed, Cancelled
    
    // Payment Method Specific Response
    public PaymentMethodResponseDto PaymentMethodResponse { get; set; } = new();
    
    // Gateway Response
    public string? GatewayResponse { get; set; }
    public DateTime ExpiryTime { get; set; }
    
    // URLs and Actions
    public string? RedirectUrl { get; set; }
    public string? QrCode { get; set; } // Base64 encoded QR code for UPI
    public Dictionary<string, string>? AdditionalData { get; set; }
}

public class PaymentMethodResponseDto
{
    public string PaymentMethod { get; set; } = string.Empty;
    
    // UPI Response
    public UpiPaymentResponseDto? UpiResponse { get; set; }
    
    // Card Response
    public CardPaymentResponseDto? CardResponse { get; set; }
    
    // NetBanking Response
    public NetBankingPaymentResponseDto? NetBankingResponse { get; set; }
    
    // Wallet Response
    public WalletPaymentResponseDto? WalletResponse { get; set; }
}

public class UpiPaymentResponseDto
{
    public string? UpiDeepLink { get; set; }
    public string? UpiQrCode { get; set; } // Base64 encoded
    public string? UpiIntentUrl { get; set; }
    public string? PaymentAddress { get; set; } // VPA for UPI
    public List<string> SupportedApps { get; set; } = new();
}

public class CardPaymentResponseDto
{
    public string? PaymentUrl { get; set; }
    public string? SessionId { get; set; }
    public bool RequiresRedirect { get; set; } = true;
    public List<string> SupportedNetworks { get; set; } = new(); // Visa, Mastercard, etc.
    public bool SaveCardSupported { get; set; }
}

public class NetBankingPaymentResponseDto
{
    public string? PaymentUrl { get; set; }
    public string BankCode { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public bool RequiresRedirect { get; set; } = true;
    public List<BankOptionDto> AvailableBanks { get; set; } = new();
}

public class WalletPaymentResponseDto
{
    public string? PaymentUrl { get; set; }
    public string WalletType { get; set; } = string.Empty; // Paytm, PhonePe, etc.
    public bool RequiresRedirect { get; set; } = true;
    public List<string> SupportedWallets { get; set; } = new();
}

public class BankOptionDto
{
    public string BankCode { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string LogoUrl { get; set; } = string.Empty;
    public bool IsPopular { get; set; }
}

public class PaymentCallbackDto
{
    public string PaymentIntentId { get; set; } = string.Empty;
    public string GatewayTransactionId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? GatewayResponse { get; set; }
    public string? Signature { get; set; }
    public Dictionary<string, string>? AdditionalData { get; set; }
}

public class PaymentStatusDto
{
    public string PaymentIntentId { get; set; } = string.Empty;
    public string GatewayTransactionId { get; set; } = string.Empty;
    public Guid BillId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public string Status { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? FailureReason { get; set; }
    public string? GatewayResponse { get; set; }
    public CustomerInfoDto Customer { get; set; } = new();
}

public class CustomerInfoDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

public class PaymentMethodsDto
{
    public List<PaymentMethodOptionDto> AvailableMethods { get; set; } = new();
    public PaymentGatewayInfoDto GatewayInfo { get; set; } = new();
}

public class PaymentMethodOptionDto
{
    public string Method { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IconUrl { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public List<string> SupportedCurrencies { get; set; } = new();
    public Dictionary<string, object>? MethodSpecificData { get; set; }
}

public class PaymentGatewayInfoDto
{
    public string GatewayName { get; set; } = string.Empty;
    public string GatewayVersion { get; set; } = string.Empty;
    public bool IsTestMode { get; set; }
    public List<string> SupportedCurrencies { get; set; } = new();
    public PaymentLimitsDto Limits { get; set; } = new();
}

public class PaymentLimitsDto
{
    public decimal MinAmount { get; set; }
    public decimal MaxAmount { get; set; }
    public decimal DailyLimit { get; set; }
    public decimal MonthlyLimit { get; set; }
    public int MaxTransactionsPerDay { get; set; }
}

public class PaymentVerificationDto
{
    public string PaymentIntentId { get; set; } = string.Empty;
    public string GatewayTransactionId { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime? PaymentDate { get; set; }
    public string? VerificationMessage { get; set; }
    public Dictionary<string, object>? GatewayData { get; set; }
}

public class PaymentRefundRequestDto
{
    [Required]
    public string PaymentIntentId { get; set; } = string.Empty;
    
    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal RefundAmount { get; set; }
    
    public string? RefundReason { get; set; }
    public string? Notes { get; set; }
    public bool IsPartialRefund { get; set; }
}

public class PaymentRefundResponseDto
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public string RefundId { get; set; } = string.Empty;
    public string PaymentIntentId { get; set; } = string.Empty;
    public decimal RefundAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? RefundDate { get; set; }
    public string? GatewayRefundId { get; set; }
}

public class PaymentAnalyticsDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int TotalTransactions { get; set; }
    public decimal TotalAmount { get; set; }
    public int SuccessfulTransactions { get; set; }
    public int FailedTransactions { get; set; }
    public decimal SuccessRate { get; set; }
    public Dictionary<string, PaymentMethodStatsDto> MethodStats { get; set; } = new();
    public List<DailyPaymentStatsDto> DailyStats { get; set; } = new();
}

public class PaymentMethodStatsDto
{
    public string Method { get; set; } = string.Empty;
    public int TransactionCount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal SuccessRate { get; set; }
    public decimal AverageAmount { get; set; }
}

public class DailyPaymentStatsDto
{
    public DateTime Date { get; set; }
    public int TransactionCount { get; set; }
    public decimal TotalAmount { get; set; }
    public int SuccessfulCount { get; set; }
    public int FailedCount { get; set; }
    public decimal SuccessRate { get; set; }
}