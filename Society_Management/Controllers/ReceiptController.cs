using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Models.DTOs.Receipt;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for managing payment receipts
/// </summary>
[ApiController]
[Route("api/receipts")]
[Authorize]
public class ReceiptController : ControllerBase
{
    private readonly IReceiptGenerationService _receiptService;
    private readonly ILogger<ReceiptController> _logger;

    public ReceiptController(
        IReceiptGenerationService receiptService,
        ILogger<ReceiptController> logger)
    {
        _receiptService = receiptService;
        _logger = logger;
    }

    /// <summary>
    /// Generate a receipt for a payment
    /// </summary>
    /// <param name="generateDto">Receipt generation parameters</param>
    /// <returns>Generated receipt information</returns>
    [HttpPost("generate")]
    [Authorize(Policy = "AdminRoles")]
    public async Task<ActionResult<ReceiptResponseDto>> GenerateReceipt([FromBody] GenerateReceiptDto generateDto)
    {
        var currentUserId = GetCurrentUserId();
        var result = await _receiptService.GenerateReceiptAsync(generateDto, currentUserId);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Generate receipts for multiple payments in bulk
    /// </summary>
    /// <param name="bulkDto">Bulk generation parameters</param>
    /// <returns>Bulk generation results</returns>
    [HttpPost("generate/bulk")]
    [Authorize(Policy = "AdminRoles")]
    public async Task<ActionResult<BulkReceiptResponseDto>> GenerateBulkReceipts([FromBody] BulkReceiptGenerationDto bulkDto)
    {
        var currentUserId = GetCurrentUserId();
        var result = await _receiptService.GenerateBulkReceiptsAsync(bulkDto, currentUserId);

        return Ok(result);
    }

    /// <summary>
    /// Regenerate an existing receipt
    /// </summary>
    /// <param name="receiptId">Receipt ID to regenerate</param>
    /// <returns>Regenerated receipt information</returns>
    [HttpPost("{receiptId}/regenerate")]
    [Authorize(Policy = "AdminRoles")]
    public async Task<ActionResult<ReceiptResponseDto>> RegenerateReceipt(Guid receiptId)
    {
        var currentUserId = GetCurrentUserId();
        var societyScope = GetSocietyScope();
        
        var result = await _receiptService.RegenerateReceiptAsync(receiptId, currentUserId);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get a specific receipt by ID
    /// </summary>
    /// <param name="receiptId">Receipt ID</param>
    /// <returns>Receipt information</returns>
    [HttpGet("{receiptId}")]
    public async Task<ActionResult<ReceiptResponseDto>> GetReceipt(Guid receiptId)
    {
        var societyScope = GetSocietyScope();
        var result = await _receiptService.GetReceiptAsync(receiptId, societyScope);

        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get a receipt by receipt number
    /// </summary>
    /// <param name="receiptNumber">Receipt number</param>
    /// <returns>Receipt information</returns>
    [HttpGet("number/{receiptNumber}")]
    public async Task<ActionResult<ReceiptResponseDto>> GetReceiptByNumber(string receiptNumber)
    {
        var societyScope = GetSocietyScope();
        var result = await _receiptService.GetReceiptByNumberAsync(receiptNumber, societyScope);

        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Search receipts with filtering and pagination
    /// </summary>
    /// <param name="searchDto">Search parameters</param>
    /// <returns>List of receipts matching criteria</returns>
    [HttpGet("search")]
    [Authorize(Policy = "AdminRoles")]
    public async Task<ActionResult<ReceiptResponseDto>> SearchReceipts([FromQuery] ReceiptSearchDto searchDto)
    {
        var societyScope = GetSocietyScope();
        var result = await _receiptService.GetReceiptsAsync(searchDto, societyScope);

        return Ok(result);
    }

    /// <summary>
    /// Get all receipts (with pagination)
    /// </summary>
    /// <param name="page">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 20, max: 100)</param>
    /// <param name="sortBy">Sort field (default: GeneratedAt)</param>
    /// <param name="sortDesc">Sort descending (default: true)</param>
    /// <returns>Paginated list of receipts</returns>
    [HttpGet]
    [Authorize(Policy = "AdminRoles")]
    public async Task<ActionResult<ReceiptResponseDto>> GetReceipts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string sortBy = "GeneratedAt",
        [FromQuery] bool sortDesc = true)
    {
        var societyScope = GetSocietyScope();
        var searchDto = new ReceiptSearchDto
        {
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDescending = sortDesc
        };

        var result = await _receiptService.GetReceiptsAsync(searchDto, societyScope);
        return Ok(result);
    }

    /// <summary>
    /// Get receipts for the current user
    /// </summary>
    /// <param name="page">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 20, max: 100)</param>
    /// <param name="sortBy">Sort field (default: GeneratedAt)</param>
    /// <param name="sortDesc">Sort descending (default: true)</param>
    /// <returns>User's receipts</returns>
    [HttpGet("my-receipts")]
    public async Task<ActionResult<ReceiptResponseDto>> GetMyReceipts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string sortBy = "GeneratedAt",
        [FromQuery] bool sortDesc = true)
    {
        var userId = GetCurrentUserId();
        var societyScope = GetSocietyScope();
        
        var searchDto = new ReceiptSearchDto
        {
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDescending = sortDesc
        };

        var result = await _receiptService.GetUserReceiptsAsync(userId, searchDto, societyScope);
        return Ok(result);
    }

    /// <summary>
    /// Get receipts for a specific user
    /// </summary>
    /// <param name="userId">User ID</param>
    /// <param name="searchDto">Search parameters</param>
    /// <returns>User's receipts</returns>
    [HttpGet("user/{userId}")]
    [Authorize(Policy = "AdminRoles")]
    public async Task<ActionResult<ReceiptResponseDto>> GetUserReceipts(
        Guid userId, 
        [FromQuery] ReceiptSearchDto searchDto)
    {
        var societyScope = GetSocietyScope();
        var result = await _receiptService.GetUserReceiptsAsync(userId, searchDto, societyScope);

        return Ok(result);
    }

    /// <summary>
    /// Download a receipt PDF
    /// </summary>
    /// <param name="receiptId">Receipt ID</param>
    /// <returns>Receipt PDF file</returns>
    [HttpGet("{receiptId}/download")]
    public async Task<IActionResult> DownloadReceipt(Guid receiptId)
    {
        var societyScope = GetSocietyScope();
        var result = await _receiptService.DownloadReceiptAsync(receiptId, societyScope);

        if (result == null)
        {
            return NotFound(new { message = "Receipt not found or PDF not available" });
        }

        return File(result.Value.content, result.Value.contentType, result.Value.fileName);
    }

    /// <summary>
    /// Get receipt download URL
    /// </summary>
    /// <param name="receiptId">Receipt ID</param>
    /// <returns>Download URL information</returns>
    [HttpGet("{receiptId}/download-url")]
    public async Task<ActionResult<ReceiptDownloadDto>> GetReceiptDownloadUrl(Guid receiptId)
    {
        var societyScope = GetSocietyScope();
        var result = await _receiptService.GetReceiptDownloadUrlAsync(receiptId, societyScope);

        if (result == null)
        {
            return NotFound(new { message = "Receipt not found or PDF not available" });
        }

        return Ok(result);
    }

    /// <summary>
    /// Send receipt via email/SMS
    /// </summary>
    /// <param name="sendDto">Send parameters</param>
    /// <returns>Send result</returns>
    [HttpPost("send")]
    public async Task<ActionResult<ReceiptResponseDto>> SendReceipt([FromBody] SendReceiptDto sendDto)
    {
        var societyScope = GetSocietyScope();
        var result = await _receiptService.SendReceiptAsync(sendDto, societyScope);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get receipt statistics
    /// </summary>
    /// <param name="societyId">Society ID (optional, admin only)</param>
    /// <param name="userId">User ID (optional, admin only)</param>
    /// <returns>Receipt statistics</returns>
    [HttpGet("statistics")]
    public async Task<ActionResult<ReceiptStatsDto>> GetReceiptStats(
        [FromQuery] Guid? societyId = null,
        [FromQuery] Guid? userId = null)
    {
        var currentUserId = GetCurrentUserId();
        var societyScope = GetSocietyScope();
        var userRoles = GetUserRoles();

        // Non-admin users can only see their own stats
        if (!userRoles.Contains("SuperAdmin") && !userRoles.Contains("SocietyAdmin"))
        {
            societyId = null;
            userId = currentUserId;
        }

        var result = await _receiptService.GetReceiptStatsAsync(societyId, userId, societyScope);
        return Ok(result);
    }

    /// <summary>
    /// Get receipt template configuration
    /// </summary>
    /// <returns>Receipt template settings</returns>
    [HttpGet("template")]
    [Authorize(Policy = "AdminRoles")]
    public async Task<ActionResult<ReceiptTemplateDto>> GetReceiptTemplate()
    {
        var societyId = GetSocietyScope();
        
        if (!societyId.HasValue)
        {
            return BadRequest(new { message = "Society scope required" });
        }

        var result = await _receiptService.GetReceiptTemplateAsync(societyId.Value);
        return Ok(result);
    }

    /// <summary>
    /// Update receipt template configuration
    /// </summary>
    /// <param name="templateDto">Template settings</param>
    /// <returns>Update result</returns>
    [HttpPut("template")]
    [Authorize(Policy = "AdminRoles")]
    public async Task<IActionResult> UpdateReceiptTemplate([FromBody] ReceiptTemplateDto templateDto)
    {
        var societyId = GetSocietyScope();
        var currentUserId = GetCurrentUserId();
        
        if (!societyId.HasValue)
        {
            return BadRequest(new { message = "Society scope required" });
        }

        var success = await _receiptService.UpdateReceiptTemplateAsync(societyId.Value, templateDto, currentUserId);
        
        if (!success)
        {
            return BadRequest(new { message = "Failed to update receipt template" });
        }

        return Ok(new { message = "Receipt template updated successfully" });
    }

    /// <summary>
    /// Check if receipt exists for a payment
    /// </summary>
    /// <param name="paymentId">Payment ID</param>
    /// <returns>Whether receipt exists</returns>
    [HttpGet("exists/{paymentId}")]
    public async Task<ActionResult<bool>> CheckReceiptExists(Guid paymentId)
    {
        var societyScope = GetSocietyScope();
        var exists = await _receiptService.ReceiptExistsAsync(paymentId, societyScope);

        return Ok(new { exists = exists });
    }

    /// <summary>
    /// Generate receipt number preview
    /// </summary>
    /// <returns>Next receipt number</returns>
    [HttpGet("next-number")]
    [Authorize(Policy = "AdminRoles")]
    public async Task<ActionResult<string>> GetNextReceiptNumber()
    {
        var societyId = GetSocietyScope();
        
        if (!societyId.HasValue)
        {
            return BadRequest(new { message = "Society scope required" });
        }

        var receiptNumber = await _receiptService.GenerateReceiptNumberAsync(societyId.Value);
        return Ok(new { receiptNumber = receiptNumber });
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    /// <returns>Service health status</returns>
    [HttpGet("health")]
    [AllowAnonymous]
    public IActionResult HealthCheck()
    {
        return Ok(new
        {
            service = "ReceiptController",
            status = "healthy",
            timestamp = DateTime.UtcNow,
            version = "1.0.0"
        });
    }

    #region Helper Methods

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    private Guid? GetSocietyScope()
    {
        var societyIdClaim = User.FindFirst("SocietyId")?.Value;
        return Guid.TryParse(societyIdClaim, out var societyId) ? societyId : null;
    }

    private List<string> GetUserRoles()
    {
        return User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
    }

    #endregion
}