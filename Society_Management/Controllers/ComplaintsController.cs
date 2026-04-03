using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.Complaint;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for complaint management (Complaint & Helpdesk system)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ComplaintsController : ControllerBase
{
    private readonly IComplaintService _complaintService;
    private readonly ILogger<ComplaintsController> _logger;

    public ComplaintsController(IComplaintService complaintService, ILogger<ComplaintsController> logger)
    {
        _complaintService = complaintService;
        _logger = logger;
    }

    #region Complaint CRUD

    /// <summary>
    /// Create a new complaint/ticket
    /// </summary>
    /// <remarks>
    /// Allows residents and admins to raise tickets with category, description, urgency, and attachments (image/video uploaded to Blob storage).
    /// 
    /// Sample request:
    /// 
    ///     POST /api/complaints
    ///     {
    ///         "categoryId": "guid",
    ///         "subject": "Water leakage in bathroom",
    ///         "description": "There is a water leakage from the ceiling in the main bathroom. Water is dripping continuously and has caused damage to the paint.",
    ///         "urgency": "High",
    ///         "location": "Flat 101, Tower A - Bathroom",
    ///         "attachments": [
    ///             {
    ///                 "fileContent": "base64-encoded-image",
    ///                 "fileName": "leakage.jpg",
    ///                 "contentType": "image/jpeg"
    ///             }
    ///         ]
    ///     }
    /// </remarks>
    [HttpPost]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(CreateComplaintResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateComplaint([FromBody] CreateComplaintWithAttachmentsDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.CreateComplaintAsync(societyId.Value, dto, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return CreatedAtAction(nameof(GetComplaint), new { id = result.ComplaintId }, result);
    }

    /// <summary>
    /// Get complaint by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetComplaint(Guid id, [FromQuery] bool includeDetails = true)
    {
        var userId = GetUserId();
        var complaint = await _complaintService.GetComplaintAsync(id, userId, includeDetails);

        if (complaint == null)
            return NotFound(new { message = "Complaint not found" });

        return Ok(complaint);
    }

    /// <summary>
    /// Update a complaint
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateComplaint(Guid id, [FromBody] UpdateComplaintDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.UpdateComplaintAsync(id, dto, userId);

        if (result == null)
            return NotFound(new { message = "Complaint not found or cannot be updated" });

        return Ok(result);
    }

    /// <summary>
    /// Delete a complaint (admin only)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteComplaint(Guid id)
    {
        var userId = GetUserId();
        var result = await _complaintService.DeleteComplaintAsync(id, userId);

        if (!result)
            return NotFound(new { message = "Complaint not found" });

        return NoContent();
    }

    #endregion

    #region Status Management

    /// <summary>
    /// Update complaint status
    /// </summary>
    /// <remarks>
    /// Valid status transitions:
    /// - Open → InProgress, OnHold, Resolved, Closed
    /// - InProgress → OnHold, Resolved, Closed
    /// - OnHold → InProgress, Resolved, Closed
    /// - Resolved → Closed, Reopened
    /// - Closed → Reopened
    /// - Reopened → InProgress, Resolved, Closed
    /// </remarks>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateComplaintStatusDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.UpdateStatusAsync(id, dto, userId);

        if (result == null)
            return NotFound(new { message = "Complaint not found or invalid status transition" });

        return Ok(result);
    }

    /// <summary>
    /// Assign complaint to staff and/or vendor
    /// </summary>
    /// <remarks>
    /// Supports three assignment types:
    /// - Staff: Assign to an internal staff member (AssigneeId required)
    /// - Vendor: Assign to an external vendor (VendorId required)  
    /// - Both: Assign to both staff and vendor (both IDs required)
    /// 
    /// Sample request:
    ///
    ///     PUT /api/complaints/{id}/assign
    ///     {
    ///         "assignmentType": "Both",
    ///         "assigneeId": "staff-user-guid",
    ///         "vendorId": "vendor-guid",
    ///         "reason": "Requires plumber and coordinator",
    ///         "notes": "Please coordinate with vendor for site visit",
    ///         "scheduledVisitDate": "2024-12-20T10:00:00Z",
    ///         "sendNotification": true
    ///     }
    /// </remarks>
    [HttpPut("{id:guid}/assign")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(AssignmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignComplaint(Guid id, [FromBody] AssignComplaintDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.AssignComplaintAsync(id, dto, userId);

        if (result == null)
            return NotFound(new { message = "Complaint not found" });

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Bulk assign multiple complaints
    /// </summary>
    /// <remarks>
    /// Assigns multiple complaints to the same staff/vendor in a single operation.
    /// Returns detailed results for each complaint including success/failure status.
    /// </remarks>
    [HttpPost("assign/bulk")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(BulkAssignmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BulkAssignComplaints([FromBody] BulkAssignComplaintsDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.BulkAssignComplaintsAsync(dto, userId);
        return Ok(result);
    }

    /// <summary>
    /// Unassign complaint from staff and/or vendor
    /// </summary>
    /// <remarks>
    /// Removes assignment from a complaint. The complaint status will be set back to Open.
    /// </remarks>
    [HttpDelete("{id:guid}/assign")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnassignComplaint(Guid id, [FromQuery] string? reason = null)
    {
        var userId = GetUserId();
        var result = await _complaintService.UnassignComplaintAsync(id, reason, userId);

        if (result == null)
            return NotFound(new { message = "Complaint not found or not assigned" });

        return Ok(result);
    }

    /// <summary>
    /// Get staff workload for assignment decisions
    /// </summary>
    /// <remarks>
    /// Returns workload information for staff members to help with assignment decisions.
    /// Includes open/in-progress counts, resolution metrics, and availability.
    /// </remarks>
    [HttpGet("workload/staff")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(List<AssigneeWorkloadDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStaffWorkload()
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.GetStaffWorkloadAsync(societyId.Value);
        return Ok(result);
    }

    /// <summary>
    /// Get vendor workload for assignment decisions
    /// </summary>
    /// <remarks>
    /// Returns workload information for vendors to help with assignment decisions.
    /// Includes open/in-progress counts, resolution metrics, and availability by category.
    /// </remarks>
    [HttpGet("workload/vendors")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(List<VendorWorkloadDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVendorWorkload()
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.GetVendorWorkloadAsync(societyId.Value);
        return Ok(result);
    }

    /// <summary>
    /// Escalate a complaint
    /// </summary>
    [HttpPost("{id:guid}/escalate")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EscalateComplaint(Guid id, [FromBody] EscalateComplaintDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.EscalateComplaintAsync(id, dto, userId);

        if (result == null)
            return NotFound(new { message = "Complaint not found" });

        return Ok(result);
    }

    /// <summary>
    /// Provide feedback on a resolved complaint
    /// </summary>
    /// <remarks>
    /// Only the complaint raiser can provide feedback on resolved/closed complaints.
    /// Set confirmClosure to true to also close the complaint with the feedback.
    /// </remarks>
    [HttpPost("{id:guid}/feedback")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ProvideFeedback(Guid id, [FromBody] ComplaintFeedbackDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.ProvideFeedbackAsync(id, dto, userId);

        if (result == null)
            return BadRequest(new { message = "Cannot provide feedback. Complaint must be resolved/closed and you must be the raiser." });

        return Ok(result);
    }

    /// <summary>
    /// Confirm closure of a resolved complaint with rating and feedback
    /// </summary>
    /// <remarks>
    /// Allows the complaint raiser to confirm closure, provide satisfaction rating, and feedback.
    /// This is the recommended way to close a complaint as it captures quality metrics.
    /// 
    /// Sample request:
    ///
    ///     POST /api/complaints/{id}/confirm-closure
    ///     {
    ///         "isSatisfied": true,
    ///         "rating": 5,
    ///         "feedback": "Issue was resolved quickly and professionally",
    ///         "serviceQualityNotes": "Staff was very helpful"
    ///     }
    /// </remarks>
    [HttpPost("{id:guid}/confirm-closure")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ClosureConfirmationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmClosure(Guid id, [FromBody] ConfirmClosureDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.ConfirmClosureAsync(id, dto, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Get preview of complaints pending auto-close
    /// </summary>
    /// <remarks>
    /// Returns a list of resolved complaints that will be automatically closed.
    /// Useful for admins to monitor pending auto-closures.
    /// </remarks>
    [HttpGet("auto-close/preview")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(AutoClosePreviewDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAutoClosePreview()
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.GetAutoClosePreviewAsync(societyId.Value);
        return Ok(result);
    }

    /// <summary>
    /// Manually trigger auto-close processing
    /// </summary>
    /// <remarks>
    /// Processes all eligible complaints for auto-close. 
    /// Normally handled by background job, but can be triggered manually.
    /// </remarks>
    [HttpPost("auto-close/process")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ProcessAutoClose()
    {
        var societyId = GetSocietyId();
        var closedCount = await _complaintService.ProcessAutoCloseComplaintsAsync(societyId);
        return Ok(new { message = $"Auto-closed {closedCount} complaints", closedCount });
    }

    /// <summary>
    /// Get quality of service metrics
    /// </summary>
    /// <remarks>
    /// Returns comprehensive QoS metrics including satisfaction rates, ratings distribution,
    /// resolution times, SLA compliance, and performance by category and assignee.
    /// </remarks>
    [HttpGet("quality-metrics")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(QualityOfServiceDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQualityOfServiceMetrics(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.GetQualityOfServiceMetricsAsync(societyId.Value, fromDate, toDate);
        return Ok(result);
    }

    #endregion

    #region Comments

    /// <summary>
    /// Add a comment to a complaint
    /// </summary>
    [HttpPost("{id:guid}/comments")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintCommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] AddComplaintCommentDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.AddCommentAsync(id, dto, userId);

        if (result == null)
            return NotFound(new { message = "Complaint not found" });

        return CreatedAtAction(nameof(GetComplaint), new { id }, result);
    }

    /// <summary>
    /// Update a comment
    /// </summary>
    [HttpPut("comments/{commentId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintCommentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateComment(Guid commentId, [FromBody] UpdateComplaintCommentDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.UpdateCommentAsync(commentId, dto, userId);

        if (result == null)
            return NotFound(new { message = "Comment not found or you don't have permission to update it" });

        return Ok(result);
    }

    /// <summary>
    /// Delete a comment
    /// </summary>
    [HttpDelete("comments/{commentId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteComment(Guid commentId)
    {
        var userId = GetUserId();
        var result = await _complaintService.DeleteCommentAsync(commentId, userId);

        if (!result)
            return NotFound(new { message = "Comment not found" });

        return NoContent();
    }

    /// <summary>
    /// Add a comment with @mentions support
    /// </summary>
    /// <remarks>
    /// Allows adding threaded comments with @mentions. Mentioned users will be notified.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/complaints/{id}/comments/with-mentions
    ///     {
    ///         "content": "Looking into this issue @john.smith. Can you provide more details?",
    ///         "isInternal": false,
    ///         "mentionedUserIds": ["guid-of-john-smith"]
    ///     }
    /// </remarks>
    [HttpPost("{id:guid}/comments/with-mentions")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(EnhancedCommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddCommentWithMentions(Guid id, [FromBody] AddCommentWithMentionsDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.AddCommentWithMentionsAsync(id, dto, userId);

        if (result == null)
            return NotFound(new { message = "Complaint not found" });

        return CreatedAtAction(nameof(GetComplaint), new { id }, result);
    }

    /// <summary>
    /// Get threaded comments for a complaint
    /// </summary>
    /// <remarks>
    /// Returns paginated threaded comments with mentions, reactions, and read status.
    /// Internal comments are only visible to staff/admin.
    /// </remarks>
    [HttpGet("{id:guid}/comments/thread")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(CommentThreadDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCommentThread(Guid id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        var result = await _complaintService.GetCommentThreadAsync(id, userId, page, pageSize);

        if (result.ComplaintNumber == string.Empty)
            return NotFound(new { message = "Complaint not found" });

        return Ok(result);
    }

    /// <summary>
    /// Add a reaction to a comment
    /// </summary>
    /// <remarks>
    /// Supported reactions: Like, Helpful, ThumbsUp, ThumbsDown, Heart, Celebrate
    /// </remarks>
    [HttpPost("comments/{commentId:guid}/reactions")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddReaction(Guid commentId, [FromBody] AddReactionDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.AddReactionAsync(commentId, dto, userId);

        if (!result)
            return NotFound(new { message = "Comment not found" });

        return Ok(new { message = "Reaction added" });
    }

    /// <summary>
    /// Remove a reaction from a comment
    /// </summary>
    [HttpDelete("comments/{commentId:guid}/reactions/{reactionType}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveReaction(Guid commentId, string reactionType)
    {
        var userId = GetUserId();
        var result = await _complaintService.RemoveReactionAsync(commentId, reactionType, userId);

        if (!result)
            return NotFound(new { message = "Reaction not found" });

        return NoContent();
    }

    /// <summary>
    /// Mark comments as read
    /// </summary>
    /// <remarks>
    /// Marks specified comments or all comments in a complaint as read for the current user.
    /// Also clears unread mention notifications.
    /// </remarks>
    [HttpPost("{id:guid}/comments/mark-read")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(MarkCommentsReadResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkCommentsRead(Guid id, [FromBody] MarkCommentsReadDto dto)
    {
        var userId = GetUserId();
        var result = await _complaintService.MarkCommentsReadAsync(id, dto, userId);
        return Ok(result);
    }

    /// <summary>
    /// Get users that can be @mentioned in a complaint
    /// </summary>
    /// <remarks>
    /// Returns users involved in the complaint (raiser, assignees, commenters) and staff.
    /// Use the optional searchTerm to filter by name or email.
    /// </remarks>
    [HttpGet("{id:guid}/mentionable-users")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<MentionableUserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMentionableUsers(Guid id, [FromQuery] string? searchTerm)
    {
        var users = await _complaintService.GetMentionableUsersAsync(id, searchTerm);
        return Ok(users);
    }

    /// <summary>
    /// Get unread mentions for the current user
    /// </summary>
    /// <remarks>
    /// Returns a list of comments where the current user was @mentioned but hasn't read yet.
    /// </remarks>
    [HttpGet("mentions/unread")]
    [Authorize]
    [ProducesResponseType(typeof(UnreadMentionsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadMentions()
    {
        var userId = GetUserId();
        var result = await _complaintService.GetUnreadMentionsAsync(userId);
        return Ok(result);
    }

    #endregion

    #region Activity Log

    /// <summary>
    /// Get activity logs for complaints
    /// </summary>
    /// <remarks>
    /// Returns a paginated list of activity logs with comprehensive audit trail.
    /// Filter by complaint, society, activity type, category, date range, etc.
    /// Internal activities are only visible to staff/admin.
    /// </remarks>
    [HttpGet("activity-logs")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ActivityLogSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActivityLogs([FromQuery] ActivityLogSearchDto searchDto)
    {
        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (searchDto.SocietyId == null && societyId.HasValue)
            searchDto.SocietyId = societyId;

        var result = await _complaintService.GetActivityLogsAsync(searchDto, userId);
        return Ok(result);
    }

    /// <summary>
    /// Get activity feed for a specific complaint
    /// </summary>
    /// <remarks>
    /// Returns a timeline-grouped activity feed showing all actions taken on the complaint.
    /// Useful for displaying a complete audit trail on the complaint detail page.
    /// </remarks>
    [HttpGet("{id:guid}/activity-feed")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ActivityFeedDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetActivityFeed(Guid id, [FromQuery] int maxItems = 50)
    {
        var userId = GetUserId();
        var result = await _complaintService.GetActivityFeedAsync(id, userId, maxItems);

        if (result.ComplaintNumber == string.Empty)
            return NotFound(new { message = "Complaint not found" });

        return Ok(result);
    }

    /// <summary>
    /// Get available activity types
    /// </summary>
    [HttpGet("activity-types")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetActivityTypes()
    {
        var types = new[]
        {
            new { Code = "Created", Category = "Complaint", Description = "Complaint was created" },
            new { Code = "Updated", Category = "Complaint", Description = "Complaint details were updated" },
            new { Code = "StatusChanged", Category = "Status", Description = "Status was changed" },
            new { Code = "Assigned", Category = "Assignment", Description = "Complaint was assigned" },
            new { Code = "Reassigned", Category = "Assignment", Description = "Complaint was reassigned" },
            new { Code = "Unassigned", Category = "Assignment", Description = "Complaint was unassigned" },
            new { Code = "Commented", Category = "Comment", Description = "A comment was added" },
            new { Code = "CommentEdited", Category = "Comment", Description = "A comment was edited" },
            new { Code = "CommentDeleted", Category = "Comment", Description = "A comment was deleted" },
            new { Code = "AttachmentAdded", Category = "Attachment", Description = "An attachment was added" },
            new { Code = "AttachmentDeleted", Category = "Attachment", Description = "An attachment was deleted" },
            new { Code = "Escalated", Category = "SLA", Description = "Complaint was escalated" },
            new { Code = "SlaWarning", Category = "SLA", Description = "SLA warning was triggered" },
            new { Code = "SlaBreach", Category = "SLA", Description = "SLA was breached" },
            new { Code = "Resolved", Category = "Status", Description = "Complaint was resolved" },
            new { Code = "Closed", Category = "Status", Description = "Complaint was closed" },
            new { Code = "Reopened", Category = "Status", Description = "Complaint was reopened" },
            new { Code = "Rated", Category = "Feedback", Description = "Complaint was rated by raiser" },
            new { Code = "AutoClosed", Category = "System", Description = "Complaint was auto-closed" },
            new { Code = "Mentioned", Category = "Comment", Description = "User was mentioned in a comment" }
        };

        return Ok(new { activityTypes = types });
    }

    /// <summary>
    /// Get available reaction types
    /// </summary>
    [HttpGet("reaction-types")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetReactionTypes()
    {
        var types = new[]
        {
            new { Code = "Like", Emoji = "👍", Description = "Like this comment" },
            new { Code = "Helpful", Emoji = "💡", Description = "This comment is helpful" },
            new { Code = "ThumbsUp", Emoji = "👆", Description = "Thumbs up" },
            new { Code = "ThumbsDown", Emoji = "👎", Description = "Thumbs down" },
            new { Code = "Heart", Emoji = "❤️", Description = "Love this comment" },
            new { Code = "Celebrate", Emoji = "🎉", Description = "Celebrate" }
        };

        return Ok(new { reactionTypes = types });
    }

    #endregion

    #region Attachments

    /// <summary>
    /// Add an attachment to a complaint
    /// </summary>
    /// <remarks>
    /// Supports images (JPEG, PNG, GIF, WebP), videos (MP4, WebM, MOV), and documents (PDF, DOC, DOCX).
    /// Maximum file size: 50MB.
    /// </remarks>
    [HttpPost("{id:guid}/attachments")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintAttachmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddAttachment(Guid id, [FromBody] ComplaintAttachmentUploadDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.AddAttachmentAsync(id, dto, userId);

        if (result == null)
            return BadRequest(new { message = "Failed to upload attachment. Check file type and size." });

        return CreatedAtAction(nameof(GetComplaint), new { id }, result);
    }

    /// <summary>
    /// Delete an attachment
    /// </summary>
    [HttpDelete("attachments/{attachmentId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAttachment(Guid attachmentId)
    {
        var userId = GetUserId();
        var result = await _complaintService.DeleteAttachmentAsync(attachmentId, userId);

        if (!result)
            return NotFound(new { message = "Attachment not found" });

        return NoContent();
    }

    #endregion

    #region Search and List

    /// <summary>
    /// Search complaints with filters
    /// </summary>
    [HttpGet]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ComplaintSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchComplaints([FromQuery] ComplaintSearchDto searchDto)
    {
        var userId = GetUserId();
        var societyId = GetSocietyId();

        // Ensure society scope
        if (!searchDto.SocietyId.HasValue && societyId.HasValue)
            searchDto.SocietyId = societyId;

        var result = await _complaintService.SearchComplaintsAsync(searchDto, userId);
        return Ok(result);
    }

    /// <summary>
    /// Get complaints raised by the current user
    /// </summary>
    [HttpGet("my")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<ComplaintSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyComplaints()
    {
        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.GetMyComplaintsAsync(societyId.Value, userId);
        return Ok(result);
    }

    /// <summary>
    /// Get complaints assigned to the current user
    /// </summary>
    [HttpGet("assigned")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<ComplaintSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAssignedComplaints()
    {
        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.GetAssignedComplaintsAsync(societyId.Value, userId);
        return Ok(result);
    }

    #endregion

    #region Categories

    /// <summary>
    /// Create a complaint category
    /// </summary>
    [HttpPost("categories")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(ComplaintCategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCategory([FromBody] CreateComplaintCategoryDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.CreateCategoryAsync(societyId.Value, dto, userId);

        if (result == null)
            return BadRequest(new { message = "Category with this name already exists" });

        return CreatedAtAction(nameof(GetCategories), new { societyId = societyId.Value }, result);
    }

    /// <summary>
    /// Update a complaint category
    /// </summary>
    [HttpPut("categories/{categoryId:guid}")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(ComplaintCategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCategory(Guid categoryId, [FromBody] UpdateComplaintCategoryDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _complaintService.UpdateCategoryAsync(categoryId, dto, userId);

        if (result == null)
            return NotFound(new { message = "Category not found" });

        return Ok(result);
    }

    /// <summary>
    /// Get complaint categories for a society
    /// </summary>
    [HttpGet("categories")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<ComplaintCategoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories([FromQuery] bool includeInactive = false)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.GetCategoriesAsync(societyId.Value, includeInactive);
        return Ok(result);
    }

    /// <summary>
    /// Delete a complaint category
    /// </summary>
    /// <remarks>
    /// Cannot delete categories that have complaints or sub-categories.
    /// </remarks>
    [HttpDelete("categories/{categoryId:guid}")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCategory(Guid categoryId)
    {
        var userId = GetUserId();
        var result = await _complaintService.DeleteCategoryAsync(categoryId, userId);

        if (!result)
            return BadRequest(new { message = "Category not found or has complaints/subcategories" });

        return NoContent();
    }

    #endregion

    #region Statistics

    /// <summary>
    /// Get complaint statistics for a society
    /// </summary>
    [HttpGet("statistics")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(ComplaintStatisticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatistics([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _complaintService.GetStatisticsAsync(societyId.Value, fromDate, toDate);
        return Ok(result);
    }

    #endregion

    #region Utility Endpoints

    /// <summary>
    /// Get available urgency levels
    /// </summary>
    [HttpGet("urgency-levels")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetUrgencyLevels()
    {
        var levels = new[]
        {
            new { Code = "Low", Name = "Low", Description = "Minor issue, no immediate impact" },
            new { Code = "Medium", Name = "Medium", Description = "Moderate issue, some inconvenience" },
            new { Code = "High", Name = "High", Description = "Significant issue, major inconvenience" },
            new { Code = "Critical", Name = "Critical", Description = "Emergency, requires immediate attention" }
        };

        return Ok(new { levels });
    }

    /// <summary>
    /// Get available complaint statuses
    /// </summary>
    [HttpGet("statuses")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetStatuses()
    {
        var statuses = new[]
        {
            new { Code = "Open", Name = "Open", Description = "Complaint is newly created" },
            new { Code = "InProgress", Name = "In Progress", Description = "Complaint is being worked on" },
            new { Code = "OnHold", Name = "On Hold", Description = "Complaint is temporarily paused" },
            new { Code = "Resolved", Name = "Resolved", Description = "Issue has been resolved" },
            new { Code = "Closed", Name = "Closed", Description = "Complaint is closed" },
            new { Code = "Reopened", Name = "Reopened", Description = "Previously resolved complaint was reopened" }
        };

        return Ok(new { statuses });
    }

    /// <summary>
    /// Get supported attachment file types
    /// </summary>
    [HttpGet("attachment-types")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetAttachmentTypes()
    {
        var types = new
        {
            Images = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" },
            Videos = new[] { "video/mp4", "video/webm", "video/quicktime" },
            Documents = new[] { "application/pdf", "application/msword", 
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
            MaxFileSizeMB = 50
        };

        return Ok(types);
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
