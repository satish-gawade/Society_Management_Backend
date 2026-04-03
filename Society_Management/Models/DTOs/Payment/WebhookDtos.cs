namespace Society_Management.Models.DTOs.Payment;

/// <summary>
/// Webhook event received from payment gateway
/// </summary>
public class PaymentWebhookDto
{
    public string EventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty; // payment.captured, payment.failed, payment.authorized, etc.
    public string PaymentIntentId { get; set; } = string.Empty;
    public string GatewayTransactionId { get; set; } = string.Empty;
    public string GatewayName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public DateTime EventTimestamp { get; set; }
    public string Signature { get; set; } = string.Empty;
    public string RawPayload { get; set; } = string.Empty;
    public Dictionary<string, object> EventData { get; set; } = new();
    public Dictionary<string, string> Headers { get; set; } = new();
}

/// <summary>
/// Response for webhook processing
/// </summary>
public class WebhookProcessingResultDto
{
    public bool IsSuccess { get; set; }
    public string EventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string ProcessingStatus { get; set; } = string.Empty; // Processed, Duplicate, Failed, Invalid
    public string Message { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
    public bool RequiresRetry { get; set; }
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}

/// <summary>
/// Webhook event processing status
/// </summary>
public class WebhookEventStatusDto
{
    public string EventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string PaymentIntentId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // Pending, Processing, Processed, Failed
    public int AttemptCount { get; set; }
    public DateTime FirstAttemptAt { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ProcessingNotes { get; set; }
}

/// <summary>
/// Webhook signature verification result
/// </summary>
public class WebhookSignatureVerificationDto
{
    public bool IsValid { get; set; }
    public string GatewayName { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
    public string Algorithm { get; set; } = string.Empty;
    public string ExpectedSignature { get; set; } = string.Empty;
    public string ReceivedSignature { get; set; } = string.Empty;
    public string VerificationMethod { get; set; } = string.Empty;
    public DateTime VerifiedAt { get; set; } = DateTime.UtcNow;
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Idempotency check result
/// </summary>
public class IdempotencyCheckDto
{
    public bool IsDuplicate { get; set; }
    public string EventId { get; set; } = string.Empty;
    public string? ExistingStatus { get; set; }
    public DateTime? PreviousProcessingTime { get; set; }
    public string? PreviousResult { get; set; }
    public bool ShouldReprocess { get; set; }
    public string CheckMethod { get; set; } = string.Empty;
}

/// <summary>
/// Webhook processing configuration
/// </summary>
public class WebhookConfigurationDto
{
    public string GatewayName { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public string SignatureHeader { get; set; } = string.Empty;
    public string SignatureAlgorithm { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public int MaxRetryAttempts { get; set; } = 3;
    public int RetryDelayMinutes { get; set; } = 5;
    public List<string> SupportedEvents { get; set; } = new();
    public bool RequireSignatureVerification { get; set; } = true;
    public bool EnableIdempotencyCheck { get; set; } = true;
    public int IdempotencyWindowHours { get; set; } = 24;
}

/// <summary>
/// Webhook analytics data
/// </summary>
public class WebhookAnalyticsDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int TotalWebhooks { get; set; }
    public int SuccessfulWebhooks { get; set; }
    public int FailedWebhooks { get; set; }
    public int DuplicateWebhooks { get; set; }
    public double SuccessRate { get; set; }
    public Dictionary<string, int> WebhooksByGateway { get; set; } = new();
    public Dictionary<string, int> WebhooksByEventType { get; set; } = new();
    public Dictionary<string, int> WebhooksByStatus { get; set; } = new();
    public Dictionary<string, WebhookGatewayStatsDto> GatewayStats { get; set; } = new();
    public List<WebhookDailyStatsDto> DailyStats { get; set; } = new();
    public List<WebhookEventStatusDto> RecentFailures { get; set; } = new();
}

/// <summary>
/// Gateway-specific webhook statistics
/// </summary>
public class WebhookGatewayStatsDto
{
    public string GatewayName { get; set; } = string.Empty;
    public int TotalEvents { get; set; }
    public int SuccessfulEvents { get; set; }
    public int FailedEvents { get; set; }
    public double SuccessRate { get; set; }
    public double AverageProcessingTime { get; set; }
    public Dictionary<string, int> EventTypeBreakdown { get; set; } = new();
    public DateTime LastWebhookReceived { get; set; }
}

/// <summary>
/// Daily webhook statistics
/// </summary>
public class WebhookDailyStatsDto
{
    public DateTime Date { get; set; }
    public int TotalWebhooks { get; set; }
    public int SuccessfulWebhooks { get; set; }
    public int FailedWebhooks { get; set; }
    public int DuplicateWebhooks { get; set; }
    public double SuccessRate { get; set; }
    public Dictionary<string, int> EventsByType { get; set; } = new();
}

/// <summary>
/// Webhook retry configuration
/// </summary>
public class WebhookRetryDto
{
    public string EventId { get; set; } = string.Empty;
    public int RetryAttempt { get; set; }
    public DateTime ScheduledAt { get; set; }
    public string RetryReason { get; set; } = string.Empty;
    public Dictionary<string, object> RetryContext { get; set; } = new();
}

/// <summary>
/// Webhook batch processing request
/// </summary>
public class WebhookBatchProcessingDto
{
    public List<PaymentWebhookDto> Webhooks { get; set; } = new();
    public bool ContinueOnError { get; set; } = true;
    public bool EnableParallelProcessing { get; set; } = false;
    public int MaxConcurrency { get; set; } = 5;
    public TimeSpan ProcessingTimeout { get; set; } = TimeSpan.FromMinutes(5);
}

/// <summary>
/// Webhook batch processing result
/// </summary>
public class WebhookBatchResultDto
{
    public int TotalWebhooks { get; set; }
    public int ProcessedSuccessfully { get; set; }
    public int Failed { get; set; }
    public int Skipped { get; set; }
    public TimeSpan TotalProcessingTime { get; set; }
    public List<WebhookProcessingResultDto> Results { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}