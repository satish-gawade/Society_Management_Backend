using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Services;
using Society_Management.Models.DTOs.Ledger;
using Society_Management.Authorization.Attributes;
using Society_Management.Authorization.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for managing unit-wise ledger operations and accounting trails
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LedgerController : ControllerBase
{
    private readonly IUnitLedgerService _ledgerService;
    private readonly ISocietyAuthorizationService _authService;
    private readonly ILogger<LedgerController> _logger;

    public LedgerController(
        IUnitLedgerService ledgerService,
        ISocietyAuthorizationService authService,
        ILogger<LedgerController> logger)
    {
        _ledgerService = ledgerService;
        _authService = authService;
        _logger = logger;
    }

    #region Ledger Entry Operations

    /// <summary>
    /// Create a manual ledger entry for a unit
    /// </summary>
    /// <param name="createDto">Ledger entry creation details</param>
    /// <returns>Created ledger entry details</returns>
    [HttpPost("entries")]
    [RequirePermission("Ledger:CreateEntry")]
    public async Task<ActionResult<LedgerResponseDto>> CreateLedgerEntry([FromBody] CreateLedgerEntryDto createDto)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var societyScope = await GetSocietyScopeAsync();

            var result = await _ledgerService.CreateLedgerEntryAsync(createDto, currentUserId, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Manual ledger entry created by user: {UserId} for unit: {UnitId}", 
                currentUserId, createDto.UnitId);

            return CreatedAtAction(
                nameof(GetLedgerEntry),
                new { ledgerId = result.Entry!.LedgerId },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating ledger entry for unit: {UnitId}", createDto.UnitId);
            return StatusCode(500, new LedgerResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while creating ledger entry"
            });
        }
    }

    /// <summary>
    /// Get a specific ledger entry by ID
    /// </summary>
    /// <param name="ledgerId">Ledger entry ID</param>
    /// <returns>Ledger entry details</returns>
    [HttpGet("entries/{ledgerId:guid}")]
    [RequirePermission("Ledger:ViewEntry")]
    public async Task<ActionResult<LedgerResponseDto>> GetLedgerEntry(Guid ledgerId)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _ledgerService.GetLedgerEntryAsync(ledgerId, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving ledger entry: {LedgerId}", ledgerId);
            return StatusCode(500, new LedgerResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving ledger entry"
            });
        }
    }

    /// <summary>
    /// Search ledger entries with filtering and pagination
    /// </summary>
    /// <param name="searchDto">Search and filter criteria</param>
    /// <returns>Filtered list of ledger entries</returns>
    [HttpPost("entries/search")]
    [RequirePermission("Ledger:ViewEntries")]
    public async Task<ActionResult<LedgerResponseDto>> SearchLedgerEntries([FromBody] LedgerSearchDto searchDto)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _ledgerService.SearchLedgerAsync(searchDto, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching ledger entries");
            return StatusCode(500, new LedgerResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while searching ledger entries"
            });
        }
    }

    /// <summary>
    /// Get ledger entries for a specific unit
    /// </summary>
    /// <param name="unitId">Unit ID</param>
    /// <param name="searchDto">Search and filter criteria</param>
    /// <returns>Unit's ledger entries</returns>
    [HttpPost("units/{unitId:guid}/entries")]
    [RequirePermission("Ledger:ViewUnitEntries")]
    public async Task<ActionResult<LedgerResponseDto>> GetUnitLedger(Guid unitId, [FromBody] LedgerSearchDto searchDto)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _ledgerService.GetUnitLedgerAsync(unitId, searchDto, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving unit ledger: {UnitId}", unitId);
            return StatusCode(500, new LedgerResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving unit ledger"
            });
        }
    }

    /// <summary>
    /// Reverse a ledger entry
    /// </summary>
    /// <param name="ledgerId">Ledger entry ID to reverse</param>
    /// <param name="reason">Reason for reversal</param>
    /// <returns>Reversal entry details</returns>
    [HttpPost("entries/{ledgerId:guid}/reverse")]
    [RequirePermission("Ledger:ReverseEntry")]
    public async Task<ActionResult<LedgerResponseDto>> ReverseLedgerEntry(Guid ledgerId, [FromBody] string reason)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return BadRequest(new LedgerResponseDto
                {
                    Success = false,
                    Message = "Reversal reason is required"
                });
            }

            var currentUserId = GetCurrentUserId();
            var societyScope = await GetSocietyScopeAsync();

            var result = await _ledgerService.ReverseLedgerEntryAsync(ledgerId, reason, currentUserId, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Ledger entry reversed by user: {UserId}, Entry: {LedgerId}", 
                currentUserId, ledgerId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reversing ledger entry: {LedgerId}", ledgerId);
            return StatusCode(500, new LedgerResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while reversing ledger entry"
            });
        }
    }

    #endregion

    #region Adjustment Operations

    /// <summary>
    /// Create a ledger adjustment
    /// </summary>
    /// <param name="createDto">Adjustment creation details</param>
    /// <returns>Created adjustment details</returns>
    [HttpPost("adjustments")]
    [RequirePermission("Ledger:CreateAdjustment")]
    public async Task<ActionResult<AdjustmentResponseDto>> CreateAdjustment([FromBody] CreateAdjustmentDto createDto)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var societyScope = await GetSocietyScopeAsync();

            var result = await _ledgerService.CreateAdjustmentAsync(createDto, currentUserId, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Adjustment created by user: {UserId} for unit: {UnitId}", 
                currentUserId, createDto.UnitId);

            return CreatedAtAction(
                nameof(GetPendingAdjustments),
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating adjustment for unit: {UnitId}", createDto.UnitId);
            return StatusCode(500, new AdjustmentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while creating adjustment"
            });
        }
    }

    /// <summary>
    /// Approve or reject an adjustment
    /// </summary>
    /// <param name="approveDto">Adjustment approval details</param>
    /// <returns>Updated adjustment details</returns>
    [HttpPost("adjustments/approve")]
    [RequirePermission("Ledger:ApproveAdjustment")]
    public async Task<ActionResult<AdjustmentResponseDto>> ApproveAdjustment([FromBody] ApproveAdjustmentDto approveDto)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var societyScope = await GetSocietyScopeAsync();

            var result = await _ledgerService.ApproveAdjustmentAsync(approveDto, currentUserId, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Adjustment {Action} by user: {UserId}, Adjustment: {AdjustmentId}", 
                approveDto.Action, currentUserId, approveDto.AdjustmentId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving adjustment: {AdjustmentId}", approveDto.AdjustmentId);
            return StatusCode(500, new AdjustmentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while processing adjustment approval"
            });
        }
    }

    /// <summary>
    /// Get pending adjustments
    /// </summary>
    /// <param name="societyId">Optional society ID filter</param>
    /// <returns>List of pending adjustments</returns>
    [HttpGet("adjustments/pending")]
    [RequirePermission("Ledger:ViewAdjustments")]
    public async Task<ActionResult<AdjustmentResponseDto>> GetPendingAdjustments([FromQuery] Guid? societyId = null)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _ledgerService.GetPendingAdjustmentsAsync(societyId, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving pending adjustments");
            return StatusCode(500, new AdjustmentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving pending adjustments"
            });
        }
    }

    #endregion

    #region Statement and Reports

    /// <summary>
    /// Generate unit ledger statement for a date range
    /// </summary>
    /// <param name="unitId">Unit ID</param>
    /// <param name="fromDate">Statement start date</param>
    /// <param name="toDate">Statement end date</param>
    /// <returns>Unit ledger statement</returns>
    [HttpGet("units/{unitId:guid}/statement")]
    [RequirePermission("Ledger:ViewStatement")]
    public async Task<ActionResult<UnitLedgerStatementDto>> GenerateUnitStatement(
        Guid unitId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        try
        {
            if (fromDate >= toDate)
            {
                return BadRequest("From date must be before to date");
            }

            if ((toDate - fromDate).TotalDays > 365)
            {
                return BadRequest("Statement period cannot exceed 365 days");
            }

            var societyScope = await GetSocietyScopeAsync();
            var statement = await _ledgerService.GenerateStatementAsync(unitId, fromDate, toDate, societyScope);

            if (statement.UnitId == Guid.Empty)
            {
                return NotFound("Unit not found or access denied");
            }

            _logger.LogInformation("Statement generated for unit: {UnitId} by user: {UserId}", 
                unitId, GetCurrentUserId());

            return Ok(statement);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating statement for unit: {UnitId}", unitId);
            return StatusCode(500, "An unexpected error occurred while generating statement");
        }
    }

    /// <summary>
    /// Get unit ledger summary with statistics
    /// </summary>
    /// <param name="unitId">Unit ID</param>
    /// <returns>Unit ledger summary and statistics</returns>
    [HttpGet("units/{unitId:guid}/summary")]
    [RequirePermission("Ledger:ViewSummary")]
    public async Task<ActionResult<LedgerSummaryDto>> GetUnitLedgerSummary(Guid unitId)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var summary = await _ledgerService.GetLedgerSummaryAsync(unitId, societyScope);

            if (summary.UnitId == Guid.Empty)
            {
                return NotFound("Unit not found or access denied");
            }

            return Ok(summary);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving ledger summary for unit: {UnitId}", unitId);
            return StatusCode(500, "An unexpected error occurred while retrieving ledger summary");
        }
    }

    /// <summary>
    /// Get overall ledger statistics
    /// </summary>
    /// <param name="societyId">Optional society ID filter</param>
    /// <returns>Ledger statistics and metrics</returns>
    [HttpGet("statistics")]
    [RequirePermission("Ledger:ViewStatistics")]
    public async Task<ActionResult<LedgerStatsDto>> GetLedgerStatistics([FromQuery] Guid? societyId = null)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var stats = await _ledgerService.GetLedgerStatsAsync(societyId, societyScope);

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving ledger statistics");
            return StatusCode(500, "An unexpected error occurred while retrieving ledger statistics");
        }
    }

    #endregion

    #region Balance Operations

    /// <summary>
    /// Get unit current balance and status
    /// </summary>
    /// <param name="unitId">Unit ID</param>
    /// <returns>Current balance information</returns>
    [HttpGet("units/{unitId:guid}/balance")]
    [RequirePermission("Ledger:ViewBalance")]
    public async Task<ActionResult<LedgerBalanceDto>> GetUnitBalance(Guid unitId)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var balance = await _ledgerService.GetLedgerBalanceAsync(unitId, societyScope);

            return Ok(balance);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving balance for unit: {UnitId}", unitId);
            return StatusCode(500, "An unexpected error occurred while retrieving balance");
        }
    }

    /// <summary>
    /// Recalculate unit ledger balance
    /// </summary>
    /// <param name="unitId">Unit ID</param>
    /// <returns>Success status</returns>
    [HttpPost("units/{unitId:guid}/balance/recalculate")]
    [RequirePermission("Ledger:RecalculateBalance")]
    public async Task<ActionResult> RecalculateUnitBalance(Guid unitId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var success = await _ledgerService.RecalculateUnitBalanceAsync(unitId, currentUserId);

            if (!success)
            {
                return NotFound("Unit not found or recalculation failed");
            }

            _logger.LogInformation("Balance recalculated for unit: {UnitId} by user: {UserId}", 
                unitId, currentUserId);

            return Ok(new { success = true, message = "Balance recalculated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recalculating balance for unit: {UnitId}", unitId);
            return StatusCode(500, "An unexpected error occurred while recalculating balance");
        }
    }

    /// <summary>
    /// Reconcile unit ledger and check for discrepancies
    /// </summary>
    /// <param name="unitId">Unit ID</param>
    /// <returns>Reconciliation results</returns>
    [HttpPost("units/{unitId:guid}/reconcile")]
    [RequirePermission("Ledger:ReconcileLedger")]
    public async Task<ActionResult<LedgerReconciliationDto>> ReconcileUnitLedger(Guid unitId)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var reconciliation = await _ledgerService.ReconcileUnitLedgerAsync(unitId, societyScope);

            _logger.LogInformation("Ledger reconciliation performed for unit: {UnitId} by user: {UserId}", 
                unitId, GetCurrentUserId());

            return Ok(reconciliation);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reconciling ledger for unit: {UnitId}", unitId);
            return StatusCode(500, "An unexpected error occurred while reconciling ledger");
        }
    }

    #endregion

    #region Bulk Operations

    /// <summary>
    /// Create multiple ledger entries in bulk
    /// </summary>
    /// <param name="bulkDto">Bulk operation details</param>
    /// <returns>Bulk operation results</returns>
    [HttpPost("entries/bulk")]
    [RequirePermission("Ledger:BulkCreateEntries")]
    public async Task<ActionResult<BulkLedgerResponseDto>> BulkCreateEntries([FromBody] BulkLedgerOperationDto bulkDto)
    {
        try
        {
            if (!bulkDto.Entries.Any())
            {
                return BadRequest(new BulkLedgerResponseDto
                {
                    Success = false,
                    Message = "No entries provided for bulk operation"
                });
            }

            if (bulkDto.Entries.Count > 100)
            {
                return BadRequest(new BulkLedgerResponseDto
                {
                    Success = false,
                    Message = "Bulk operation limited to 100 entries per request"
                });
            }

            var currentUserId = GetCurrentUserId();
            var societyScope = await GetSocietyScopeAsync();

            var result = await _ledgerService.BulkCreateEntriesAsync(bulkDto, currentUserId, societyScope);

            _logger.LogInformation("Bulk ledger operation completed by user: {UserId}, Total: {Total}, Success: {Success}", 
                currentUserId, result.TotalRequested, result.ProcessedSuccessfully);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk ledger operation");
            return StatusCode(500, new BulkLedgerResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred during bulk operation"
            });
        }
    }

    #endregion

    #region Auto-Generation Endpoints (For Integration)

    /// <summary>
    /// Trigger ledger entry creation for a bill (typically called by bill service)
    /// </summary>
    /// <param name="billId">Bill ID</param>
    /// <returns>Success status</returns>
    [HttpPost("auto/bill/{billId:guid}")]
    [RequirePermission("Ledger:CreateAutoEntry")]
    public async Task<ActionResult> CreateBillLedgerEntry(Guid billId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            await _ledgerService.CreateBillLedgerEntryAsync(billId, currentUserId);

            _logger.LogInformation("Auto bill ledger entry created for bill: {BillId}", billId);

            return Ok(new { success = true, message = "Bill ledger entry created" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating bill ledger entry: {BillId}", billId);
            return StatusCode(500, "An unexpected error occurred while creating bill ledger entry");
        }
    }

    /// <summary>
    /// Trigger ledger entry creation for a payment (typically called by payment service)
    /// </summary>
    /// <param name="paymentId">Payment ID</param>
    /// <returns>Success status</returns>
    [HttpPost("auto/payment/{paymentId:guid}")]
    [RequirePermission("Ledger:CreateAutoEntry")]
    public async Task<ActionResult> CreatePaymentLedgerEntry(Guid paymentId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            await _ledgerService.CreatePaymentLedgerEntryAsync(paymentId, currentUserId);

            _logger.LogInformation("Auto payment ledger entry created for payment: {PaymentId}", paymentId);

            return Ok(new { success = true, message = "Payment ledger entry created" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating payment ledger entry: {PaymentId}", paymentId);
            return StatusCode(500, "An unexpected error occurred while creating payment ledger entry");
        }
    }

    /// <summary>
    /// Trigger ledger entry creation for a late fee (typically called by late fee service)
    /// </summary>
    /// <param name="lateFeeHistoryId">Late fee history ID</param>
    /// <returns>Success status</returns>
    [HttpPost("auto/latefee/{lateFeeHistoryId:guid}")]
    [RequirePermission("Ledger:CreateAutoEntry")]
    public async Task<ActionResult> CreateLateFeeLedgerEntry(Guid lateFeeHistoryId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            await _ledgerService.CreateLateFeeLedgerEntryAsync(lateFeeHistoryId, currentUserId);

            _logger.LogInformation("Auto late fee ledger entry created for late fee: {LateFeeHistoryId}", lateFeeHistoryId);

            return Ok(new { success = true, message = "Late fee ledger entry created" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating late fee ledger entry: {LateFeeHistoryId}", lateFeeHistoryId);
            return StatusCode(500, "An unexpected error occurred while creating late fee ledger entry");
        }
    }

    #endregion

    #region Utility Endpoints

    /// <summary>
    /// Check if unit has any ledger entries
    /// </summary>
    /// <param name="unitId">Unit ID</param>
    /// <returns>Boolean indicating presence of ledger entries</returns>
    [HttpGet("units/{unitId:guid}/exists")]
    [RequirePermission("Ledger:ViewEntries")]
    public async Task<ActionResult<bool>> UnitHasLedgerEntries(Guid unitId)
    {
        try
        {
            var hasEntries = await _ledgerService.UnitHasLedgerEntriesAsync(unitId);
            return Ok(hasEntries);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking ledger entries for unit: {UnitId}", unitId);
            return StatusCode(500, "An unexpected error occurred while checking ledger entries");
        }
    }

    /// <summary>
    /// Get quick unit balance (simple decimal value)
    /// </summary>
    /// <param name="unitId">Unit ID</param>
    /// <returns>Current balance amount</returns>
    [HttpGet("units/{unitId:guid}/balance/current")]
    [RequirePermission("Ledger:ViewBalance")]
    public async Task<ActionResult<decimal>> GetUnitCurrentBalance(Guid unitId)
    {
        try
        {
            var balance = await _ledgerService.GetUnitCurrentBalanceAsync(unitId);
            return Ok(balance);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving current balance for unit: {UnitId}", unitId);
            return StatusCode(500, "An unexpected error occurred while retrieving current balance");
        }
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