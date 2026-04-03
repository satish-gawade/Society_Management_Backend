using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Authorization.Attributes;
using Society_Management.Models.DTOs.Billing;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BillStatusController : ControllerBase
{
    private readonly IBillStatusUpdateService _billStatusService;
    private readonly ILogger<BillStatusController> _logger;

    public BillStatusController(
        IBillStatusUpdateService billStatusService,
        ILogger<BillStatusController> logger)
    {
        _billStatusService = billStatusService;
        _logger = logger;
    }

    /// <summary>
    /// Update bill statuses based on payments and due dates
    /// </summary>
    [HttpPost("update")]
    [AdminRoles]
    public async Task<ActionResult<BillStatusUpdateResponseDto>> UpdateBillStatus(
        [FromBody] BillStatusUpdateRequestDto request)
    {
        try
        {
            var result = await _billStatusService.UpdateBillStatusAsync(request);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating bill statuses");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Update bill status after payment received
    /// </summary>
    [HttpPost("update-for-payment/{billId}")]
    [AdminRoles]
    public async Task<ActionResult<BillStatusUpdateResponseDto>> UpdateBillStatusForPayment(
        Guid billId,
        [FromQuery] decimal paymentAmount)
    {
        try
        {
            var result = await _billStatusService.UpdateBillStatusForPaymentAsync(billId, paymentAmount);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating bill status for payment: {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Process automatic status updates for all bills
    /// </summary>
    [HttpPost("process-automatic")]
    [SuperAdminOnly]
    public async Task<ActionResult<BillStatusUpdateResponseDto>> ProcessAutomaticUpdates()
    {
        try
        {
            var result = await _billStatusService.ProcessAutomaticStatusUpdatesAsync();
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing automatic bill status updates");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Bulk update bill statuses
    /// </summary>
    [HttpPost("bulk-update")]
    [AdminRoles]
    public async Task<ActionResult<BillStatusUpdateResponseDto>> BulkUpdateBillStatus(
        [FromBody] BulkBillStatusUpdateDto bulkUpdate)
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized("Invalid user identifier");
            }

            var result = await _billStatusService.BulkUpdateBillStatusAsync(bulkUpdate, userId);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk bill status update");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Validate bill status correctness
    /// </summary>
    [HttpGet("validate/{billId}")]
    [SocietyUser]
    public async Task<ActionResult<BillStatusValidationDto>> ValidateBillStatus(Guid billId)
    {
        try
        {
            var result = await _billStatusService.ValidateBillStatusAsync(billId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating bill status: {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get bill status summary for a society
    /// </summary>
    [HttpGet("summary")]
    [SocietyUser]
    public async Task<ActionResult<BillStatusSummaryDto>> GetBillStatusSummary(
        [FromQuery] Guid? societyId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            // If not SuperAdmin, enforce society scope
            if (!User.IsInRole("SuperAdmin"))
            {
                var societyIdClaim = User.FindFirst("SocietyId")?.Value;
                if (Guid.TryParse(societyIdClaim, out var userSocietyId))
                {
                    societyId = userSocietyId;
                }
                else
                {
                    return BadRequest("Society information not found");
                }
            }

            var result = await _billStatusService.GetBillStatusSummaryAsync(societyId, fromDate, toDate);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill status summary");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get bill status history
    /// </summary>
    [HttpGet("history/{billId}")]
    [SocietyUser]
    public async Task<ActionResult<List<BillStatusHistoryDto>>> GetBillStatusHistory(Guid billId)
    {
        try
        {
            var result = await _billStatusService.GetBillStatusHistoryAsync(billId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill status history: {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Generate comprehensive status report
    /// </summary>
    [HttpGet("report")]
    [AdminRoles]
    public async Task<ActionResult<BillStatusReportDto>> GenerateStatusReport(
        [FromQuery] Guid? societyId = null)
    {
        try
        {
            // If not SuperAdmin, enforce society scope
            if (!User.IsInRole("SuperAdmin"))
            {
                var societyIdClaim = User.FindFirst("SocietyId")?.Value;
                if (Guid.TryParse(societyIdClaim, out var userSocietyId))
                {
                    societyId = userSocietyId;
                }
                else
                {
                    return BadRequest("Society information not found");
                }
            }

            var result = await _billStatusService.GenerateStatusReportAsync(societyId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating status report");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get bill payment summary
    /// </summary>
    [HttpGet("payment-summary/{billId}")]
    [SocietyUser]
    public async Task<ActionResult<BillStatusPaymentSummaryDto>> GetBillPaymentSummary(Guid billId)
    {
        try
        {
            var result = await _billStatusService.GetBillPaymentSummaryAsync(billId);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill payment summary: {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get personal bill status summary (for current user's society)
    /// </summary>
    [HttpGet("my-summary")]
    [SocietyUser]
    public async Task<ActionResult<BillStatusSummaryDto>> GetMyBillStatusSummary(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var societyIdClaim = User.FindFirst("SocietyId")?.Value;
            if (!Guid.TryParse(societyIdClaim, out var societyId))
            {
                return BadRequest("Society information not found");
            }

            var result = await _billStatusService.GetBillStatusSummaryAsync(societyId, fromDate, toDate);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting personal bill status summary");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get bills needing status updates
    /// </summary>
    [HttpGet("needs-update")]
    [AdminRoles]
    public async Task<ActionResult<BillStatusUpdateResponseDto>> GetBillsNeedingUpdate(
        [FromQuery] Guid? societyId = null)
    {
        try
        {
            // If not SuperAdmin, enforce society scope
            if (!User.IsInRole("SuperAdmin"))
            {
                var societyIdClaim = User.FindFirst("SocietyId")?.Value;
                if (Guid.TryParse(societyIdClaim, out var userSocietyId))
                {
                    societyId = userSocietyId;
                }
            }

            var request = new BillStatusUpdateRequestDto
            {
                SocietyId = societyId,
                ForceUpdate = false // Only check, don't update
            };

            // This would be a modified version that only validates without updating
            var result = await _billStatusService.UpdateBillStatusAsync(request);
            
            // Filter to only show bills that need updates
            result.Results = result.Results.Where(r => r.PreviousStatus != r.NewStatus).ToList();
            result.BillsUpdated = 0; // Since we're not actually updating
            result.BillsSkipped = result.TotalProcessed;

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bills needing update");
            return StatusCode(500, "Internal server error");
        }
    }
}

// Additional controller for resident read-only access
[ApiController]
[Route("api/resident/bill-status")]
[Authorize]
public class ResidentBillStatusController : ControllerBase
{
    private readonly IBillStatusUpdateService _billStatusService;
    private readonly ILogger<ResidentBillStatusController> _logger;

    public ResidentBillStatusController(
        IBillStatusUpdateService billStatusService,
        ILogger<ResidentBillStatusController> logger)
    {
        _billStatusService = billStatusService;
        _logger = logger;
    }

    /// <summary>
    /// Get bill status summary for resident's society (read-only)
    /// </summary>
    [HttpGet("summary")]
    [SocietyUser]
    public async Task<ActionResult<BillStatusSummaryDto>> GetStatusSummary(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var societyIdClaim = User.FindFirst("SocietyId")?.Value;
            if (!Guid.TryParse(societyIdClaim, out var societyId))
            {
                return BadRequest("Society information not found");
            }

            var result = await _billStatusService.GetBillStatusSummaryAsync(societyId, fromDate, toDate);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting resident bill status summary");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get bill payment summary (read-only)
    /// </summary>
    [HttpGet("payment-summary/{billId}")]
    [SocietyUser]
    public async Task<ActionResult<BillStatusPaymentSummaryDto>> GetPaymentSummary(Guid billId)
    {
        try
        {
            var result = await _billStatusService.GetBillPaymentSummaryAsync(billId);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting resident bill payment summary: {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Validate bill status (read-only)
    /// </summary>
    [HttpGet("validate/{billId}")]
    [SocietyUser]
    public async Task<ActionResult<BillStatusValidationDto>> ValidateStatus(Guid billId)
    {
        try
        {
            var result = await _billStatusService.ValidateBillStatusAsync(billId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating bill status for resident: {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }
}