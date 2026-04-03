using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Authorization.Attributes;
using Society_Management.Models.DTOs.Billing;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/units/{unitId:guid}/bills")]
[Authorize]
public class BillHistoryController : ControllerBase
{
    private readonly IBillHistoryService _billHistoryService;
    private readonly IUnitService _unitService;
    private readonly ILogger<BillHistoryController> _logger;

    public BillHistoryController(
        IBillHistoryService billHistoryService,
        IUnitService unitService,
        ILogger<BillHistoryController> logger)
    {
        _billHistoryService = billHistoryService;
        _unitService = unitService;
        _logger = logger;
    }

    /// <summary>
    /// Get bill history for a unit with pagination and filtering
    /// </summary>
    [HttpGet]
    [SocietyUser]
    public async Task<ActionResult<BillHistoryResponseDto>> GetUnitBillHistory(
        Guid unitId,
        [FromQuery] BillHistoryRequestDto request)
    {
        try
        {
            // Verify unit access
            if (!await CanAccessUnit(unitId))
            {
                return Forbid("Access denied to this unit's bill history");
            }

            var result = await _billHistoryService.GetUnitBillHistoryAsync(unitId, request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill history for unit {UnitId}", unitId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get bill statistics and analytics for a unit
    /// </summary>
    [HttpGet("stats")]
    [SocietyUser]
    public async Task<ActionResult<UnitBillStatsDto>> GetUnitBillStats(Guid unitId)
    {
        try
        {
            if (!await CanAccessUnit(unitId))
            {
                return Forbid("Access denied to this unit's bill statistics");
            }

            var result = await _billHistoryService.GetUnitBillStatsAsync(unitId);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill stats for unit {UnitId}", unitId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get overdue bills for a unit
    /// </summary>
    [HttpGet("overdue")]
    [SocietyUser]
    public async Task<ActionResult<List<BillHistoryDto>>> GetOverdueBills(Guid unitId)
    {
        try
        {
            if (!await CanAccessUnit(unitId))
            {
                return Forbid("Access denied to this unit's overdue bills");
            }

            var result = await _billHistoryService.GetOverdueBillsForUnitAsync(unitId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting overdue bills for unit {UnitId}", unitId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get bill summary for a unit
    /// </summary>
    [HttpGet("summary")]
    [SocietyUser]
    public async Task<ActionResult<BillSummaryDto>> GetBillSummary(
        Guid unitId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            if (!await CanAccessUnit(unitId))
            {
                return Forbid("Access denied to this unit's bill summary");
            }

            var result = await _billHistoryService.GetBillSummaryForUnitAsync(unitId, fromDate, toDate);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill summary for unit {UnitId}", unitId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get detailed information for a specific bill
    /// </summary>
    [HttpGet("{billId:guid}")]
    [SocietyUser]
    public async Task<ActionResult<BillHistoryDto>> GetBillDetails(Guid unitId, Guid billId)
    {
        try
        {
            if (!await CanAccessUnit(unitId))
            {
                return Forbid("Access denied to this unit's bills");
            }

            var result = await _billHistoryService.GetBillDetailsAsync(billId);
            
            if (result == null)
            {
                return NotFound("Bill not found");
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill details for {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get download link for a bill PDF
    /// </summary>
    [HttpGet("{billId:guid}/download")]
    [SocietyUser]
    public async Task<ActionResult<BillDownloadResponseDto>> GetBillDownloadLink(
        Guid unitId, 
        Guid billId,
        [FromQuery] bool regeneratePdf = false)
    {
        try
        {
            if (!await CanAccessUnit(unitId))
            {
                return Forbid("Access denied to this unit's bills");
            }

            var result = await _billHistoryService.GetBillDownloadLinkAsync(billId, regeneratePdf);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting download link for bill {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Download bill PDF directly (redirect to blob storage)
    /// </summary>
    [HttpGet("{billId:guid}/pdf")]
    [SocietyUser]
    public async Task<ActionResult> DownloadBillPdf(
        Guid unitId, 
        Guid billId,
        [FromQuery] bool regeneratePdf = false)
    {
        try
        {
            if (!await CanAccessUnit(unitId))
            {
                return Forbid("Access denied to this unit's bills");
            }

            var downloadResult = await _billHistoryService.GetBillDownloadLinkAsync(billId, regeneratePdf);
            
            if (!downloadResult.IsSuccess || string.IsNullOrEmpty(downloadResult.DownloadUrl))
            {
                return BadRequest(downloadResult.ErrorMessage ?? "Could not generate download link");
            }

            return Redirect(downloadResult.DownloadUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading bill PDF for {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    private async Task<bool> CanAccessUnit(Guid unitId)
    {
        try
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var societyIdClaim = User.FindFirst("SocietyId")?.Value;

            if (!Guid.TryParse(userIdClaim, out var userId) || 
                !Guid.TryParse(societyIdClaim, out var societyId))
            {
                return false;
            }

            // Check if user is SuperAdmin
            if (User.IsInRole("SuperAdmin"))
            {
                return true;
            }

            // Check if user is SocietyAdmin for this unit's society
            if (User.IsInRole("SocietyAdmin"))
            {
                var unit = await _unitService.GetUnitByIdAsync(unitId);
                return unit != null && unit.SocietyId == societyId;
            }

            // Check if user is resident of this unit or has access through unit membership
            var hasAccess = await _unitService.HasUserAccessToUnitAsync(unitId, userId);
            return hasAccess;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking unit access for user");
            return false;
        }
    }
}

// Additional controller for admin operations
[ApiController]
[Route("api/admin/bills")]
[Authorize]
public class AdminBillHistoryController : ControllerBase
{
    private readonly IBillHistoryService _billHistoryService;
    private readonly ILogger<AdminBillHistoryController> _logger;

    public AdminBillHistoryController(
        IBillHistoryService billHistoryService,
        ILogger<AdminBillHistoryController> logger)
    {
        _billHistoryService = billHistoryService;
        _logger = logger;
    }

    /// <summary>
    /// Get bill details (Admin access)
    /// </summary>
    [HttpGet("{billId:guid}")]
    [AdminRoles]
    public async Task<ActionResult<BillHistoryDto>> GetBillDetails(Guid billId)
    {
        try
        {
            var result = await _billHistoryService.GetBillDetailsAsync(billId);
            
            if (result == null)
            {
                return NotFound("Bill not found");
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill details for {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get bill download link (Admin access)
    /// </summary>
    [HttpGet("{billId:guid}/download")]
    [AdminRoles]
    public async Task<ActionResult<BillDownloadResponseDto>> GetBillDownloadLink(
        Guid billId,
        [FromQuery] bool regeneratePdf = false)
    {
        try
        {
            var result = await _billHistoryService.GetBillDownloadLinkAsync(billId, regeneratePdf);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting admin download link for bill {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Download bill PDF directly (Admin access)
    /// </summary>
    [HttpGet("{billId:guid}/pdf")]
    [AdminRoles]
    public async Task<ActionResult> DownloadBillPdf(
        Guid billId,
        [FromQuery] bool regeneratePdf = false)
    {
        try
        {
            var downloadResult = await _billHistoryService.GetBillDownloadLinkAsync(billId, regeneratePdf);
            
            if (!downloadResult.IsSuccess || string.IsNullOrEmpty(downloadResult.DownloadUrl))
            {
                return BadRequest(downloadResult.ErrorMessage ?? "Could not generate download link");
            }

            return Redirect(downloadResult.DownloadUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading admin bill PDF for {BillId}", billId);
            return StatusCode(500, "Internal server error");
        }
    }
}