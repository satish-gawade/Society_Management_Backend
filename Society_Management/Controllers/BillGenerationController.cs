using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Services;
using Society_Management.Models.DTOs.Billing;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BillGenerationController : ControllerBase
{
    private readonly IBillGenerationService _billGenerationService;
    private readonly IBillNotificationService _notificationService;
    private readonly ILogger<BillGenerationController> _logger;

    public BillGenerationController(
        IBillGenerationService billGenerationService,
        IBillNotificationService notificationService,
        ILogger<BillGenerationController> logger)
    {
        _billGenerationService = billGenerationService;
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <summary>
    /// Generate bills for a specific maintenance setting
    /// </summary>
    /// <param name="maintenanceSettingId">Maintenance setting ID</param>
    /// <returns>Bill generation result</returns>
    [HttpPost("maintenance-settings/{maintenanceSettingId:guid}/generate")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> GenerateBillsForMaintenanceSetting(Guid maintenanceSettingId)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            
            var result = await _billGenerationService.GenerateBillsForMaintenanceSettingAsync(maintenanceSettingId);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Manual bill generation triggered for maintenance setting: {SettingId} by user: {UserId}. Generated: {Count}",
                maintenanceSettingId, HttpContext.Items["UserId"], result.GeneratedCount);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating bills for maintenance setting: {SettingId}", maintenanceSettingId);
            return StatusCode(500, new { message = "Internal server error occurred while generating bills" });
        }
    }

    /// <summary>
    /// Generate bills for entire society
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="forDate">Optional date for bill generation (defaults to today)</param>
    /// <returns>Bill generation result</returns>
    [HttpPost("societies/{societyId:guid}/generate")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> GenerateBillsForSociety(Guid societyId, [FromQuery] DateTime? forDate = null)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return Forbid("Access denied to this society's bill generation");
            }

            var result = await _billGenerationService.GenerateBillsForSocietyAsync(societyId, forDate);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Manual bill generation triggered for society: {SocietyId} by user: {UserId}. Generated: {Count}",
                societyId, HttpContext.Items["UserId"], result.GeneratedCount);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating bills for society: {SocietyId}", societyId);
            return StatusCode(500, new { message = "Internal server error occurred while generating bills" });
        }
    }

    /// <summary>
    /// Manual bill generation with specific parameters
    /// </summary>
    /// <param name="request">Manual bill generation request</param>
    /// <returns>Bill generation result</returns>
    [HttpPost("manual")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> ManualBillGeneration([FromBody] ManualBillGenerationDto request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            
            var bills = await _billGenerationService.CreateBillsForUnitsAsync(
                request.MaintenanceSettingId, 
                request.UnitIds, 
                request.DueDate);

            _logger.LogInformation("Manual bill generation completed: {Count} bills created by user: {UserId}",
                bills.Count, HttpContext.Items["UserId"]);

            return Ok(new BillGenerationResultDto
            {
                Success = true,
                Message = $"Successfully generated {bills.Count} bills",
                GeneratedCount = bills.Count,
                TotalAmount = bills.Sum(b => b.TotalAmount),
                Bills = bills
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in manual bill generation");
            return StatusCode(500, new { message = "Internal server error occurred during manual bill generation" });
        }
    }

    /// <summary>
    /// Run scheduled bill generation (for testing/manual trigger)
    /// </summary>
    /// <param name="forDate">Optional date for bill generation (defaults to today)</param>
    /// <returns>Scheduled bill generation result</returns>
    [HttpPost("scheduled")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> RunScheduledBillGeneration([FromQuery] DateTime? forDate = null)
    {
        try
        {
            var result = await _billGenerationService.GenerateScheduledBillsAsync(forDate);

            _logger.LogInformation("Scheduled bill generation manually triggered by user: {UserId}. Generated: {Count}",
                HttpContext.Items["UserId"], result.GeneratedCount);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in scheduled bill generation");
            return StatusCode(500, new { message = "Internal server error occurred during scheduled bill generation" });
        }
    }

    /// <summary>
    /// Get bill generation statistics
    /// </summary>
    /// <param name="societyId">Optional society ID for filtering</param>
    /// <returns>Bill generation statistics</returns>
    [HttpGet("statistics")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetBillGenerationStatistics([FromQuery] Guid? societyId = null)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            if (societyScope.HasValue)
            {
                societyId = societyScope.Value;
            }

            var statistics = await _billGenerationService.GetBillGenerationStatsAsync(societyId);

            return Ok(new
            {
                success = true,
                message = "Bill generation statistics retrieved successfully",
                statistics
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill generation statistics");
            return StatusCode(500, new { message = "Internal server error occurred while retrieving statistics" });
        }
    }

    /// <summary>
    /// Get upcoming bill generation schedule
    /// </summary>
    /// <param name="societyId">Optional society ID for filtering</param>
    /// <param name="days">Number of days to look ahead (default: 30)</param>
    /// <returns>Upcoming bill generation schedule</returns>
    [HttpGet("schedule")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetUpcomingBillGenerationSchedule([FromQuery] Guid? societyId = null, [FromQuery] int days = 30)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            if (societyScope.HasValue)
            {
                societyId = societyScope.Value;
            }

            var schedule = await _billGenerationService.GetUpcomingBillGenerationScheduleAsync(societyId, days);

            return Ok(new
            {
                success = true,
                message = $"Retrieved bill generation schedule for next {days} days",
                schedule,
                totalScheduled = schedule.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill generation schedule");
            return StatusCode(500, new { message = "Internal server error occurred while retrieving schedule" });
        }
    }

    /// <summary>
    /// Check if bills should be generated for a maintenance setting
    /// </summary>
    /// <param name="maintenanceSettingId">Maintenance setting ID</param>
    /// <param name="checkDate">Date to check (defaults to today)</param>
    /// <returns>Boolean indicating if bills should be generated</returns>
    [HttpGet("maintenance-settings/{maintenanceSettingId:guid}/should-generate")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> ShouldGenerateBills(Guid maintenanceSettingId, [FromQuery] DateTime? checkDate = null)
    {
        try
        {
            var date = checkDate?.Date ?? DateTime.UtcNow.Date;
            var shouldGenerate = await _billGenerationService.ShouldGenerateBillsAsync(maintenanceSettingId, date);

            return Ok(new
            {
                success = true,
                maintenanceSettingId,
                checkDate = date,
                shouldGenerate,
                message = shouldGenerate ? "Bills should be generated" : "Bills are not scheduled for generation"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking bill generation requirement for setting: {SettingId}", maintenanceSettingId);
            return StatusCode(500, new { message = "Internal server error occurred while checking generation requirement" });
        }
    }

    /// <summary>
    /// Get eligible units for billing
    /// </summary>
    /// <param name="maintenanceSettingId">Maintenance setting ID</param>
    /// <returns>List of eligible unit IDs</returns>
    [HttpGet("maintenance-settings/{maintenanceSettingId:guid}/eligible-units")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetEligibleUnitsForBilling(Guid maintenanceSettingId)
    {
        try
        {
            var unitIds = await _billGenerationService.GetEligibleUnitsForBillingAsync(maintenanceSettingId);

            return Ok(new
            {
                success = true,
                maintenanceSettingId,
                eligibleUnits = unitIds,
                count = unitIds.Count,
                message = $"Found {unitIds.Count} eligible units for billing"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting eligible units for maintenance setting: {SettingId}", maintenanceSettingId);
            return StatusCode(500, new { message = "Internal server error occurred while retrieving eligible units" });
        }
    }

    /// <summary>
    /// Send due reminder notifications
    /// </summary>
    /// <param name="societyId">Optional society ID for filtering</param>
    /// <returns>Notification sending result</returns>
    [HttpPost("notifications/due-reminders")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> SendDueReminderNotifications([FromQuery] Guid? societyId = null)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            if (societyScope.HasValue)
            {
                societyId = societyScope.Value;
            }

            await _notificationService.SendDueReminderNotificationsAsync(societyId);

            _logger.LogInformation("Due reminder notifications sent manually by user: {UserId} for society: {SocietyId}",
                HttpContext.Items["UserId"], societyId);

            return Ok(new
            {
                success = true,
                message = "Due reminder notifications sent successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending due reminder notifications");
            return StatusCode(500, new { message = "Internal server error occurred while sending notifications" });
        }
    }

    /// <summary>
    /// Send overdue notifications
    /// </summary>
    /// <param name="societyId">Optional society ID for filtering</param>
    /// <returns>Notification sending result</returns>
    [HttpPost("notifications/overdue")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> SendOverdueNotifications([FromQuery] Guid? societyId = null)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            if (societyScope.HasValue)
            {
                societyId = societyScope.Value;
            }

            await _notificationService.SendOverdueNotificationsAsync(societyId);

            _logger.LogInformation("Overdue notifications sent manually by user: {UserId} for society: {SocietyId}",
                HttpContext.Items["UserId"], societyId);

            return Ok(new
            {
                success = true,
                message = "Overdue notifications sent successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending overdue notifications");
            return StatusCode(500, new { message = "Internal server error occurred while sending notifications" });
        }
    }

    /// <summary>
    /// Process pending notification events
    /// </summary>
    /// <returns>Processing result</returns>
    [HttpPost("events/process")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> ProcessBillGenerationEvents()
    {
        try
        {
            await _billGenerationService.ProcessBillGenerationEventsAsync();

            _logger.LogInformation("Bill generation events processed manually by user: {UserId}",
                HttpContext.Items["UserId"]);

            return Ok(new
            {
                success = true,
                message = "Bill generation events processed successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing bill generation events");
            return StatusCode(500, new { message = "Internal server error occurred while processing events" });
        }
    }
}