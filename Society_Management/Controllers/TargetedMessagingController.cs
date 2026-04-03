using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.TargetedMessaging;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// API controller for targeted messaging via Notification Hubs
/// </summary>
[ApiController]
[Route("api/societies/{societyId}/[controller]")]
[Authorize]
public class TargetedMessagingController : ControllerBase
{
    private readonly ITargetedMessagingService _messagingService;
    private readonly ILogger<TargetedMessagingController> _logger;

    public TargetedMessagingController(
        ITargetedMessagingService messagingService,
        ILogger<TargetedMessagingController> logger)
    {
        _messagingService = messagingService;
        _logger = logger;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    #region Send Messages

    /// <summary>
    /// Send a targeted message to specific audience
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="dto">Message details</param>
    /// <returns>Send result</returns>
    [HttpPost("messages")]
    [ProducesResponseType(typeof(SendTargetedMessageResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendMessage(Guid societyId, [FromBody] SendTargetedMessageDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _messagingService.SendMessageAsync(societyId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Preview target audience before sending
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="dto">Target criteria</param>
    /// <returns>Audience preview</returns>
    [HttpPost("messages/preview-audience")]
    [ProducesResponseType(typeof(AudiencePreviewDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> PreviewAudience(Guid societyId, [FromBody] PreviewAudienceRequestDto dto)
    {
        var preview = await _messagingService.PreviewAudienceAsync(societyId, dto);
        return Ok(preview);
    }

    #endregion

    #region Message Management

    /// <summary>
    /// Get message details
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="messageId">Message ID</param>
    /// <returns>Message details</returns>
    [HttpGet("messages/{messageId}")]
    [ProducesResponseType(typeof(TargetedMessageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMessage(Guid societyId, Guid messageId)
    {
        var message = await _messagingService.GetMessageAsync(messageId);
        if (message == null)
            return NotFound(new { message = "Message not found" });

        return Ok(message);
    }

    /// <summary>
    /// Search messages with filters
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="query">Search parameters</param>
    /// <returns>Paginated messages</returns>
    [HttpGet("messages")]
    [ProducesResponseType(typeof(TargetedMessageSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchMessages(Guid societyId, [FromQuery] TargetedMessageQueryDto query)
    {
        var result = await _messagingService.SearchMessagesAsync(societyId, query);
        return Ok(result);
    }

    /// <summary>
    /// Cancel a scheduled or pending message
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="messageId">Message ID</param>
    /// <param name="dto">Cancellation details</param>
    /// <returns>Cancellation result</returns>
    [HttpPost("messages/{messageId}/cancel")]
    [ProducesResponseType(typeof(CancelMessageResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CancelMessage(
        Guid societyId, Guid messageId, [FromBody] CancelMessageRequestDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _messagingService.CancelMessageAsync(messageId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Resend failed deliveries
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="messageId">Message ID</param>
    /// <param name="dto">Resend options</param>
    /// <returns>Resend result</returns>
    [HttpPost("messages/{messageId}/resend-failed")]
    [ProducesResponseType(typeof(ResendFailedResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendFailed(
        Guid societyId, Guid messageId, [FromBody] ResendFailedRequestDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _messagingService.ResendFailedAsync(messageId, dto, userId);
        return Ok(result);
    }

    #endregion

    #region Delivery Tracking

    /// <summary>
    /// Get delivery status for a message
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="messageId">Message ID</param>
    /// <returns>Delivery status</returns>
    [HttpGet("messages/{messageId}/delivery-status")]
    [ProducesResponseType(typeof(MessageDeliveryStatusDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeliveryStatus(Guid societyId, Guid messageId)
    {
        var status = await _messagingService.GetDeliveryStatusAsync(messageId);
        return Ok(status);
    }

    /// <summary>
    /// Get individual delivery records
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="messageId">Message ID</param>
    /// <param name="query">Query parameters</param>
    /// <returns>Delivery records</returns>
    [HttpGet("messages/{messageId}/deliveries")]
    [ProducesResponseType(typeof(DeliveryRecordSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeliveryRecords(
        Guid societyId, Guid messageId, [FromQuery] DeliveryRecordQueryDto query)
    {
        var records = await _messagingService.GetDeliveryRecordsAsync(messageId, query);
        return Ok(records);
    }

    #endregion

    #region Templates

    /// <summary>
    /// Create a message template
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="dto">Template details</param>
    /// <returns>Created template</returns>
    [HttpPost("templates")]
    [ProducesResponseType(typeof(MessageTemplateDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateTemplate(Guid societyId, [FromBody] CreateMessageTemplateDto dto)
    {
        var userId = GetCurrentUserId();
        var template = await _messagingService.CreateTemplateAsync(societyId, dto, userId);

        if (template == null)
            return BadRequest(new { message = "Failed to create template" });

        return CreatedAtAction(nameof(GetTemplate), 
            new { societyId, templateId = template.TemplateId }, template);
    }

    /// <summary>
    /// Get template details
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="templateId">Template ID</param>
    /// <returns>Template details</returns>
    [HttpGet("templates/{templateId}")]
    [ProducesResponseType(typeof(MessageTemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTemplate(Guid societyId, Guid templateId)
    {
        var template = await _messagingService.GetTemplateAsync(templateId);
        if (template == null)
            return NotFound(new { message = "Template not found" });

        return Ok(template);
    }

    /// <summary>
    /// Get all templates
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="category">Filter by category</param>
    /// <returns>List of templates</returns>
    [HttpGet("templates")]
    [ProducesResponseType(typeof(List<MessageTemplateSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTemplates(Guid societyId, [FromQuery] string? category = null)
    {
        var templates = await _messagingService.GetTemplatesAsync(societyId, category);
        return Ok(templates);
    }

    /// <summary>
    /// Update a template
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="templateId">Template ID</param>
    /// <param name="dto">Update details</param>
    /// <returns>Updated template</returns>
    [HttpPut("templates/{templateId}")]
    [ProducesResponseType(typeof(MessageTemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTemplate(
        Guid societyId, Guid templateId, [FromBody] UpdateMessageTemplateDto dto)
    {
        var userId = GetCurrentUserId();
        var template = await _messagingService.UpdateTemplateAsync(templateId, dto, userId);

        if (template == null)
            return NotFound(new { message = "Template not found or cannot be updated" });

        return Ok(template);
    }

    /// <summary>
    /// Delete a template
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="templateId">Template ID</param>
    /// <returns>Success status</returns>
    [HttpDelete("templates/{templateId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTemplate(Guid societyId, Guid templateId)
    {
        var userId = GetCurrentUserId();
        var success = await _messagingService.DeleteTemplateAsync(templateId, userId);

        if (!success)
            return NotFound(new { message = "Template not found or cannot be deleted" });

        return NoContent();
    }

    /// <summary>
    /// Preview template with placeholders
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="dto">Preview request</param>
    /// <returns>Rendered template</returns>
    [HttpPost("templates/preview")]
    [ProducesResponseType(typeof(PreviewTemplateResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> PreviewTemplate(Guid societyId, [FromBody] PreviewTemplateRequestDto dto)
    {
        var preview = await _messagingService.PreviewTemplateAsync(dto);
        return Ok(preview);
    }

    #endregion

    #region Statistics

    /// <summary>
    /// Get messaging statistics
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="fromDate">Start date</param>
    /// <param name="toDate">End date</param>
    /// <returns>Statistics</returns>
    [HttpGet("statistics")]
    [ProducesResponseType(typeof(MessagingStatisticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatistics(
        Guid societyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var stats = await _messagingService.GetStatisticsAsync(societyId, fromDate, toDate);
        return Ok(stats);
    }

    #endregion
}

/// <summary>
/// API controller for user's message inbox
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserMessagesController : ControllerBase
{
    private readonly ITargetedMessagingService _messagingService;

    public UserMessagesController(ITargetedMessagingService messagingService)
    {
        _messagingService = messagingService;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    /// <summary>
    /// Get user's message inbox
    /// </summary>
    /// <param name="query">Query parameters</param>
    /// <returns>Inbox messages</returns>
    [HttpGet("inbox")]
    [ProducesResponseType(typeof(UserInboxResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInbox([FromQuery] UserInboxQueryDto query)
    {
        var userId = GetCurrentUserId();
        var inbox = await _messagingService.GetUserInboxAsync(userId, query);
        return Ok(inbox);
    }

    /// <summary>
    /// Mark message as read
    /// </summary>
    /// <param name="dto">Read details</param>
    /// <returns>Success status</returns>
    [HttpPost("read")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead([FromBody] MarkMessageReadDto dto)
    {
        var userId = GetCurrentUserId();
        var success = await _messagingService.MarkAsReadAsync(userId, dto);

        if (!success)
            return NotFound(new { message = "Message not found" });

        return Ok(new { success = true });
    }

    /// <summary>
    /// Acknowledge message receipt
    /// </summary>
    /// <param name="dto">Acknowledgment details</param>
    /// <returns>Success status</returns>
    [HttpPost("acknowledge")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcknowledgeMessage([FromBody] AcknowledgeMessageDto dto)
    {
        var userId = GetCurrentUserId();
        var success = await _messagingService.AcknowledgeMessageAsync(userId, dto);

        if (!success)
            return NotFound(new { message = "Message not found" });

        return Ok(new { success = true });
    }

    /// <summary>
    /// Track message click/action
    /// </summary>
    /// <param name="dto">Click details</param>
    /// <returns>Success status</returns>
    [HttpPost("click")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> TrackClick([FromBody] TrackMessageClickDto dto)
    {
        var userId = GetCurrentUserId();
        await _messagingService.TrackClickAsync(userId, dto);
        return Ok(new { success = true });
    }
}
