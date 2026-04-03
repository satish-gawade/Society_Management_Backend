using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Security;
using Society_Management.Data;
using Society_Management.Models.DTOs.Payment;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public interface IPaymentService
{
    Task<PaymentIntentResponseDto> CreatePaymentIntentAsync(PaymentIntentRequestDto request, Guid? currentUserId = null);
    Task<PaymentStatusDto> GetPaymentStatusAsync(string paymentIntentId, Guid? currentUserId = null);
    Task<PaymentCallbackDto> HandlePaymentCallbackAsync(PaymentCallbackDto callback);
    Task<PaymentVerificationDto> VerifyPaymentAsync(string paymentIntentId, string gatewayTransactionId);
    Task<PaymentMethodsDto> GetAvailablePaymentMethodsAsync(Guid societyId);
    Task<PaymentRefundResponseDto> ProcessRefundAsync(PaymentRefundRequestDto request, Guid? currentUserId = null);
    Task<PaymentAnalyticsDto> GetPaymentAnalyticsAsync(Guid societyId, DateTime fromDate, DateTime toDate, Guid? currentUserId = null);
    Task<List<PaymentStatusDto>> GetUserPaymentsAsync(Guid userId, int page = 1, int pageSize = 20);
    Task<bool> ValidatePaymentAccessAsync(string paymentIntentId, Guid userId);
}

public class PaymentService : IPaymentService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<PaymentService> _logger;
    private readonly IBillStatusUpdateService _billStatusService;
    private readonly IPaymentGatewayService _gatewayService;
    private readonly IReceiptGenerationService _receiptService;
    private readonly IUnitLedgerService _ledgerService;
    private readonly IConfiguration _configuration;

    public PaymentService(
        SocietyManagementDbContext context,
        ILogger<PaymentService> logger,
        IBillStatusUpdateService billStatusService,
        IPaymentGatewayService gatewayService,
        IReceiptGenerationService receiptService,
        IUnitLedgerService ledgerService,
        IConfiguration configuration)
    {
        _context = context;
        _logger = logger;
        _billStatusService = billStatusService;
        _gatewayService = gatewayService;
        _receiptService = receiptService;
        _ledgerService = ledgerService;
        _configuration = configuration;
    }

    public async Task<PaymentIntentResponseDto> CreatePaymentIntentAsync(PaymentIntentRequestDto request, Guid? currentUserId = null)
    {
        try
        {
            // Validate bill exists and user has access
            var bill = await _context.Bills
                .Include(b => b.Unit)
                .ThenInclude(u => u.Society)
                .FirstOrDefaultAsync(b => b.BillId == request.BillId);

            if (bill == null)
            {
                return new PaymentIntentResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "Bill not found"
                };
            }

            // Validate user access to bill
            if (currentUserId.HasValue)
            {
                var hasAccess = await ValidateBillAccessAsync(bill, currentUserId.Value);
                if (!hasAccess)
                {
                    return new PaymentIntentResponseDto
                    {
                        IsSuccess = false,
                        ErrorMessage = "Access denied to this bill"
                    };
                }
            }

            // Validate amount
            if (request.Amount <= 0 || request.Amount > bill.TotalAmount)
            {
                return new PaymentIntentResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "Invalid payment amount"
                };
            }

            // Check for existing pending payments
            var existingPayment = await _context.Payments
                .FirstOrDefaultAsync(p => p.BillId == request.BillId && 
                                        (p.PaymentStatus == "Created" || p.PaymentStatus == "Pending") &&
                                        p.ExpiryTime > DateTime.UtcNow);

            if (existingPayment != null)
            {
                return new PaymentIntentResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "A pending payment already exists for this bill"
                };
            }

            // Generate payment intent ID
            var paymentIntentId = $"PI_{DateTime.UtcNow:yyyyMMdd}_{Guid.NewGuid():N}";

            // Create payment record
            var payment = new Payment
            {
                PaymentId = Guid.NewGuid(),
                PaymentIntentId = paymentIntentId,
                BillId = request.BillId,
                UserId = currentUserId ?? Guid.Empty,
                Amount = request.Amount,
                Currency = request.Currency ?? "INR",
                PaymentMethod = request.PaymentMethod,
                PaymentStatus = "Created",
                Description = request.Description ?? $"Payment for Bill #{bill.BillNumber}",
                CustomerName = request.CustomerName,
                CustomerEmail = request.CustomerEmail,
                CustomerPhone = request.CustomerPhone,
                SuccessUrl = request.SuccessUrl,
                FailureUrl = request.FailureUrl,
                CancelUrl = request.CancelUrl,
                ExpiryTime = DateTime.UtcNow.AddMinutes(30),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId
            };

            // Store additional metadata
            if (request.Metadata != null)
            {
                payment.AdditionalData = JsonSerializer.Serialize(request.Metadata);
            }

            // Store payment method specific data
            switch (request.PaymentMethod.ToUpper())
            {
                case "UPI":
                    payment.UpiId = request.UpiId;
                    break;
                case "NETBANKING":
                    payment.BankCode = request.BankCode;
                    break;
            }

            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            // Create gateway payment intent
            var gatewayRequest = MapToGatewayRequest(request, payment, bill);
            var gatewayResponse = await _gatewayService.CreatePaymentIntentAsync(gatewayRequest);

            if (!gatewayResponse.IsSuccess)
            {
                // Update payment status to failed
                payment.PaymentStatus = "Failed";
                payment.FailureReason = gatewayResponse.ErrorMessage;
                payment.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return new PaymentIntentResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = gatewayResponse.ErrorMessage
                };
            }

            // Update payment with gateway response
            payment.GatewayTransactionId = gatewayResponse.GatewayTransactionId;
            payment.GatewayName = gatewayResponse.GatewayName;
            payment.GatewayResponse = JsonSerializer.Serialize(gatewayResponse);
            payment.PaymentStatus = "Pending";
            payment.RedirectUrl = gatewayResponse.RedirectUrl;
            payment.UpiDeepLink = gatewayResponse.UpiDeepLink;
            payment.UpiQrCode = gatewayResponse.UpiQrCode;
            payment.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Payment intent created: {PaymentIntentId} for bill: {BillId} amount: {Amount}", 
                paymentIntentId, request.BillId, request.Amount);

            return new PaymentIntentResponseDto
            {
                IsSuccess = true,
                PaymentIntentId = payment.PaymentIntentId!,
                GatewayTransactionId = payment.GatewayTransactionId!,
                Amount = payment.Amount ?? 0,
                Currency = payment.Currency,
                Status = payment.PaymentStatus ?? "Unknown",
                RedirectUrl = payment.RedirectUrl,
                QrCode = payment.UpiQrCode,
                ExpiryTime = payment.ExpiryTime,
                PaymentMethodResponse = MapToPaymentMethodResponse(gatewayResponse, request.PaymentMethod),
                AdditionalData = gatewayResponse.AdditionalData
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating payment intent for bill: {BillId}", request.BillId);
            return new PaymentIntentResponseDto
            {
                IsSuccess = false,
                ErrorMessage = "An error occurred while creating payment intent"
            };
        }
    }

    public async Task<PaymentStatusDto> GetPaymentStatusAsync(string paymentIntentId, Guid? currentUserId = null)
    {
        try
        {
            var payment = await _context.Payments
                .Include(p => p.Bill)
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.PaymentIntentId == paymentIntentId);

            if (payment == null)
            {
                throw new ArgumentException("Payment not found");
            }

            // Validate access
            if (currentUserId.HasValue && !await ValidatePaymentAccessAsync(paymentIntentId, currentUserId.Value))
            {
                throw new UnauthorizedAccessException("Access denied");
            }

            return new PaymentStatusDto
            {
                PaymentIntentId = payment.PaymentIntentId!,
                GatewayTransactionId = payment.GatewayTransactionId ?? string.Empty,
                BillId = payment.BillId ?? Guid.Empty,
                Amount = payment.Amount ?? 0,
                Currency = payment.Currency,
                Status = payment.PaymentStatus ?? "Unknown",
                PaymentMethod = payment.PaymentMethod ?? string.Empty,
                CreatedAt = payment.CreatedAt,
                CompletedAt = payment.CompletedAt,
                FailureReason = payment.FailureReason,
                GatewayResponse = payment.GatewayResponse,
                Customer = new CustomerInfoDto
                {
                    Name = payment.CustomerName ?? string.Empty,
                    Email = payment.CustomerEmail ?? string.Empty,
                    Phone = payment.CustomerPhone ?? string.Empty
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment status: {PaymentIntentId}", paymentIntentId);
            throw;
        }
    }

    public async Task<PaymentCallbackDto> HandlePaymentCallbackAsync(PaymentCallbackDto callback)
    {
        try
        {
            // Verify signature
            var isValidSignature = await _gatewayService.VerifyCallbackSignatureAsync(callback);
            if (!isValidSignature)
            {
                _logger.LogWarning("Invalid signature in payment callback: {PaymentIntentId}", callback.PaymentIntentId);
                throw new SecurityException("Invalid callback signature");
            }

            var payment = await _context.Payments
                .Include(p => p.Bill)
                .FirstOrDefaultAsync(p => p.PaymentIntentId == callback.PaymentIntentId);

            if (payment == null)
            {
                _logger.LogWarning("Payment not found for callback: {PaymentIntentId}", callback.PaymentIntentId);
                return callback;
            }

            var previousStatus = payment.PaymentStatus ?? "Unknown";
            payment.PaymentStatus = callback.Status;
            payment.GatewayResponse = callback.GatewayResponse;
            payment.UpdatedAt = DateTime.UtcNow;

            if (callback.Status == "Success")
            {
                payment.CompletedAt = DateTime.UtcNow;

                // Update bill status to paid
                await _billStatusService.UpdateBillStatusForPaymentAsync(
                    payment.BillId ?? Guid.Empty, 
                    payment.Amount ?? 0);

                // Create ledger entry for payment (credit to unit account)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _ledgerService.CreatePaymentLedgerEntryAsync(payment.PaymentId);
                        _logger.LogInformation("Payment ledger entry created for payment: {PaymentId}", payment.PaymentId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error creating payment ledger entry for payment: {PaymentId}", payment.PaymentId);
                    }
                });

                // Trigger automatic receipt generation (fire and forget)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _receiptService.AutoGenerateReceiptForPaymentAsync(payment.PaymentId);
                        _logger.LogInformation("Automatic receipt generation triggered for payment: {PaymentId}", payment.PaymentId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error triggering automatic receipt generation for payment: {PaymentId}", payment.PaymentId);
                    }
                });
            }
            else if (callback.Status == "Failed")
            {
                payment.FailedAt = DateTime.UtcNow;
                payment.FailureReason = callback.AdditionalData?.GetValueOrDefault("failure_reason") ?? "Payment failed";
            }

            // Create status history
            var statusHistory = new PaymentStatusHistory
            {
                PaymentStatusHistoryId = Guid.NewGuid(),
                PaymentId = payment.PaymentId,
                FromStatus = previousStatus,
                ToStatus = callback.Status,
                GatewayResponse = callback.GatewayResponse,
                ChangedAt = DateTime.UtcNow
            };

            _context.PaymentStatusHistories.Add(statusHistory);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Payment callback processed: {PaymentIntentId} status: {Status}", 
                callback.PaymentIntentId, callback.Status);

            return callback;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling payment callback: {PaymentIntentId}", callback.PaymentIntentId);
            throw;
        }
    }

    public async Task<PaymentVerificationDto> VerifyPaymentAsync(string paymentIntentId, string gatewayTransactionId)
    {
        try
        {
            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.PaymentIntentId == paymentIntentId);

            if (payment == null)
            {
                return new PaymentVerificationDto
                {
                    PaymentIntentId = paymentIntentId,
                    GatewayTransactionId = gatewayTransactionId,
                    IsVerified = false,
                    VerificationMessage = "Payment not found"
                };
            }

            // Verify with gateway
            var gatewayVerification = await _gatewayService.VerifyPaymentAsync(gatewayTransactionId);

            var verification = new PaymentVerificationDto
            {
                PaymentIntentId = paymentIntentId,
                GatewayTransactionId = gatewayTransactionId,
                IsVerified = gatewayVerification.IsVerified,
                Status = gatewayVerification.Status,
                Amount = gatewayVerification.Amount,
                PaymentDate = gatewayVerification.PaymentDate,
                VerificationMessage = gatewayVerification.Message,
                GatewayData = gatewayVerification.AdditionalData
            };

            // Update payment if verification shows different status
            if (gatewayVerification.IsVerified && payment.PaymentStatus != gatewayVerification.Status)
            {
                var previousStatus = payment.PaymentStatus ?? "Unknown";
                payment.PaymentStatus = gatewayVerification.Status;
                payment.UpdatedAt = DateTime.UtcNow;

                if (gatewayVerification.Status == "Success" && previousStatus != "Success")
                {
                    payment.CompletedAt = DateTime.UtcNow;

                    // Update bill status
                    await _billStatusService.UpdateBillStatusForPaymentAsync(
                        payment.BillId ?? Guid.Empty, 
                        payment.Amount ?? 0);

                    // Create ledger entry for payment (credit to unit account)
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await _ledgerService.CreatePaymentLedgerEntryAsync(payment.PaymentId);
                            _logger.LogInformation("Payment ledger entry created for verified payment: {PaymentId}", payment.PaymentId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error creating payment ledger entry for verified payment: {PaymentId}", payment.PaymentId);
                        }
                    });

                    // Trigger automatic receipt generation (fire and forget)
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await _receiptService.AutoGenerateReceiptForPaymentAsync(payment.PaymentId);
                            _logger.LogInformation("Automatic receipt generation triggered for verified payment: {PaymentId}", payment.PaymentId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error triggering automatic receipt generation for verified payment: {PaymentId}", payment.PaymentId);
                        }
                    });
                }

                await _context.SaveChangesAsync();
            }

            return verification;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying payment: {PaymentIntentId}", paymentIntentId);
            return new PaymentVerificationDto
            {
                PaymentIntentId = paymentIntentId,
                GatewayTransactionId = gatewayTransactionId,
                IsVerified = false,
                VerificationMessage = "Verification failed"
            };
        }
    }

    public async Task<PaymentMethodsDto> GetAvailablePaymentMethodsAsync(Guid societyId)
    {
        try
        {
            var configuration = await _context.PaymentConfigurations
                .FirstOrDefaultAsync(c => c.SocietyId == societyId && c.IsEnabled);

            if (configuration == null)
            {
                return new PaymentMethodsDto
                {
                    AvailableMethods = new List<PaymentMethodOptionDto>(),
                    GatewayInfo = new PaymentGatewayInfoDto
                    {
                        GatewayName = "None",
                        IsTestMode = false
                    }
                };
            }

            var methods = new List<PaymentMethodOptionDto>();

            if (configuration.SupportsUpi)
            {
                methods.Add(new PaymentMethodOptionDto
                {
                    Method = "UPI",
                    DisplayName = "UPI",
                    Description = "Pay using UPI apps like GPay, PhonePe, Paytm",
                    IconUrl = "/icons/upi.png",
                    IsEnabled = true,
                    MinAmount = configuration.MinAmount,
                    MaxAmount = configuration.MaxAmount,
                    SupportedCurrencies = new List<string> { "INR" }
                });
            }

            if (configuration.SupportsCards)
            {
                methods.Add(new PaymentMethodOptionDto
                {
                    Method = "Card",
                    DisplayName = "Credit/Debit Card",
                    Description = "Pay using Visa, Mastercard, RuPay cards",
                    IconUrl = "/icons/card.png",
                    IsEnabled = true,
                    MinAmount = configuration.MinAmount,
                    MaxAmount = configuration.MaxAmount,
                    SupportedCurrencies = new List<string> { "INR" }
                });
            }

            if (configuration.SupportsNetBanking)
            {
                methods.Add(new PaymentMethodOptionDto
                {
                    Method = "NetBanking",
                    DisplayName = "Net Banking",
                    Description = "Pay directly from your bank account",
                    IconUrl = "/icons/netbanking.png",
                    IsEnabled = true,
                    MinAmount = configuration.MinAmount,
                    MaxAmount = configuration.MaxAmount,
                    SupportedCurrencies = new List<string> { "INR" }
                });
            }

            if (configuration.SupportsWallets)
            {
                methods.Add(new PaymentMethodOptionDto
                {
                    Method = "Wallet",
                    DisplayName = "Digital Wallet",
                    Description = "Pay using digital wallets",
                    IconUrl = "/icons/wallet.png",
                    IsEnabled = true,
                    MinAmount = configuration.MinAmount,
                    MaxAmount = configuration.MaxAmount,
                    SupportedCurrencies = new List<string> { "INR" }
                });
            }

            return new PaymentMethodsDto
            {
                AvailableMethods = methods,
                GatewayInfo = new PaymentGatewayInfoDto
                {
                    GatewayName = configuration.GatewayName,
                    IsTestMode = configuration.IsTestMode,
                    SupportedCurrencies = new List<string> { "INR" },
                    Limits = new PaymentLimitsDto
                    {
                        MinAmount = configuration.MinAmount,
                        MaxAmount = configuration.MaxAmount,
                        DailyLimit = configuration.DailyLimit,
                        MonthlyLimit = configuration.DailyLimit * 30,
                        MaxTransactionsPerDay = 50
                    }
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment methods for society: {SocietyId}", societyId);
            throw;
        }
    }

    public async Task<PaymentRefundResponseDto> ProcessRefundAsync(PaymentRefundRequestDto request, Guid? currentUserId = null)
    {
        try
        {
            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.PaymentIntentId == request.PaymentIntentId);

            if (payment == null)
            {
                return new PaymentRefundResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "Payment not found"
                };
            }

            if (payment.PaymentStatus != "Success")
            {
                return new PaymentRefundResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "Payment is not in success status"
                };
            }

            if (request.RefundAmount > (payment.Amount ?? 0))
            {
                return new PaymentRefundResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "Refund amount cannot be greater than payment amount"
                };
            }

            // Process refund with gateway
            var gatewayRefundResponse = await _gatewayService.ProcessRefundAsync(
                payment.GatewayTransactionId!, 
                request.RefundAmount, 
                request.RefundReason ?? "Refund requested");

            if (!gatewayRefundResponse.IsSuccess)
            {
                return new PaymentRefundResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = gatewayRefundResponse.ErrorMessage
                };
            }

            // Update payment record
            payment.RefundedAmount = (payment.RefundedAmount ?? 0) + request.RefundAmount;
            payment.RefundTransactionId = gatewayRefundResponse.RefundId;
            payment.RefundedAt = DateTime.UtcNow;
            payment.RefundReason = request.RefundReason;
            payment.UpdatedAt = DateTime.UtcNow;
            payment.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            return new PaymentRefundResponseDto
            {
                IsSuccess = true,
                RefundId = gatewayRefundResponse.RefundId,
                PaymentIntentId = request.PaymentIntentId,
                RefundAmount = request.RefundAmount,
                Status = gatewayRefundResponse.Status,
                RefundDate = DateTime.UtcNow,
                GatewayRefundId = gatewayRefundResponse.RefundId
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing refund for payment: {PaymentIntentId}", request.PaymentIntentId);
            return new PaymentRefundResponseDto
            {
                IsSuccess = false,
                ErrorMessage = "An error occurred while processing refund"
            };
        }
    }

    public async Task<PaymentAnalyticsDto> GetPaymentAnalyticsAsync(Guid societyId, DateTime fromDate, DateTime toDate, Guid? currentUserId = null)
    {
        try
        {
            var payments = await _context.Payments
                .Include(p => p.Bill)
                .ThenInclude(b => b.Unit)
                .Where(p => p.Bill.Unit.SocietyId == societyId && 
                           p.CreatedAt >= fromDate && 
                           p.CreatedAt <= toDate)
                .ToListAsync();

            var totalTransactions = payments.Count;
            var totalAmount = payments.Sum(p => p.Amount ?? 0);
            var successfulTransactions = payments.Count(p => p.PaymentStatus == "Success");
            var failedTransactions = payments.Count(p => p.PaymentStatus == "Failed");
            var successRate = totalTransactions > 0 ? (decimal)successfulTransactions / totalTransactions * 100 : 0;

            var methodStats = payments
                .Where(p => !string.IsNullOrEmpty(p.PaymentMethod))
                .GroupBy(p => p.PaymentMethod!)
                .ToDictionary(g => g.Key, g => new PaymentMethodStatsDto
                {
                    Method = g.Key,
                    TransactionCount = g.Count(),
                    TotalAmount = g.Sum(p => p.Amount ?? 0),
                    SuccessRate = g.Count() > 0 ? (decimal)g.Count(p => p.PaymentStatus == "Success") / g.Count() * 100 : 0,
                    AverageAmount = g.Count() > 0 ? g.Average(p => p.Amount ?? 0) : 0
                });

            var dailyStats = payments
                .GroupBy(p => p.CreatedAt.Date)
                .Select(g => new DailyPaymentStatsDto
                {
                    Date = g.Key,
                    TransactionCount = g.Count(),
                    TotalAmount = g.Sum(p => p.Amount ?? 0),
                    SuccessfulCount = g.Count(p => p.PaymentStatus == "Success"),
                    FailedCount = g.Count(p => p.PaymentStatus == "Failed"),
                    SuccessRate = g.Count() > 0 ? (decimal)g.Count(p => p.PaymentStatus == "Success") / g.Count() * 100 : 0
                })
                .OrderBy(d => d.Date)
                .ToList();

            return new PaymentAnalyticsDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                TotalTransactions = totalTransactions,
                TotalAmount = totalAmount,
                SuccessfulTransactions = successfulTransactions,
                FailedTransactions = failedTransactions,
                SuccessRate = successRate,
                MethodStats = methodStats,
                DailyStats = dailyStats
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment analytics for society: {SocietyId}", societyId);
            throw;
        }
    }

    public async Task<List<PaymentStatusDto>> GetUserPaymentsAsync(Guid userId, int page = 1, int pageSize = 20)
    {
        try
        {
            var payments = await _context.Payments
                .Include(p => p.Bill)
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return payments.Select(p => new PaymentStatusDto
            {
                PaymentIntentId = p.PaymentIntentId ?? string.Empty,
                GatewayTransactionId = p.GatewayTransactionId ?? string.Empty,
                BillId = p.BillId ?? Guid.Empty,
                Amount = p.Amount ?? 0,
                Currency = p.Currency,
                Status = p.PaymentStatus ?? "Unknown",
                PaymentMethod = p.PaymentMethod ?? string.Empty,
                CreatedAt = p.CreatedAt,
                CompletedAt = p.CompletedAt,
                FailureReason = p.FailureReason,
                Customer = new CustomerInfoDto
                {
                    Name = p.CustomerName ?? string.Empty,
                    Email = p.CustomerEmail ?? string.Empty,
                    Phone = p.CustomerPhone ?? string.Empty
                }
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payments for user: {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> ValidatePaymentAccessAsync(string paymentIntentId, Guid userId)
    {
        try
        {
            var payment = await _context.Payments
                .Include(p => p.Bill)
                .ThenInclude(b => b.Unit)
                .FirstOrDefaultAsync(p => p.PaymentIntentId == paymentIntentId);

            if (payment == null) return false;

            // Check if user is the payment creator
            if (payment.UserId == userId) return true;

            // Check if user has access to the unit/bill
            var hasUnitAccess = await _context.UnitMembers
                .AnyAsync(um => um.UnitId == payment.Bill.UnitId && 
                               um.UserId == userId && 
                               um.IsActive);

            return hasUnitAccess;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating payment access: {PaymentIntentId} for user: {UserId}", 
                paymentIntentId, userId);
            return false;
        }
    }

    private async Task<bool> ValidateBillAccessAsync(Bill bill, Guid userId)
    {
        try
        {
            // Check if user is the primary owner or tenant
            if (bill.Unit.PrimaryOwnerId == userId || bill.Unit.CurrentTenantId == userId)
                return true;

            // Check if user is a unit member
            var isMember = await _context.UnitMembers
                .AnyAsync(um => um.UnitId == bill.UnitId && um.UserId == userId && um.IsActive);

            return isMember;
        }
        catch
        {
            return false;
        }
    }

    private static GatewayPaymentRequest MapToGatewayRequest(PaymentIntentRequestDto request, Payment payment, Bill bill)
    {
        return new GatewayPaymentRequest
        {
            PaymentIntentId = payment.PaymentIntentId,
            Amount = request.Amount,
            Currency = request.Currency ?? "INR",
            PaymentMethod = request.PaymentMethod,
            Description = request.Description ?? $"Payment for Bill #{bill.BillNumber}",
            CustomerName = request.CustomerName,
            CustomerEmail = request.CustomerEmail,
            CustomerPhone = request.CustomerPhone,
            SuccessUrl = request.SuccessUrl,
            FailureUrl = request.FailureUrl,
            CancelUrl = request.CancelUrl,
            UpiId = request.UpiId,
            BankCode = request.BankCode,
            Metadata = request.Metadata
        };
    }

    private static PaymentMethodResponseDto MapToPaymentMethodResponse(GatewayPaymentResponse gatewayResponse, string paymentMethod)
    {
        var response = new PaymentMethodResponseDto
        {
            PaymentMethod = paymentMethod
        };

        switch (paymentMethod.ToUpper())
        {
            case "UPI":
                response.UpiResponse = new UpiPaymentResponseDto
                {
                    UpiDeepLink = gatewayResponse.UpiDeepLink,
                    UpiQrCode = gatewayResponse.UpiQrCode,
                    UpiIntentUrl = gatewayResponse.RedirectUrl,
                    PaymentAddress = gatewayResponse.AdditionalData?.GetValueOrDefault("upi_vpa"),
                    SupportedApps = new List<string> { "GPay", "PhonePe", "Paytm", "BHIM", "Amazon Pay" }
                };
                break;

            case "CARD":
                response.CardResponse = new CardPaymentResponseDto
                {
                    PaymentUrl = gatewayResponse.RedirectUrl,
                    SessionId = gatewayResponse.AdditionalData?.GetValueOrDefault("session_id"),
                    RequiresRedirect = true,
                    SupportedNetworks = new List<string> { "Visa", "Mastercard", "RuPay", "Maestro" },
                    SaveCardSupported = true
                };
                break;

            case "NETBANKING":
                response.NetBankingResponse = new NetBankingPaymentResponseDto
                {
                    PaymentUrl = gatewayResponse.RedirectUrl,
                    RequiresRedirect = true,
                    BankCode = gatewayResponse.AdditionalData?.GetValueOrDefault("bank_code") ?? "",
                    BankName = gatewayResponse.AdditionalData?.GetValueOrDefault("bank_name") ?? "",
                    AvailableBanks = GetSupportedBanks()
                };
                break;

            case "WALLET":
                response.WalletResponse = new WalletPaymentResponseDto
                {
                    PaymentUrl = gatewayResponse.RedirectUrl,
                    RequiresRedirect = true,
                    WalletType = gatewayResponse.AdditionalData?.GetValueOrDefault("wallet_type") ?? "",
                    SupportedWallets = new List<string> { "Paytm", "PhonePe", "Amazon Pay", "Mobikwik" }
                };
                break;
        }

        return response;
    }

    private static List<BankOptionDto> GetSupportedBanks()
    {
        return new List<BankOptionDto>
        {
            new() { BankCode = "SBIN", BankName = "State Bank of India", IsPopular = true },
            new() { BankCode = "HDFCBANK", BankName = "HDFC Bank", IsPopular = true },
            new() { BankCode = "ICICIBANK", BankName = "ICICI Bank", IsPopular = true },
            new() { BankCode = "AXISBANK", BankName = "Axis Bank", IsPopular = true },
            new() { BankCode = "KOTAKBANK", BankName = "Kotak Mahindra Bank", IsPopular = true },
            new() { BankCode = "PNB", BankName = "Punjab National Bank", IsPopular = false },
            new() { BankCode = "CANBK", BankName = "Canara Bank", IsPopular = false },
            new() { BankCode = "UNIONBANK", BankName = "Union Bank of India", IsPopular = false }
        };
    }
}

// Gateway service interfaces and classes for payment processing
public interface IPaymentGatewayService
{
    Task<GatewayPaymentResponse> CreatePaymentIntentAsync(GatewayPaymentRequest request);
    Task<bool> VerifyCallbackSignatureAsync(PaymentCallbackDto callback);
    Task<GatewayVerificationResponse> VerifyPaymentAsync(string gatewayTransactionId);
    Task<GatewayRefundResponse> ProcessRefundAsync(string gatewayTransactionId, decimal refundAmount, string reason);
}

public class GatewayPaymentRequest
{
    public string PaymentIntentId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public string PaymentMethod { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? SuccessUrl { get; set; }
    public string? FailureUrl { get; set; }
    public string? CancelUrl { get; set; }
    public string? UpiId { get; set; }
    public string? BankCode { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

public class GatewayPaymentResponse
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public string GatewayTransactionId { get; set; } = string.Empty;
    public string GatewayName { get; set; } = string.Empty;
    public string? RedirectUrl { get; set; }
    public string? UpiDeepLink { get; set; }
    public string? UpiQrCode { get; set; }
    public Dictionary<string, string>? AdditionalData { get; set; }
}

public class GatewayVerificationResponse
{
    public bool IsVerified { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime? PaymentDate { get; set; }
    public string? Message { get; set; }
    public Dictionary<string, object>? AdditionalData { get; set; }
}

public class GatewayRefundResponse
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public string RefundId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}