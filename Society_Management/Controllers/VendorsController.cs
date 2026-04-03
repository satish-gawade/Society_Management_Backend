using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.Vendor;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for vendor management operations
/// </summary>
[ApiController]
[Route("api/societies/{societyId}/[controller]")]
[Authorize]
public class VendorsController : ControllerBase
{
    private readonly IVendorService _vendorService;
    private readonly ILogger<VendorsController> _logger;

    public VendorsController(
        IVendorService vendorService,
        ILogger<VendorsController> logger)
    {
        _vendorService = vendorService;
        _logger = logger;
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    #region Vendor CRUD

    /// <summary>
    /// Register a new vendor
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RegisterVendorResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterVendor(
        [FromRoute] Guid societyId,
        [FromBody] RegisterVendorDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.RegisterVendorAsync(societyId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetVendor),
            new { societyId, vendorId = result.VendorId }, result);
    }

    /// <summary>
    /// Get vendor details
    /// </summary>
    [HttpGet("{vendorId}")]
    [ProducesResponseType(typeof(VendorDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVendor(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId)
    {
        var vendor = await _vendorService.GetVendorAsync(vendorId);

        if (vendor == null)
            return NotFound(new { message = "Vendor not found" });

        return Ok(vendor);
    }

    /// <summary>
    /// Update vendor details
    /// </summary>
    [HttpPut("{vendorId}")]
    [ProducesResponseType(typeof(VendorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateVendor(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromBody] UpdateVendorDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.UpdateVendorAsync(vendorId, dto, userId);

        if (result == null)
            return NotFound(new { message = "Vendor not found" });

        return Ok(result);
    }

    /// <summary>
    /// Update vendor status
    /// </summary>
    [HttpPatch("{vendorId}/status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateVendorStatus(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromBody] UpdateVendorStatusDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.UpdateVendorStatusAsync(vendorId, dto, userId);

        if (!result)
            return BadRequest(new { message = "Failed to update vendor status" });

        return Ok(new { message = "Vendor status updated successfully" });
    }

    /// <summary>
    /// Delete vendor (soft delete)
    /// </summary>
    [HttpDelete("{vendorId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteVendor(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId)
    {
        var userId = GetUserId();
        var result = await _vendorService.DeleteVendorAsync(vendorId, userId);

        if (!result)
            return BadRequest(new { message = "Cannot delete vendor. It may have active contracts." });

        return Ok(new { message = "Vendor deleted successfully" });
    }

    /// <summary>
    /// Search vendors
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(VendorSearchResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchVendors(
        [FromRoute] Guid societyId,
        [FromQuery] VendorSearchDto searchDto)
    {
        var result = await _vendorService.SearchVendorsAsync(societyId, searchDto);
        return Ok(result);
    }

    /// <summary>
    /// Verify vendor
    /// </summary>
    [HttpPost("{vendorId}/verify")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VerifyVendor(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId)
    {
        var userId = GetUserId();
        var result = await _vendorService.VerifyVendorAsync(vendorId, userId);

        if (!result)
            return NotFound(new { message = "Vendor not found" });

        return Ok(new { message = "Vendor verified successfully" });
    }

    #endregion

    #region Contracts

    /// <summary>
    /// Create a new contract for vendor
    /// </summary>
    [HttpPost("{vendorId}/contracts")]
    [ProducesResponseType(typeof(CreateContractResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateContract(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromBody] CreateVendorContractDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.CreateContractAsync(vendorId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetContract),
            new { societyId, vendorId, contractId = result.ContractId }, result);
    }

    /// <summary>
    /// Get contract details
    /// </summary>
    [HttpGet("{vendorId}/contracts/{contractId}")]
    [ProducesResponseType(typeof(VendorContractDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetContract(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid contractId)
    {
        var contract = await _vendorService.GetContractAsync(contractId);

        if (contract == null)
            return NotFound(new { message = "Contract not found" });

        return Ok(contract);
    }

    /// <summary>
    /// Update contract
    /// </summary>
    [HttpPut("{vendorId}/contracts/{contractId}")]
    [ProducesResponseType(typeof(VendorContractDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateContract(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid contractId,
        [FromBody] UpdateVendorContractDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.UpdateContractAsync(contractId, dto, userId);

        if (result == null)
            return NotFound(new { message = "Contract not found or cannot be updated" });

        return Ok(result);
    }

    /// <summary>
    /// Activate a draft contract
    /// </summary>
    [HttpPost("{vendorId}/contracts/{contractId}/activate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ActivateContract(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid contractId)
    {
        var userId = GetUserId();
        var result = await _vendorService.ActivateContractAsync(contractId, userId);

        if (!result)
            return BadRequest(new { message = "Contract not found or is not in draft status" });

        return Ok(new { message = "Contract activated successfully" });
    }

    /// <summary>
    /// Terminate a contract
    /// </summary>
    [HttpPost("{vendorId}/contracts/{contractId}/terminate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> TerminateContract(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid contractId,
        [FromBody] TerminateContractDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.TerminateContractAsync(contractId, dto, userId);

        if (!result)
            return BadRequest(new { message = "Contract not found or is not active" });

        return Ok(new { message = "Contract terminated successfully" });
    }

    /// <summary>
    /// Renew a contract
    /// </summary>
    [HttpPost("{vendorId}/contracts/{contractId}/renew")]
    [ProducesResponseType(typeof(CreateContractResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RenewContract(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid contractId,
        [FromBody] RenewContractDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.RenewContractAsync(contractId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetContract),
            new { societyId, vendorId, contractId = result.ContractId }, result);
    }

    /// <summary>
    /// Get all contracts for a vendor
    /// </summary>
    [HttpGet("{vendorId}/contracts")]
    [ProducesResponseType(typeof(List<VendorContractDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVendorContracts(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId)
    {
        var contracts = await _vendorService.GetVendorContractsAsync(vendorId);
        return Ok(contracts);
    }

    /// <summary>
    /// Upload signed contract document
    /// </summary>
    [HttpPost("{vendorId}/contracts/{contractId}/signed-copy")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadSignedContract(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid contractId,
        [FromBody] UploadSignedContractDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.UploadSignedContractAsync(
            contractId, dto.FileBase64, dto.FileName, userId);

        if (!result)
            return BadRequest(new { message = "Failed to upload signed contract" });

        return Ok(new { message = "Signed contract uploaded successfully" });
    }

    #endregion

    #region Documents

    /// <summary>
    /// Upload vendor document
    /// </summary>
    [HttpPost("{vendorId}/documents")]
    [ProducesResponseType(typeof(UploadDocumentResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadDocument(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromBody] UploadVendorDocumentDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.UploadDocumentAsync(vendorId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetDocument),
            new { societyId, vendorId, documentId = result.DocumentId }, result);
    }

    /// <summary>
    /// Get document details
    /// </summary>
    [HttpGet("{vendorId}/documents/{documentId}")]
    [ProducesResponseType(typeof(VendorDocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocument(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid documentId)
    {
        var document = await _vendorService.GetDocumentAsync(documentId);

        if (document == null)
            return NotFound(new { message = "Document not found" });

        return Ok(document);
    }

    /// <summary>
    /// Get all documents for a vendor
    /// </summary>
    [HttpGet("{vendorId}/documents")]
    [ProducesResponseType(typeof(List<VendorDocumentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVendorDocuments(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromQuery] string? documentType = null)
    {
        var documents = await _vendorService.GetVendorDocumentsAsync(vendorId, documentType);
        return Ok(documents);
    }

    /// <summary>
    /// Verify a document
    /// </summary>
    [HttpPost("{vendorId}/documents/{documentId}/verify")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VerifyDocument(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid documentId,
        [FromBody] VerifyDocumentDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.VerifyDocumentAsync(documentId, dto, userId);

        if (!result)
            return NotFound(new { message = "Document not found" });

        return Ok(new { message = "Document verification status updated" });
    }

    /// <summary>
    /// Delete a document
    /// </summary>
    [HttpDelete("{vendorId}/documents/{documentId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDocument(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid documentId)
    {
        var userId = GetUserId();
        var result = await _vendorService.DeleteDocumentAsync(documentId, userId);

        if (!result)
            return NotFound(new { message = "Document not found" });

        return Ok(new { message = "Document deleted successfully" });
    }

    #endregion

    #region Ratings

    /// <summary>
    /// Rate a vendor
    /// </summary>
    [HttpPost("{vendorId}/ratings")]
    [ProducesResponseType(typeof(VendorRatingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RateVendor(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromBody] RateVendorDto dto,
        [FromQuery] Guid? unitId = null)
    {
        var userId = GetUserId();
        var result = await _vendorService.RateVendorAsync(vendorId, dto, userId, unitId);

        if (result == null)
            return BadRequest(new { message = "Failed to rate vendor" });

        return CreatedAtAction(nameof(GetVendorRatings),
            new { societyId, vendorId }, result);
    }

    /// <summary>
    /// Get vendor ratings
    /// </summary>
    [HttpGet("{vendorId}/ratings")]
    [ProducesResponseType(typeof(List<VendorRatingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVendorRatings(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromQuery] int limit = 10)
    {
        var ratings = await _vendorService.GetVendorRatingsAsync(vendorId, limit);
        return Ok(ratings);
    }

    /// <summary>
    /// Respond to a rating (vendor response)
    /// </summary>
    [HttpPost("{vendorId}/ratings/{ratingId}/respond")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RespondToRating(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromRoute] Guid ratingId,
        [FromBody] RespondToRatingDto dto)
    {
        var result = await _vendorService.RespondToRatingAsync(ratingId, dto);

        if (!result)
            return NotFound(new { message = "Rating not found" });

        return Ok(new { message = "Response added successfully" });
    }

    #endregion

    #region Work Orders

    /// <summary>
    /// Create a work order
    /// </summary>
    [HttpPost("work-orders")]
    [ProducesResponseType(typeof(CreateWorkOrderResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateWorkOrder(
        [FromRoute] Guid societyId,
        [FromBody] CreateWorkOrderDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.CreateWorkOrderAsync(societyId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetWorkOrder),
            new { societyId, workOrderId = result.WorkOrderId }, result);
    }

    /// <summary>
    /// Get work order details
    /// </summary>
    [HttpGet("work-orders/{workOrderId}")]
    [ProducesResponseType(typeof(WorkOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWorkOrder(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId)
    {
        var workOrder = await _vendorService.GetWorkOrderAsync(workOrderId);

        if (workOrder == null)
            return NotFound(new { message = "Work order not found" });

        return Ok(workOrder);
    }

    /// <summary>
    /// Update work order status
    /// </summary>
    [HttpPatch("work-orders/{workOrderId}/status")]
    [ProducesResponseType(typeof(WorkOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateWorkOrderStatus(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId,
        [FromBody] UpdateWorkOrderStatusDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.UpdateWorkOrderStatusAsync(workOrderId, dto, userId);

        if (result == null)
            return BadRequest(new { message = "Failed to update work order status" });

        return Ok(result);
    }

    /// <summary>
    /// Search work orders
    /// </summary>
    [HttpGet("work-orders")]
    [ProducesResponseType(typeof(List<WorkOrderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchWorkOrders(
        [FromRoute] Guid societyId,
        [FromQuery] WorkOrderSearchDto searchDto)
    {
        var workOrders = await _vendorService.SearchWorkOrdersAsync(societyId, searchDto);
        return Ok(workOrders);
    }

    /// <summary>
    /// Verify work order completion
    /// </summary>
    [HttpPost("work-orders/{workOrderId}/verify")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyWorkOrder(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId,
        [FromBody] VerifyWorkOrderDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.VerifyWorkOrderAsync(workOrderId, dto, userId);

        if (!result)
            return BadRequest(new { message = "Work order not found or is not completed" });

        return Ok(new { message = "Work order verified successfully" });
    }

    /// <summary>
    /// Create work order from complaint
    /// </summary>
    [HttpPost("work-orders/from-complaint")]
    [ProducesResponseType(typeof(CreateWorkOrderResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateWorkOrderFromComplaint(
        [FromRoute] Guid societyId,
        [FromBody] CreateWorkOrderFromComplaintDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.CreateWorkOrderFromComplaintAsync(societyId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetWorkOrder),
            new { societyId, workOrderId = result.WorkOrderId }, result);
    }

    /// <summary>
    /// Get detailed work order information
    /// </summary>
    [HttpGet("work-orders/{workOrderId}/detail")]
    [ProducesResponseType(typeof(WorkOrderDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWorkOrderDetail(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId)
    {
        var workOrder = await _vendorService.GetWorkOrderDetailAsync(workOrderId);

        if (workOrder == null)
            return NotFound(new { message = "Work order not found" });

        return Ok(workOrder);
    }

    /// <summary>
    /// Complete a work order
    /// </summary>
    [HttpPost("work-orders/{workOrderId}/complete")]
    [ProducesResponseType(typeof(WorkOrderOperationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompleteWorkOrder(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId,
        [FromBody] CompleteWorkOrderDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.CompleteWorkOrderAsync(workOrderId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Reassign work order to another vendor
    /// </summary>
    [HttpPost("work-orders/{workOrderId}/reassign")]
    [ProducesResponseType(typeof(WorkOrderOperationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ReassignWorkOrder(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId,
        [FromBody] ReassignWorkOrderDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.ReassignWorkOrderAsync(workOrderId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Put work order on hold
    /// </summary>
    [HttpPost("work-orders/{workOrderId}/hold")]
    [ProducesResponseType(typeof(WorkOrderOperationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> HoldWorkOrder(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId,
        [FromBody] HoldWorkOrderDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.HoldWorkOrderAsync(workOrderId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Cancel a work order
    /// </summary>
    [HttpPost("work-orders/{workOrderId}/cancel")]
    [ProducesResponseType(typeof(WorkOrderOperationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CancelWorkOrder(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId,
        [FromBody] CancelWorkOrderDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.CancelWorkOrderAsync(workOrderId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Reschedule a work order
    /// </summary>
    [HttpPost("work-orders/{workOrderId}/reschedule")]
    [ProducesResponseType(typeof(WorkOrderOperationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RescheduleWorkOrder(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId,
        [FromBody] RescheduleWorkOrderDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.RescheduleWorkOrderAsync(workOrderId, dto, userId);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    /// <summary>
    /// Add material to work order
    /// </summary>
    [HttpPost("work-orders/{workOrderId}/materials")]
    [ProducesResponseType(typeof(WorkOrderMaterialDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddMaterial(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId,
        [FromBody] AddWorkOrderMaterialDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.AddMaterialAsync(workOrderId, dto, userId);

        if (result == null)
            return BadRequest(new { message = "Work order not found" });

        return CreatedAtAction(nameof(GetWorkOrderDetail),
            new { societyId, workOrderId }, result);
    }

    /// <summary>
    /// Add labor entry to work order
    /// </summary>
    [HttpPost("work-orders/{workOrderId}/labor")]
    [ProducesResponseType(typeof(WorkOrderLaborDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddLaborEntry(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId,
        [FromBody] AddWorkOrderLaborDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.AddLaborEntryAsync(workOrderId, dto, userId);

        if (result == null)
            return BadRequest(new { message = "Work order not found" });

        return CreatedAtAction(nameof(GetWorkOrderDetail),
            new { societyId, workOrderId }, result);
    }

    /// <summary>
    /// Get work order status history
    /// </summary>
    [HttpGet("work-orders/{workOrderId}/history")]
    [ProducesResponseType(typeof(List<WorkOrderStatusHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWorkOrderHistory(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId)
    {
        var history = await _vendorService.GetWorkOrderHistoryAsync(workOrderId);
        return Ok(history);
    }

    /// <summary>
    /// Get work order tracking information
    /// </summary>
    [HttpGet("work-orders/{workOrderId}/tracking")]
    [ProducesResponseType(typeof(WorkOrderTrackingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWorkOrderTracking(
        [FromRoute] Guid societyId,
        [FromRoute] Guid workOrderId)
    {
        var tracking = await _vendorService.GetWorkOrderTrackingAsync(workOrderId);

        if (tracking == null)
            return NotFound(new { message = "Work order not found" });

        return Ok(tracking);
    }

    /// <summary>
    /// Get work order dashboard
    /// </summary>
    [HttpGet("work-orders/dashboard")]
    [ProducesResponseType(typeof(WorkOrderDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWorkOrderDashboard([FromRoute] Guid societyId)
    {
        var dashboard = await _vendorService.GetWorkOrderDashboardAsync(societyId);
        return Ok(dashboard);
    }

    /// <summary>
    /// Bulk work order operations
    /// </summary>
    [HttpPost("work-orders/bulk")]
    [ProducesResponseType(typeof(BulkWorkOrderOperationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BulkWorkOrderOperation(
        [FromRoute] Guid societyId,
        [FromBody] BulkWorkOrderOperationDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.BulkWorkOrderOperationAsync(societyId, dto, userId);
        return Ok(result);
    }

    #endregion

    #region Renewal Reminders

    /// <summary>
    /// Get pending renewal reminders
    /// </summary>
    [HttpGet("reminders")]
    [ProducesResponseType(typeof(List<VendorRenewalReminderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingReminders([FromRoute] Guid societyId)
    {
        var reminders = await _vendorService.GetPendingRemindersAsync(societyId);
        return Ok(reminders);
    }

    /// <summary>
    /// Acknowledge a reminder
    /// </summary>
    [HttpPost("reminders/{reminderId}/acknowledge")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcknowledgeReminder(
        [FromRoute] Guid societyId,
        [FromRoute] Guid reminderId,
        [FromBody] AcknowledgeReminderDto dto)
    {
        var userId = GetUserId();
        var result = await _vendorService.AcknowledgeReminderAsync(reminderId, dto, userId);

        if (!result)
            return NotFound(new { message = "Reminder not found" });

        return Ok(new { message = "Reminder acknowledged" });
    }

    /// <summary>
    /// Get expiring items dashboard
    /// </summary>
    [HttpGet("expiring")]
    [ProducesResponseType(typeof(ExpiringItemsDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExpiringItems(
        [FromRoute] Guid societyId,
        [FromQuery] int daysThreshold = 30)
    {
        var result = await _vendorService.GetExpiringItemsAsync(societyId, daysThreshold);
        return Ok(result);
    }

    /// <summary>
    /// Trigger sending of due reminders
    /// </summary>
    [HttpPost("reminders/send")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SendDueReminders([FromRoute] Guid societyId)
    {
        await _vendorService.SendDueRemindersAsync(societyId);
        return Ok(new { message = "Reminders sent successfully" });
    }

    #endregion

    #region Dashboard & Statistics

    /// <summary>
    /// Get vendor management dashboard
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(VendorDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard([FromRoute] Guid societyId)
    {
        var dashboard = await _vendorService.GetDashboardAsync(societyId);
        return Ok(dashboard);
    }

    /// <summary>
    /// Get vendor statistics
    /// </summary>
    [HttpGet("{vendorId}/statistics")]
    [ProducesResponseType(typeof(VendorStatsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVendorStatistics(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId)
    {
        var stats = await _vendorService.GetVendorStatsAsync(vendorId);
        return Ok(stats);
    }

    /// <summary>
    /// Get vendor categories
    /// </summary>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(List<VendorCategoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories([FromRoute] Guid societyId)
    {
        var categories = await _vendorService.GetCategoriesAsync(societyId);
        return Ok(categories);
    }

    #endregion

    #region AMC Tracking

    /// <summary>
    /// Get AMC (Annual Maintenance Contract) dashboard
    /// </summary>
    [HttpGet("amc/dashboard")]
    [ProducesResponseType(typeof(AmcDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAmcDashboard([FromRoute] Guid societyId)
    {
        var dashboard = await _vendorService.GetAmcDashboardAsync(societyId);
        return Ok(dashboard);
    }

    /// <summary>
    /// Get AMC compliance report
    /// </summary>
    [HttpGet("amc/compliance")]
    [ProducesResponseType(typeof(AmcComplianceReportDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetComplianceReport([FromRoute] Guid societyId)
    {
        var report = await _vendorService.GetComplianceReportAsync(societyId);
        return Ok(report);
    }

    /// <summary>
    /// Get urgent items (expiring contracts/documents)
    /// </summary>
    [HttpGet("amc/urgent")]
    [ProducesResponseType(typeof(List<AmcUrgencyItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUrgentItems(
        [FromRoute] Guid societyId,
        [FromQuery] string urgencyLevel = "Critical")
    {
        var items = await _vendorService.GetUrgentItemsAsync(societyId, urgencyLevel);
        return Ok(items);
    }

    /// <summary>
    /// Get contract renewal history
    /// </summary>
    [HttpGet("amc/contracts/{contractId}/history")]
    [ProducesResponseType(typeof(AmcRenewalHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetContractRenewalHistory(
        [FromRoute] Guid societyId,
        [FromRoute] Guid contractId)
    {
        var history = await _vendorService.GetContractRenewalHistoryAsync(contractId);

        if (history == null)
            return NotFound(new { message = "Contract not found" });

        return Ok(history);
    }

    /// <summary>
    /// Get AMC calendar view
    /// </summary>
    [HttpGet("amc/calendar")]
    [ProducesResponseType(typeof(AmcCalendarDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAmcCalendar(
        [FromRoute] Guid societyId,
        [FromQuery] int? year = null,
        [FromQuery] int? month = null)
    {
        var targetYear = year ?? DateTime.Today.Year;
        var targetMonth = month ?? DateTime.Today.Month;

        var calendar = await _vendorService.GetAmcCalendarAsync(societyId, targetYear, targetMonth);
        return Ok(calendar);
    }

    /// <summary>
    /// Bulk renew contracts
    /// </summary>
    [HttpPost("amc/bulk-renew")]
    [ProducesResponseType(typeof(BulkRenewalResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BulkRenewContracts(
        [FromRoute] Guid societyId,
        [FromBody] BulkRenewalRequestDto dto)
    {
        if (dto.ContractIds.Count == 0)
            return BadRequest(new { message = "No contracts specified" });

        if (dto.ContractIds.Count > 50)
            return BadRequest(new { message = "Maximum 50 contracts can be renewed at once" });

        var userId = GetUserId();
        var result = await _vendorService.BulkRenewContractsAsync(societyId, dto, userId);

        return Ok(result);
    }

    #endregion

    #region Performance Metrics

    /// <summary>
    /// Get comprehensive performance metrics for a specific vendor
    /// </summary>
    [HttpGet("{vendorId:guid}/performance")]
    [ProducesResponseType(typeof(VendorPerformanceMetricsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPerformanceMetrics(
        [FromRoute] Guid vendorId,
        [FromQuery] PerformanceMetricsQueryDto query)
    {
        try
        {
            var metrics = await _vendorService.GetPerformanceMetricsAsync(vendorId, query);
            return Ok(metrics);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get detailed performance report for a vendor with comparison and trends
    /// </summary>
    [HttpGet("{vendorId:guid}/performance/report")]
    [ProducesResponseType(typeof(VendorPerformanceReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPerformanceReport(
        [FromRoute] Guid vendorId,
        [FromQuery] PerformanceMetricsQueryDto query)
    {
        try
        {
            var report = await _vendorService.GetPerformanceReportAsync(vendorId, query);
            return Ok(report);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get performance trends over time for a vendor
    /// </summary>
    [HttpGet("{vendorId:guid}/performance/trends")]
    [ProducesResponseType(typeof(PerformanceTrendsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPerformanceTrends(
        [FromRoute] Guid vendorId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string granularity = "Weekly")
    {
        try
        {
            var trends = await _vendorService.GetPerformanceTrendsAsync(vendorId, fromDate, toDate, granularity);
            return Ok(trends);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Compare performance of multiple vendors
    /// </summary>
    [HttpGet("performance/compare")]
    [ProducesResponseType(typeof(VendorComparisonDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> CompareVendors(
        [FromRoute] Guid societyId,
        [FromQuery] List<Guid>? vendorIds,
        [FromQuery] string? category,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var comparison = await _vendorService.CompareVendorsAsync(societyId, vendorIds, category, fromDate, toDate);
        return Ok(comparison);
    }

    /// <summary>
    /// Get vendor performance leaderboard
    /// </summary>
    [HttpGet("performance/leaderboard")]
    [ProducesResponseType(typeof(VendorLeaderboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLeaderboard(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int topN = 10)
    {
        var leaderboard = await _vendorService.GetLeaderboardAsync(societyId, fromDate, toDate, topN);
        return Ok(leaderboard);
    }

    /// <summary>
    /// Get performance alerts for all vendors in a society
    /// </summary>
    [HttpGet("performance/alerts")]
    [ProducesResponseType(typeof(PerformanceAlertsResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPerformanceAlerts(
        [FromRoute] Guid societyId,
        [FromQuery] string? severity,
        [FromQuery] bool unacknowledgedOnly = false)
    {
        var alerts = await _vendorService.GetPerformanceAlertsAsync(societyId, severity, unacknowledgedOnly);
        return Ok(alerts);
    }

    /// <summary>
    /// Export performance report as PDF, Excel or CSV
    /// </summary>
    [HttpPost("performance/export")]
    [ProducesResponseType(typeof(PerformanceReportExportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportPerformanceReport(
        [FromRoute] Guid societyId,
        [FromBody] PerformanceReportExportDto dto)
    {
        var validFormats = new[] { "pdf", "xlsx", "csv" };
        if (!validFormats.Contains(dto.Format.ToLower()))
        {
            return BadRequest(new { message = "Invalid export format. Supported formats: pdf, xlsx, csv" });
        }

        var result = await _vendorService.ExportPerformanceReportAsync(societyId, dto);
        if (!result.Success)
        {
            return BadRequest(new { message = result.Message });
        }

        return Ok(result);
    }

    #endregion
}

#region Supporting DTOs

/// <summary>
/// DTO for uploading signed contract
/// </summary>
public class UploadSignedContractDto
{
    public string FileBase64 { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}

#endregion
