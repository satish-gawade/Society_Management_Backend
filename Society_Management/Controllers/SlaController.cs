using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.Complaint;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for SLA configuration and monitoring
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SlaController : ControllerBase
{
    private readonly ISlaService _slaService;
    private readonly ILogger<SlaController> _logger;

    public SlaController(ISlaService slaService, ILogger<SlaController> logger)
    {
        _slaService = slaService;
        _logger = logger;
    }

    #region SLA Configuration CRUD

    /// <summary>
    /// Create a new SLA configuration
    /// </summary>
    /// <remarks>
    /// Creates an SLA configuration for the society. Can be category-specific or society-wide.
    /// 
    /// Sample request:
    ///
    ///     POST /api/sla/configurations
    ///     {
    ///         "name": "Critical Issues SLA",
    ///         "urgency": "Critical",
    ///         "firstResponseHours": 1,
    ///         "resolutionHours": 4,
    ///         "warningThresholdPercent": 75,
    ///         "autoEscalate": true,
    ///         "escalationLevel1UserId": "guid",
    ///         "emailNotifications": true
    ///     }
    /// </remarks>
    [HttpPost("configurations")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(SlaConfigurationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateSlaConfiguration([FromBody] CreateSlaConfigurationDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _slaService.CreateSlaConfigurationAsync(societyId.Value, dto, userId);

        if (result == null)
            return BadRequest(new { message = "SLA configuration with this name already exists" });

        return CreatedAtAction(nameof(GetSlaConfiguration), new { id = result.SlaConfigurationId }, result);
    }

    /// <summary>
    /// Update an SLA configuration
    /// </summary>
    [HttpPut("configurations/{id:guid}")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(SlaConfigurationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSlaConfiguration(Guid id, [FromBody] UpdateSlaConfigurationDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _slaService.UpdateSlaConfigurationAsync(id, dto, userId);

        if (result == null)
            return NotFound(new { message = "SLA configuration not found" });

        return Ok(result);
    }

    /// <summary>
    /// Get an SLA configuration by ID
    /// </summary>
    [HttpGet("configurations/{id:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(SlaConfigurationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSlaConfiguration(Guid id)
    {
        var result = await _slaService.GetSlaConfigurationAsync(id);

        if (result == null)
            return NotFound(new { message = "SLA configuration not found" });

        return Ok(result);
    }

    /// <summary>
    /// Get all SLA configurations for a society
    /// </summary>
    [HttpGet("configurations")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<SlaConfigurationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSlaConfigurations([FromQuery] bool includeInactive = false)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _slaService.GetSlaConfigurationsAsync(societyId.Value, includeInactive);
        return Ok(result);
    }

    /// <summary>
    /// Delete (deactivate) an SLA configuration
    /// </summary>
    [HttpDelete("configurations/{id:guid}")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSlaConfiguration(Guid id)
    {
        var userId = GetUserId();
        var result = await _slaService.DeleteSlaConfigurationAsync(id, userId);

        if (!result)
            return NotFound(new { message = "SLA configuration not found" });

        return NoContent();
    }

    #endregion

    #region SLA Status

    /// <summary>
    /// Get SLA status for a complaint
    /// </summary>
    /// <remarks>
    /// Returns detailed SLA status including first response and resolution tracking,
    /// breach history, and current status (OnTrack, Warning, Breached, Met).
    /// </remarks>
    [HttpGet("complaints/{complaintId:guid}/status")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintSlaStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetComplaintSlaStatus(Guid complaintId)
    {
        var result = await _slaService.GetComplaintSlaStatusAsync(complaintId);

        if (result == null)
            return NotFound(new { message = "Complaint not found" });

        return Ok(result);
    }

    /// <summary>
    /// Get applicable SLA for a category and urgency
    /// </summary>
    [HttpGet("applicable")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(SlaConfigurationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetApplicableSla(
        [FromQuery] Guid? categoryId,
        [FromQuery] string urgency = "Medium")
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _slaService.GetApplicableSlaAsync(societyId.Value, categoryId, urgency);

        if (result == null)
            return Ok(new { message = "No applicable SLA found", sla = (object?)null });

        return Ok(result);
    }

    #endregion

    #region SLA Breach Events

    /// <summary>
    /// Get breach events for a complaint
    /// </summary>
    [HttpGet("complaints/{complaintId:guid}/breaches")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<SlaBreachEventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBreachEvents(Guid complaintId)
    {
        var result = await _slaService.GetBreachEventsAsync(complaintId);
        return Ok(result);
    }

    /// <summary>
    /// Acknowledge an SLA breach
    /// </summary>
    /// <remarks>
    /// Marks a breach event as acknowledged. Used for audit and tracking.
    /// </remarks>
    [HttpPost("breaches/{breachEventId:guid}/acknowledge")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcknowledgeBreach(Guid breachEventId, [FromBody] AcknowledgeSlaBreachDto dto)
    {
        var userId = GetUserId();
        var result = await _slaService.AcknowledgeBreachAsync(breachEventId, dto, userId);

        if (!result)
            return NotFound(new { message = "Breach event not found" });

        return Ok(new { message = "Breach acknowledged successfully" });
    }

    #endregion

    #region SLA Dashboard

    /// <summary>
    /// Get SLA dashboard metrics
    /// </summary>
    /// <remarks>
    /// Returns comprehensive SLA metrics including compliance rates,
    /// breaches, at-risk complaints, and breakdowns by urgency and category.
    /// </remarks>
    [HttpGet("dashboard")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(SlaDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSlaDashboard(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _slaService.GetSlaDashboardAsync(societyId.Value, fromDate, toDate);
        return Ok(result);
    }

    #endregion

    #region Escalation

    /// <summary>
    /// Manually escalate a complaint
    /// </summary>
    /// <remarks>
    /// Manually escalates a complaint to a specific level. Optionally reassigns
    /// to the escalation target configured in the SLA or a specified user.
    /// 
    /// Sample request:
    ///
    ///     POST /api/sla/complaints/{id}/escalate
    ///     {
    ///         "escalationLevel": 2,
    ///         "reason": "Customer VIP, requires immediate attention",
    ///         "escalateToUserId": "guid",
    ///         "sendNotification": true
    ///     }
    /// </remarks>
    [HttpPost("complaints/{complaintId:guid}/escalate")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(EscalationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ManualEscalate(Guid complaintId, [FromBody] ManualEscalationDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _slaService.ManualEscalateAsync(complaintId, dto, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result);
    }

    #endregion

    #region Manual Processing (Admin)

    /// <summary>
    /// Manually trigger SLA monitoring
    /// </summary>
    /// <remarks>
    /// Normally handled by background job, but can be triggered manually.
    /// </remarks>
    [HttpPost("process/monitor")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ProcessSlaMonitoring()
    {
        var societyId = GetSocietyId();
        var processedCount = await _slaService.ProcessSlaMonitoringAsync(societyId);
        return Ok(new { message = $"Processed {processedCount} complaints", processedCount });
    }

    /// <summary>
    /// Manually trigger SLA escalations
    /// </summary>
    /// <remarks>
    /// Normally handled by background job, but can be triggered manually.
    /// </remarks>
    [HttpPost("process/escalate")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ProcessSlaEscalations()
    {
        var societyId = GetSocietyId();
        var escalatedCount = await _slaService.ProcessSlaEscalationsAsync(societyId);
        return Ok(new { message = $"Escalated {escalatedCount} complaints", escalatedCount });
    }

    #endregion

    #region Utility Endpoints

    /// <summary>
    /// Get available urgency levels for SLA configuration
    /// </summary>
    [HttpGet("urgency-levels")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetUrgencyLevels()
    {
        var levels = new[]
        {
            new { Code = "All", Name = "All Urgencies", Description = "Applies to all urgency levels" },
            new { Code = "Low", Name = "Low", Description = "Low priority issues" },
            new { Code = "Medium", Name = "Medium", Description = "Medium priority issues" },
            new { Code = "High", Name = "High", Description = "High priority issues" },
            new { Code = "Critical", Name = "Critical", Description = "Critical/Emergency issues" }
        };

        return Ok(new { levels });
    }

    /// <summary>
    /// Get default SLA templates
    /// </summary>
    [HttpGet("templates")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetSlaTemplates()
    {
        var templates = new[]
        {
            new
            {
                Name = "Standard Support",
                Description = "Standard support SLA for general issues",
                Urgency = "All",
                FirstResponseHours = 4,
                ResolutionHours = 48,
                WarningThresholdPercent = 75
            },
            new
            {
                Name = "Critical Response",
                Description = "Fast response SLA for critical issues",
                Urgency = "Critical",
                FirstResponseHours = 1,
                ResolutionHours = 4,
                WarningThresholdPercent = 50
            },
            new
            {
                Name = "High Priority",
                Description = "Priority handling for high urgency issues",
                Urgency = "High",
                FirstResponseHours = 2,
                ResolutionHours = 24,
                WarningThresholdPercent = 75
            },
            new
            {
                Name = "Low Priority",
                Description = "Extended timeline for low priority issues",
                Urgency = "Low",
                FirstResponseHours = 8,
                ResolutionHours = 168,
                WarningThresholdPercent = 80
            }
        };

        return Ok(new { templates });
    }

    #endregion

    #region Helper Methods

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    private Guid? GetSocietyId()
    {
        var societyIdClaim = User.FindFirst("SocietyId")?.Value;
        return Guid.TryParse(societyIdClaim, out var societyId) ? societyId : null;
    }

    #endregion
}
