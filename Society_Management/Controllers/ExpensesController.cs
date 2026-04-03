using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Services;
using Society_Management.Models.DTOs.Expense;
using Society_Management.Authorization.Attributes;
using Society_Management.Authorization.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for managing expenses with invoice upload and vendor integration
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _expenseService;
    private readonly ISocietyAuthorizationService _authService;
    private readonly ILogger<ExpensesController> _logger;

    public ExpensesController(
        IExpenseService expenseService,
        ISocietyAuthorizationService authService,
        ILogger<ExpensesController> logger)
    {
        _expenseService = expenseService;
        _authService = authService;
        _logger = logger;
    }

    #region CRUD Operations

    /// <summary>
    /// Create a new expense record
    /// </summary>
    /// <param name="createDto">Expense creation details</param>
    /// <returns>Created expense details</returns>
    [HttpPost]
    [RequirePermission("Expense:Create")]
    public async Task<ActionResult<ExpenseResponseDto>> CreateExpense([FromBody] CreateExpenseDto createDto)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var result = await _expenseService.CreateExpenseAsync(createDto, societyScope.Value, currentUserId.Value);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Expense created by user: {UserId} for society: {SocietyId}", 
                currentUserId, societyScope);

            return CreatedAtAction(
                nameof(GetExpense),
                new { expenseId = result.Expense!.ExpenseId },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating expense");
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while creating expense"
            });
        }
    }

    /// <summary>
    /// Get a specific expense by ID
    /// </summary>
    /// <param name="expenseId">Expense ID</param>
    /// <returns>Expense details</returns>
    [HttpGet("{expenseId:guid}")]
    [RequirePermission("Expense:View")]
    public async Task<ActionResult<ExpenseResponseDto>> GetExpense(Guid expenseId)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseService.GetExpenseAsync(expenseId, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense: {ExpenseId}", expenseId);
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving expense"
            });
        }
    }

    /// <summary>
    /// Update an existing expense
    /// </summary>
    /// <param name="expenseId">Expense ID</param>
    /// <param name="updateDto">Updated expense details</param>
    /// <returns>Updated expense details</returns>
    [HttpPut("{expenseId:guid}")]
    [RequirePermission("Expense:Update")]
    public async Task<ActionResult<ExpenseResponseDto>> UpdateExpense(Guid expenseId, [FromBody] UpdateExpenseDto updateDto)
    {
        try
        {
            if (expenseId != updateDto.ExpenseId)
            {
                return BadRequest(new ExpenseResponseDto
                {
                    Success = false,
                    Message = "Expense ID in URL does not match the ID in request body"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseService.UpdateExpenseAsync(updateDto, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Expense updated: {ExpenseId} by user: {UserId}", 
                expenseId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating expense: {ExpenseId}", expenseId);
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating expense"
            });
        }
    }

    /// <summary>
    /// Delete an expense
    /// </summary>
    /// <param name="expenseId">Expense ID</param>
    /// <returns>Deletion result</returns>
    [HttpDelete("{expenseId:guid}")]
    [RequirePermission("Expense:Delete")]
    public async Task<ActionResult<ExpenseResponseDto>> DeleteExpense(Guid expenseId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseService.DeleteExpenseAsync(expenseId, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Expense deleted: {ExpenseId} by user: {UserId}", 
                expenseId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting expense: {ExpenseId}", expenseId);
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while deleting expense"
            });
        }
    }

    #endregion

    #region Search and Listing

    /// <summary>
    /// Search expenses with filtering and pagination
    /// </summary>
    /// <param name="searchDto">Search and filter criteria</param>
    /// <returns>Filtered list of expenses</returns>
    [HttpPost("search")]
    [RequirePermission("Expense:View")]
    public async Task<ActionResult<ExpenseResponseDto>> SearchExpenses([FromBody] ExpenseSearchDto searchDto)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseService.SearchExpensesAsync(searchDto, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching expenses");
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while searching expenses"
            });
        }
    }

    /// <summary>
    /// Get all expenses for current user's society
    /// </summary>
    /// <param name="pageSize">Number of items per page</param>
    /// <param name="pageNumber">Page number</param>
    /// <param name="status">Filter by status</param>
    /// <param name="paymentStatus">Filter by payment status</param>
    /// <returns>List of society expenses</returns>
    [HttpGet]
    [RequirePermission("Expense:View")]
    public async Task<ActionResult<ExpenseResponseDto>> GetSocietyExpenses(
        [FromQuery] int pageSize = 20,
        [FromQuery] int pageNumber = 1,
        [FromQuery] string? status = null,
        [FromQuery] string? paymentStatus = null)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var searchDto = new ExpenseSearchDto
            {
                Status = status,
                PaymentStatus = paymentStatus,
                PageSize = pageSize,
                PageNumber = pageNumber,
                SortBy = "ExpenseDate",
                SortDescending = true
            };

            var result = await _expenseService.GetSocietyExpensesAsync(societyScope.Value, searchDto, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving society expenses");
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving society expenses"
            });
        }
    }

    /// <summary>
    /// Get expenses for a specific society (admin only)
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="pageSize">Number of items per page</param>
    /// <param name="pageNumber">Page number</param>
    /// <returns>List of society expenses</returns>
    [HttpGet("society/{societyId:guid}")]
    [RequirePermission("Expense:ViewAll")]
    public async Task<ActionResult<ExpenseResponseDto>> GetExpensesForSociety(
        Guid societyId,
        [FromQuery] int pageSize = 20,
        [FromQuery] int pageNumber = 1)
    {
        try
        {
            var searchDto = new ExpenseSearchDto
            {
                PageSize = pageSize,
                PageNumber = pageNumber,
                SortBy = "ExpenseDate",
                SortDescending = true
            };

            var result = await _expenseService.GetSocietyExpensesAsync(societyId, searchDto);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expenses for society: {SocietyId}", societyId);
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving expenses"
            });
        }
    }

    #endregion

    #region File Upload Operations

    /// <summary>
    /// Upload invoice file for an expense
    /// </summary>
    /// <param name="expenseId">Expense ID</param>
    /// <param name="invoiceFile">Invoice file to upload</param>
    /// <param name="invoiceNumber">Invoice number</param>
    /// <param name="invoiceDate">Invoice date</param>
    /// <param name="description">File description</param>
    /// <returns>Upload result</returns>
    [HttpPost("{expenseId:guid}/invoice")]
    [RequirePermission("Expense:UploadInvoice")]
    public async Task<ActionResult<FileUploadResponseDto>> UploadInvoice(
        Guid expenseId,
        [FromForm] IFormFile invoiceFile,
        [FromForm] string? invoiceNumber = null,
        [FromForm] DateTime? invoiceDate = null,
        [FromForm] string? description = null)
    {
        try
        {
            if (invoiceFile == null || invoiceFile.Length == 0)
            {
                return BadRequest(new FileUploadResponseDto
                {
                    Success = false,
                    Message = "Invoice file is required"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();

            var uploadDto = new InvoiceUploadDto
            {
                ExpenseId = expenseId,
                InvoiceFile = invoiceFile,
                InvoiceNumber = invoiceNumber,
                InvoiceDate = invoiceDate,
                Description = description
            };

            var result = await _expenseService.UploadInvoiceAsync(uploadDto, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Invoice uploaded for expense: {ExpenseId} by user: {UserId}", 
                expenseId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading invoice for expense: {ExpenseId}", expenseId);
            return StatusCode(500, new FileUploadResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while uploading invoice"
            });
        }
    }

    /// <summary>
    /// Upload additional attachment for an expense
    /// </summary>
    /// <param name="expenseId">Expense ID</param>
    /// <param name="attachmentFile">Attachment file to upload</param>
    /// <param name="attachmentType">Type of attachment (Receipt, Quote, Contract, etc.)</param>
    /// <param name="description">File description</param>
    /// <returns>Upload result</returns>
    [HttpPost("{expenseId:guid}/attachments")]
    [RequirePermission("Expense:UploadAttachment")]
    public async Task<ActionResult<FileUploadResponseDto>> UploadAttachment(
        Guid expenseId,
        [FromForm] IFormFile attachmentFile,
        [FromForm] string attachmentType,
        [FromForm] string? description = null)
    {
        try
        {
            if (attachmentFile == null || attachmentFile.Length == 0)
            {
                return BadRequest(new FileUploadResponseDto
                {
                    Success = false,
                    Message = "Attachment file is required"
                });
            }

            if (string.IsNullOrWhiteSpace(attachmentType))
            {
                return BadRequest(new FileUploadResponseDto
                {
                    Success = false,
                    Message = "Attachment type is required"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();

            var uploadDto = new ExpenseAttachmentUploadDto
            {
                ExpenseId = expenseId,
                AttachmentFile = attachmentFile,
                AttachmentType = attachmentType,
                Description = description
            };

            var result = await _expenseService.UploadAttachmentAsync(uploadDto, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Attachment uploaded for expense: {ExpenseId} by user: {UserId}", 
                expenseId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading attachment for expense: {ExpenseId}", expenseId);
            return StatusCode(500, new FileUploadResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while uploading attachment"
            });
        }
    }

    #endregion

    #region Approval Workflow

    /// <summary>
    /// Approve or reject an expense
    /// </summary>
    /// <param name="approvalDto">Approval details</param>
    /// <returns>Updated expense details</returns>
    [HttpPost("approve")]
    [RequirePermission("Expense:Approve")]
    public async Task<ActionResult<ExpenseResponseDto>> ApproveExpense([FromBody] ExpenseApprovalDto approvalDto)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseService.ApproveExpenseAsync(approvalDto, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Expense {Action} by user: {UserId}, Expense: {ExpenseId}", 
                approvalDto.Action, currentUserId, approvalDto.ExpenseId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing expense approval: {ExpenseId}", approvalDto.ExpenseId);
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while processing expense approval"
            });
        }
    }

    /// <summary>
    /// Get expenses pending approval for current user
    /// </summary>
    /// <returns>List of pending expense summaries</returns>
    [HttpGet("pending-approvals")]
    [RequirePermission("Expense:Approve")]
    public async Task<ActionResult<List<ExpenseSummaryDto>>> GetPendingApprovals()
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseService.GetPendingApprovalsAsync(currentUserId.Value, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving pending approvals for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, "An unexpected error occurred while retrieving pending approvals");
        }
    }

    #endregion

    #region Payment Operations

    /// <summary>
    /// Record a payment for an expense
    /// </summary>
    /// <param name="paymentDto">Payment details</param>
    /// <returns>Updated expense details</returns>
    [HttpPost("payments")]
    [RequirePermission("Expense:RecordPayment")]
    public async Task<ActionResult<ExpenseResponseDto>> RecordPayment([FromBody] CreateExpensePaymentDto paymentDto)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseService.RecordExpensePaymentAsync(paymentDto, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Payment recorded for expense: {ExpenseId} by user: {UserId}", 
                paymentDto.ExpenseId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording payment for expense: {ExpenseId}", paymentDto.ExpenseId);
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while recording payment"
            });
        }
    }

    #endregion

    #region Statistics and Reports

    /// <summary>
    /// Get expense statistics and analytics
    /// </summary>
    /// <param name="fromDate">Statistics from date</param>
    /// <param name="toDate">Statistics to date</param>
    /// <param name="societyId">Optional society ID filter (admin only)</param>
    /// <returns>Expense statistics</returns>
    [HttpGet("statistics")]
    [RequirePermission("Expense:ViewStats")]
    public async Task<ActionResult<ExpenseResponseDto>> GetExpenseStatistics(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? societyId = null)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseService.GetExpenseStatisticsAsync(societyId, fromDate, toDate, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense statistics");
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving expense statistics"
            });
        }
    }

    /// <summary>
    /// Get overdue expenses for current society
    /// </summary>
    /// <returns>List of overdue expense summaries</returns>
    [HttpGet("overdue")]
    [RequirePermission("Expense:ViewOverdue")]
    public async Task<ActionResult<List<ExpenseSummaryDto>>> GetOverdueExpenses()
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var result = await _expenseService.GetOverdueExpensesAsync(societyScope.Value);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving overdue expenses");
            return StatusCode(500, "An unexpected error occurred while retrieving overdue expenses");
        }
    }

    #endregion

    #region Bulk Operations

    /// <summary>
    /// Perform bulk operations on expenses
    /// </summary>
    /// <param name="bulkDto">Bulk operation details</param>
    /// <returns>Bulk operation results</returns>
    [HttpPost("bulk")]
    [RequirePermission("Expense:BulkUpdate")]
    public async Task<ActionResult<BulkExpenseResponseDto>> BulkOperation([FromBody] BulkExpenseOperationDto bulkDto)
    {
        try
        {
            if (!bulkDto.ExpenseIds.Any())
            {
                return BadRequest(new BulkExpenseResponseDto
                {
                    Success = false,
                    Message = "No expense IDs provided for bulk operation"
                });
            }

            if (bulkDto.ExpenseIds.Count > 100)
            {
                return BadRequest(new BulkExpenseResponseDto
                {
                    Success = false,
                    Message = "Bulk operation limited to 100 expenses per request"
                });
            }

            var validOperations = new[] { "approve", "reject", "delete", "update_status", "update_priority" };
            if (!validOperations.Contains(bulkDto.OperationType.ToLower()))
            {
                return BadRequest(new BulkExpenseResponseDto
                {
                    Success = false,
                    Message = "Invalid operation type. Supported operations: approve, reject, delete, update_status, update_priority"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseService.BulkOperationAsync(bulkDto, currentUserId.Value, societyScope);

            _logger.LogInformation("Bulk expense operation completed by user: {UserId}, Operation: {Operation}, Total: {Total}", 
                currentUserId, bulkDto.OperationType, result.TotalRequested);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk expense operation");
            return StatusCode(500, new BulkExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred during bulk operation"
            });
        }
    }

    #endregion

    #region Integration Operations

    /// <summary>
    /// Post expense to ledger system
    /// </summary>
    /// <param name="expenseId">Expense ID</param>
    /// <returns>Success status</returns>
    [HttpPost("{expenseId:guid}/post-to-ledger")]
    [RequirePermission("Expense:PostToLedger")]
    public async Task<ActionResult> PostExpenseToLedger(Guid expenseId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var success = await _expenseService.PostExpenseToLedgerAsync(expenseId, currentUserId.Value);

            if (!success)
            {
                return BadRequest(new { success = false, message = "Failed to post expense to ledger" });
            }

            _logger.LogInformation("Expense posted to ledger: {ExpenseId} by user: {UserId}", 
                expenseId, currentUserId);

            return Ok(new { success = true, message = "Expense posted to ledger successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error posting expense to ledger: {ExpenseId}", expenseId);
            return StatusCode(500, "An unexpected error occurred while posting expense to ledger");
        }
    }

    /// <summary>
    /// Process recurring expenses for current society
    /// </summary>
    /// <returns>Processing results</returns>
    [HttpPost("process-recurring")]
    [RequirePermission("Expense:ProcessRecurring")]
    public async Task<ActionResult<ExpenseResponseDto>> ProcessRecurringExpenses()
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var result = await _expenseService.ProcessRecurringExpensesAsync(societyScope.Value);

            _logger.LogInformation("Recurring expenses processed for society: {SocietyId} by user: {UserId}", 
                societyScope.Value, GetCurrentUserId());

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing recurring expenses");
            return StatusCode(500, new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while processing recurring expenses"
            });
        }
    }

    #endregion

    #region Utility Endpoints

    /// <summary>
    /// Get expense priority options
    /// </summary>
    /// <returns>List of priority options</returns>
    [HttpGet("priorities")]
    [RequirePermission("Expense:View")]
    public async Task<ActionResult<List<string>>> GetExpensePriorities()
    {
        try
        {
            var priorities = new List<string>
            {
                "Low",
                "Medium",
                "High",
                "Critical"
            };

            return Ok(priorities);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense priorities");
            return StatusCode(500, "An unexpected error occurred while retrieving expense priorities");
        }
    }

    /// <summary>
    /// Get expense status options
    /// </summary>
    /// <returns>List of status options</returns>
    [HttpGet("statuses")]
    [RequirePermission("Expense:View")]
    public async Task<ActionResult<Dictionary<string, List<string>>>> GetExpenseStatuses()
    {
        try
        {
            var statuses = new Dictionary<string, List<string>>
            {
                ["ExpenseStatus"] = new List<string> { "Pending", "Approved", "Rejected", "Paid" },
                ["PaymentStatus"] = new List<string> { "Unpaid", "Partially Paid", "Paid", "Overdue" },
                ["PaymentMethods"] = new List<string> { "Cash", "Cheque", "Online Transfer", "UPI", "Card", "NEFT", "RTGS" }
            };

            return Ok(statuses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense statuses");
            return StatusCode(500, "An unexpected error occurred while retrieving expense statuses");
        }
    }

    #endregion

    #region Private Helper Methods

    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId) ? userId : null;
    }

    private async Task<Guid?> GetSocietyScopeAsync()
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId == null) return null;

        return await _authService.GetUserSocietyScopeAsync(currentUserId.Value);
    }

    #endregion
}