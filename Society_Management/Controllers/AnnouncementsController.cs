using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.Announcement;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for Communication & Notifications - Announcements
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AnnouncementsController : ControllerBase
{
    private readonly IAnnouncementService _announcementService;
    private readonly ILogger<AnnouncementsController> _logger;

    public AnnouncementsController(
        IAnnouncementService announcementService,
        ILogger<AnnouncementsController> logger)
    {
        _announcementService = announcementService;
        _logger = logger;
    }

    #region CRUD Operations

    /// <summary>
    /// Create a new announcement
    /// </summary>
    /// <remarks>
    /// Creates an announcement with rich text content, optional attachments, and scheduling.
    /// 
    /// Target Audience Options:
    /// - All: All society members
    /// - Owners: Only unit owners
    /// - Tenants: Only tenants
    /// - Committee: Committee members and admins
    /// - Building: Specific building (provide TargetBuildingId)
    /// - Wing: Specific wing (provide TargetWingId)
    /// - Custom: Specific users/units (provide CustomTargetUserIds/CustomTargetUnitIds)
    /// 
    /// Sample request:
    /// 
    ///     POST /api/announcements
    ///     {
    ///         "title": "Society Annual Meeting",
    ///         "content": "&lt;h1&gt;Annual General Meeting&lt;/h1&gt;&lt;p&gt;Please attend...&lt;/p&gt;",
    ///         "announcementType": "Meeting",
    ///         "priority": "High",
    ///         "targetAudience": "All",
    ///         "scheduledPublishAt": "2024-01-20T10:00:00Z",
    ///         "expiresAt": "2024-01-25T23:59:59Z",
    ///         "allowComments": true,
    ///         "requireAcknowledgment": true,
    ///         "sendPushNotification": true,
    ///         "tags": ["meeting", "annual", "important"]
    ///     }
    /// </remarks>
    [HttpPost]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAnnouncement([FromBody] CreateAnnouncementDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        // Validate target audience requirements
        if (dto.TargetAudience == "Building" && !dto.TargetBuildingId.HasValue)
            return BadRequest(new { message = "TargetBuildingId is required for Building audience" });

        if (dto.TargetAudience == "Wing" && !dto.TargetWingId.HasValue)
            return BadRequest(new { message = "TargetWingId is required for Wing audience" });

        if (dto.TargetAudience == "Custom" &&
            (dto.CustomTargetUserIds == null || dto.CustomTargetUserIds.Count == 0) &&
            (dto.CustomTargetUnitIds == null || dto.CustomTargetUnitIds.Count == 0))
        {
            return BadRequest(new { message = "CustomTargetUserIds or CustomTargetUnitIds required for Custom audience" });
        }

        var result = await _announcementService.CreateAnnouncementAsync(societyId.Value, dto, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return CreatedAtAction(nameof(GetAnnouncement), new { id = result.AnnouncementId }, result);
    }

    /// <summary>
    /// Update an announcement
    /// </summary>
    /// <remarks>
    /// Only draft and scheduled announcements can be updated.
    /// Published announcements cannot be edited.
    /// </remarks>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAnnouncement(Guid id, [FromBody] UpdateAnnouncementDto dto)
    {
        var userId = GetUserId();
        var result = await _announcementService.UpdateAnnouncementAsync(id, dto, userId);

        if (!result.Success)
        {
            if (result.Message == "Announcement not found")
                return NotFound(new { message = result.Message });
            return BadRequest(new { message = result.Message });
        }

        return Ok(result);
    }

    /// <summary>
    /// Get announcement details
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAnnouncement(Guid id)
    {
        var userId = GetUserId();
        var announcement = await _announcementService.GetAnnouncementAsync(id, userId);

        if (announcement == null)
            return NotFound(new { message = "Announcement not found" });

        return Ok(announcement);
    }

    /// <summary>
    /// Get announcements list with filtering
    /// </summary>
    /// <remarks>
    /// Filter options:
    /// - status: Draft, Scheduled, Published, Archived
    /// - announcementType: General, Maintenance, Emergency, Event, Meeting, Notice, Alert
    /// - priority: Low, Normal, High, Urgent
    /// - targetAudience: All, Owners, Tenants, Committee, Building, Wing, Custom
    /// - searchTerm: Search in title and content
    /// - tag: Filter by tag
    /// - fromDate/toDate: Date range
    /// - isPinned: true to get only pinned
    /// - unreadOnly: true to get only unread (for current user)
    /// </remarks>
    [HttpGet]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementListResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAnnouncements([FromQuery] AnnouncementQueryDto query)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var userId = GetUserId();
        var result = await _announcementService.GetAnnouncementsAsync(societyId.Value, query, userId);

        return Ok(result);
    }

    /// <summary>
    /// Delete an announcement (soft delete)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAnnouncement(Guid id)
    {
        var userId = GetUserId();
        var result = await _announcementService.DeleteAnnouncementAsync(id, userId);

        if (!result)
            return NotFound(new { message = "Announcement not found" });

        return NoContent();
    }

    #endregion

    #region Publishing

    /// <summary>
    /// Publish an announcement
    /// </summary>
    /// <remarks>
    /// Publishes a draft or scheduled announcement immediately or reschedules it.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/announcements/{id}/publish
    ///     {
    ///         "publishNow": true,
    ///         "sendPushNotification": true,
    ///         "sendSms": false
    ///     }
    /// </remarks>
    [HttpPost("{id:guid}/publish")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> PublishAnnouncement(Guid id, [FromBody] PublishAnnouncementDto dto)
    {
        var userId = GetUserId();
        var result = await _announcementService.PublishAnnouncementAsync(id, dto, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Archive an announcement
    /// </summary>
    [HttpPost("{id:guid}/archive")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ArchiveAnnouncement(Guid id)
    {
        var userId = GetUserId();
        var result = await _announcementService.ArchiveAnnouncementAsync(id, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Restore an archived announcement
    /// </summary>
    [HttpPost("{id:guid}/unarchive")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UnarchiveAnnouncement(Guid id)
    {
        var userId = GetUserId();
        var result = await _announcementService.UnarchiveAnnouncementAsync(id, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result);
    }

    #endregion

    #region Attachments

    /// <summary>
    /// Add attachment to announcement
    /// </summary>
    /// <remarks>
    /// Upload a document attachment to an announcement.
    /// Supported formats: PDF, DOC, DOCX, XLS, XLSX, PPT, PPTX, TXT, JPG, PNG, etc.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/announcements/{id}/attachments
    ///     {
    ///         "fileBase64": "base64-encoded-file-content",
    ///         "fileName": "meeting-agenda.pdf",
    ///         "contentType": "application/pdf",
    ///         "description": "Meeting agenda document"
    ///     }
    /// </remarks>
    [HttpPost("{id:guid}/attachments")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AttachmentUploadResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddAttachment(Guid id, [FromBody] AddAnnouncementAttachmentDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _announcementService.AddAttachmentAsync(id, dto, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Created($"/api/announcements/{id}/attachments/{result.AttachmentId}", result);
    }

    /// <summary>
    /// Get announcement attachments
    /// </summary>
    [HttpGet("{id:guid}/attachments")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<AnnouncementAttachmentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAttachments(Guid id)
    {
        var attachments = await _announcementService.GetAttachmentsAsync(id);
        return Ok(attachments);
    }

    /// <summary>
    /// Remove attachment from announcement
    /// </summary>
    [HttpDelete("attachments/{attachmentId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveAttachment(Guid attachmentId)
    {
        var userId = GetUserId();
        var result = await _announcementService.RemoveAttachmentAsync(attachmentId, userId);

        if (!result)
            return NotFound(new { message = "Attachment not found" });

        return NoContent();
    }

    #endregion

    #region Interactions

    /// <summary>
    /// Mark announcement as read
    /// </summary>
    /// <remarks>
    /// Records that the current user has read the announcement.
    /// Optionally track reading duration.
    /// </remarks>
    [HttpPost("{id:guid}/read")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAsRead(Guid id, [FromQuery] int? durationSeconds = null)
    {
        var userId = GetUserId();
        await _announcementService.MarkAsReadAsync(id, userId, durationSeconds);
        return Ok(new { message = "Marked as read" });
    }

    /// <summary>
    /// Acknowledge an announcement
    /// </summary>
    /// <remarks>
    /// Acknowledges an announcement that requires acknowledgment.
    /// </remarks>
    [HttpPost("{id:guid}/acknowledge")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Acknowledge(Guid id, [FromBody] AcknowledgeAnnouncementDto? dto = null)
    {
        var userId = GetUserId();
        await _announcementService.AcknowledgeAsync(id, userId, dto);
        return Ok(new { message = "Acknowledged" });
    }

    /// <summary>
    /// React to an announcement
    /// </summary>
    /// <remarks>
    /// Add a reaction to an announcement.
    /// 
    /// Reaction Types: Like, Love, Celebrate, Support, Insightful
    /// 
    /// Sample request:
    /// 
    ///     POST /api/announcements/{id}/react
    ///     {
    ///         "reactionType": "Like"
    ///     }
    /// </remarks>
    [HttpPost("{id:guid}/react")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> React(Guid id, [FromBody] ReactToAnnouncementDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        await _announcementService.ReactAsync(id, userId, dto);
        return Ok(new { message = "Reaction added" });
    }

    /// <summary>
    /// Remove reaction from announcement
    /// </summary>
    [HttpDelete("{id:guid}/react")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveReaction(Guid id)
    {
        var userId = GetUserId();
        await _announcementService.RemoveReactionAsync(id, userId);
        return NoContent();
    }

    #endregion

    #region Comments

    /// <summary>
    /// Add a comment to announcement
    /// </summary>
    /// <remarks>
    /// Sample request:
    /// 
    ///     POST /api/announcements/{id}/comments
    ///     {
    ///         "content": "Thank you for the update!",
    ///         "parentCommentId": null
    ///     }
    /// </remarks>
    [HttpPost("{id:guid}/comments")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementCommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] AddAnnouncementCommentDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var comment = await _announcementService.AddCommentAsync(id, dto, userId);

        if (comment == null)
            return BadRequest(new { message = "Cannot add comment. Announcement not found or comments disabled." });

        return Created($"/api/announcements/{id}/comments/{comment.CommentId}", comment);
    }

    /// <summary>
    /// Get announcement comments
    /// </summary>
    [HttpGet("{id:guid}/comments")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<AnnouncementCommentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetComments(Guid id)
    {
        var userId = GetUserId();
        var comments = await _announcementService.GetCommentsAsync(id, userId);
        return Ok(comments);
    }

    /// <summary>
    /// Delete a comment
    /// </summary>
    [HttpDelete("comments/{commentId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteComment(Guid commentId)
    {
        var userId = GetUserId();
        var result = await _announcementService.DeleteCommentAsync(commentId, userId);

        if (!result)
            return BadRequest(new { message = "Cannot delete comment. Not found or not authorized." });

        return NoContent();
    }

    #endregion

    #region Statistics & Feed

    /// <summary>
    /// Get announcement statistics
    /// </summary>
    /// <remarks>
    /// Returns detailed statistics including views, reactions, acknowledgments, and pending acknowledgers.
    /// </remarks>
    [HttpGet("{id:guid}/statistics")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatistics(Guid id)
    {
        var stats = await _announcementService.GetStatisticsAsync(id);

        if (stats == null)
            return NotFound(new { message = "Announcement not found" });

        return Ok(stats);
    }

    /// <summary>
    /// Get announcements dashboard
    /// </summary>
    /// <remarks>
    /// Returns overview statistics for the society's announcements.
    /// </remarks>
    [HttpGet("dashboard")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard()
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var dashboard = await _announcementService.GetDashboardAsync(societyId.Value);
        return Ok(dashboard);
    }

    /// <summary>
    /// Get announcements feed for current user
    /// </summary>
    /// <remarks>
    /// Returns published announcements targeted to the current user,
    /// filtered by audience and sorted by pinned status and publish date.
    /// </remarks>
    [HttpGet("feed")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(AnnouncementListResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFeed([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var userId = GetUserId();
        var feed = await _announcementService.GetFeedAsync(societyId.Value, userId, page, pageSize);

        return Ok(feed);
    }

    #endregion

    #region Reference Data

    /// <summary>
    /// Get announcement types
    /// </summary>
    [HttpGet("types")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetAnnouncementTypes()
    {
        var types = new[]
        {
            new { Code = "General", Name = "General", Description = "General announcements" },
            new { Code = "Maintenance", Name = "Maintenance", Description = "Maintenance related updates" },
            new { Code = "Emergency", Name = "Emergency", Description = "Emergency alerts" },
            new { Code = "Event", Name = "Event", Description = "Society events" },
            new { Code = "Meeting", Name = "Meeting", Description = "Meeting notices" },
            new { Code = "Notice", Name = "Notice", Description = "Official notices" },
            new { Code = "Alert", Name = "Alert", Description = "Important alerts" }
        };

        return Ok(new { announcementTypes = types });
    }

    /// <summary>
    /// Get priority levels
    /// </summary>
    [HttpGet("priorities")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetPriorities()
    {
        var priorities = new[]
        {
            new { Code = "Low", Name = "Low", Description = "Low priority" },
            new { Code = "Normal", Name = "Normal", Description = "Normal priority" },
            new { Code = "High", Name = "High", Description = "High priority" },
            new { Code = "Urgent", Name = "Urgent", Description = "Urgent - immediate attention required" }
        };

        return Ok(new { priorities });
    }

    /// <summary>
    /// Get target audience options
    /// </summary>
    [HttpGet("audiences")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetAudienceOptions()
    {
        var audiences = new[]
        {
            new { Code = "All", Name = "All Members", Description = "All society members" },
            new { Code = "Owners", Name = "Owners Only", Description = "Unit owners only" },
            new { Code = "Tenants", Name = "Tenants Only", Description = "Tenants only" },
            new { Code = "Committee", Name = "Committee", Description = "Committee members and admins" },
            new { Code = "Building", Name = "Building", Description = "Specific building (requires TargetBuildingId)" },
            new { Code = "Wing", Name = "Wing", Description = "Specific wing (requires TargetWingId)" },
            new { Code = "Custom", Name = "Custom Selection", Description = "Custom users or units" }
        };

        return Ok(new { audiences });
    }

    /// <summary>
    /// Get reaction types
    /// </summary>
    [HttpGet("reactions")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetReactionTypes()
    {
        var reactions = new[]
        {
            new { Code = "Like", Name = "Like", Emoji = "👍" },
            new { Code = "Love", Name = "Love", Emoji = "❤️" },
            new { Code = "Celebrate", Name = "Celebrate", Emoji = "🎉" },
            new { Code = "Support", Name = "Support", Emoji = "🙌" },
            new { Code = "Insightful", Name = "Insightful", Emoji = "💡" }
        };

        return Ok(new { reactions });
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
