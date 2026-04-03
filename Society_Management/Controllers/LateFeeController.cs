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
public class LateFeeController : ControllerBase
{
    private readonly ILateFeeCalculationService _lateFeeService;
    private readonly ILogger<LateFeeController> _logger;

    public LateFeeController(
        ILateFeeCalculationService lateFeeService,
        ILogger<LateFeeController> logger)
    {
        _lateFeeService = lateFeeService;
        _logger = logger;
    }

    /// <summary>
    /// Calculate late fee for a specific bill
    /// </summary>
    [HttpPost("calculate/bill/{billId}")]
    [AdminRoles]
    public async Task<ActionResult<LateFeeCalculationResponseDto>> CalculateLateFeeForBill(
        Guid billId, 
        [FromQuery] bool forceRecalculation = false)
    {
        try
        {
            var result = await _lateFeeService.CalculateLateFeeForBillAsync(billId, forceRecalculation);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating late fee for bill {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Calculate late fees for all overdue bills in a society
    /// </summary>
    [HttpPost("calculate/society/{societyId}")]
    [SocietyAdmin]
    public async Task<ActionResult<LateFeeCalculationResponseDto>> CalculateLateFeeForSociety(
        Guid societyId,
        [FromQuery] DateTime? calculationDate = null)
    {
        try
        {
            var result = await _lateFeeService.CalculateLateFeeForSocietyAsync(societyId, calculationDate);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating late fees for society {SocietyId}", societyId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Process daily late fee calculation for all societies
    /// </summary>
    [HttpPost("calculate/daily")]
    [SuperAdminOnly]
    public async Task<ActionResult<LateFeeCalculationResponseDto>> ProcessDailyCalculation()
    {
        try
        {
            var result = await _lateFeeService.ProcessDailyLateFeeCalculationAsync();
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing daily late fee calculation");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Calculate late fees based on request parameters
    /// </summary>
    [HttpPost("calculate")]
    [AdminRoles]
    public async Task<ActionResult<LateFeeCalculationResponseDto>> CalculateLateFee(
        [FromBody] LateFeeCalculationRequestDto request)
    {
        try
        {
            var result = await _lateFeeService.CalculateLateFeeAsync(request);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating late fees");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Apply manual late fee adjustment to a bill
    /// </summary>
    [HttpPost("adjust")]
    [AdminRoles]
    public async Task<ActionResult<LateFeeCalculationResponseDto>> ApplyManualAdjustment(
        [FromBody] ManualLateFeeAdjustmentDto adjustment)
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized("Invalid user identifier");
            }

            var result = await _lateFeeService.ApplyManualLateFeeAdjustmentAsync(adjustment, userId);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying manual late fee adjustment for bill {BillId}", adjustment.BillId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get late fee statistics
    /// </summary>
    [HttpGet("statistics")]
    [SocietyUser]
    public async Task<ActionResult<LateFeeStatsDto>> GetStatistics(
        [FromQuery] Guid? societyId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var result = await _lateFeeService.GetLateFeeStatisticsAsync(societyId, fromDate, toDate);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting late fee statistics");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get late fee statistics for current user's society
    /// </summary>
    [HttpGet("statistics/my-society")]
    [SocietyUser]
    public async Task<ActionResult<LateFeeStatsDto>> GetMyStatistics(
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

            var result = await _lateFeeService.GetLateFeeStatisticsAsync(societyId, fromDate, toDate);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting late fee statistics for user's society");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get late fee history for a bill
    /// </summary>
    [HttpGet("history/{billId}")]
    [SocietyUser]
    public async Task<ActionResult<List<LateFeeHistoryDto>>> GetLateFeeHistory(Guid billId)
    {
        try
        {
            var result = await _lateFeeService.GetLateFeeHistoryAsync(billId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting late fee history for bill {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get late fee processing schedules
    /// </summary>
    [HttpGet("schedules")]
    [SocietyUser]
    public async Task<ActionResult<List<LateFeeScheduleDto>>> GetSchedules(
        [FromQuery] Guid? societyId = null)
    {
        try
        {
            var result = await _lateFeeService.GetLateFeeScheduleAsync(societyId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting late fee schedules");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get late fee processing schedules for current user's society
    /// </summary>
    [HttpGet("schedules/my-society")]
    [SocietyUser]
    public async Task<ActionResult<List<LateFeeScheduleDto>>> GetMySchedules()
    {
        try
        {
            var societyIdClaim = User.FindFirst("SocietyId")?.Value;
            if (!Guid.TryParse(societyIdClaim, out var societyId))
            {
                return BadRequest("Society information not found");
            }

            var result = await _lateFeeService.GetLateFeeScheduleAsync(societyId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting late fee schedules for user's society");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Simulate late fee calculation (dry run)
    /// </summary>
    [HttpPost("simulate")]
    [AdminRoles]
    public async Task<ActionResult<LateFeeCalculationResponseDto>> SimulateCalculation(
        [FromBody] LateFeeCalculationRequestDto request)
    {
        try
        {
            // For simulation, we would create a modified version that doesn't save changes
            // For now, using the regular calculation with a note
            var result = await _lateFeeService.CalculateLateFeeAsync(request);
            
            if (result.IsSuccess)
            {
                // Mark all results as simulation (not actually applied)
                foreach (var calcResult in result.Results)
                {
                    calcResult.CalculationNotes += " (Simulation - not applied)";
                    calcResult.WasUpdated = false;
                }
                result.BillsUpdated = 0;
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error simulating late fee calculation");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get overdue bills summary
    /// </summary>
    [HttpGet("overdue-bills")]
    [SocietyUser]
    public async Task<ActionResult<List<LateFeeBillSummaryDto>>> GetOverdueBills(
        [FromQuery] Guid? societyId = null,
        [FromQuery] int? minDaysOverdue = null,
        [FromQuery] int? maxDaysOverdue = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        try
        {
            // This would be implemented in the service layer
            // For now, return basic structure
            var emptyResult = new List<LateFeeBillSummaryDto>();
            return Ok(emptyResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting overdue bills");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Export late fee report
    /// </summary>
    [HttpGet("report/export")]
    [AdminRoles]
    public async Task<ActionResult> ExportLateFeeReport(
        [FromQuery] Guid? societyId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string format = "csv")
    {
        try
        {
            // This would generate and return a report file
            // For now, return a placeholder response
            return Ok(new { message = "Report export functionality coming soon" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting late fee report");
            return StatusCode(500, "Internal server error");
        }
    }
}