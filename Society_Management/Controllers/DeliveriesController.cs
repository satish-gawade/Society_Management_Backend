using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.Delivery;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for Parcel & Delivery Management (PDM)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DeliveriesController : ControllerBase
{
    private readonly IDeliveryService _deliveryService;
    private readonly ILogger<DeliveriesController> _logger;

    public DeliveriesController(IDeliveryService deliveryService, ILogger<DeliveriesController> logger)
    {
        _deliveryService = deliveryService;
        _logger = logger;
    }

    #region Delivery Entry/Exit

    /// <summary>
    /// Log a delivery at the gate (Security Guard)
    /// </summary>
    /// <remarks>
    /// Security guard logs incoming courier/delivery with package details.
    /// Automatically matches with pre-approvals if AWB number is provided.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/deliveries
    ///     {
    ///         "unitId": "guid",
    ///         "courierCompany": "Amazon",
    ///         "courierPersonName": "John",
    ///         "courierMobile": "9876543210",
    ///         "awbNumber": "AWB123456789",
    ///         "deliveryType": "Parcel",
    ///         "packageDescription": "Large box",
    ///         "packageCount": 1,
    ///         "packageSize": "Large",
    ///         "entryGate": "Main Gate",
    ///         "notifyResident": true
    ///     }
    /// </remarks>
    [HttpPost]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryEntryResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LogDeliveryEntry([FromBody] DeliveryEntryDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _deliveryService.LogDeliveryEntryAsync(societyId.Value, dto, userId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return CreatedAtAction(nameof(GetDelivery), new { id = result.DeliveryId }, result);
    }

    /// <summary>
    /// Log delivery exit (Security Guard)
    /// </summary>
    /// <remarks>
    /// Records when courier leaves the premises.
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/deliveries/{id}/exit
    ///     {
    ///         "exitGate": "Main Gate",
    ///         "finalStatus": "Delivered",
    ///         "securityRemarks": "Delivered to flat"
    ///     }
    /// </remarks>
    [HttpPut("{id:guid}/exit")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryExitResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LogDeliveryExit(Guid id, [FromBody] DeliveryExitDto dto)
    {
        var userId = GetUserId();
        var result = await _deliveryService.LogDeliveryExitAsync(id, dto, userId);

        if (!result.Success)
            return NotFound(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Get delivery details
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDelivery(Guid id)
    {
        var delivery = await _deliveryService.GetDeliveryAsync(id);

        if (delivery == null)
            return NotFound(new { message = "Delivery not found" });

        return Ok(delivery);
    }

    /// <summary>
    /// Search deliveries with filters
    /// </summary>
    /// <remarks>
    /// Search deliveries with various filters including date range, status, courier company, etc.
    /// 
    /// Query Parameters:
    /// - `trackingNumber`: Filter by tracking number
    /// - `awbNumber`: Filter by AWB number
    /// - `courierCompany`: Filter by courier company
    /// - `deliveryType`: Parcel, Document, Food, Grocery, Medicine, Flower, Other
    /// - `status`: AtGate, InTransit, Delivered, Returned, Rejected, StoredAtSecurity
    /// - `fromDate`, `toDate`: Date range filter
    /// - `storedAtSecurity`: Filter by stored at security
    /// - `isCod`: Filter COD deliveries
    /// - `searchText`: Search in tracking number, AWB, courier name
    /// </remarks>
    [HttpGet]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliverySearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchDeliveries([FromQuery] DeliverySearchDto searchDto)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        searchDto.SocietyId = societyId.Value;
        var result = await _deliveryService.SearchDeliveriesAsync(searchDto);
        return Ok(result);
    }

    #endregion

    #region Collection

    /// <summary>
    /// Mark delivery as collected (Security Guard)
    /// </summary>
    /// <remarks>
    /// Mark a delivery as collected by resident or authorized person.
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/deliveries/{id}/collect
    ///     {
    ///         "collectedBy": "Resident",
    ///         "collectorName": "Amit Kumar",
    ///         "collectorRelation": "Owner",
    ///         "notes": "Collected with signature"
    ///     }
    /// </remarks>
    [HttpPut("{id:guid}/collect")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryCollectionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsCollected(Guid id, [FromBody] DeliveryCollectionDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _deliveryService.MarkAsCollectedAsync(id, dto, userId);

        if (!result.Success)
            return NotFound(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Store delivery at security (Security Guard)
    /// </summary>
    /// <remarks>
    /// Store a delivery at security for later collection by resident.
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/deliveries/{id}/store
    ///     {
    ///         "storageLocation": "Shelf A-1",
    ///         "sendCollectionOtp": true,
    ///         "notes": "Large package"
    ///     }
    /// </remarks>
    [HttpPut("{id:guid}/store")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryStorageResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> StoreAtSecurity(Guid id, [FromBody] DeliveryStorageDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _deliveryService.StoreAtSecurityAsync(id, dto, userId);

        if (!result.Success)
            return NotFound(new { message = result.Message });

        return Ok(result);
    }

    #endregion

    #region Pickup Tracking

    /// <summary>
    /// Update delivery status (Pickup Tracking)
    /// </summary>
    /// <remarks>
    /// Update delivery status for end-to-end traceability.
    /// 
    /// Valid statuses: Pending, AtGate, InTransit, StoredAtSecurity, Received, PickedUp, Delivered, Returned, Rejected
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/deliveries/{id}/status
    ///     {
    ///         "status": "PickedUp",
    ///         "reason": "Resident collected from security",
    ///         "recipientName": "Amit Kumar",
    ///         "recipientRelation": "Owner",
    ///         "location": "Security Office",
    ///         "notifyResident": true
    ///     }
    /// 
    /// Status transition rules:
    /// - AtGate → InTransit, StoredAtSecurity, Received, PickedUp, Delivered, Returned, Rejected
    /// - InTransit → Received, PickedUp, Delivered, StoredAtSecurity, Returned
    /// - StoredAtSecurity → Received, PickedUp, Delivered, Returned
    /// - Delivered, Returned, Rejected are final states
    /// </remarks>
    [HttpPut("{id:guid}/status")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(UpdateDeliveryStatusResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateDeliveryStatusDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _deliveryService.UpdateStatusAsync(id, dto, userId);

        if (!result.Success)
        {
            if (result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                return NotFound(new { message = result.Message });
            return BadRequest(new { message = result.Message });
        }

        return Ok(result);
    }

    /// <summary>
    /// Bulk update delivery status
    /// </summary>
    /// <remarks>
    /// Update status for multiple deliveries at once. Maximum 100 deliveries per request.
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/deliveries/status/bulk
    ///     {
    ///         "deliveryIds": ["guid1", "guid2", "guid3"],
    ///         "status": "PickedUp",
    ///         "reason": "Bulk pickup by security",
    ///         "notifyResidents": true
    ///     }
    /// </remarks>
    [HttpPut("status/bulk")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(BulkDeliveryStatusUpdateResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BulkUpdateStatus([FromBody] BulkDeliveryStatusUpdateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (dto.DeliveryIds.Count == 0)
            return BadRequest(new { message = "At least one delivery ID is required" });

        var userId = GetUserId();
        var result = await _deliveryService.BulkUpdateStatusAsync(dto, userId);

        return Ok(result);
    }

    /// <summary>
    /// Get delivery tracking information
    /// </summary>
    /// <remarks>
    /// Get detailed tracking information including timeline of all status changes.
    /// </remarks>
    [HttpGet("{id:guid}/tracking")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryTrackingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTracking(Guid id)
    {
        var tracking = await _deliveryService.GetTrackingInfoAsync(id);

        if (tracking == null)
            return NotFound(new { message = "Delivery not found" });

        return Ok(tracking);
    }

    /// <summary>
    /// Track delivery by tracking number
    /// </summary>
    /// <remarks>
    /// Get tracking information using the tracking number (e.g., D20240115-0001).
    /// </remarks>
    [HttpGet("track/{trackingNumber}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryTrackingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TrackByNumber(string trackingNumber)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var tracking = await _deliveryService.GetTrackingByNumberAsync(trackingNumber, societyId.Value);

        if (tracking == null)
            return NotFound(new { message = "Delivery not found" });

        return Ok(tracking);
    }

    #endregion

    #region Pre-approvals

    /// <summary>
    /// Create delivery pre-approval (Resident)
    /// </summary>
    /// <remarks>
    /// Resident pre-approves an expected delivery for faster processing at gate.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/deliveries/units/{unitId}/pre-approvals
    ///     {
    ///         "courierCompany": "Amazon",
    ///         "awbNumber": "AWB123456789",
    ///         "deliveryType": "Parcel",
    ///         "description": "Laptop",
    ///         "expectedDate": "2024-01-20",
    ///         "expectedTimeFrom": "09:00",
    ///         "expectedTimeTo": "18:00",
    ///         "autoAccept": true,
    ///         "allowSecurityCollection": true
    ///     }
    /// </remarks>
    [HttpPost("units/{unitId:guid}/pre-approvals")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryPreApprovalDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreatePreApproval(Guid unitId, [FromBody] CreateDeliveryPreApprovalDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _deliveryService.CreatePreApprovalAsync(unitId, dto, userId);

        if (result == null)
            return BadRequest(new { message = "Failed to create pre-approval. Unit not found." });

        return CreatedAtAction(nameof(GetPreApproval), new { preApprovalId = result.PreApprovalId }, result);
    }

    /// <summary>
    /// Get delivery pre-approval
    /// </summary>
    [HttpGet("pre-approvals/{preApprovalId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryPreApprovalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPreApproval(Guid preApprovalId)
    {
        var preApproval = await _deliveryService.GetPreApprovalAsync(preApprovalId);

        if (preApproval == null)
            return NotFound(new { message = "Pre-approval not found" });

        return Ok(preApproval);
    }

    /// <summary>
    /// Get pre-approvals for a unit
    /// </summary>
    [HttpGet("units/{unitId:guid}/pre-approvals")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<DeliveryPreApprovalDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPreApprovalsForUnit(
        Guid unitId, [FromQuery] bool includeExpired = false)
    {
        var preApprovals = await _deliveryService.GetPreApprovalsAsync(unitId, includeExpired);
        return Ok(preApprovals);
    }

    /// <summary>
    /// Cancel delivery pre-approval (Resident)
    /// </summary>
    [HttpDelete("pre-approvals/{preApprovalId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelPreApproval(Guid preApprovalId)
    {
        var userId = GetUserId();
        var result = await _deliveryService.CancelPreApprovalAsync(preApprovalId, userId);

        if (!result)
            return NotFound(new { message = "Pre-approval not found or already used" });

        return NoContent();
    }

    #endregion

    #region Notifications

    /// <summary>
    /// Send notification to resident about delivery
    /// </summary>
    /// <remarks>
    /// Security guard can manually trigger notification to resident.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/deliveries/{id}/notify
    ///     {
    ///         "sendSms": true,
    ///         "sendPush": true,
    ///         "customMessage": "Your Amazon package has arrived"
    ///     }
    /// </remarks>
    [HttpPost("{id:guid}/notify")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(SendDeliveryNotificationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SendNotification(Guid id, [FromBody] SendDeliveryNotificationDto dto)
    {
        var result = await _deliveryService.SendNotificationAsync(id, dto);

        if (!result.Success)
            return NotFound(new { message = result.Message });

        return Ok(result);
    }

    /// <summary>
    /// Resident response to delivery notification
    /// </summary>
    /// <remarks>
    /// Resident accepts or rejects a delivery.
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/deliveries/{id}/respond
    ///     {
    ///         "response": "Accepted",
    ///         "instructions": "Please deliver to flat door",
    ///         "allowSecurityCollection": true
    ///     }
    /// </remarks>
    [HttpPut("{id:guid}/respond")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(ResidentDeliveryResponseResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RespondToDelivery(Guid id, [FromBody] ResidentDeliveryResponseDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetUserId();
        var result = await _deliveryService.ProcessResidentResponseAsync(id, dto, userId);

        if (!result.Success)
            return NotFound(new { message = result.Message });

        return Ok(result);
    }

    #endregion

    #region Statistics & Dashboard

    /// <summary>
    /// Get delivery statistics
    /// </summary>
    /// <remarks>
    /// Get delivery statistics for a date range with breakdowns by type, courier, status, etc.
    /// </remarks>
    [HttpGet("statistics")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryStatisticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatistics(
        [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var stats = await _deliveryService.GetStatisticsAsync(societyId.Value, fromDate, toDate);
        return Ok(stats);
    }

    /// <summary>
    /// Get pending deliveries at gate
    /// </summary>
    /// <remarks>
    /// Get all deliveries that are currently at gate awaiting action.
    /// </remarks>
    [HttpGet("pending")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<DeliverySummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingDeliveries()
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var deliveries = await _deliveryService.GetPendingDeliveriesAsync(societyId.Value);
        return Ok(deliveries);
    }

    /// <summary>
    /// Get deliveries stored at security
    /// </summary>
    /// <remarks>
    /// Get all deliveries currently stored at security for collection.
    /// </remarks>
    [HttpGet("stored")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<DeliverySummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStoredDeliveries()
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var deliveries = await _deliveryService.GetStoredDeliveriesAsync(societyId.Value);
        return Ok(deliveries);
    }

    /// <summary>
    /// Get delivery status history
    /// </summary>
    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(List<DeliveryStatusHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatusHistory(Guid id)
    {
        var history = await _deliveryService.GetStatusHistoryAsync(id);
        return Ok(history);
    }

    #endregion

    #region History & Export

    /// <summary>
    /// Get delivery history with filtering and pagination
    /// </summary>
    /// <remarks>
    /// Retrieves past delivery records with comprehensive filtering options.
    /// 
    /// Sample request:
    /// 
    ///     GET /api/deliveries/history?unitId={guid}&amp;fromDate=2024-01-01&amp;toDate=2024-01-31&amp;page=1&amp;pageSize=20
    /// 
    /// Filter options:
    /// - unitId: Filter by specific unit
    /// - buildingId: Filter by building
    /// - fromDate/toDate: Date range filter
    /// - status: Filter by delivery status
    /// - deliveryType: Filter by type (Parcel, Document, Food, etc.)
    /// - courierCompany: Filter by courier
    /// - searchTerm: Search in tracking number, AWB, description
    /// - isCod: Filter COD deliveries only
    /// - storedAtSecurity: Filter stored deliveries only
    /// </remarks>
    [HttpGet("history")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryHistoryResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeliveryHistory([FromQuery] DeliveryHistoryQueryDto query)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var history = await _deliveryService.GetHistoryAsync(societyId.Value, query);
        return Ok(history);
    }

    /// <summary>
    /// Get delivery history for a specific unit
    /// </summary>
    /// <remarks>
    /// Retrieves delivery history summary and recent deliveries for a unit.
    /// 
    /// Sample request:
    /// 
    ///     GET /api/deliveries/units/{unitId}/history?recentCount=10
    /// </remarks>
    [HttpGet("units/{unitId:guid}/history")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(UnitDeliveryHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUnitDeliveryHistory(Guid unitId, [FromQuery] int recentCount = 10)
    {
        var history = await _deliveryService.GetUnitHistoryAsync(unitId, recentCount);

        if (history == null)
            return NotFound(new { message = "Unit not found" });

        return Ok(history);
    }

    /// <summary>
    /// Get delivery trends and analytics
    /// </summary>
    /// <remarks>
    /// Retrieves delivery trends including daily/hourly distribution, courier performance, and delivery type breakdown.
    /// 
    /// Sample request:
    /// 
    ///     GET /api/deliveries/trends?fromDate=2024-01-01&amp;toDate=2024-01-31
    /// </remarks>
    [HttpGet("trends")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryTrendsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeliveryTrends(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var trends = await _deliveryService.GetTrendsAsync(societyId.Value, fromDate, toDate);
        return Ok(trends);
    }

    /// <summary>
    /// Export delivery history
    /// </summary>
    /// <remarks>
    /// Exports delivery history to CSV or XLSX format.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/deliveries/history/export
    ///     {
    ///         "format": "csv",
    ///         "filter": {
    ///             "fromDate": "2024-01-01",
    ///             "toDate": "2024-01-31",
    ///             "status": "Delivered"
    ///         },
    ///         "includeSummary": true,
    ///         "columns": ["TrackingNumber", "CourierCompany", "UnitNumber", "EntryTime", "Status"]
    ///     }
    /// 
    /// Supported formats: csv, xlsx
    /// </remarks>
    [HttpPost("history/export")]
    [Authorize(Policy = "SocietyScope")]
    [ProducesResponseType(typeof(DeliveryHistoryExportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportDeliveryHistory([FromBody] DeliveryHistoryExportDto exportDto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var societyId = GetSocietyId();

        if (!societyId.HasValue)
            return BadRequest(new { message = "Society context is required" });

        var result = await _deliveryService.ExportHistoryAsync(societyId.Value, exportDto);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(result);
    }

    #endregion

    #region Reference Data

    /// <summary>
    /// Get delivery types
    /// </summary>
    [HttpGet("types")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetDeliveryTypes()
    {
        var types = new[]
        {
            new { Code = "Parcel", Name = "Parcel/Package", Description = "General packages and boxes" },
            new { Code = "Document", Name = "Document", Description = "Documents and letters" },
            new { Code = "Food", Name = "Food Delivery", Description = "Food orders (Swiggy, Zomato, etc.)" },
            new { Code = "Grocery", Name = "Grocery", Description = "Grocery deliveries (BigBasket, Blinkit, etc.)" },
            new { Code = "Medicine", Name = "Medicine", Description = "Pharmacy/Medical deliveries" },
            new { Code = "Flower", Name = "Flower", Description = "Flower and gift deliveries" },
            new { Code = "Furniture", Name = "Furniture", Description = "Furniture and large items" },
            new { Code = "Electronics", Name = "Electronics", Description = "Electronics and appliances" },
            new { Code = "Other", Name = "Other", Description = "Other delivery types" }
        };

        return Ok(new { deliveryTypes = types });
    }

    /// <summary>
    /// Get courier companies
    /// </summary>
    [HttpGet("couriers")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetCourierCompanies()
    {
        var couriers = new[]
        {
            "Amazon", "Flipkart", "Myntra", "Ajio",
            "Swiggy", "Zomato", "BigBasket", "Blinkit", "Zepto",
            "Dunzo", "PharmEasy", "1mg", "Netmeds",
            "BlueDart", "DTDC", "Delhivery", "FedEx", "DHL",
            "India Post", "Professional Courier", "Ekart",
            "Shadowfax", "Ecom Express", "XpressBees",
            "Other"
        };

        return Ok(new { courierCompanies = couriers });
    }

    /// <summary>
    /// Get delivery statuses
    /// </summary>
    [HttpGet("statuses")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetDeliveryStatuses()
    {
        var statuses = new[]
        {
            new { Code = "Pending", Name = "Pending", Description = "Waiting for resident response" },
            new { Code = "AtGate", Name = "At Gate", Description = "Courier at gate" },
            new { Code = "InTransit", Name = "In Transit", Description = "Courier proceeding to flat" },
            new { Code = "StoredAtSecurity", Name = "Stored at Security", Description = "Package stored at security" },
            new { Code = "Delivered", Name = "Delivered", Description = "Successfully delivered" },
            new { Code = "Returned", Name = "Returned", Description = "Package returned to courier" },
            new { Code = "Rejected", Name = "Rejected", Description = "Delivery rejected by resident" }
        };

        return Ok(new { deliveryStatuses = statuses });
    }

    /// <summary>
    /// Get package sizes
    /// </summary>
    [HttpGet("package-sizes")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetPackageSizes()
    {
        var sizes = new[]
        {
            new { Code = "Small", Name = "Small", Description = "Fits in hand (documents, small items)" },
            new { Code = "Medium", Name = "Medium", Description = "Shoebox size" },
            new { Code = "Large", Name = "Large", Description = "Large box (TV, appliances)" },
            new { Code = "ExtraLarge", Name = "Extra Large", Description = "Furniture, multiple boxes" }
        };

        return Ok(new { packageSizes = sizes });
    }

    /// <summary>
    /// Get collector types
    /// </summary>
    [HttpGet("collector-types")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetCollectorTypes()
    {
        var types = new[]
        {
            new { Code = "Resident", Name = "Resident/Owner" },
            new { Code = "FamilyMember", Name = "Family Member" },
            new { Code = "DomesticHelp", Name = "Domestic Help" },
            new { Code = "Security", Name = "Security Guard" },
            new { Code = "Other", Name = "Other" }
        };

        return Ok(new { collectorTypes = types });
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
