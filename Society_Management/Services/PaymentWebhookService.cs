using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Society_Management.Data;
using Society_Management.Models.DTOs.Payment;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public interface IPaymentWebhookService
{
    Task<WebhookProcessingResultDto> ProcessWebhookAsync(PaymentWebhookDto webhook);
    Task<WebhookSignatureVerificationDto> VerifyWebhookSignatureAsync(PaymentWebhookDto webhook);
    Task<IdempotencyCheckDto> CheckIdempotencyAsync(string eventId, string gatewayName);
    Task<WebhookEventStatusDto> GetWebhookEventStatusAsync(string eventId);
    Task<List<WebhookEventStatusDto>> GetFailedWebhooksAsync(int page = 1, int pageSize = 20);
    Task<WebhookProcessingResultDto> RetryWebhookAsync(string eventId);
    Task<WebhookBatchResultDto> ProcessWebhookBatchAsync(WebhookBatchProcessingDto batchRequest);
    Task<WebhookAnalyticsDto> GetWebhookAnalyticsAsync(Guid societyId, DateTime fromDate, DateTime toDate);
    Task ProcessRetryQueueAsync();
    Task CleanupOldWebhookLogsAsync(int retentionDays = 90);
}

public class PaymentWebhookService : IPaymentWebhookService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<PaymentWebhookService> _logger;
    private readonly IPaymentService _paymentService;
    private readonly IConfiguration _configuration;

    // Processing instance ID for this service instance
    private readonly string _processingInstanceId = Environment.MachineName + "_" + Guid.NewGuid().ToString("N")[..8];

    public PaymentWebhookService(
        SocietyManagementDbContext context,
        ILogger<PaymentWebhookService> logger,
        IPaymentService paymentService,
        IConfiguration configuration)
    {
        _context = context;
        _logger = logger;
        _paymentService = paymentService;
        _configuration = configuration;
    }

    public async Task<WebhookProcessingResultDto> ProcessWebhookAsync(PaymentWebhookDto webhook)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        WebhookSignatureVerificationDto? signatureVerification = null;

        try
        {
            _logger.LogInformation("Processing webhook: EventId={EventId}, Type={EventType}, Gateway={Gateway}", 
                webhook.EventId, webhook.EventType, webhook.GatewayName);

            // Step 1: Check idempotency
            var idempotencyCheck = await CheckIdempotencyAsync(webhook.EventId, webhook.GatewayName);
            if (idempotencyCheck.IsDuplicate && !idempotencyCheck.ShouldReprocess)
            {
                return new WebhookProcessingResultDto
                {
                    IsSuccess = true,
                    EventId = webhook.EventId,
                    EventType = webhook.EventType,
                    ProcessingStatus = "Duplicate",
                    Message = "Event already processed successfully"
                };
            }

            // Step 2: Verify webhook signature
            signatureVerification = await VerifyWebhookSignatureAsync(webhook);
            if (!signatureVerification.IsValid)
            {
                await LogWebhookEventAsync(webhook, "Failed", "Invalid signature", false, stopwatch.ElapsedMilliseconds);

                return new WebhookProcessingResultDto
                {
                    IsSuccess = false,
                    EventId = webhook.EventId,
                    EventType = webhook.EventType,
                    ProcessingStatus = "Failed",
                    Message = "Webhook signature verification failed"
                };
            }

            // Step 3: Acquire processing lock
            var lockAcquired = await AcquireProcessingLockAsync(webhook.EventId, webhook.GatewayName);
            if (!lockAcquired)
            {
                return new WebhookProcessingResultDto
                {
                    IsSuccess = false,
                    EventId = webhook.EventId,
                    EventType = webhook.EventType,
                    ProcessingStatus = "Failed",
                    Message = "Could not acquire processing lock - event may be processing concurrently",
                    RequiresRetry = true
                };
            }

            try
            {
                // Step 4: Log webhook event
                await LogWebhookEventAsync(webhook, "Processing", null, true, null);

                // Step 5: Process the webhook based on event type
                var result = await ProcessWebhookByTypeAsync(webhook);

                // Step 6: Update webhook log with result
                await UpdateWebhookEventLogAsync(webhook.EventId, 
                    result.IsSuccess ? "Processed" : "Failed",
                    result.Message,
                    stopwatch.ElapsedMilliseconds,
                    result);

                // Step 7: Handle retry if needed
                if (!result.IsSuccess && result.RequiresRetry)
                {
                    await ScheduleWebhookRetryAsync(webhook, result.Message);
                }

                return result;
            }
            finally
            {
                // Always release the processing lock
                await ReleaseProcessingLockAsync(webhook.EventId, webhook.GatewayName);
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error processing webhook: EventId={EventId}", webhook.EventId);

            await LogWebhookEventAsync(webhook, "Failed", ex.Message, 
                signatureVerification?.IsValid ?? false, stopwatch.ElapsedMilliseconds);

            return new WebhookProcessingResultDto
            {
                IsSuccess = false,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Failed",
                Message = "Internal processing error",
                RequiresRetry = true
            };
        }
    }

    private async Task<WebhookProcessingResultDto> ProcessWebhookByTypeAsync(PaymentWebhookDto webhook)
    {
        try
        {
            switch (webhook.EventType.ToLower())
            {
                case "payment.captured":
                case "payment.success":
                    return await ProcessPaymentSuccessWebhookAsync(webhook);

                case "payment.failed":
                case "payment.error":
                    return await ProcessPaymentFailureWebhookAsync(webhook);

                case "payment.authorized":
                    return await ProcessPaymentAuthorizedWebhookAsync(webhook);

                case "refund.processed":
                case "refund.success":
                    return await ProcessRefundWebhookAsync(webhook);

                case "payment.dispute":
                    return await ProcessPaymentDisputeWebhookAsync(webhook);

                default:
                    _logger.LogWarning("Unsupported webhook event type: {EventType}", webhook.EventType);
                    return new WebhookProcessingResultDto
                    {
                        IsSuccess = true,
                        EventId = webhook.EventId,
                        EventType = webhook.EventType,
                        ProcessingStatus = "Skipped",
                        Message = $"Unsupported event type: {webhook.EventType}"
                    };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing webhook by type: {EventType}", webhook.EventType);
            throw;
        }
    }

    private async Task<WebhookProcessingResultDto> ProcessPaymentSuccessWebhookAsync(PaymentWebhookDto webhook)
    {
        try
        {
            // Create payment callback DTO from webhook
            var callback = new PaymentCallbackDto
            {
                PaymentIntentId = webhook.PaymentIntentId,
                GatewayTransactionId = webhook.GatewayTransactionId,
                Status = "Success",
                Amount = webhook.Amount,
                GatewayResponse = webhook.RawPayload,
                Signature = webhook.Signature,
                AdditionalData = webhook.EventData.ToDictionary(
                    kvp => kvp.Key, 
                    kvp => kvp.Value?.ToString() ?? string.Empty)
            };

            // Process through existing payment service
            await _paymentService.HandlePaymentCallbackAsync(callback);

            return new WebhookProcessingResultDto
            {
                IsSuccess = true,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Processed",
                Message = "Payment success processed successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment success webhook: {EventId}", webhook.EventId);
            return new WebhookProcessingResultDto
            {
                IsSuccess = false,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Failed",
                Message = $"Failed to process payment success: {ex.Message}",
                RequiresRetry = true
            };
        }
    }

    private async Task<WebhookProcessingResultDto> ProcessPaymentFailureWebhookAsync(PaymentWebhookDto webhook)
    {
        try
        {
            var callback = new PaymentCallbackDto
            {
                PaymentIntentId = webhook.PaymentIntentId,
                GatewayTransactionId = webhook.GatewayTransactionId,
                Status = "Failed",
                Amount = webhook.Amount,
                GatewayResponse = webhook.RawPayload,
                Signature = webhook.Signature,
                AdditionalData = webhook.EventData.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value?.ToString() ?? string.Empty)
            };

            await _paymentService.HandlePaymentCallbackAsync(callback);

            return new WebhookProcessingResultDto
            {
                IsSuccess = true,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Processed",
                Message = "Payment failure processed successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment failure webhook: {EventId}", webhook.EventId);
            return new WebhookProcessingResultDto
            {
                IsSuccess = false,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Failed",
                Message = $"Failed to process payment failure: {ex.Message}",
                RequiresRetry = true
            };
        }
    }

    private async Task<WebhookProcessingResultDto> ProcessPaymentAuthorizedWebhookAsync(PaymentWebhookDto webhook)
    {
        try
        {
            var callback = new PaymentCallbackDto
            {
                PaymentIntentId = webhook.PaymentIntentId,
                GatewayTransactionId = webhook.GatewayTransactionId,
                Status = "Authorized",
                Amount = webhook.Amount,
                GatewayResponse = webhook.RawPayload,
                Signature = webhook.Signature,
                AdditionalData = webhook.EventData.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value?.ToString() ?? string.Empty)
            };

            await _paymentService.HandlePaymentCallbackAsync(callback);

            return new WebhookProcessingResultDto
            {
                IsSuccess = true,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Processed",
                Message = "Payment authorization processed successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment authorization webhook: {EventId}", webhook.EventId);
            return new WebhookProcessingResultDto
            {
                IsSuccess = false,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Failed",
                Message = $"Failed to process payment authorization: {ex.Message}",
                RequiresRetry = true
            };
        }
    }

    private async Task<WebhookProcessingResultDto> ProcessRefundWebhookAsync(PaymentWebhookDto webhook)
    {
        try
        {
            // Handle refund webhook - could update payment refund status
            _logger.LogInformation("Processing refund webhook: {EventId} for payment: {PaymentIntentId}", 
                webhook.EventId, webhook.PaymentIntentId);

            // Here you could add specific refund processing logic if needed
            // For now, we'll just log it as processed

            return new WebhookProcessingResultDto
            {
                IsSuccess = true,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Processed",
                Message = "Refund webhook processed successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing refund webhook: {EventId}", webhook.EventId);
            return new WebhookProcessingResultDto
            {
                IsSuccess = false,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Failed",
                Message = $"Failed to process refund: {ex.Message}",
                RequiresRetry = true
            };
        }
    }

    private async Task<WebhookProcessingResultDto> ProcessPaymentDisputeWebhookAsync(PaymentWebhookDto webhook)
    {
        try
        {
            _logger.LogWarning("Payment dispute webhook received: {EventId} for payment: {PaymentIntentId}", 
                webhook.EventId, webhook.PaymentIntentId);

            // Here you could add dispute handling logic
            // For now, we'll just log and acknowledge

            return new WebhookProcessingResultDto
            {
                IsSuccess = true,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Processed",
                Message = "Payment dispute webhook logged successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment dispute webhook: {EventId}", webhook.EventId);
            return new WebhookProcessingResultDto
            {
                IsSuccess = false,
                EventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessingStatus = "Failed",
                Message = $"Failed to process dispute: {ex.Message}",
                RequiresRetry = false // Disputes don't typically need retries
            };
        }
    }

    public async Task<WebhookSignatureVerificationDto> VerifyWebhookSignatureAsync(PaymentWebhookDto webhook)
    {
        try
        {
            // Get webhook configuration for the gateway
            var config = await GetWebhookConfigurationAsync(webhook.GatewayName);
            if (config == null)
            {
                return new WebhookSignatureVerificationDto
                {
                    IsValid = false,
                    GatewayName = webhook.GatewayName,
                    EventId = webhook.EventId,
                    ErrorMessage = $"No webhook configuration found for gateway: {webhook.GatewayName}"
                };
            }

            if (!config.RequireSignatureVerification)
            {
                return new WebhookSignatureVerificationDto
                {
                    IsValid = true,
                    GatewayName = webhook.GatewayName,
                    EventId = webhook.EventId,
                    VerificationMethod = "Disabled"
                };
            }

            // Verify signature based on gateway type
            var isValid = webhook.GatewayName.ToLower() switch
            {
                "razorpay" => VerifyRazorpaySignature(webhook, config),
                "paypal" => VerifyPayPalSignature(webhook, config),
                "stripe" => VerifyStripeSignature(webhook, config),
                "mockgateway" => VerifyMockGatewaySignature(webhook, config),
                _ => throw new NotSupportedException($"Signature verification not implemented for gateway: {webhook.GatewayName}")
            };

            return new WebhookSignatureVerificationDto
            {
                IsValid = isValid,
                GatewayName = webhook.GatewayName,
                EventId = webhook.EventId,
                Algorithm = config.SignatureAlgorithm,
                ReceivedSignature = webhook.Signature,
                VerificationMethod = config.SignatureAlgorithm
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying webhook signature: {EventId}", webhook.EventId);
            return new WebhookSignatureVerificationDto
            {
                IsValid = false,
                GatewayName = webhook.GatewayName,
                EventId = webhook.EventId,
                ErrorMessage = ex.Message
            };
        }
    }

    private bool VerifyRazorpaySignature(PaymentWebhookDto webhook, WebhookConfiguration config)
    {
        try
        {
            var payload = webhook.RawPayload;
            var signature = webhook.Signature;
            
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(config.WebhookSecret));
            var computedSignature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLower();
            
            return computedSignature == signature?.Replace("sha256=", "").ToLower();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying Razorpay signature");
            return false;
        }
    }

    private bool VerifyPayPalSignature(PaymentWebhookDto webhook, WebhookConfiguration config)
    {
        // Implement PayPal signature verification
        // This would involve verifying with PayPal's public key
        _logger.LogWarning("PayPal signature verification not implemented");
        return true; // Placeholder
    }

    private bool VerifyStripeSignature(PaymentWebhookDto webhook, WebhookConfiguration config)
    {
        try
        {
            var timestamp = webhook.Headers.GetValueOrDefault("stripe-timestamp", "");
            var payload = $"{timestamp}.{webhook.RawPayload}";
            
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(config.WebhookSecret));
            var computedSignature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLower();
            
            return webhook.Signature.Contains(computedSignature);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying Stripe signature");
            return false;
        }
    }

    private bool VerifyMockGatewaySignature(PaymentWebhookDto webhook, WebhookConfiguration config)
    {
        try
        {
            // Simple verification for mock gateway
            var dataToSign = $"{webhook.PaymentIntentId}|{webhook.GatewayTransactionId}|{webhook.Status}|{webhook.Amount}";
            
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(config.WebhookSecret));
            var computedSignature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(dataToSign))).ToLower();
            
            return computedSignature == webhook.Signature?.ToLower();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying mock gateway signature");
            return false;
        }
    }

    public async Task<IdempotencyCheckDto> CheckIdempotencyAsync(string eventId, string gatewayName)
    {
        try
        {
            var existingEvent = await _context.WebhookEventLogs
                .FirstOrDefaultAsync(w => w.EventId == eventId && w.GatewayName == gatewayName);

            if (existingEvent == null)
            {
                return new IdempotencyCheckDto
                {
                    IsDuplicate = false,
                    EventId = eventId,
                    CheckMethod = "Database"
                };
            }

            // Check if event was processed successfully
            var wasSuccessful = existingEvent.Status == "Processed";
            var shouldReprocess = !wasSuccessful && existingEvent.ProcessingAttempts < 3;

            return new IdempotencyCheckDto
            {
                IsDuplicate = true,
                EventId = eventId,
                ExistingStatus = existingEvent.Status,
                PreviousProcessingTime = existingEvent.ProcessedAt,
                PreviousResult = existingEvent.ProcessingResult,
                ShouldReprocess = shouldReprocess,
                CheckMethod = "Database"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking idempotency for event: {EventId}", eventId);
            
            // In case of error, allow processing to avoid blocking legitimate webhooks
            return new IdempotencyCheckDto
            {
                IsDuplicate = false,
                EventId = eventId,
                CheckMethod = "Error - DefaultToProcess"
            };
        }
    }

    private async Task<bool> AcquireProcessingLockAsync(string eventId, string gatewayName)
    {
        try
        {
            var lockEntry = new WebhookProcessingLock
            {
                LockId = Guid.NewGuid(),
                EventId = eventId,
                GatewayName = gatewayName,
                ProcessingInstanceId = _processingInstanceId,
                LockedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5), // 5-minute lock timeout
                LockStatus = "Active"
            };

            _context.WebhookProcessingLocks.Add(lockEntry);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (DbUpdateException)
        {
            // Unique constraint violation - lock already exists
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error acquiring processing lock for event: {EventId}", eventId);
            return false;
        }
    }

    private async Task ReleaseProcessingLockAsync(string eventId, string gatewayName)
    {
        try
        {
            var lockEntry = await _context.WebhookProcessingLocks
                .FirstOrDefaultAsync(l => l.EventId == eventId && 
                                         l.GatewayName == gatewayName && 
                                         l.ProcessingInstanceId == _processingInstanceId);

            if (lockEntry != null)
            {
                lockEntry.LockStatus = "Released";
                lockEntry.ReleasedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error releasing processing lock for event: {EventId}", eventId);
        }
    }

    private async Task LogWebhookEventAsync(PaymentWebhookDto webhook, string status, string? error, bool signatureVerified, double? processingTimeMs)
    {
        try
        {
            var existingLog = await _context.WebhookEventLogs
                .FirstOrDefaultAsync(w => w.EventId == webhook.EventId && w.GatewayName == webhook.GatewayName);

            if (existingLog != null)
            {
                // Update existing log
                existingLog.Status = status;
                existingLog.ProcessingError = error;
                existingLog.ProcessingAttempts++;
                existingLog.ProcessingTimeMs = processingTimeMs;
                if (status == "Processed")
                    existingLog.ProcessedAt = DateTime.UtcNow;
                existingLog.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                // Create new log entry
                var logEntry = new WebhookEventLog
                {
                    WebhookEventLogId = Guid.NewGuid(),
                    EventId = webhook.EventId,
                    EventType = webhook.EventType,
                    GatewayName = webhook.GatewayName,
                    PaymentIntentId = webhook.PaymentIntentId,
                    GatewayTransactionId = webhook.GatewayTransactionId,
                    Status = status,
                    Amount = webhook.Amount,
                    Currency = webhook.Currency,
                    EventTimestamp = webhook.EventTimestamp,
                    RawPayload = webhook.RawPayload,
                    Signature = webhook.Signature,
                    SignatureVerified = signatureVerified,
                    ProcessingAttempts = 1,
                    ProcessingError = error,
                    EventData = JsonSerializer.Serialize(webhook.EventData),
                    Headers = JsonSerializer.Serialize(webhook.Headers),
                    ProcessingTimeMs = processingTimeMs
                };

                _context.WebhookEventLogs.Add(logEntry);
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging webhook event: {EventId}", webhook.EventId);
        }
    }

    private async Task UpdateWebhookEventLogAsync(string eventId, string status, string? message, double processingTimeMs, WebhookProcessingResultDto result)
    {
        try
        {
            var logEntry = await _context.WebhookEventLogs
                .FirstOrDefaultAsync(w => w.EventId == eventId);

            if (logEntry != null)
            {
                logEntry.Status = status;
                logEntry.ProcessedAt = DateTime.UtcNow;
                logEntry.ProcessingTimeMs = processingTimeMs;
                logEntry.ProcessingResult = JsonSerializer.Serialize(result);
                logEntry.ProcessingNotes = message;
                logEntry.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating webhook event log: {EventId}", eventId);
        }
    }

    private async Task ScheduleWebhookRetryAsync(PaymentWebhookDto webhook, string retryReason)
    {
        try
        {
            var config = await GetWebhookConfigurationAsync(webhook.GatewayName);
            if (config == null || !config.EnableRetries)
                return;

            var logEntry = await _context.WebhookEventLogs
                .FirstOrDefaultAsync(w => w.EventId == webhook.EventId);

            if (logEntry == null || logEntry.ProcessingAttempts >= config.MaxRetryAttempts)
                return;

            var retryDelay = TimeSpan.FromMinutes(config.RetryDelayMinutes * logEntry.ProcessingAttempts);
            var scheduledAt = DateTime.UtcNow.Add(retryDelay);

            var retryEntry = new WebhookRetryQueue
            {
                RetryQueueId = Guid.NewGuid(),
                WebhookEventLogId = logEntry.WebhookEventLogId,
                EventId = webhook.EventId,
                RetryAttempt = logEntry.ProcessingAttempts + 1,
                ScheduledAt = scheduledAt,
                RetryReason = retryReason,
                Status = "Pending"
            };

            _context.WebhookRetryQueues.Add(retryEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Scheduled webhook retry: EventId={EventId}, Attempt={Attempt}, ScheduledAt={ScheduledAt}",
                webhook.EventId, retryEntry.RetryAttempt, scheduledAt);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error scheduling webhook retry: {EventId}", webhook.EventId);
        }
    }

    private async Task<WebhookConfiguration?> GetWebhookConfigurationAsync(string gatewayName)
    {
        try
        {
            return await _context.WebhookConfigurations
                .FirstOrDefaultAsync(c => c.GatewayName == gatewayName && c.IsEnabled);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting webhook configuration for gateway: {GatewayName}", gatewayName);
            return null;
        }
    }

    public async Task<WebhookEventStatusDto> GetWebhookEventStatusAsync(string eventId)
    {
        try
        {
            var eventLog = await _context.WebhookEventLogs
                .FirstOrDefaultAsync(w => w.EventId == eventId);

            if (eventLog == null)
            {
                return new WebhookEventStatusDto
                {
                    EventId = eventId,
                    Status = "NotFound"
                };
            }

            return new WebhookEventStatusDto
            {
                EventId = eventLog.EventId,
                EventType = eventLog.EventType,
                PaymentIntentId = eventLog.PaymentIntentId ?? string.Empty,
                Status = eventLog.Status,
                AttemptCount = eventLog.ProcessingAttempts,
                FirstAttemptAt = eventLog.ReceivedAt,
                LastAttemptAt = eventLog.UpdatedAt,
                ProcessedAt = eventLog.ProcessedAt,
                ErrorMessage = eventLog.ProcessingError,
                ProcessingNotes = eventLog.ProcessingNotes
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting webhook event status: {EventId}", eventId);
            throw;
        }
    }

    public async Task<List<WebhookEventStatusDto>> GetFailedWebhooksAsync(int page = 1, int pageSize = 20)
    {
        try
        {
            var failedWebhooks = await _context.WebhookEventLogs
                .Where(w => w.Status == "Failed")
                .OrderByDescending(w => w.ReceivedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(w => new WebhookEventStatusDto
                {
                    EventId = w.EventId,
                    EventType = w.EventType,
                    PaymentIntentId = w.PaymentIntentId ?? string.Empty,
                    Status = w.Status,
                    AttemptCount = w.ProcessingAttempts,
                    FirstAttemptAt = w.ReceivedAt,
                    LastAttemptAt = w.UpdatedAt,
                    ProcessedAt = w.ProcessedAt,
                    ErrorMessage = w.ProcessingError,
                    ProcessingNotes = w.ProcessingNotes
                })
                .ToListAsync();

            return failedWebhooks;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting failed webhooks");
            throw;
        }
    }

    public async Task<WebhookProcessingResultDto> RetryWebhookAsync(string eventId)
    {
        try
        {
            var eventLog = await _context.WebhookEventLogs
                .FirstOrDefaultAsync(w => w.EventId == eventId);

            if (eventLog == null)
            {
                return new WebhookProcessingResultDto
                {
                    IsSuccess = false,
                    EventId = eventId,
                    ProcessingStatus = "Failed",
                    Message = "Webhook event not found"
                };
            }

            if (eventLog.Status == "Processed")
            {
                return new WebhookProcessingResultDto
                {
                    IsSuccess = true,
                    EventId = eventId,
                    ProcessingStatus = "AlreadyProcessed",
                    Message = "Webhook already processed successfully"
                };
            }

            // Reconstruct webhook from stored data
            var webhook = new PaymentWebhookDto
            {
                EventId = eventLog.EventId,
                EventType = eventLog.EventType,
                PaymentIntentId = eventLog.PaymentIntentId ?? string.Empty,
                GatewayTransactionId = eventLog.GatewayTransactionId ?? string.Empty,
                GatewayName = eventLog.GatewayName,
                Status = eventLog.Status,
                Amount = eventLog.Amount ?? 0,
                Currency = eventLog.Currency ?? "INR",
                EventTimestamp = eventLog.EventTimestamp,
                Signature = eventLog.Signature ?? string.Empty,
                RawPayload = eventLog.RawPayload ?? string.Empty,
                EventData = string.IsNullOrEmpty(eventLog.EventData) 
                    ? new Dictionary<string, object>()
                    : JsonSerializer.Deserialize<Dictionary<string, object>>(eventLog.EventData) ?? new(),
                Headers = string.IsNullOrEmpty(eventLog.Headers)
                    ? new Dictionary<string, string>()
                    : JsonSerializer.Deserialize<Dictionary<string, string>>(eventLog.Headers) ?? new()
            };

            // Process the webhook
            return await ProcessWebhookAsync(webhook);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrying webhook: {EventId}", eventId);
            return new WebhookProcessingResultDto
            {
                IsSuccess = false,
                EventId = eventId,
                ProcessingStatus = "Failed",
                Message = $"Retry failed: {ex.Message}"
            };
        }
    }

    public async Task<WebhookBatchResultDto> ProcessWebhookBatchAsync(WebhookBatchProcessingDto batchRequest)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var results = new List<WebhookProcessingResultDto>();
        var errors = new List<string>();
        int processed = 0, failed = 0, skipped = 0;

        try
        {
            if (batchRequest.EnableParallelProcessing)
            {
                var semaphore = new SemaphoreSlim(batchRequest.MaxConcurrency);
                var tasks = batchRequest.Webhooks.Select(async webhook =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        var result = await ProcessWebhookAsync(webhook);
                        lock (results)
                        {
                            results.Add(result);
                            if (result.IsSuccess) processed++; else failed++;
                        }
                    }
                    catch (Exception ex)
                    {
                        lock (errors)
                        {
                            errors.Add($"Webhook {webhook.EventId}: {ex.Message}");
                            failed++;
                        }
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

                await Task.WhenAll(tasks);
            }
            else
            {
                foreach (var webhook in batchRequest.Webhooks)
                {
                    try
                    {
                        var result = await ProcessWebhookAsync(webhook);
                        results.Add(result);
                        
                        if (result.IsSuccess) processed++;
                        else
                        {
                            failed++;
                            if (!batchRequest.ContinueOnError) break;
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"Webhook {webhook.EventId}: {ex.Message}");
                        failed++;
                        if (!batchRequest.ContinueOnError) break;
                    }
                }
            }

            stopwatch.Stop();

            return new WebhookBatchResultDto
            {
                TotalWebhooks = batchRequest.Webhooks.Count,
                ProcessedSuccessfully = processed,
                Failed = failed,
                Skipped = skipped,
                TotalProcessingTime = stopwatch.Elapsed,
                Results = results,
                Errors = errors
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing webhook batch");
            stopwatch.Stop();

            return new WebhookBatchResultDto
            {
                TotalWebhooks = batchRequest.Webhooks.Count,
                ProcessedSuccessfully = processed,
                Failed = failed,
                Skipped = batchRequest.Webhooks.Count - processed - failed,
                TotalProcessingTime = stopwatch.Elapsed,
                Results = results,
                Errors = errors.Concat(new[] { $"Batch processing failed: {ex.Message}" }).ToList()
            };
        }
    }

    public async Task<WebhookAnalyticsDto> GetWebhookAnalyticsAsync(Guid societyId, DateTime fromDate, DateTime toDate)
    {
        try
        {
            var webhooks = await _context.WebhookEventLogs
                .Where(w => w.ReceivedAt >= fromDate && w.ReceivedAt <= toDate)
                .ToListAsync();

            var totalWebhooks = webhooks.Count;
            var successfulWebhooks = webhooks.Count(w => w.Status == "Processed");
            var failedWebhooks = webhooks.Count(w => w.Status == "Failed");
            var duplicateWebhooks = webhooks.Count(w => w.Status == "Duplicate");
            var successRate = totalWebhooks > 0 ? (double)successfulWebhooks / totalWebhooks * 100 : 0;

            var webhooksByGateway = webhooks
                .GroupBy(w => w.GatewayName)
                .ToDictionary(g => g.Key, g => g.Count());

            var webhooksByEventType = webhooks
                .GroupBy(w => w.EventType)
                .ToDictionary(g => g.Key, g => g.Count());

            var webhooksByStatus = webhooks
                .GroupBy(w => w.Status)
                .ToDictionary(g => g.Key, g => g.Count());

            var gatewayStats = webhooks
                .GroupBy(w => w.GatewayName)
                .ToDictionary(g => g.Key, g => new WebhookGatewayStatsDto
                {
                    GatewayName = g.Key,
                    TotalEvents = g.Count(),
                    SuccessfulEvents = g.Count(w => w.Status == "Processed"),
                    FailedEvents = g.Count(w => w.Status == "Failed"),
                    SuccessRate = g.Count() > 0 ? (double)g.Count(w => w.Status == "Processed") / g.Count() * 100 : 0,
                    AverageProcessingTime = g.Where(w => w.ProcessingTimeMs.HasValue).DefaultIfEmpty().Average(w => w?.ProcessingTimeMs ?? 0),
                    EventTypeBreakdown = g.GroupBy(w => w.EventType).ToDictionary(et => et.Key, et => et.Count()),
                    LastWebhookReceived = g.Max(w => w.ReceivedAt)
                });

            var dailyStats = webhooks
                .GroupBy(w => w.ReceivedAt.Date)
                .Select(g => new WebhookDailyStatsDto
                {
                    Date = g.Key,
                    TotalWebhooks = g.Count(),
                    SuccessfulWebhooks = g.Count(w => w.Status == "Processed"),
                    FailedWebhooks = g.Count(w => w.Status == "Failed"),
                    DuplicateWebhooks = g.Count(w => w.Status == "Duplicate"),
                    SuccessRate = g.Count() > 0 ? (double)g.Count(w => w.Status == "Processed") / g.Count() * 100 : 0,
                    EventsByType = g.GroupBy(w => w.EventType).ToDictionary(et => et.Key, et => et.Count())
                })
                .OrderBy(d => d.Date)
                .ToList();

            var recentFailures = await _context.WebhookEventLogs
                .Where(w => w.Status == "Failed" && w.ReceivedAt >= fromDate.AddDays(-7))
                .OrderByDescending(w => w.ReceivedAt)
                .Take(10)
                .Select(w => new WebhookEventStatusDto
                {
                    EventId = w.EventId,
                    EventType = w.EventType,
                    PaymentIntentId = w.PaymentIntentId ?? string.Empty,
                    Status = w.Status,
                    AttemptCount = w.ProcessingAttempts,
                    FirstAttemptAt = w.ReceivedAt,
                    ErrorMessage = w.ProcessingError
                })
                .ToListAsync();

            return new WebhookAnalyticsDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                TotalWebhooks = totalWebhooks,
                SuccessfulWebhooks = successfulWebhooks,
                FailedWebhooks = failedWebhooks,
                DuplicateWebhooks = duplicateWebhooks,
                SuccessRate = Math.Round(successRate, 2),
                WebhooksByGateway = webhooksByGateway,
                WebhooksByEventType = webhooksByEventType,
                WebhooksByStatus = webhooksByStatus,
                GatewayStats = gatewayStats,
                DailyStats = dailyStats,
                RecentFailures = recentFailures
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting webhook analytics for society: {SocietyId}", societyId);
            throw;
        }
    }

    public async Task ProcessRetryQueueAsync()
    {
        try
        {
            var retryItems = await _context.WebhookRetryQueues
                .Include(r => r.WebhookEventLog)
                .Where(r => r.Status == "Pending" && r.ScheduledAt <= DateTime.UtcNow)
                .Take(100) // Process max 100 retries per batch
                .ToListAsync();

            foreach (var retryItem in retryItems)
            {
                try
                {
                    retryItem.Status = "Processing";
                    await _context.SaveChangesAsync();

                    var result = await RetryWebhookAsync(retryItem.EventId);

                    retryItem.Status = result.IsSuccess ? "Completed" : "Failed";
                    retryItem.ProcessedAt = DateTime.UtcNow;
                    retryItem.LastError = result.IsSuccess ? null : result.Message;
                    retryItem.UpdatedAt = DateTime.UtcNow;

                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing retry for event: {EventId}", retryItem.EventId);
                    
                    retryItem.Status = "Failed";
                    retryItem.LastError = ex.Message;
                    retryItem.UpdatedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
            }

            if (retryItems.Any())
            {
                _logger.LogInformation("Processed {Count} webhook retries", retryItems.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing webhook retry queue");
        }
    }

    public async Task CleanupOldWebhookLogsAsync(int retentionDays = 90)
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);

            var oldLogs = await _context.WebhookEventLogs
                .Where(w => w.ReceivedAt < cutoffDate && (w.Status == "Processed" || w.Status == "Failed"))
                .ToListAsync();

            if (oldLogs.Any())
            {
                _context.WebhookEventLogs.RemoveRange(oldLogs);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Cleaned up {Count} old webhook logs older than {Days} days", 
                    oldLogs.Count, retentionDays);
            }

            // Also cleanup old retry queue entries
            var oldRetries = await _context.WebhookRetryQueues
                .Where(r => r.CreatedAt < cutoffDate && (r.Status == "Completed" || r.Status == "Failed"))
                .ToListAsync();

            if (oldRetries.Any())
            {
                _context.WebhookRetryQueues.RemoveRange(oldRetries);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Cleaned up {Count} old webhook retries older than {Days} days",
                    oldRetries.Count, retentionDays);
            }

            // Cleanup expired processing locks
            var expiredLocks = await _context.WebhookProcessingLocks
                .Where(l => l.ExpiresAt < DateTime.UtcNow || l.LockedAt < cutoffDate)
                .ToListAsync();

            if (expiredLocks.Any())
            {
                _context.WebhookProcessingLocks.RemoveRange(expiredLocks);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Cleaned up {Count} expired webhook processing locks", expiredLocks.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up old webhook logs");
        }
    }
}