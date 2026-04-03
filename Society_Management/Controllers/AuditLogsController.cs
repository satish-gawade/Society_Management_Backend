using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.AuditLog;
using Society_Management.Services;

namespace Society_Management.Controllers;

/// <summary>
/// Audit Log API - Security & Compliance (who/what/when tracking)
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<AuditLogsController> _logger;

    public AuditLogsController(
        IAuditLogService auditLogService,
        ILogger<AuditLogsController> logger)
    {
        _auditLogService = auditLogService;
        _logger = logger;
    }

    /// <summary>
    /// Search audit logs with filters
    /// </summary>
    /// <param name="societyId">Society ID (optional for system-wide search)</param>
    /// <param name="query">Search query parameters</param>
    /// <returns>Paginated audit logs with summary</returns>
    [HttpGet("societies/{societyId}/audit-logs")]
    [ProducesResponseType(typeof(AuditLogSearchResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchSocietyLogs(
        [FromRoute] Guid societyId,
        [FromQuery] AuditLogQueryDto query)
    {
        try
        {
            var result = await _auditLogService.SearchAsync(societyId, query);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching audit logs for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to search audit logs" });
        }
    }

    /// <summary>
    /// Search all audit logs (admin only)
    /// </summary>
    /// <param name="query">Search query parameters</param>
    /// <returns>Paginated audit logs with summary</returns>
    [HttpGet("audit-logs")]
    [ProducesResponseType(typeof(AuditLogSearchResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchAllLogs([FromQuery] AuditLogQueryDto query)
    {
        try
        {
            var result = await _auditLogService.SearchAsync(null, query);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching all audit logs");
            return StatusCode(500, new { success = false, error = "Failed to search audit logs" });
        }
    }

    /// <summary>
    /// Get audit log details by ID
    /// </summary>
    /// <param name="auditLogId">Audit log ID</param>
    /// <returns>Detailed audit log entry</returns>
    [HttpGet("audit-logs/{auditLogId}")]
    [ProducesResponseType(typeof(AuditLogDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([FromRoute] Guid auditLogId)
    {
        try
        {
            var result = await _auditLogService.GetByIdAsync(auditLogId);
            if (result == null)
            {
                return NotFound(new { success = false, error = "Audit log not found" });
            }
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting audit log {AuditLogId}", auditLogId);
            return StatusCode(500, new { success = false, error = "Failed to get audit log" });
        }
    }

    /// <summary>
    /// Get user activity summary
    /// </summary>
    /// <param name="userId">User ID</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>User activity summary with action breakdown</returns>
    [HttpGet("users/{userId}/activity")]
    [ProducesResponseType(typeof(UserActivitySummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserActivity(
        [FromRoute] Guid userId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var result = await _auditLogService.GetUserActivityAsync(userId, startDate, endDate);
            if (result == null)
            {
                return NotFound(new { success = false, error = "No activity found for user" });
            }
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user activity for {UserId}", userId);
            return StatusCode(500, new { success = false, error = "Failed to get user activity" });
        }
    }

    /// <summary>
    /// Get entity audit trail
    /// </summary>
    /// <param name="entityType">Entity type (User, Bill, Payment, etc.)</param>
    /// <param name="entityId">Entity ID</param>
    /// <returns>Complete audit trail for the entity</returns>
    [HttpGet("audit-logs/entity/{entityType}/{entityId}")]
    [ProducesResponseType(typeof(EntityAuditTrailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEntityAuditTrail(
        [FromRoute] string entityType,
        [FromRoute] Guid entityId)
    {
        try
        {
            var result = await _auditLogService.GetEntityAuditTrailAsync(entityType, entityId);
            if (result == null)
            {
                return NotFound(new { success = false, error = "No audit trail found for entity" });
            }
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting audit trail for {EntityType}/{EntityId}", entityType, entityId);
            return StatusCode(500, new { success = false, error = "Failed to get entity audit trail" });
        }
    }

    /// <summary>
    /// Get security event summary
    /// </summary>
    /// <param name="societyId">Society ID (optional)</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Security event summary with alerts</returns>
    [HttpGet("societies/{societyId}/audit-logs/security-summary")]
    [ProducesResponseType(typeof(SecurityEventSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSecuritySummary(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var result = await _auditLogService.GetSecuritySummaryAsync(societyId, startDate, endDate);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting security summary for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get security summary" });
        }
    }

    /// <summary>
    /// Get system-wide security summary (admin only)
    /// </summary>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Security event summary with alerts</returns>
    [HttpGet("audit-logs/security-summary")]
    [ProducesResponseType(typeof(SecurityEventSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSystemSecuritySummary(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var result = await _auditLogService.GetSecuritySummaryAsync(null, startDate, endDate);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting system security summary");
            return StatusCode(500, new { success = false, error = "Failed to get security summary" });
        }
    }

    /// <summary>
    /// Get audit log analytics
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Analytics with charts data</returns>
    [HttpGet("societies/{societyId}/audit-logs/analytics")]
    [ProducesResponseType(typeof(AuditLogAnalyticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAnalytics(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var result = await _auditLogService.GetAnalyticsAsync(societyId, startDate, endDate);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting audit analytics for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get analytics" });
        }
    }

    /// <summary>
    /// Get system-wide analytics (admin only)
    /// </summary>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Analytics with charts data</returns>
    [HttpGet("audit-logs/analytics")]
    [ProducesResponseType(typeof(AuditLogAnalyticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSystemAnalytics(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var result = await _auditLogService.GetAnalyticsAsync(null, startDate, endDate);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting system audit analytics");
            return StatusCode(500, new { success = false, error = "Failed to get analytics" });
        }
    }

    /// <summary>
    /// Review audit logs
    /// </summary>
    /// <param name="request">Review request with log IDs and status</param>
    /// <returns>Number of logs reviewed</returns>
    [HttpPost("audit-logs/review")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReviewLogs([FromBody] AuditLogReviewRequestDto request)
    {
        try
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var reviewerId))
            {
                return Unauthorized(new { success = false, error = "User not authenticated" });
            }

            var count = await _auditLogService.ReviewLogsAsync(reviewerId, request);
            return Ok(new { success = true, data = new { reviewedCount = count } });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reviewing audit logs");
            return StatusCode(500, new { success = false, error = "Failed to review audit logs" });
        }
    }

    /// <summary>
    /// Export audit logs
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="request">Export request with format and filters</param>
    /// <returns>Export URL and metadata</returns>
    [HttpPost("societies/{societyId}/audit-logs/export")]
    [ProducesResponseType(typeof(AuditLogExportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportSocietyLogs(
        [FromRoute] Guid societyId,
        [FromBody] AuditLogExportRequestDto request)
    {
        try
        {
            var result = await _auditLogService.ExportAsync(societyId, request);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting audit logs for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to export audit logs" });
        }
    }

    /// <summary>
    /// Export all audit logs (admin only)
    /// </summary>
    /// <param name="request">Export request with format and filters</param>
    /// <returns>Export URL and metadata</returns>
    [HttpPost("audit-logs/export")]
    [ProducesResponseType(typeof(AuditLogExportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportAllLogs([FromBody] AuditLogExportRequestDto request)
    {
        try
        {
            var result = await _auditLogService.ExportAsync(null, request);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting all audit logs");
            return StatusCode(500, new { success = false, error = "Failed to export audit logs" });
        }
    }

    /// <summary>
    /// Download audit logs
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="format">Export format (CSV, JSON)</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>File download</returns>
    [HttpGet("societies/{societyId}/audit-logs/download")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> DownloadSocietyLogs(
        [FromRoute] Guid societyId,
        [FromQuery] string format = "CSV",
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var request = new AuditLogExportRequestDto
            {
                Format = format,
                StartDate = startDate,
                EndDate = endDate
            };

            var result = await _auditLogService.DownloadAsync(societyId, request);
            if (result == null)
            {
                return BadRequest(new { success = false, error = "Failed to generate download" });
            }

            return File(result.FileContent, result.ContentType, result.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading audit logs for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to download audit logs" });
        }
    }

    /// <summary>
    /// Download all audit logs (admin only)
    /// </summary>
    /// <param name="format">Export format (CSV, JSON)</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>File download</returns>
    [HttpGet("audit-logs/download")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> DownloadAllLogs(
        [FromQuery] string format = "CSV",
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var request = new AuditLogExportRequestDto
            {
                Format = format,
                StartDate = startDate,
                EndDate = endDate
            };

            var result = await _auditLogService.DownloadAsync(null, request);
            if (result == null)
            {
                return BadRequest(new { success = false, error = "Failed to generate download" });
            }

            return File(result.FileContent, result.ContentType, result.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading all audit logs");
            return StatusCode(500, new { success = false, error = "Failed to download audit logs" });
        }
    }

    /// <summary>
    /// Get pending review count
    /// </summary>
    /// <param name="societyId">Society ID (optional)</param>
    /// <returns>Count of logs pending review</returns>
    [HttpGet("societies/{societyId}/audit-logs/pending-review-count")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingReviewCount([FromRoute] Guid societyId)
    {
        try
        {
            var query = new AuditLogQueryDto
            {
                RequiresReview = true,
                ReviewStatus = null,
                PageSize = 1
            };
            var result = await _auditLogService.SearchAsync(societyId, query);
            return Ok(new { success = true, data = new { pendingCount = result.Summary.PendingReviewCount } });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting pending review count");
            return StatusCode(500, new { success = false, error = "Failed to get pending review count" });
        }
    }
}
