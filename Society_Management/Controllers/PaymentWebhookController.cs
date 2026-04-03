using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using System.Text.Json;
using Society_Management.Models.DTOs.Payment;
using Society_Management.Services;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for handling payment webhook notifications from various payment gateways
/// </summary>
[ApiController]
[Route("api/webhooks/payments")]
[AllowAnonymous] // Webhooks don't use standard authentication
public class PaymentWebhookController : ControllerBase
{
    private readonly IPaymentWebhookService _webhookService;
    private readonly ILogger<PaymentWebhookController> _logger;

    public PaymentWebhookController(
        IPaymentWebhookService webhookService,
        ILogger<PaymentWebhookController> logger)
    {
        _webhookService = webhookService;
        _logger = logger;
    }

    /// <summary>
    /// Webhook endpoint for Razorpay payment notifications
    /// </summary>
    /// <param name="payload">Raw webhook payload</param>
    /// <returns>Webhook processing result</returns>
    [HttpPost("razorpay")]
    public async Task<IActionResult> HandleRazorpayWebhook()
    {
        try
        {
            var webhook = await ParseRazorpayWebhookAsync();
            if (webhook == null)
            {
                return BadRequest(new { message = "Invalid webhook payload" });
            }

            var result = await _webhookService.ProcessWebhookAsync(webhook);

            return result.IsSuccess 
                ? Ok(new { status = "success", message = result.Message })
                : BadRequest(new { status = "error", message = result.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Razorpay webhook");
            return StatusCode(500, new { status = "error", message = "Internal server error" });
        }
    }

    /// <summary>
    /// Webhook endpoint for PayPal payment notifications
    /// </summary>
    /// <returns>Webhook processing result</returns>
    [HttpPost("paypal")]
    public async Task<IActionResult> HandlePayPalWebhook()
    {
        try
        {
            var webhook = await ParsePayPalWebhookAsync();
            if (webhook == null)
            {
                return BadRequest(new { message = "Invalid webhook payload" });
            }

            var result = await _webhookService.ProcessWebhookAsync(webhook);

            return result.IsSuccess 
                ? Ok(new { status = "success", message = result.Message })
                : BadRequest(new { status = "error", message = result.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing PayPal webhook");
            return StatusCode(500, new { status = "error", message = "Internal server error" });
        }
    }

    /// <summary>
    /// Webhook endpoint for Stripe payment notifications
    /// </summary>
    /// <returns>Webhook processing result</returns>
    [HttpPost("stripe")]
    public async Task<IActionResult> HandleStripeWebhook()
    {
        try
        {
            var webhook = await ParseStripeWebhookAsync();
            if (webhook == null)
            {
                return BadRequest(new { message = "Invalid webhook payload" });
            }

            var result = await _webhookService.ProcessWebhookAsync(webhook);

            return result.IsSuccess 
                ? Ok(new { status = "success", message = result.Message })
                : BadRequest(new { status = "error", message = result.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Stripe webhook");
            return StatusCode(500, new { status = "error", message = "Internal server error" });
        }
    }

    /// <summary>
    /// Webhook endpoint for Mock Gateway payment notifications (for testing)
    /// </summary>
    /// <returns>Webhook processing result</returns>
    [HttpPost("mock")]
    public async Task<IActionResult> HandleMockGatewayWebhook()
    {
        try
        {
            var webhook = await ParseMockGatewayWebhookAsync();
            if (webhook == null)
            {
                return BadRequest(new { message = "Invalid webhook payload" });
            }

            var result = await _webhookService.ProcessWebhookAsync(webhook);

            return result.IsSuccess 
                ? Ok(new { status = "success", message = result.Message })
                : BadRequest(new { status = "error", message = result.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Mock Gateway webhook");
            return StatusCode(500, new { status = "error", message = "Internal server error" });
        }
    }

    /// <summary>
    /// Generic webhook endpoint that auto-detects gateway from headers or payload
    /// </summary>
    /// <returns>Webhook processing result</returns>
    [HttpPost("generic")]
    public async Task<IActionResult> HandleGenericWebhook()
    {
        try
        {
            var webhook = await ParseGenericWebhookAsync();
            if (webhook == null)
            {
                return BadRequest(new { message = "Invalid or unsupported webhook payload" });
            }

            var result = await _webhookService.ProcessWebhookAsync(webhook);

            return result.IsSuccess 
                ? Ok(new { status = "success", message = result.Message })
                : BadRequest(new { status = "error", message = result.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing generic webhook");
            return StatusCode(500, new { status = "error", message = "Internal server error" });
        }
    }

    /// <summary>
    /// Batch webhook processing endpoint for high-volume scenarios
    /// </summary>
    /// <param name="batchRequest">Batch of webhooks to process</param>
    /// <returns>Batch processing results</returns>
    [HttpPost("batch")]
    public async Task<IActionResult> ProcessWebhookBatch([FromBody] WebhookBatchProcessingDto batchRequest)
    {
        try
        {
            if (batchRequest?.Webhooks == null || !batchRequest.Webhooks.Any())
            {
                return BadRequest(new { message = "No webhooks provided for batch processing" });
            }

            if (batchRequest.Webhooks.Count > 100)
            {
                return BadRequest(new { message = "Batch size cannot exceed 100 webhooks" });
            }

            var result = await _webhookService.ProcessWebhookBatchAsync(batchRequest);

            return Ok(new 
            { 
                status = "completed",
                summary = result,
                message = $"Processed {result.ProcessedSuccessfully} of {result.TotalWebhooks} webhooks successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing webhook batch");
            return StatusCode(500, new { status = "error", message = "Internal server error" });
        }
    }

    /// <summary>
    /// Get webhook event status by event ID
    /// </summary>
    /// <param name="eventId">Webhook event ID</param>
    /// <returns>Event status information</returns>
    [HttpGet("status/{eventId}")]
    public async Task<IActionResult> GetWebhookStatus(string eventId)
    {
        try
        {
            if (string.IsNullOrEmpty(eventId))
            {
                return BadRequest(new { message = "Event ID is required" });
            }

            var status = await _webhookService.GetWebhookEventStatusAsync(eventId);
            return Ok(status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting webhook status for event: {EventId}", eventId);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Get list of failed webhooks for manual retry
    /// </summary>
    /// <param name="page">Page number</param>
    /// <param name="pageSize">Number of items per page</param>
    /// <returns>List of failed webhooks</returns>
    [HttpGet("failed")]
    public async Task<IActionResult> GetFailedWebhooks([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        try
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var failedWebhooks = await _webhookService.GetFailedWebhooksAsync(page, pageSize);
            
            return Ok(new 
            { 
                status = "success",
                data = failedWebhooks,
                page = page,
                pageSize = pageSize,
                count = failedWebhooks.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting failed webhooks");
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Manually retry a failed webhook
    /// </summary>
    /// <param name="eventId">Event ID to retry</param>
    /// <returns>Retry result</returns>
    [HttpPost("retry/{eventId}")]
    public async Task<IActionResult> RetryWebhook(string eventId)
    {
        try
        {
            if (string.IsNullOrEmpty(eventId))
            {
                return BadRequest(new { message = "Event ID is required" });
            }

            var result = await _webhookService.RetryWebhookAsync(eventId);

            return result.IsSuccess 
                ? Ok(new { status = "success", message = result.Message, result = result })
                : BadRequest(new { status = "error", message = result.Message, result = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrying webhook: {EventId}", eventId);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Get webhook analytics for a date range
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="fromDate">Start date (optional)</param>
    /// <param name="toDate">End date (optional)</param>
    /// <returns>Webhook analytics data</returns>
    [HttpGet("analytics")]
    public async Task<IActionResult> GetWebhookAnalytics(
        [FromQuery] Guid societyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            if (societyId == Guid.Empty)
            {
                return BadRequest(new { message = "Valid Society ID is required" });
            }

            fromDate ??= DateTime.UtcNow.AddDays(-30);
            toDate ??= DateTime.UtcNow;

            if (fromDate > toDate)
            {
                return BadRequest(new { message = "From date cannot be greater than to date" });
            }

            var analytics = await _webhookService.GetWebhookAnalyticsAsync(societyId, fromDate.Value, toDate.Value);
            
            return Ok(new 
            { 
                status = "success",
                analytics = analytics,
                dateRange = new { from = fromDate, to = toDate }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting webhook analytics for society: {SocietyId}", societyId);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Health check endpoint for webhook service
    /// </summary>
    /// <returns>Service health status</returns>
    [HttpGet("health")]
    public IActionResult HealthCheck()
    {
        return Ok(new 
        { 
            status = "healthy",
            service = "PaymentWebhookController",
            timestamp = DateTime.UtcNow,
            version = "1.0.0"
        });
    }

    #region Private Helper Methods

    private async Task<PaymentWebhookDto?> ParseRazorpayWebhookAsync()
    {
        try
        {
            var rawPayload = await GetRawPayloadAsync();
            var signature = Request.Headers["X-Razorpay-Signature"].FirstOrDefault();

            if (string.IsNullOrEmpty(rawPayload) || string.IsNullOrEmpty(signature))
            {
                return null;
            }

            var eventData = JsonSerializer.Deserialize<JsonElement>(rawPayload);
            var paymentEntity = eventData.GetProperty("payload").GetProperty("payment").GetProperty("entity");

            return new PaymentWebhookDto
            {
                EventId = eventData.GetProperty("event").GetProperty("id").GetString() ?? Guid.NewGuid().ToString(),
                EventType = eventData.GetProperty("event").GetString() ?? "unknown",
                PaymentIntentId = paymentEntity.GetProperty("order_id").GetString() ?? string.Empty,
                GatewayTransactionId = paymentEntity.GetProperty("id").GetString() ?? string.Empty,
                GatewayName = "Razorpay",
                Status = paymentEntity.GetProperty("status").GetString() ?? string.Empty,
                Amount = paymentEntity.GetProperty("amount").GetInt32() / 100m, // Razorpay sends in paise
                Currency = paymentEntity.GetProperty("currency").GetString() ?? "INR",
                EventTimestamp = DateTimeOffset.FromUnixTimeSeconds(
                    eventData.GetProperty("created_at").GetInt64()).DateTime,
                Signature = signature,
                RawPayload = rawPayload,
                Headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString())
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing Razorpay webhook");
            return null;
        }
    }

    private async Task<PaymentWebhookDto?> ParsePayPalWebhookAsync()
    {
        try
        {
            var rawPayload = await GetRawPayloadAsync();
            var signature = Request.Headers["PAYPAL-TRANSMISSION-SIG"].FirstOrDefault();

            if (string.IsNullOrEmpty(rawPayload) || string.IsNullOrEmpty(signature))
            {
                return null;
            }

            var eventData = JsonSerializer.Deserialize<JsonElement>(rawPayload);

            return new PaymentWebhookDto
            {
                EventId = eventData.GetProperty("id").GetString() ?? Guid.NewGuid().ToString(),
                EventType = eventData.GetProperty("event_type").GetString() ?? "unknown",
                PaymentIntentId = eventData.GetProperty("resource").GetProperty("invoice_id").GetString() ?? string.Empty,
                GatewayTransactionId = eventData.GetProperty("resource").GetProperty("id").GetString() ?? string.Empty,
                GatewayName = "PayPal",
                Status = eventData.GetProperty("resource").GetProperty("state").GetString() ?? string.Empty,
                Amount = decimal.Parse(eventData.GetProperty("resource").GetProperty("amount").GetProperty("total").GetString() ?? "0"),
                Currency = eventData.GetProperty("resource").GetProperty("amount").GetProperty("currency").GetString() ?? "USD",
                EventTimestamp = DateTime.Parse(eventData.GetProperty("create_time").GetString() ?? DateTime.UtcNow.ToString()),
                Signature = signature,
                RawPayload = rawPayload,
                Headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString())
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing PayPal webhook");
            return null;
        }
    }

    private async Task<PaymentWebhookDto?> ParseStripeWebhookAsync()
    {
        try
        {
            var rawPayload = await GetRawPayloadAsync();
            var signature = Request.Headers["Stripe-Signature"].FirstOrDefault();

            if (string.IsNullOrEmpty(rawPayload) || string.IsNullOrEmpty(signature))
            {
                return null;
            }

            var eventData = JsonSerializer.Deserialize<JsonElement>(rawPayload);
            var dataObject = eventData.GetProperty("data").GetProperty("object");

            return new PaymentWebhookDto
            {
                EventId = eventData.GetProperty("id").GetString() ?? Guid.NewGuid().ToString(),
                EventType = eventData.GetProperty("type").GetString() ?? "unknown",
                PaymentIntentId = dataObject.GetProperty("payment_intent").GetString() ?? string.Empty,
                GatewayTransactionId = dataObject.GetProperty("id").GetString() ?? string.Empty,
                GatewayName = "Stripe",
                Status = dataObject.GetProperty("status").GetString() ?? string.Empty,
                Amount = dataObject.GetProperty("amount").GetInt32() / 100m, // Stripe sends in cents
                Currency = dataObject.GetProperty("currency").GetString() ?? "usd",
                EventTimestamp = DateTimeOffset.FromUnixTimeSeconds(
                    eventData.GetProperty("created").GetInt64()).DateTime,
                Signature = signature,
                RawPayload = rawPayload,
                Headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString())
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing Stripe webhook");
            return null;
        }
    }

    private async Task<PaymentWebhookDto?> ParseMockGatewayWebhookAsync()
    {
        try
        {
            var rawPayload = await GetRawPayloadAsync();
            var signature = Request.Headers["X-Mock-Signature"].FirstOrDefault();

            if (string.IsNullOrEmpty(rawPayload))
            {
                return null;
            }

            var eventData = JsonSerializer.Deserialize<JsonElement>(rawPayload);

            return new PaymentWebhookDto
            {
                EventId = eventData.GetProperty("eventId").GetString() ?? Guid.NewGuid().ToString(),
                EventType = eventData.GetProperty("eventType").GetString() ?? "unknown",
                PaymentIntentId = eventData.GetProperty("paymentIntentId").GetString() ?? string.Empty,
                GatewayTransactionId = eventData.GetProperty("transactionId").GetString() ?? string.Empty,
                GatewayName = "MockGateway",
                Status = eventData.GetProperty("status").GetString() ?? string.Empty,
                Amount = eventData.GetProperty("amount").GetDecimal(),
                Currency = eventData.GetProperty("currency").GetString() ?? "INR",
                EventTimestamp = DateTime.Parse(eventData.GetProperty("timestamp").GetString() ?? DateTime.UtcNow.ToString()),
                Signature = signature ?? string.Empty,
                RawPayload = rawPayload,
                Headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString())
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing Mock Gateway webhook");
            return null;
        }
    }

    private async Task<PaymentWebhookDto?> ParseGenericWebhookAsync()
    {
        try
        {
            // Auto-detect gateway from headers or payload structure
            var userAgent = Request.Headers["User-Agent"].FirstOrDefault() ?? string.Empty;
            var contentType = Request.ContentType ?? string.Empty;

            if (Request.Headers.ContainsKey("X-Razorpay-Signature"))
            {
                return await ParseRazorpayWebhookAsync();
            }
            else if (Request.Headers.ContainsKey("PAYPAL-TRANSMISSION-SIG"))
            {
                return await ParsePayPalWebhookAsync();
            }
            else if (Request.Headers.ContainsKey("Stripe-Signature"))
            {
                return await ParseStripeWebhookAsync();
            }
            else if (Request.Headers.ContainsKey("X-Mock-Signature") || userAgent.Contains("MockGateway"))
            {
                return await ParseMockGatewayWebhookAsync();
            }

            _logger.LogWarning("Could not determine gateway type for generic webhook");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing generic webhook");
            return null;
        }
    }

    private async Task<string> GetRawPayloadAsync()
    {
        Request.EnableBuffering();
        Request.Body.Position = 0;
        
        using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
        var payload = await reader.ReadToEndAsync();
        
        Request.Body.Position = 0;
        return payload;
    }

    #endregion
}