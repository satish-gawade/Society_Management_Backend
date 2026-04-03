using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.Visitor;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for Visitor & Security Management (VSM)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VisitorsController : ControllerBase
{
    private readonly IVisitorService _visitorService;
    private readonly ILogger<VisitorsController> _logger;

    public VisitorsController(IVisitorService visitorService, ILogger<VisitorsController> logger)
    {
        _visitorService = visitorService;
        _logger = logger;
    }

    #region Visitor Entry/Exit

    /// <summary>
    /// Check-in a visitor (Security Guard)
    /// </summary>
    /// <remarks>
    /// Captures visitor details including name, photo, mobile, vehicle, purpose, and destination flat.
    /// Automatically checks against blacklist and matches with pre-approvals or frequent visitors.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/visitors/entry
    ///     {
    ///         "unitId": "guid",
    ///         "name": "John Doe",
    ///         "mobile": "9876543210",
    ///         "purpose": "Guest",
    ///         "vehicleType": "Car",
    ///         "vehicleNumber": "MH12AB1234",
    ///         "photoBase64": "base64-encoded-image",
    ///         "entryGate": "Main Gate"
    ///     }
    /// </remarks>
    [HttpPost("entry")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(VisitorEntryResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CheckInVisitor([FromBody] VisitorEntryDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _visitorService.CheckInVisitorAsync(societyId.Value, dto, userId);

        if (!result.Success)
        {
            if (result.IsBlacklisted)
                return BadRequest(new { 
                    message = result.Message, 
                    isBlacklisted = true, 
                    blacklistReason = result.BlacklistReason 
                });
            return BadRequest(new { message = result.Message });
        }

        return CreatedAtAction(nameof(GetVisitor), new { id = result.VisitorId }, result);
    }

    /// <summary>
    /// Check-out a visitor (Security Guard)
    /// </summary>
    /// <remarks>
    /// Records visitor exit with timestamp, completing the visit cycle.
    /// Updates visitor status to CheckedOut and calculates visit duration.
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/visitors/{id}/exit
    ///     {
    ///         "exitGate": "Main Gate",
    ///         "securityRemarks": "Visitor left peacefully"
    ///     }
    /// 
    /// Optional fields:
    /// - `exitTime`: Custom exit time (defaults to current time)
    /// - `itemsReturned`: Whether visitor returned borrowed items
    /// - `parkingSlotFreed`: Parking slot that was freed
    /// - `forceExit`: Force exit even if status is not CheckedIn
    /// </remarks>
    [HttpPut("{id:guid}/exit")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(VisitorExitResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CheckOutVisitor(Guid id, [FromBody] VisitorExitDto dto)
    {
        var userId = GetUserId();
        var result = await _visitorService.CheckOutVisitorAsync(id, dto, userId);

        if (!result.Success)
        {
            if (result.Message.Contains("not found"))
                return NotFound(new { message = result.Message });
            return BadRequest(new { message = result.Message });
        }

        return Ok(result);
    }

    /// <summary>
    /// Bulk check-out multiple visitors (Security Guard)
    /// </summary>
    /// <remarks>
    /// Check out multiple visitors at once (e.g., end of day or event).
    /// Returns individual success/failure for each visitor.
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/visitors/exit/bulk
    ///     {
    ///         "visitorIds": ["guid1", "guid2", "guid3"],
    ///         "exitGate": "Main Gate",
    ///         "securityRemarks": "End of day checkout"
    ///     }
    /// </remarks>
    [HttpPut("exit/bulk")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(BulkVisitorExitResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BulkCheckOut([FromBody] BulkVisitorExitDto dto)
    {
        if (dto.VisitorIds == null || dto.VisitorIds.Count == 0)
            return BadRequest(new { message = "At least one visitor ID is required" });

        if (dto.VisitorIds.Count > 100)
            return BadRequest(new { message = "Maximum 100 visitors can be checked out at once" });

        var userId = GetUserId();
        var result = await _visitorService.BulkCheckOutAsync(dto, userId);

        return Ok(result);
    }

    /// <summary>
    /// Get visitor details by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(VisitorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVisitor(Guid id)
    {
        var visitor = await _visitorService.GetVisitorAsync(id);

        if (visitor == null)
            return NotFound(new { message = "Visitor not found" });

        return Ok(visitor);
    }

    /// <summary>
    /// Search and filter visitors
    /// </summary>
    /// <remarks>
    /// Filter by date range, status, purpose, unit, gate, and more.
    /// Use `currentlyIn=true` to get only visitors who haven't checked out.
    /// </remarks>
    [HttpGet]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(VisitorSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchVisitors([FromQuery] VisitorSearchDto searchDto)
    {
        var societyId = GetSocietyId();
        
        if (searchDto.SocietyId == null && societyId.HasValue)
            searchDto.SocietyId = societyId;

        var result = await _visitorService.SearchVisitorsAsync(searchDto);
        return Ok(result);
    }

    /// <summary>
    /// Get currently checked-in visitors
    /// </summary>
    [HttpGet("currently-in")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<VisitorSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentlyInVisitors()
    {
        var societyId = GetSocietyId();
        
        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var visitors = await _visitorService.GetCurrentlyInVisitorsAsync(societyId.Value);
        return Ok(visitors);
    }

    #endregion

    #region Quick Entry

    /// <summary>
    /// Quick entry for delivery person
    /// </summary>
    /// <remarks>
    /// Simplified form for quick delivery check-in with minimal required fields.
    /// </remarks>
    [HttpPost("entry/delivery")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(VisitorEntryResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> QuickDeliveryEntry([FromBody] QuickDeliveryEntryDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _visitorService.QuickDeliveryEntryAsync(societyId.Value, dto, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return CreatedAtAction(nameof(GetVisitor), new { id = result.VisitorId }, result);
    }

    /// <summary>
    /// Quick entry for cab/taxi
    /// </summary>
    /// <remarks>
    /// Simplified form for quick cab entry, primarily capturing vehicle details.
    /// </remarks>
    [HttpPost("entry/cab")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(VisitorEntryResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> QuickCabEntry([FromBody] QuickCabEntryDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _visitorService.QuickCabEntryAsync(societyId.Value, dto, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return CreatedAtAction(nameof(GetVisitor), new { id = result.VisitorId }, result);
    }

    #endregion

    #region Resident Approval

    /// <summary>
    /// Approve or deny a visitor (Resident)
    /// </summary>
    /// <remarks>
    /// Residents can approve or deny visitors at their unit.
    /// Denied visitors will be marked accordingly and cannot enter.
    /// </remarks>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ApprovalResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveVisitor(Guid id, [FromBody] ResidentApprovalDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!dto.Approve && string.IsNullOrWhiteSpace(dto.DenialReason))
            return BadRequest(new { message = "Denial reason is required when denying a visitor" });

        var userId = GetUserId();
        var result = await _visitorService.ResidentApproveVisitorAsync(id, dto, userId);

        if (!result.Success)
            return result.Message.Contains("not found") 
                ? NotFound(new { message = result.Message }) 
                : BadRequest(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Get pending visitor approvals for a unit
    /// </summary>
    [HttpGet("units/{unitId:guid}/pending-approvals")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<VisitorSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingApprovals(Guid unitId)
    {
        var approvals = await _visitorService.GetPendingApprovalsAsync(unitId);
        return Ok(approvals);
    }

    #endregion

    #region Pre-Approvals

    /// <summary>
    /// Create a visitor pre-approval (Resident)
    /// </summary>
    /// <remarks>
    /// Residents can pre-approve expected visitors for a specific date/time.
    /// Pre-approved visitors are automatically allowed entry without calling the resident.
    /// </remarks>
    [HttpPost("units/{unitId:guid}/pre-approvals")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(PreApprovalDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreatePreApproval(Guid unitId, [FromBody] CreatePreApprovalDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (dto.ExpectedDate.Date < DateTime.Today)
            return BadRequest(new { message = "Expected date cannot be in the past" });

        var userId = GetUserId();
        var result = await _visitorService.CreatePreApprovalAsync(unitId, dto, userId);

        if (result == null)
            return BadRequest(new { message = "Failed to create pre-approval" });

        return CreatedAtAction(nameof(GetPreApprovals), new { unitId }, result);
    }

    /// <summary>
    /// Get pre-approvals for a unit
    /// </summary>
    [HttpGet("units/{unitId:guid}/pre-approvals")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<PreApprovalDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPreApprovals(Guid unitId, [FromQuery] bool includeExpired = false)
    {
        var preApprovals = await _visitorService.GetPreApprovalsAsync(unitId, includeExpired);
        return Ok(preApprovals);
    }

    /// <summary>
    /// Cancel a pre-approval
    /// </summary>
    [HttpDelete("pre-approvals/{preApprovalId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelPreApproval(Guid preApprovalId)
    {
        var userId = GetUserId();
        var result = await _visitorService.CancelPreApprovalAsync(preApprovalId, userId);

        if (!result)
            return NotFound(new { message = "Pre-approval not found" });

        return NoContent();
    }

    /// <summary>
    /// Get pre-approval details by ID (includes QR code)
    /// </summary>
    [HttpGet("pre-approvals/{preApprovalId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(PreApprovalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPreApproval(Guid preApprovalId)
    {
        var preApproval = await _visitorService.GetPreApprovalAsync(preApprovalId);

        if (preApproval == null)
            return NotFound(new { message = "Pre-approval not found" });

        return Ok(preApproval);
    }

    /// <summary>
    /// Validate a pre-approval QR code or short code (Security Guard)
    /// </summary>
    /// <remarks>
    /// Security guards use this endpoint to validate QR codes scanned at the gate.
    /// Can validate by either access token (from QR code) or short code (manual entry).
    /// 
    /// Sample request:
    /// 
    ///     POST /api/visitors/pre-approvals/validate
    ///     {
    ///         "accessToken": "base64-url-safe-token"  // from QR code scan
    ///     }
    /// 
    /// Or:
    /// 
    ///     POST /api/visitors/pre-approvals/validate
    ///     {
    ///         "shortCode": "123456"  // 6-digit code for manual entry
    ///     }
    /// 
    /// Response includes validation status and pre-approval details.
    /// </remarks>
    [HttpPost("pre-approvals/validate")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(PreApprovalValidationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidatePreApproval([FromBody] ValidatePreApprovalDto dto)
    {
        if (string.IsNullOrEmpty(dto.AccessToken) && string.IsNullOrEmpty(dto.ShortCode))
            return BadRequest(new { message = "Either access token or short code is required" });

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _visitorService.ValidatePreApprovalAsync(societyId.Value, dto, userId);

        return Ok(result);
    }

    /// <summary>
    /// Lookup pre-approval by access token (Public endpoint for visitor view)
    /// </summary>
    /// <remarks>
    /// Visitors can use this to view their pass details using the QR code link.
    /// Returns pre-approval details without sensitive information.
    /// </remarks>
    [HttpGet("pre-approvals/token/{accessToken}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PreApprovalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPreApprovalByToken(string accessToken)
    {
        var preApproval = await _visitorService.GetPreApprovalByTokenAsync(accessToken);

        if (preApproval == null)
            return NotFound(new { message = "Pre-approval not found or has expired" });

        // Return limited information for public access
        return Ok(new
        {
            preApproval.PreApprovalId,
            preApproval.VisitorName,
            preApproval.UnitNumber,
            preApproval.BuildingName,
            preApproval.Purpose,
            preApproval.ExpectedDate,
            preApproval.ExpectedTimeFrom,
            preApproval.ExpectedTimeTo,
            preApproval.ExpectedCount,
            preApproval.Status,
            preApproval.IsValid,
            preApproval.ValidationMessage,
            preApproval.ShortCode,
            preApproval.QrCodeBase64
        });
    }

    /// <summary>
    /// Regenerate QR code for an existing pre-approval
    /// </summary>
    /// <remarks>
    /// Generates a new access token and QR code, invalidating the previous one.
    /// Use this if the original QR code is compromised or lost.
    /// </remarks>
    [HttpPost("pre-approvals/{preApprovalId:guid}/regenerate-qr")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(PreApprovalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegenerateQrCode(Guid preApprovalId)
    {
        var userId = GetUserId();
        var result = await _visitorService.RegenerateQrCodeAsync(preApprovalId, userId);

        if (result == null)
            return NotFound(new { message = "Pre-approval not found or is no longer active" });

        return Ok(result);
    }

    /// <summary>
    /// Share pre-approval with visitor via SMS/WhatsApp/Email
    /// </summary>
    /// <remarks>
    /// Sends the pre-approval details and QR code to the visitor's mobile or email.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/visitors/pre-approvals/{id}/share
    ///     {
    ///         "shareViaSms": true,
    ///         "shareViaWhatsApp": true,
    ///         "customMessage": "Looking forward to seeing you!"
    ///     }
    /// </remarks>
    [HttpPost("pre-approvals/{preApprovalId:guid}/share")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(SharePreApprovalResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SharePreApproval(Guid preApprovalId, [FromBody] SharePreApprovalDto dto)
    {
        var userId = GetUserId();
        var result = await _visitorService.SharePreApprovalAsync(preApprovalId, dto, userId);

        if (!result.Success)
            return NotFound(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Get pre-approval by short code (Security Guard lookup)
    /// </summary>
    /// <remarks>
    /// Used when visitor doesn't have QR code but has the 6-digit short code.
    /// </remarks>
    [HttpGet("pre-approvals/code/{shortCode}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(PreApprovalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPreApprovalByShortCode(string shortCode)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var preApproval = await _visitorService.GetPreApprovalByShortCodeAsync(shortCode, societyId.Value);

        if (preApproval == null)
            return NotFound(new { message = "Pre-approval not found for today or invalid code" });

        return Ok(preApproval);
    }

    #endregion

    #region QR Scan & Auto-Approve

    /// <summary>
    /// Scan QR code and get auto-fill data (Security Guard)
    /// </summary>
    /// <remarks>
    /// Validates the QR code and returns pre-approval details with auto-fill data.
    /// Use this for quick lookup before completing entry.
    /// 
    /// Sample request:
    /// 
    ///     GET /api/visitors/scan/lookup?qrContent=VISITOR|guid|token|societyId
    ///     
    /// Response includes validation status, warnings, and auto-fill data.
    /// </remarks>
    [HttpGet("scan/lookup")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(QrLookupResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LookupQrCode([FromQuery] string qrContent)
    {
        if (string.IsNullOrWhiteSpace(qrContent))
            return BadRequest(new { message = "QR content is required" });

        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _visitorService.LookupQrCodeAsync(societyId.Value, qrContent);

        return Ok(result);
    }

    /// <summary>
    /// Scan QR code and process visitor entry (Security Guard)
    /// </summary>
    /// <remarks>
    /// Complete endpoint for QR-based visitor entry. Validates the QR code,
    /// auto-fills details from pre-approval, captures photo and vehicle info,
    /// and checks in the visitor.
    /// 
    /// If auto-approve is enabled on the pre-approval, visitor is immediately
    /// checked in. Otherwise, entry is recorded as pending approval.
    /// 
    /// Sample request (QR code scan):
    /// 
    ///     POST /api/visitors/scan
    ///     {
    ///         "qrContent": "VISITOR|guid|token|societyId",
    ///         "photoBase64": "base64-encoded-image",
    ///         "vehicleNumber": "MH12AB1234",
    ///         "vehicleType": "Car",
    ///         "entryGate": "Main Gate"
    ///     }
    /// 
    /// Sample request (short code entry):
    /// 
    ///     POST /api/visitors/scan
    ///     {
    ///         "shortCode": "123456",
    ///         "actualVisitorName": "John Doe",
    ///         "actualMobile": "9876543210",
    ///         "photoBase64": "base64-encoded-image",
    ///         "entryGate": "Main Gate"
    ///     }
    /// 
    /// Response includes visitor pass number, entry time, and approval status.
    /// </remarks>
    [HttpPost("scan")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(QrScanEntryResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProcessQrScanEntry([FromBody] QrScanEntryDto dto)
    {
        if (string.IsNullOrEmpty(dto.QrContent) && 
            string.IsNullOrEmpty(dto.AccessToken) && 
            string.IsNullOrEmpty(dto.ShortCode))
        {
            return BadRequest(new { message = "QR content, access token, or short code is required" });
        }

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _visitorService.ProcessQrScanEntryAsync(societyId.Value, dto, userId);

        if (!result.Success && result.IsBlacklisted)
        {
            return StatusCode(StatusCodes.Status403Forbidden, result);
        }

        return Ok(result);
    }

    #endregion

    #region Resident Approval Notifications

    /// <summary>
    /// Send approval notification to resident (Security Guard)
    /// </summary>
    /// <remarks>
    /// Sends SMS/Push notification to resident for non-pre-approved visitor.
    /// Creates an approval request that resident can respond to.
    /// </remarks>
    [HttpPost("{visitorId:guid}/notify-resident")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(SendApprovalNotificationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SendApprovalNotification(Guid visitorId)
    {
        var userId = GetUserId();
        var result = await _visitorService.SendApprovalNotificationAsync(visitorId, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Process resident's approval response
    /// </summary>
    /// <remarks>
    /// Resident approves or rejects the visitor entry using the approval token.
    /// Token is provided via SMS/push notification link.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/visitors/approval-response
    ///     {
    ///         "approvalToken": "secure-token-from-notification",
    ///         "approve": true,
    ///         "instructions": "Please send them to Block A",
    ///         "parkingSlot": "V-15"
    ///     }
    /// </remarks>
    [HttpPost("approval-response")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApprovalActionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProcessApprovalResponse([FromBody] ResidentApprovalResponseDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!dto.Approve && string.IsNullOrEmpty(dto.DenialReason))
            return BadRequest(new { message = "Denial reason is required when rejecting" });

        var result = await _visitorService.ProcessApprovalResponseAsync(dto);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Get approval request details by token
    /// </summary>
    /// <remarks>
    /// Used by resident to view visitor details before approving/rejecting.
    /// Token is provided in the notification link.
    /// </remarks>
    [HttpGet("approval-request/{token}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(VisitorApprovalRequestDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetApprovalRequestByToken(string token)
    {
        var request = await _visitorService.GetApprovalRequestByTokenAsync(token);

        if (request == null)
            return NotFound(new { message = "Approval request not found or has expired" });

        return Ok(request);
    }

    /// <summary>
    /// Get pending approval requests for authenticated resident
    /// </summary>
    /// <remarks>
    /// Returns all pending visitor approval requests for the authenticated resident.
    /// Used in resident app dashboard.
    /// </remarks>
    [HttpGet("my-pending-approvals")]
    [Authorize]
    [ProducesResponseType(typeof(PendingApprovalListDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyPendingApprovals()
    {
        var userId = GetUserId();
        var result = await _visitorService.GetPendingApprovalRequestsAsync(userId);
        return Ok(result);
    }

    /// <summary>
    /// Cancel an approval request (Security Guard)
    /// </summary>
    /// <remarks>
    /// Cancels pending approval request if visitor leaves or entry is cancelled.
    /// </remarks>
    [HttpDelete("approval-request/{requestId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelApprovalRequest(Guid requestId)
    {
        var userId = GetUserId();
        var result = await _visitorService.CancelApprovalRequestAsync(requestId, userId);

        if (!result)
            return NotFound(new { message = "Approval request not found or already processed" });

        return NoContent();
    }

    /// <summary>
    /// Send reminder for pending approval (Security Guard)
    /// </summary>
    [HttpPost("approval-request/{requestId:guid}/remind")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendApprovalReminder(Guid requestId)
    {
        var result = await _visitorService.SendApprovalReminderAsync(requestId);

        if (!result)
            return BadRequest(new { message = "Could not send reminder. Request may be expired or already processed." });

        return Ok(new { message = "Reminder sent successfully" });
    }

    #endregion

    #region Frequent Visitors

    /// <summary>
    /// Register a frequent visitor (Resident)
    /// </summary>
    /// <remarks>
    /// Register domestic help, drivers, service providers who visit regularly.
    /// Frequent visitors get faster check-in and don't require resident approval each time.
    /// </remarks>
    [HttpPost("units/{unitId:guid}/frequent-visitors")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(FrequentVisitorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterFrequentVisitor(Guid unitId, [FromBody] RegisterFrequentVisitorDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _visitorService.RegisterFrequentVisitorAsync(unitId, dto, userId);

        if (result == null)
            return BadRequest(new { message = "Failed to register frequent visitor. May already be registered." });

        return CreatedAtAction(nameof(GetFrequentVisitors), new { unitId }, result);
    }

    /// <summary>
    /// Get frequent visitors for a unit
    /// </summary>
    [HttpGet("units/{unitId:guid}/frequent-visitors")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<FrequentVisitorDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFrequentVisitors(Guid unitId)
    {
        var visitors = await _visitorService.GetFrequentVisitorsAsync(unitId);
        return Ok(visitors);
    }

    /// <summary>
    /// Update frequent visitor status
    /// </summary>
    /// <remarks>
    /// Suspend or terminate a frequent visitor registration.
    /// </remarks>
    [HttpPut("frequent-visitors/{frequentVisitorId:guid}/status")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateFrequentVisitorStatus(
        Guid frequentVisitorId, [FromBody] UpdateFrequentVisitorStatusDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _visitorService.UpdateFrequentVisitorStatusAsync(frequentVisitorId, dto, userId);

        if (!result)
            return NotFound(new { message = "Frequent visitor not found" });

        return Ok(new { message = $"Status updated to {dto.Status}" });
    }

    /// <summary>
    /// Lookup frequent visitor by mobile number
    /// </summary>
    [HttpGet("frequent-visitors/lookup")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(FrequentVisitorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LookupFrequentVisitor([FromQuery] string mobile)
    {
        var societyId = GetSocietyId();
        
        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var visitor = await _visitorService.GetFrequentVisitorByMobileAsync(societyId.Value, mobile);

        if (visitor == null)
            return NotFound(new { message = "Frequent visitor not found" });

        return Ok(visitor);
    }

    #endregion

    #region Blacklist

    /// <summary>
    /// Add a person to blacklist (Admin/Security)
    /// </summary>
    /// <remarks>
    /// Blacklist a visitor by mobile, vehicle number, or ID proof.
    /// Blacklisted visitors cannot check-in.
    /// </remarks>
    [HttpPost("blacklist")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(BlacklistEntryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddToBlacklist([FromBody] AddToBlacklistDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _visitorService.AddToBlacklistAsync(societyId.Value, dto, userId);

        if (result == null)
            return BadRequest(new { message = "At least one identifier (mobile, vehicle, ID) is required" });

        return CreatedAtAction(nameof(GetBlacklist), result);
    }

    /// <summary>
    /// Get blacklist for society
    /// </summary>
    [HttpGet("blacklist")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<BlacklistEntryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBlacklist()
    {
        var societyId = GetSocietyId();
        
        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var blacklist = await _visitorService.GetBlacklistAsync(societyId.Value);
        return Ok(blacklist);
    }

    /// <summary>
    /// Remove from blacklist
    /// </summary>
    [HttpDelete("blacklist/{blacklistId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveFromBlacklist(Guid blacklistId)
    {
        var userId = GetUserId();
        var result = await _visitorService.RemoveFromBlacklistAsync(blacklistId, userId);

        if (!result)
            return NotFound(new { message = "Blacklist entry not found" });

        return NoContent();
    }

    /// <summary>
    /// Check if visitor is blacklisted
    /// </summary>
    [HttpGet("blacklist/check")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckBlacklist(
        [FromQuery] string? mobile, 
        [FromQuery] string? vehicleNumber, 
        [FromQuery] string? idProofNumber)
    {
        var societyId = GetSocietyId();
        
        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var isBlacklisted = await _visitorService.CheckBlacklistAsync(
            societyId.Value, mobile, vehicleNumber, idProofNumber);

        return Ok(new { isBlacklisted });
    }

    #endregion

    #region Statistics

    /// <summary>
    /// Get visitor statistics
    /// </summary>
    [HttpGet("statistics")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(VisitorStatisticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatistics(
        [FromQuery] DateTime? fromDate, 
        [FromQuery] DateTime? toDate)
    {
        var societyId = GetSocietyId();
        
        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var statistics = await _visitorService.GetStatisticsAsync(societyId.Value, fromDate, toDate);
        return Ok(statistics);
    }

    /// <summary>
    /// Get gate activity summary
    /// </summary>
    [HttpGet("gate-activity")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<GateActivitySummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGateActivity()
    {
        var societyId = GetSocietyId();
        
        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var activity = await _visitorService.GetGateActivityAsync(societyId.Value);
        return Ok(activity);
    }

    #endregion

    #region Reports & Export

    /// <summary>
    /// Generate visitor entry/exit report with filters
    /// </summary>
    /// <remarks>
    /// Generates comprehensive visitor reports with filtering, analytics, and pagination.
    /// Supports filtering by date range, unit/flat, vehicle, status, purpose, gates, etc.
    /// 
    /// Query Parameters:
    /// - `fromDate` (required): Start date for report (yyyy-MM-dd)
    /// - `toDate` (required): End date for report (yyyy-MM-dd)
    /// - `unitId`: Filter by specific flat/unit
    /// - `buildingId`: Filter by building
    /// - `status`: Filter by status (CheckedIn, CheckedOut, Denied, Pending)
    /// - `purpose`: Filter by purpose (Delivery, Guest, Service, Vendor, Meeting, Other)
    /// - `hasVehicle`: Filter visitors with/without vehicles
    /// - `vehicleType`: Filter by vehicle type
    /// - `vehicleNumber`: Filter by vehicle number (partial match)
    /// - `entryGate`: Filter by entry gate
    /// - `exitGate`: Filter by exit gate
    /// - `isPreApproved`: Filter pre-approved visitors
    /// - `isFrequentVisitor`: Filter frequent visitors
    /// - `searchText`: Search in name, mobile, company
    /// - `groupBy`: Group results (Day, Week, Month, Hour, Purpose, Gate, Unit)
    /// - `sortBy`: Sort field (EntryTime, Name, Unit, Purpose, Status)
    /// - `sortDescending`: Sort direction (default: true)
    /// - `page`: Page number (default: 1)
    /// - `pageSize`: Records per page (default: 50, max: 1000)
    /// 
    /// Sample requests:
    /// 
    ///     GET /api/visitors/report?fromDate=2024-01-01&amp;toDate=2024-01-31
    ///     GET /api/visitors/report?fromDate=2024-01-01&amp;toDate=2024-01-31&amp;unitId=guid&amp;hasVehicle=true
    ///     GET /api/visitors/report?fromDate=2024-01-01&amp;toDate=2024-01-31&amp;groupBy=Day
    /// </remarks>
    [HttpGet("report")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(VisitorReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GenerateReport([FromQuery] VisitorReportRequestDto request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        // Set society ID from context
        request.SocietyId = societyId.Value;

        // Validate date range
        if (request.FromDate > request.ToDate)
            return BadRequest(new { message = "FromDate must be before or equal to ToDate" });

        if ((request.ToDate - request.FromDate).Days > 365)
            return BadRequest(new { message = "Date range cannot exceed 365 days" });

        var report = await _visitorService.GenerateReportAsync(request);
        return Ok(report);
    }

    /// <summary>
    /// Export visitor report as CSV or XLSX
    /// </summary>
    /// <remarks>
    /// Exports visitor data to CSV or XLSX format for offline analysis and compliance.
    /// Supports all filters from the report endpoint plus export-specific options.
    /// 
    /// Additional Query Parameters:
    /// - `format` (required): Export format (CSV, XLSX)
    /// - `includeSummary`: Include summary sheet (XLSX only, default: true)
    /// - `includeAnalytics`: Include analytics sheet (XLSX only, default: true)
    /// - `columns`: Comma-separated list of columns to include
    /// 
    /// Available columns:
    /// PassNumber, Name, Mobile, Email, Purpose, PurposeDetails, CompanyName,
    /// NumberOfVisitors, UnitNumber, BuildingName, ResidentName, HasVehicle,
    /// VehicleType, VehicleNumber, ParkingSlot, EntryTime, ExitTime, EntryGate,
    /// ExitGate, Status, DurationMinutes, IsPreApproved, IsFrequentVisitor,
    /// CheckedInBy, CheckedOutBy, SecurityRemarks
    /// 
    /// Sample requests:
    /// 
    ///     GET /api/visitors/report/export?fromDate=2024-01-01&amp;toDate=2024-01-31&amp;format=CSV
    ///     GET /api/visitors/report/export?fromDate=2024-01-01&amp;toDate=2024-01-31&amp;format=XLSX&amp;unitId=guid
    /// </remarks>
    [HttpGet("report/export")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportReport([FromQuery] VisitorReportExportRequestDto request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        request.SocietyId = societyId.Value;

        // Validate date range
        if (request.FromDate > request.ToDate)
            return BadRequest(new { message = "FromDate must be before or equal to ToDate" });

        if ((request.ToDate - request.FromDate).Days > 365)
            return BadRequest(new { message = "Date range cannot exceed 365 days" });

        var result = await _visitorService.ExportReportAsync(request);

        if (!result.Success || result.FileContent == null)
            return BadRequest(new { message = result.Message });

        return File(result.FileContent, result.ContentType!, result.FileName!);
    }

    /// <summary>
    /// Generate compliance report for auditing
    /// </summary>
    /// <remarks>
    /// Generates a compliance report highlighting potential security issues:
    /// - Visitors without ID verification
    /// - Long duration visits (>8 hours)
    /// - After-hours entries (before 6 AM or after 10 PM)
    /// - Missing exit records (checked in >24 hours without exit)
    /// - Approval timeouts
    /// - Blacklist hits
    /// 
    /// Returns a compliance score (0-100) based on the findings.
    /// 
    /// Sample request:
    /// 
    ///     GET /api/visitors/report/compliance?fromDate=2024-01-01&amp;toDate=2024-01-31
    /// </remarks>
    [HttpGet("report/compliance")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(VisitorComplianceReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GenerateComplianceReport(
        [FromQuery] DateTime fromDate, 
        [FromQuery] DateTime toDate)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        if (fromDate > toDate)
            return BadRequest(new { message = "fromDate must be before or equal to toDate" });

        if ((toDate - fromDate).Days > 365)
            return BadRequest(new { message = "Date range cannot exceed 365 days" });

        var report = await _visitorService.GenerateComplianceReportAsync(societyId.Value, fromDate, toDate);
        return Ok(report);
    }

    #endregion

    #region Reference Data

    /// <summary>
    /// Get available visit purposes
    /// </summary>
    [HttpGet("purposes")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetPurposes()
    {
        var purposes = new[]
        {
            new { Code = "Delivery", Name = "Delivery", Description = "Package/Food delivery" },
            new { Code = "Guest", Name = "Guest", Description = "Personal guest/visitor" },
            new { Code = "Service", Name = "Service", Description = "Service provider (plumber, electrician, etc.)" },
            new { Code = "Vendor", Name = "Vendor", Description = "Vendor/Contractor" },
            new { Code = "Meeting", Name = "Meeting", Description = "Official meeting" },
            new { Code = "Other", Name = "Other", Description = "Other purpose" }
        };

        return Ok(new { purposes });
    }

    /// <summary>
    /// Get vehicle types
    /// </summary>
    [HttpGet("vehicle-types")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetVehicleTypes()
    {
        var types = new[]
        {
            new { Code = "Car", Name = "Car" },
            new { Code = "Bike", Name = "Bike/Motorcycle" },
            new { Code = "Scooter", Name = "Scooter" },
            new { Code = "Auto", Name = "Auto Rickshaw" },
            new { Code = "Truck", Name = "Truck" },
            new { Code = "Van", Name = "Van" },
            new { Code = "Other", Name = "Other" }
        };

        return Ok(new { vehicleTypes = types });
    }

    /// <summary>
    /// Get frequent visitor categories
    /// </summary>
    [HttpGet("frequent-visitor-categories")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetFrequentVisitorCategories()
    {
        var categories = new[]
        {
            new { Code = "DomesticHelp", Name = "Domestic Help", Description = "Maid, cleaner" },
            new { Code = "Driver", Name = "Driver", Description = "Personal driver" },
            new { Code = "Cook", Name = "Cook", Description = "Cook/Chef" },
            new { Code = "Nanny", Name = "Nanny", Description = "Nanny/Babysitter" },
            new { Code = "Tutor", Name = "Tutor", Description = "Tutor/Teacher" },
            new { Code = "Gardener", Name = "Gardener", Description = "Gardener" },
            new { Code = "Plumber", Name = "Plumber", Description = "Plumber" },
            new { Code = "Electrician", Name = "Electrician", Description = "Electrician" },
            new { Code = "Other", Name = "Other", Description = "Other category" }
        };

        return Ok(new { categories });
    }

    /// <summary>
    /// Get ID proof types
    /// </summary>
    [HttpGet("id-proof-types")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetIdProofTypes()
    {
        var types = new[]
        {
            new { Code = "Aadhaar", Name = "Aadhaar Card" },
            new { Code = "PAN", Name = "PAN Card" },
            new { Code = "Passport", Name = "Passport" },
            new { Code = "DrivingLicense", Name = "Driving License" },
            new { Code = "VoterId", Name = "Voter ID" },
            new { Code = "Other", Name = "Other" }
        };

        return Ok(new { idProofTypes = types });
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
