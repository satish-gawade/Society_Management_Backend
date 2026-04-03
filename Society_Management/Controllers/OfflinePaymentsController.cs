using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Services;
using Society_Management.Models.DTOs.Payment;
using Society_Management.Authorization.Attributes;
using Society_Management.Authorization.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for managing offline payments (cash, cheque, bank transfer)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OfflinePaymentsController : ControllerBase
{
    private readonly IOfflinePaymentService _offlinePaymentService;
    private readonly ISocietyAuthorizationService _authService;
    private readonly ILogger<OfflinePaymentsController> _logger;

    public OfflinePaymentsController(
        IOfflinePaymentService offlinePaymentService,
        ISocietyAuthorizationService authService,
        ILogger<OfflinePaymentsController> logger)
    {
        _offlinePaymentService = offlinePaymentService;
        _authService = authService;
        _logger = logger;
    }

    #region Payment Recording

    /// <summary>
    /// Record a new offline payment (cash/cheque/bank transfer)
    /// </summary>
    /// <param name="paymentDto">Payment details</param>
    /// <returns>Created payment details</returns>
    [HttpPost]
    [RequirePermission("OfflinePayment:Record")]
    public async Task<ActionResult<OfflinePaymentResponseDto>> RecordPayment([FromBody] RecordOfflinePaymentDto paymentDto)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var result = await _offlinePaymentService.RecordPaymentAsync(paymentDto, societyScope.Value, currentUserId.Value);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Offline payment recorded by user: {UserId} for bill: {BillId}, Amount: {Amount}",
                currentUserId, paymentDto.BillId, paymentDto.Amount);

            return CreatedAtAction(
                nameof(GetPayment),
                new { paymentId = result.Payment!.PaymentId },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording offline payment");
            return StatusCode(500, new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while recording payment"
            });
        }
    }

    /// <summary>
    /// Get a specific offline payment by ID
    /// </summary>
    /// <param name="paymentId">Payment ID</param>
    /// <returns>Payment details</returns>
    [HttpGet("{paymentId:guid}")]
    [RequirePermission("OfflinePayment:View")]
    public async Task<ActionResult<OfflinePaymentResponseDto>> GetPayment(Guid paymentId)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _offlinePaymentService.GetPaymentAsync(paymentId, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving offline payment: {PaymentId}", paymentId);
            return StatusCode(500, new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving payment"
            });
        }
    }

    /// <summary>
    /// Update an offline payment
    /// </summary>
    /// <param name="paymentId">Payment ID</param>
    /// <param name="updateDto">Updated payment details</param>
    /// <returns>Updated payment details</returns>
    [HttpPut("{paymentId:guid}")]
    [RequirePermission("OfflinePayment:Update")]
    public async Task<ActionResult<OfflinePaymentResponseDto>> UpdatePayment(Guid paymentId, [FromBody] UpdateOfflinePaymentDto updateDto)
    {
        try
        {
            if (paymentId != updateDto.PaymentId)
            {
                return BadRequest(new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Payment ID in URL does not match the ID in request body"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _offlinePaymentService.UpdatePaymentAsync(updateDto, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Offline payment updated: {PaymentId} by user: {UserId}",
                paymentId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating offline payment: {PaymentId}", paymentId);
            return StatusCode(500, new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating payment"
            });
        }
    }

    /// <summary>
    /// Void/cancel an offline payment
    /// </summary>
    /// <param name="voidDto">Void details</param>
    /// <returns>Updated payment details</returns>
    [HttpPost("void")]
    [RequirePermission("OfflinePayment:Void")]
    public async Task<ActionResult<OfflinePaymentResponseDto>> VoidPayment([FromBody] VoidOfflinePaymentDto voidDto)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _offlinePaymentService.VoidPaymentAsync(voidDto, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Offline payment voided: {PaymentId} by user: {UserId}, Reason: {Reason}",
                voidDto.PaymentId, currentUserId, voidDto.Reason);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error voiding offline payment: {PaymentId}", voidDto.PaymentId);
            return StatusCode(500, new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while voiding payment"
            });
        }
    }

    #endregion

    #region Search and Listing

    /// <summary>
    /// Search offline payments with filtering and pagination
    /// </summary>
    /// <param name="searchDto">Search and filter criteria</param>
    /// <returns>Filtered list of payments</returns>
    [HttpPost("search")]
    [RequirePermission("OfflinePayment:View")]
    public async Task<ActionResult<OfflinePaymentResponseDto>> SearchPayments([FromBody] OfflinePaymentSearchDto searchDto)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _offlinePaymentService.SearchPaymentsAsync(searchDto, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching offline payments");
            return StatusCode(500, new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while searching payments"
            });
        }
    }

    /// <summary>
    /// Get payments for a specific bill
    /// </summary>
    /// <param name="billId">Bill ID</param>
    /// <returns>List of payments for the bill</returns>
    [HttpGet("bill/{billId:guid}")]
    [RequirePermission("OfflinePayment:View")]
    public async Task<ActionResult<OfflinePaymentResponseDto>> GetBillPayments(Guid billId)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _offlinePaymentService.GetBillPaymentsAsync(billId, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payments for bill: {BillId}", billId);
            return StatusCode(500, new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving bill payments"
            });
        }
    }

    /// <summary>
    /// Get payments for a specific unit
    /// </summary>
    /// <param name="unitId">Unit ID</param>
    /// <param name="pageSize">Items per page</param>
    /// <param name="pageNumber">Page number</param>
    /// <returns>List of payments for the unit</returns>
    [HttpGet("unit/{unitId:guid}")]
    [RequirePermission("OfflinePayment:View")]
    public async Task<ActionResult<OfflinePaymentResponseDto>> GetUnitPayments(
        Guid unitId,
        [FromQuery] int pageSize = 20,
        [FromQuery] int pageNumber = 1)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var searchDto = new OfflinePaymentSearchDto
            {
                UnitId = unitId,
                PageSize = pageSize,
                PageNumber = pageNumber,
                SortBy = "PaymentDate",
                SortDescending = true
            };

            var result = await _offlinePaymentService.GetUnitPaymentsAsync(unitId, searchDto, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payments for unit: {UnitId}", unitId);
            return StatusCode(500, new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving unit payments"
            });
        }
    }

    #endregion

    #region Bulk Operations

    /// <summary>
    /// Record multiple offline payments in bulk
    /// </summary>
    /// <param name="bulkDto">Bulk payment details</param>
    /// <returns>Bulk operation results</returns>
    [HttpPost("bulk")]
    [RequirePermission("OfflinePayment:BulkRecord")]
    public async Task<ActionResult<BulkOfflinePaymentResponseDto>> RecordBulkPayments([FromBody] BulkOfflinePaymentDto bulkDto)
    {
        try
        {
            if (!bulkDto.Payments.Any())
            {
                return BadRequest(new BulkOfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "No payments provided for bulk operation"
                });
            }

            if (bulkDto.Payments.Count > 100)
            {
                return BadRequest(new BulkOfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Bulk operation limited to 100 payments per request"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var result = await _offlinePaymentService.RecordBulkPaymentsAsync(bulkDto, societyScope.Value, currentUserId.Value);

            _logger.LogInformation("Bulk payment recording completed by user: {UserId}, Success: {Success}, Failed: {Failed}",
                currentUserId, result.ProcessedSuccessfully, result.Failed);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk payment recording");
            return StatusCode(500, new BulkOfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred during bulk operation"
            });
        }
    }

    #endregion

    #region Cheque Management

    /// <summary>
    /// Update cheque clearance status
    /// </summary>
    /// <param name="clearanceDto">Clearance details</param>
    /// <returns>Updated payment details</returns>
    [HttpPost("cheque/clearance")]
    [RequirePermission("OfflinePayment:ChequeClearance")]
    public async Task<ActionResult<OfflinePaymentResponseDto>> UpdateChequeClearance([FromBody] ChequeClearanceDto clearanceDto)
    {
        try
        {
            var validActions = new[] { "Cleared", "Bounced" };
            if (!validActions.Contains(clearanceDto.Action, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest(new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Invalid action. Valid actions: Cleared, Bounced"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _offlinePaymentService.UpdateChequeClearanceAsync(clearanceDto, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Cheque clearance updated: {PaymentId}, Action: {Action} by user: {UserId}",
                clearanceDto.PaymentId, clearanceDto.Action, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating cheque clearance: {PaymentId}", clearanceDto.PaymentId);
            return StatusCode(500, new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating cheque clearance"
            });
        }
    }

    /// <summary>
    /// Get pending cheques awaiting clearance
    /// </summary>
    /// <returns>List of pending cheque payments</returns>
    [HttpGet("cheques/pending")]
    [RequirePermission("OfflinePayment:ChequeClearance")]
    public async Task<ActionResult<List<OfflinePaymentSummaryDto>>> GetPendingCheques()
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var result = await _offlinePaymentService.GetPendingChequesAsync(societyScope.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving pending cheques");
            return StatusCode(500, "An unexpected error occurred while retrieving pending cheques");
        }
    }

    #endregion

    #region Ledger Integration

    /// <summary>
    /// Post a payment to the ledger
    /// </summary>
    /// <param name="paymentId">Payment ID</param>
    /// <returns>Updated payment details with ledger entry</returns>
    [HttpPost("{paymentId:guid}/post-to-ledger")]
    [RequirePermission("OfflinePayment:PostToLedger")]
    public async Task<ActionResult<OfflinePaymentResponseDto>> PostPaymentToLedger(Guid paymentId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var result = await _offlinePaymentService.PostPaymentToLedgerAsync(paymentId, currentUserId.Value);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Payment posted to ledger: {PaymentId} by user: {UserId}",
                paymentId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error posting payment to ledger: {PaymentId}", paymentId);
            return StatusCode(500, new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while posting to ledger"
            });
        }
    }

    /// <summary>
    /// Reconcile payments with ledger
    /// </summary>
    /// <param name="reconciliationDto">Reconciliation parameters</param>
    /// <returns>Reconciliation results</returns>
    [HttpPost("reconcile")]
    [RequirePermission("OfflinePayment:Reconcile")]
    public async Task<ActionResult<ReconciliationResultDto>> ReconcileLedger([FromBody] LedgerReconciliationDto reconciliationDto)
    {
        try
        {
            if (reconciliationDto.FromDate >= reconciliationDto.ToDate)
            {
                return BadRequest(new ReconciliationResultDto
                {
                    Success = false,
                    Message = "From date must be before to date"
                });
            }

            if ((reconciliationDto.ToDate - reconciliationDto.FromDate).TotalDays > 365)
            {
                return BadRequest(new ReconciliationResultDto
                {
                    Success = false,
                    Message = "Reconciliation period cannot exceed 365 days"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var result = await _offlinePaymentService.ReconcileLedgerAsync(reconciliationDto, societyScope.Value, currentUserId.Value);

            _logger.LogInformation("Ledger reconciliation performed for society: {SocietyId}, Variance: {Variance}",
                societyScope.Value, result.Variance);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reconciling ledger");
            return StatusCode(500, new ReconciliationResultDto
            {
                Success = false,
                Message = "An unexpected error occurred during reconciliation"
            });
        }
    }

    #endregion

    #region Statistics and Reports

    /// <summary>
    /// Get offline payment statistics
    /// </summary>
    /// <param name="fromDate">Statistics from date</param>
    /// <param name="toDate">Statistics to date</param>
    /// <returns>Payment statistics</returns>
    [HttpGet("statistics")]
    [RequirePermission("OfflinePayment:ViewStats")]
    public async Task<ActionResult<OfflinePaymentStatsDto>> GetPaymentStatistics(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var stats = await _offlinePaymentService.GetPaymentStatisticsAsync(societyScope.Value, fromDate, toDate);

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payment statistics");
            return StatusCode(500, "An unexpected error occurred while retrieving statistics");
        }
    }

    #endregion

    #region Utility Endpoints

    /// <summary>
    /// Get available payment methods
    /// </summary>
    /// <returns>List of payment methods</returns>
    [HttpGet("methods")]
    [RequirePermission("OfflinePayment:View")]
    public ActionResult<List<string>> GetPaymentMethods()
    {
        var methods = new List<string>
        {
            "Cash",
            "Cheque",
            "BankTransfer",
            "NEFT",
            "RTGS",
            "IMPS",
            "UPI"
        };

        return Ok(methods);
    }

    /// <summary>
    /// Get available payment statuses
    /// </summary>
    /// <returns>Dictionary of status types</returns>
    [HttpGet("statuses")]
    [RequirePermission("OfflinePayment:View")]
    public ActionResult<Dictionary<string, List<string>>> GetPaymentStatuses()
    {
        var statuses = new Dictionary<string, List<string>>
        {
            ["PaymentStatus"] = new List<string> { "Completed", "Pending", "Voided", "Bounced" },
            ["ChequeStatus"] = new List<string> { "Pending", "Cleared", "Bounced" }
        };

        return Ok(statuses);
    }

    #endregion

    #region Private Helper Methods

    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId) ? userId : null;
    }

    private async Task<Guid?> GetSocietyScopeAsync()
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId == null) return null;

        return await _authService.GetUserSocietyScopeAsync(currentUserId.Value);
    }

    #endregion
}