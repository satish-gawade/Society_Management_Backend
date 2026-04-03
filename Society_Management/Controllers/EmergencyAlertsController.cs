using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.EmergencyAlert;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// API controller for emergency alerts - high priority broadcast with quiet hours bypass
/// </summary>
[ApiController]
[Route("api/societies/{societyId}/[controller]")]
[Authorize]
public class EmergencyAlertsController : ControllerBase
{
    private readonly IEmergencyAlertService _alertService;
    private readonly ILogger<EmergencyAlertsController> _logger;

    public EmergencyAlertsController(
        IEmergencyAlertService alertService,
        ILogger<EmergencyAlertsController> logger)
    {
        _alertService = alertService;
        _logger = logger;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    #region Issue & Manage Alerts

    /// <summary>
    /// Issue an emergency alert with high-priority broadcast
    /// </summary>
    /// <remarks>
    /// Sends notifications via all configured channels, bypassing quiet hours.
    /// Supports targeting by society, building, wing, or floor.
    /// </remarks>
    /// <param name="societyId">Society ID</param>
    /// <param name="dto">Alert details</param>
    /// <returns>Alert issue result</returns>
    [HttpPost]
    [ProducesResponseType(typeof(IssueEmergencyAlertResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> IssueAlert(Guid societyId, [FromBody] IssueEmergencyAlertDto dto)
    {
        var userId = GetCurrentUserId();
        
        _logger.LogWarning(
            "🚨 EMERGENCY ALERT INITIATED by {UserId} - Type: {EmergencyType}, Severity: {Severity}",
            userId, dto.EmergencyType, dto.Severity);

        var result = await _alertService.IssueAlertAsync(societyId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Get emergency alert details
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="alertId">Alert ID</param>
    /// <returns>Alert details</returns>
    [HttpGet("{alertId}")]
    [ProducesResponseType(typeof(EmergencyAlertDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAlert(Guid societyId, Guid alertId)
    {
        var alert = await _alertService.GetAlertAsync(alertId);
        if (alert == null)
            return NotFound(new { message = "Alert not found" });

        return Ok(alert);
    }

    /// <summary>
    /// Search emergency alerts
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="query">Search parameters</param>
    /// <returns>Paginated alerts</returns>
    [HttpGet]
    [ProducesResponseType(typeof(EmergencyAlertSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchAlerts(Guid societyId, [FromQuery] EmergencyAlertQueryDto query)
    {
        var result = await _alertService.SearchAlertsAsync(societyId, query);
        return Ok(result);
    }

    /// <summary>
    /// Get only active alerts
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <returns>Active alerts</returns>
    [HttpGet("active")]
    [ProducesResponseType(typeof(EmergencyAlertSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveAlerts(Guid societyId)
    {
        var query = new EmergencyAlertQueryDto { ActiveOnly = true, PageSize = 100 };
        var result = await _alertService.SearchAlertsAsync(societyId, query);
        return Ok(result);
    }

    /// <summary>
    /// Post an update to an ongoing emergency
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="alertId">Alert ID</param>
    /// <param name="dto">Update details</param>
    /// <returns>Update result</returns>
    [HttpPost("{alertId}/updates")]
    [ProducesResponseType(typeof(PostAlertUpdateResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> PostUpdate(
        Guid societyId, Guid alertId, [FromBody] PostAlertUpdateDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _alertService.PostUpdateAsync(alertId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Resolve or cancel an alert
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="alertId">Alert ID</param>
    /// <param name="dto">Resolution details</param>
    /// <returns>Resolution result</returns>
    [HttpPost("{alertId}/resolve")]
    [ProducesResponseType(typeof(ResolveAlertResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResolveAlert(
        Guid societyId, Guid alertId, [FromBody] ResolveAlertDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _alertService.ResolveAlertAsync(alertId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    #endregion

    #region Responses

    /// <summary>
    /// Get responses for an alert
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="alertId">Alert ID</param>
    /// <param name="query">Query parameters</param>
    /// <returns>Paginated responses</returns>
    [HttpGet("{alertId}/responses")]
    [ProducesResponseType(typeof(EmergencyResponseSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetResponses(
        Guid societyId, Guid alertId, [FromQuery] EmergencyResponseQueryDto query)
    {
        var result = await _alertService.GetResponsesAsync(alertId, query);
        return Ok(result);
    }

    /// <summary>
    /// Get responses that need help
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="alertId">Alert ID</param>
    /// <returns>Help-needed responses</returns>
    [HttpGet("{alertId}/responses/need-help")]
    [ProducesResponseType(typeof(EmergencyResponseSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNeedHelpResponses(Guid societyId, Guid alertId)
    {
        var query = new EmergencyResponseQueryDto 
        { 
            ResponseType = "NeedHelp", 
            PageSize = 100 
        };
        var result = await _alertService.GetResponsesAsync(alertId, query);
        return Ok(result);
    }

    /// <summary>
    /// Get responses pending followup
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="alertId">Alert ID</param>
    /// <returns>Pending followup responses</returns>
    [HttpGet("{alertId}/responses/pending-followup")]
    [ProducesResponseType(typeof(EmergencyResponseSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingFollowupResponses(Guid societyId, Guid alertId)
    {
        var query = new EmergencyResponseQueryDto 
        { 
            FollowupRequired = true, 
            FollowupCompleted = false,
            PageSize = 100 
        };
        var result = await _alertService.GetResponsesAsync(alertId, query);
        return Ok(result);
    }

    /// <summary>
    /// Complete followup for a response
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="alertId">Alert ID</param>
    /// <param name="dto">Followup details</param>
    /// <returns>Success status</returns>
    [HttpPost("{alertId}/responses/complete-followup")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompleteFollowup(
        Guid societyId, Guid alertId, [FromBody] CompleteFollowupDto dto)
    {
        var userId = GetCurrentUserId();
        var success = await _alertService.CompleteFollowupAsync(dto, userId);

        if (!success)
            return NotFound(new { message = "Response not found" });

        return Ok(new { success = true, message = "Followup completed" });
    }

    #endregion

    #region Emergency Contacts

    /// <summary>
    /// Create an emergency contact
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="dto">Contact details</param>
    /// <returns>Created contact</returns>
    [HttpPost("contacts")]
    [ProducesResponseType(typeof(EmergencyContactDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateContact(Guid societyId, [FromBody] CreateEmergencyContactDto dto)
    {
        var contact = await _alertService.CreateContactAsync(societyId, dto);
        return CreatedAtAction(nameof(GetContacts), new { societyId }, contact);
    }

    /// <summary>
    /// Get all emergency contacts
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <returns>List of contacts</returns>
    [HttpGet("contacts")]
    [ProducesResponseType(typeof(List<EmergencyContactDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetContacts(Guid societyId)
    {
        var contacts = await _alertService.GetContactsAsync(societyId);
        return Ok(contacts);
    }

    /// <summary>
    /// Update an emergency contact
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="contactId">Contact ID</param>
    /// <param name="dto">Update details</param>
    /// <returns>Updated contact</returns>
    [HttpPut("contacts/{contactId}")]
    [ProducesResponseType(typeof(EmergencyContactDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateContact(
        Guid societyId, Guid contactId, [FromBody] UpdateEmergencyContactDto dto)
    {
        var contact = await _alertService.UpdateContactAsync(contactId, dto);
        if (contact == null)
            return NotFound(new { message = "Contact not found" });

        return Ok(contact);
    }

    /// <summary>
    /// Delete an emergency contact
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="contactId">Contact ID</param>
    /// <returns>Success status</returns>
    [HttpDelete("contacts/{contactId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteContact(Guid societyId, Guid contactId)
    {
        var success = await _alertService.DeleteContactAsync(contactId);
        if (!success)
            return NotFound(new { message = "Contact not found" });

        return NoContent();
    }

    #endregion

    #region Dashboard & Statistics

    /// <summary>
    /// Get emergency dashboard
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <returns>Dashboard data</returns>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(EmergencyDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(Guid societyId)
    {
        var dashboard = await _alertService.GetDashboardAsync(societyId);
        return Ok(dashboard);
    }

    /// <summary>
    /// Get emergency statistics
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="fromDate">Start date</param>
    /// <param name="toDate">End date</param>
    /// <returns>Statistics</returns>
    [HttpGet("statistics")]
    [ProducesResponseType(typeof(EmergencyAlertStatisticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatistics(
        Guid societyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var stats = await _alertService.GetStatisticsAsync(societyId, fromDate, toDate);
        return Ok(stats);
    }

    #endregion
}

/// <summary>
/// API controller for user emergency alert interactions
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserEmergencyController : ControllerBase
{
    private readonly IEmergencyAlertService _alertService;

    public UserEmergencyController(IEmergencyAlertService alertService)
    {
        _alertService = alertService;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    /// <summary>
    /// Get active emergency alerts for the user
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <returns>Active alerts</returns>
    [HttpGet("alerts")]
    [ProducesResponseType(typeof(UserActiveAlertsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveAlerts([FromQuery] Guid societyId)
    {
        var userId = GetCurrentUserId();
        var alerts = await _alertService.GetUserActiveAlertsAsync(userId, societyId);
        return Ok(alerts);
    }

    /// <summary>
    /// Get specific alert details for user
    /// </summary>
    /// <param name="alertId">Alert ID</param>
    /// <returns>Alert details</returns>
    [HttpGet("alerts/{alertId}")]
    [ProducesResponseType(typeof(UserEmergencyAlertDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAlert(Guid alertId)
    {
        var userId = GetCurrentUserId();
        var alert = await _alertService.GetUserAlertAsync(alertId, userId);

        if (alert == null)
            return NotFound(new { message = "Alert not found" });

        return Ok(alert);
    }

    /// <summary>
    /// Submit response to emergency alert
    /// </summary>
    /// <remarks>
    /// Response types:
    /// - Acknowledged: Confirmed receipt of alert
    /// - Safe: User is safe
    /// - NeedHelp: User needs assistance
    /// - Evacuated: User has evacuated
    /// - NotAffected: User is not affected
    /// </remarks>
    /// <param name="dto">Response details</param>
    /// <returns>Response result</returns>
    [HttpPost("respond")]
    [ProducesResponseType(typeof(SubmitEmergencyResponseResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitResponse([FromBody] SubmitEmergencyResponseDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _alertService.SubmitResponseAsync(userId, dto);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Quick acknowledgment of alert
    /// </summary>
    /// <param name="alertId">Alert ID</param>
    /// <returns>Response result</returns>
    [HttpPost("alerts/{alertId}/acknowledge")]
    [ProducesResponseType(typeof(SubmitEmergencyResponseResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> AcknowledgeAlert(Guid alertId)
    {
        var userId = GetCurrentUserId();
        var dto = new SubmitEmergencyResponseDto
        {
            AlertId = alertId,
            ResponseType = "Acknowledged"
        };
        var result = await _alertService.SubmitResponseAsync(userId, dto);
        return Ok(result);
    }

    /// <summary>
    /// Mark self as safe
    /// </summary>
    /// <param name="alertId">Alert ID</param>
    /// <param name="peopleCount">Number of people in unit</param>
    /// <returns>Response result</returns>
    [HttpPost("alerts/{alertId}/mark-safe")]
    [ProducesResponseType(typeof(SubmitEmergencyResponseResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkSafe(Guid alertId, [FromQuery] int? peopleCount = null)
    {
        var userId = GetCurrentUserId();
        var dto = new SubmitEmergencyResponseDto
        {
            AlertId = alertId,
            ResponseType = "Safe",
            PeopleCount = peopleCount
        };
        var result = await _alertService.SubmitResponseAsync(userId, dto);
        return Ok(result);
    }

    /// <summary>
    /// Request help
    /// </summary>
    /// <param name="alertId">Alert ID</param>
    /// <param name="dto">Help request details</param>
    /// <returns>Response result</returns>
    [HttpPost("alerts/{alertId}/need-help")]
    [ProducesResponseType(typeof(SubmitEmergencyResponseResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> NeedHelp(Guid alertId, [FromBody] NeedHelpRequestDto dto)
    {
        var userId = GetCurrentUserId();
        var response = new SubmitEmergencyResponseDto
        {
            AlertId = alertId,
            ResponseType = "NeedHelp",
            Message = dto.Message,
            Location = dto.Location,
            PeopleCount = dto.PeopleCount,
            NeedsAssistance = true,
            AssistanceNeeded = dto.AssistanceNeeded
        };
        var result = await _alertService.SubmitResponseAsync(userId, response);
        return Ok(result);
    }

    /// <summary>
    /// Get emergency contacts for society
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <returns>Emergency contacts</returns>
    [HttpGet("contacts")]
    [ProducesResponseType(typeof(List<EmergencyContactDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEmergencyContacts([FromQuery] Guid societyId)
    {
        var contacts = await _alertService.GetContactsAsync(societyId);
        return Ok(contacts);
    }
}

/// <summary>
/// DTO for help request
/// </summary>
public class NeedHelpRequestDto
{
    public string? Message { get; set; }
    public string? Location { get; set; }
    public int? PeopleCount { get; set; }
    public string? AssistanceNeeded { get; set; }
}
