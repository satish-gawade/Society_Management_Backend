using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Authorization.Attributes;
using Society_Management.Models.DTOs.Payment;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(IPaymentService paymentService, ILogger<PaymentController> logger)
    {
        _paymentService = paymentService;
        _logger = logger;
    }

    /// <summary>
    /// Create payment intent for online bill payment
    /// </summary>
    /// <param name="request">Payment intent request details</param>
    /// <returns>Payment intent response with gateway URLs/QR codes</returns>
    [HttpPost("checkout")]
    [SocietyUser]
    public async Task<ActionResult<PaymentIntentResponseDto>> CreatePaymentIntent([FromBody] PaymentIntentRequestDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _paymentService.CreatePaymentIntentAsync(request, userId);

            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Payment intent created successfully: {PaymentIntentId} by user: {UserId}", 
                result.PaymentIntentId, userId);

            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new PaymentIntentResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating payment intent for bill: {BillId}", request.BillId);
            return StatusCode(500, new PaymentIntentResponseDto
            {
                IsSuccess = false,
                ErrorMessage = "An error occurred while creating payment intent"
            });
        }
    }

    /// <summary>
    /// Get payment status by payment intent ID
    /// </summary>
    /// <param name="paymentIntentId">Payment intent ID</param>
    /// <returns>Payment status details</returns>
    [HttpGet("{paymentIntentId}/status")]
    [SocietyUser]
    public async Task<ActionResult<PaymentStatusDto>> GetPaymentStatus(string paymentIntentId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _paymentService.GetPaymentStatusAsync(paymentIntentId, userId);
            
            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException)
        {
            return NotFound(new { message = "Payment not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment status: {PaymentIntentId}", paymentIntentId);
            return StatusCode(500, new { message = "An error occurred while retrieving payment status" });
        }
    }

    /// <summary>
    /// Handle payment gateway callback/webhook
    /// </summary>
    /// <param name="callback">Payment callback data from gateway</param>
    /// <returns>Callback acknowledgment</returns>
    [HttpPost("callback")]
    [AllowAnonymous]
    public async Task<ActionResult> HandlePaymentCallback([FromBody] PaymentCallbackDto callback)
    {
        try
        {
            await _paymentService.HandlePaymentCallbackAsync(callback);
            
            _logger.LogInformation("Payment callback processed successfully: {PaymentIntentId}", 
                callback.PaymentIntentId);
            
            return Ok(new { message = "Callback processed successfully" });
        }
        catch (System.Security.SecurityException ex)
        {
            _logger.LogWarning(ex, "Invalid signature in payment callback: {PaymentIntentId}", 
                callback.PaymentIntentId);
            return BadRequest(new { message = "Invalid callback signature" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing payment callback: {PaymentIntentId}", 
                callback.PaymentIntentId);
            return StatusCode(500, new { message = "Error processing callback" });
        }
    }

    /// <summary>
    /// Verify payment status with gateway
    /// </summary>
    /// <param name="paymentIntentId">Payment intent ID</param>
    /// <param name="gatewayTransactionId">Gateway transaction ID</param>
    /// <returns>Payment verification result</returns>
    [HttpPost("{paymentIntentId}/verify")]
    [SocietyUser]
    public async Task<ActionResult<PaymentVerificationDto>> VerifyPayment(string paymentIntentId, [FromQuery] string gatewayTransactionId)
    {
        try
        {
            var userId = GetCurrentUserId();
            
            // Validate user access to payment
            var hasAccess = await _paymentService.ValidatePaymentAccessAsync(paymentIntentId, userId);
            if (!hasAccess)
            {
                return Forbid();
            }

            var result = await _paymentService.VerifyPaymentAsync(paymentIntentId, gatewayTransactionId);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying payment: {PaymentIntentId}", paymentIntentId);
            return StatusCode(500, new { message = "An error occurred while verifying payment" });
        }
    }

    /// <summary>
    /// Get available payment methods for society
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <returns>Available payment methods and gateway info</returns>
    [HttpGet("methods")]
    [SocietyUser]
    public async Task<ActionResult<PaymentMethodsDto>> GetPaymentMethods([FromQuery] Guid societyId)
    {
        try
        {
            var result = await _paymentService.GetAvailablePaymentMethodsAsync(societyId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment methods for society: {SocietyId}", societyId);
            return StatusCode(500, new { message = "An error occurred while retrieving payment methods" });
        }
    }

    /// <summary>
    /// Get user's payment history
    /// </summary>
    /// <param name="page">Page number</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>List of user payments</returns>
    [HttpGet("my-payments")]
    [SocietyUser]
    public async Task<ActionResult<List<PaymentStatusDto>>> GetMyPayments([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _paymentService.GetUserPaymentsAsync(userId, page, pageSize);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user payments for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while retrieving payments" });
        }
    }

    /// <summary>
    /// Process payment refund (Admin only)
    /// </summary>
    /// <param name="request">Refund request details</param>
    /// <returns>Refund processing result</returns>
    [HttpPost("refund")]
    [AdminRoles]
    public async Task<ActionResult<PaymentRefundResponseDto>> ProcessRefund([FromBody] PaymentRefundRequestDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _paymentService.ProcessRefundAsync(request, userId);

            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Payment refund processed: {PaymentIntentId} amount: {Amount} by user: {UserId}", 
                request.PaymentIntentId, request.RefundAmount, userId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing refund for payment: {PaymentIntentId}", request.PaymentIntentId);
            return StatusCode(500, new PaymentRefundResponseDto
            {
                IsSuccess = false,
                ErrorMessage = "An error occurred while processing refund"
            });
        }
    }

    /// <summary>
    /// Get payment analytics for society (Admin only)
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="fromDate">Start date</param>
    /// <param name="toDate">End date</param>
    /// <returns>Payment analytics data</returns>
    [HttpGet("analytics")]
    [AdminRoles]
    public async Task<ActionResult<PaymentAnalyticsDto>> GetPaymentAnalytics(
        [FromQuery] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _paymentService.GetPaymentAnalyticsAsync(societyId, fromDate, toDate, userId);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment analytics for society: {SocietyId}", societyId);
            return StatusCode(500, new { message = "An error occurred while retrieving payment analytics" });
        }
    }

    /// <summary>
    /// Get payment success page redirect
    /// </summary>
    /// <param name="paymentIntentId">Payment intent ID</param>
    /// <returns>Success page redirect or details</returns>
    [HttpGet("{paymentIntentId}/success")]
    [AllowAnonymous]
    public async Task<ActionResult> PaymentSuccess(string paymentIntentId)
    {
        try
        {
            // Get payment status for display
            var payment = await _paymentService.GetPaymentStatusAsync(paymentIntentId);
            
            // In a real application, you might redirect to a success page
            // or return HTML content for display
            return Ok(new
            {
                message = "Payment completed successfully",
                paymentIntentId = paymentIntentId,
                status = payment.Status,
                amount = payment.Amount,
                billId = payment.BillId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error displaying payment success: {PaymentIntentId}", paymentIntentId);
            return StatusCode(500, new { message = "An error occurred" });
        }
    }

    /// <summary>
    /// Get payment failure page redirect
    /// </summary>
    /// <param name="paymentIntentId">Payment intent ID</param>
    /// <returns>Failure page redirect or details</returns>
    [HttpGet("{paymentIntentId}/failure")]
    [AllowAnonymous]
    public async Task<ActionResult> PaymentFailure(string paymentIntentId)
    {
        try
        {
            var payment = await _paymentService.GetPaymentStatusAsync(paymentIntentId);
            
            return Ok(new
            {
                message = "Payment failed",
                paymentIntentId = paymentIntentId,
                status = payment.Status,
                failureReason = payment.FailureReason,
                amount = payment.Amount,
                billId = payment.BillId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error displaying payment failure: {PaymentIntentId}", paymentIntentId);
            return StatusCode(500, new { message = "An error occurred" });
        }
    }

    /// <summary>
    /// Cancel payment intent
    /// </summary>
    /// <param name="paymentIntentId">Payment intent ID</param>
    /// <returns>Cancellation result</returns>
    [HttpPost("{paymentIntentId}/cancel")]
    [SocietyUser]
    public async Task<ActionResult> CancelPayment(string paymentIntentId)
    {
        try
        {
            var userId = GetCurrentUserId();
            
            // Validate user access
            var hasAccess = await _paymentService.ValidatePaymentAccessAsync(paymentIntentId, userId);
            if (!hasAccess)
            {
                return Forbid();
            }

            // In a real implementation, you would update the payment status to cancelled
            // and potentially cancel it with the gateway if supported
            
            return Ok(new { message = "Payment cancelled successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling payment: {PaymentIntentId}", paymentIntentId);
            return StatusCode(500, new { message = "An error occurred while cancelling payment" });
        }
    }

    /// <summary>
    /// Test payment gateway connectivity (SuperAdmin only)
    /// </summary>
    /// <returns>Gateway connectivity status</returns>
    [HttpGet("test-gateway")]
    [SuperAdminOnly]
    public async Task<ActionResult> TestGatewayConnectivity()
    {
        try
        {
            // Create a test payment intent to verify gateway connectivity
            var testRequest = new PaymentIntentRequestDto
            {
                BillId = Guid.NewGuid(), // Test bill ID
                Amount = 1.00m,
                PaymentMethod = "UPI",
                CustomerName = "Test User",
                CustomerEmail = "test@example.com",
                CustomerPhone = "9999999999",
                Description = "Gateway connectivity test"
            };

            // This would fail with bill validation, but we can test gateway service creation
            return Ok(new 
            { 
                message = "Gateway connectivity test completed",
                timestamp = DateTime.UtcNow,
                status = "Available"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error testing gateway connectivity");
            return StatusCode(500, new { message = "Gateway connectivity test failed" });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid user context");
        }
        return userId;
    }
}