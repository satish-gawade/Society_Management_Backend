using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Services;
using Society_Management.Models.DTOs.ExpenseCategory;
using Society_Management.Authorization.Attributes;
using Society_Management.Authorization.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for managing expense categories with CRUD operations and standardization
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExpenseCategoriesController : ControllerBase
{
    private readonly IExpenseCategoryService _expenseCategoryService;
    private readonly ISocietyAuthorizationService _authService;
    private readonly ILogger<ExpenseCategoriesController> _logger;

    public ExpenseCategoriesController(
        IExpenseCategoryService expenseCategoryService,
        ISocietyAuthorizationService authService,
        ILogger<ExpenseCategoriesController> logger)
    {
        _expenseCategoryService = expenseCategoryService;
        _authService = authService;
        _logger = logger;
    }

    #region CRUD Operations

    /// <summary>
    /// Create a new expense category
    /// </summary>
    /// <param name="createDto">Expense category creation details</param>
    /// <returns>Created expense category details</returns>
    [HttpPost]
    [RequirePermission("ExpenseCategory:Create")]
    public async Task<ActionResult<ExpenseCategoryResponseDto>> CreateCategory([FromBody] CreateExpenseCategoryDto createDto)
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

            var result = await _expenseCategoryService.CreateCategoryAsync(createDto, societyScope.Value, currentUserId.Value);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Expense category created by user: {UserId} for society: {SocietyId}", 
                currentUserId, societyScope);

            return CreatedAtAction(
                nameof(GetCategory),
                new { categoryId = result.Category!.CategoryId },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating expense category");
            return StatusCode(500, new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while creating expense category"
            });
        }
    }

    /// <summary>
    /// Get a specific expense category by ID
    /// </summary>
    /// <param name="categoryId">Expense category ID</param>
    /// <returns>Expense category details</returns>
    [HttpGet("{categoryId:guid}")]
    [RequirePermission("ExpenseCategory:View")]
    public async Task<ActionResult<ExpenseCategoryResponseDto>> GetCategory(Guid categoryId)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseCategoryService.GetCategoryAsync(categoryId, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense category: {CategoryId}", categoryId);
            return StatusCode(500, new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving expense category"
            });
        }
    }

    /// <summary>
    /// Update an existing expense category
    /// </summary>
    /// <param name="categoryId">Expense category ID</param>
    /// <param name="updateDto">Updated expense category details</param>
    /// <returns>Updated expense category details</returns>
    [HttpPut("{categoryId:guid}")]
    [RequirePermission("ExpenseCategory:Update")]
    public async Task<ActionResult<ExpenseCategoryResponseDto>> UpdateCategory(Guid categoryId, [FromBody] UpdateExpenseCategoryDto updateDto)
    {
        try
        {
            if (categoryId != updateDto.CategoryId)
            {
                return BadRequest(new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Category ID in URL does not match the ID in request body"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseCategoryService.UpdateCategoryAsync(updateDto, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Expense category updated: {CategoryId} by user: {UserId}", 
                categoryId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating expense category: {CategoryId}", categoryId);
            return StatusCode(500, new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating expense category"
            });
        }
    }

    /// <summary>
    /// Delete an expense category
    /// </summary>
    /// <param name="categoryId">Expense category ID</param>
    /// <returns>Deletion result</returns>
    [HttpDelete("{categoryId:guid}")]
    [RequirePermission("ExpenseCategory:Delete")]
    public async Task<ActionResult<ExpenseCategoryResponseDto>> DeleteCategory(Guid categoryId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseCategoryService.DeleteCategoryAsync(categoryId, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Expense category deleted: {CategoryId} by user: {UserId}", 
                categoryId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting expense category: {CategoryId}", categoryId);
            return StatusCode(500, new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while deleting expense category"
            });
        }
    }

    #endregion

    #region Search and Listing

    /// <summary>
    /// Search expense categories with filtering and pagination
    /// </summary>
    /// <param name="searchDto">Search and filter criteria</param>
    /// <returns>Filtered list of expense categories</returns>
    [HttpPost("search")]
    [RequirePermission("ExpenseCategory:View")]
    public async Task<ActionResult<ExpenseCategoryResponseDto>> SearchCategories([FromBody] ExpenseCategorySearchDto searchDto)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseCategoryService.SearchCategoriesAsync(searchDto, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching expense categories");
            return StatusCode(500, new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while searching expense categories"
            });
        }
    }

    /// <summary>
    /// Get all expense categories for current user's society
    /// </summary>
    /// <param name="includeInactive">Include inactive categories</param>
    /// <returns>List of society expense categories</returns>
    [HttpGet]
    [RequirePermission("ExpenseCategory:View")]
    public async Task<ActionResult<ExpenseCategoryResponseDto>> GetSocietyCategories([FromQuery] bool includeInactive = false)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var result = await _expenseCategoryService.GetSocietyCategoriesAsync(societyScope.Value, includeInactive, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving society expense categories");
            return StatusCode(500, new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving society expense categories"
            });
        }
    }

    /// <summary>
    /// Get active expense categories for dropdown/selection purposes
    /// </summary>
    /// <returns>List of active expense category summaries</returns>
    [HttpGet("active")]
    [RequirePermission("ExpenseCategory:View")]
    public async Task<ActionResult<List<ExpenseCategorySummaryDto>>> GetActiveCategories()
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var categories = await _expenseCategoryService.GetActiveCategoriesForSocietyAsync(societyScope.Value);

            return Ok(categories);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active expense categories");
            return StatusCode(500, "An unexpected error occurred while retrieving active expense categories");
        }
    }

    /// <summary>
    /// Get expense categories for a specific society (admin only)
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="includeInactive">Include inactive categories</param>
    /// <returns>List of society expense categories</returns>
    [HttpGet("society/{societyId:guid}")]
    [RequirePermission("ExpenseCategory:ViewAll")]
    public async Task<ActionResult<ExpenseCategoryResponseDto>> GetCategoriesForSociety(Guid societyId, [FromQuery] bool includeInactive = false)
    {
        try
        {
            var result = await _expenseCategoryService.GetSocietyCategoriesAsync(societyId, includeInactive);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense categories for society: {SocietyId}", societyId);
            return StatusCode(500, new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving expense categories"
            });
        }
    }

    #endregion

    #region Bulk Operations

    /// <summary>
    /// Perform bulk operations on expense categories
    /// </summary>
    /// <param name="bulkDto">Bulk operation details</param>
    /// <returns>Bulk operation results</returns>
    [HttpPost("bulk")]
    [RequirePermission("ExpenseCategory:BulkUpdate")]
    public async Task<ActionResult<BulkExpenseCategoryResponseDto>> BulkOperation([FromBody] BulkExpenseCategoryOperationDto bulkDto)
    {
        try
        {
            if (!bulkDto.CategoryIds.Any())
            {
                return BadRequest(new BulkExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "No category IDs provided for bulk operation"
                });
            }

            if (bulkDto.CategoryIds.Count > 50)
            {
                return BadRequest(new BulkExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Bulk operation limited to 50 categories per request"
                });
            }

            var validOperations = new[] { "activate", "deactivate", "delete", "updatetype" };
            if (!validOperations.Contains(bulkDto.OperationType.ToLower()))
            {
                return BadRequest(new BulkExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Invalid operation type. Supported operations: activate, deactivate, delete, updatetype"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseCategoryService.BulkOperationAsync(bulkDto, currentUserId.Value, societyScope);

            _logger.LogInformation("Bulk expense category operation completed by user: {UserId}, Operation: {Operation}, Total: {Total}", 
                currentUserId, bulkDto.OperationType, result.TotalRequested);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk expense category operation");
            return StatusCode(500, new BulkExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred during bulk operation"
            });
        }
    }

    /// <summary>
    /// Toggle expense category status (active/inactive)
    /// </summary>
    /// <param name="categoryId">Expense category ID</param>
    /// <returns>Updated category status</returns>
    [HttpPost("{categoryId:guid}/toggle-status")]
    [RequirePermission("ExpenseCategory:Update")]
    public async Task<ActionResult<ExpenseCategoryResponseDto>> ToggleCategoryStatus(Guid categoryId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseCategoryService.ToggleCategoryStatusAsync(categoryId, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Expense category status toggled: {CategoryId} by user: {UserId}", 
                categoryId, currentUserId);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling expense category status: {CategoryId}", categoryId);
            return StatusCode(500, new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating category status"
            });
        }
    }

    /// <summary>
    /// Reorder expense categories display order
    /// </summary>
    /// <param name="reorderDto">Reorder data with category IDs and new display orders</param>
    /// <returns>Reorder operation result</returns>
    [HttpPost("reorder")]
    [RequirePermission("ExpenseCategory:Update")]
    public async Task<ActionResult<ExpenseCategoryResponseDto>> ReorderCategories([FromBody] List<CategoryReorderDto> reorderDto)
    {
        try
        {
            if (!reorderDto.Any())
            {
                return BadRequest(new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "No reorder data provided"
                });
            }

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized("User ID not found");
            }

            var reorderData = reorderDto.Select(r => (r.CategoryId, r.DisplayOrder)).ToList();
            var societyScope = await GetSocietyScopeAsync();
            var result = await _expenseCategoryService.ReorderCategoriesAsync(reorderData, currentUserId.Value, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Expense categories reordered by user: {UserId}, Count: {Count}", 
                currentUserId, reorderDto.Count);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reordering expense categories");
            return StatusCode(500, new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while reordering categories"
            });
        }
    }

    #endregion

    #region Validation and Statistics

    /// <summary>
    /// Validate expense category data before creation
    /// </summary>
    /// <param name="createDto">Category data to validate</param>
    /// <returns>Validation results</returns>
    [HttpPost("validate")]
    [RequirePermission("ExpenseCategory:Create")]
    public async Task<ActionResult<ExpenseCategoryValidationDto>> ValidateCategory([FromBody] CreateExpenseCategoryDto createDto)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var validation = await _expenseCategoryService.ValidateCategoryAsync(createDto, societyScope.Value);

            return Ok(validation);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating expense category");
            return StatusCode(500, new ExpenseCategoryValidationDto
            {
                IsValid = false,
                ValidationErrors = new List<string> { "Validation failed due to system error" }
            });
        }
    }

    /// <summary>
    /// Validate expense category data before update
    /// </summary>
    /// <param name="updateDto">Category data to validate</param>
    /// <returns>Validation results</returns>
    [HttpPost("validate-update")]
    [RequirePermission("ExpenseCategory:Update")]
    public async Task<ActionResult<ExpenseCategoryValidationDto>> ValidateCategoryUpdate([FromBody] UpdateExpenseCategoryDto updateDto)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var validation = await _expenseCategoryService.ValidateCategoryUpdateAsync(updateDto, societyScope);

            return Ok(validation);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating expense category update");
            return StatusCode(500, new ExpenseCategoryValidationDto
            {
                IsValid = false,
                ValidationErrors = new List<string> { "Validation failed due to system error" }
            });
        }
    }

    /// <summary>
    /// Check if category code is unique within society
    /// </summary>
    /// <param name="categoryCode">Category code to check</param>
    /// <param name="excludeCategoryId">Category ID to exclude from check (for updates)</param>
    /// <returns>True if unique, false if exists</returns>
    [HttpGet("check-code/{categoryCode}")]
    [RequirePermission("ExpenseCategory:View")]
    public async Task<ActionResult<bool>> CheckCategoryCodeUnique(string categoryCode, [FromQuery] Guid? excludeCategoryId = null)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var isUnique = await _expenseCategoryService.IsCategoryCodeUniqueAsync(categoryCode, societyScope.Value, excludeCategoryId);

            return Ok(isUnique);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking category code uniqueness");
            return StatusCode(500, "An unexpected error occurred while checking category code");
        }
    }

    /// <summary>
    /// Check if category name is unique within society
    /// </summary>
    /// <param name="categoryName">Category name to check</param>
    /// <param name="excludeCategoryId">Category ID to exclude from check (for updates)</param>
    /// <returns>True if unique, false if exists</returns>
    [HttpGet("check-name/{categoryName}")]
    [RequirePermission("ExpenseCategory:View")]
    public async Task<ActionResult<bool>> CheckCategoryNameUnique(string categoryName, [FromQuery] Guid? excludeCategoryId = null)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var isUnique = await _expenseCategoryService.IsCategoryNameUniqueAsync(categoryName, societyScope.Value, excludeCategoryId);

            return Ok(isUnique);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking category name uniqueness");
            return StatusCode(500, "An unexpected error occurred while checking category name");
        }
    }

    /// <summary>
    /// Check if expense category can be deleted
    /// </summary>
    /// <param name="categoryId">Category ID to check</param>
    /// <returns>True if can be deleted, false if in use</returns>
    [HttpGet("{categoryId:guid}/can-delete")]
    [RequirePermission("ExpenseCategory:Delete")]
    public async Task<ActionResult<bool>> CanDeleteCategory(Guid categoryId)
    {
        try
        {
            var canDelete = await _expenseCategoryService.CanDeleteCategoryAsync(categoryId);

            return Ok(canDelete);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if category can be deleted: {CategoryId}", categoryId);
            return StatusCode(500, "An unexpected error occurred while checking category deletion eligibility");
        }
    }

    /// <summary>
    /// Get expense category statistics
    /// </summary>
    /// <param name="societyId">Optional society ID filter (admin only)</param>
    /// <returns>Category statistics and metrics</returns>
    [HttpGet("statistics")]
    [RequirePermission("ExpenseCategory:ViewStats")]
    public async Task<ActionResult<ExpenseCategoryStatsDto>> GetCategoryStatistics([FromQuery] Guid? societyId = null)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            var stats = await _expenseCategoryService.GetCategoryStatsAsync(societyId, societyScope);

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense category statistics");
            return StatusCode(500, "An unexpected error occurred while retrieving category statistics");
        }
    }

    #endregion

    #region Utility Endpoints

    /// <summary>
    /// Get category types used in the system
    /// </summary>
    /// <returns>List of distinct category types</returns>
    [HttpGet("types")]
    [RequirePermission("ExpenseCategory:View")]
    public async Task<ActionResult<List<string>>> GetCategoryTypes()
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            
            // For now, return predefined types. Could be made dynamic based on existing data
            var categoryTypes = new List<string>
            {
                "Administrative",
                "Maintenance",
                "Utility", 
                "Security",
                "Cleaning",
                "Landscaping",
                "Insurance",
                "Legal",
                "Emergency",
                "Capital Expenditure",
                "Repairs",
                "Supplies",
                "Services",
                "Equipment",
                "Other"
            };

            return Ok(categoryTypes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving category types");
            return StatusCode(500, "An unexpected error occurred while retrieving category types");
        }
    }

    /// <summary>
    /// Export expense categories to CSV
    /// </summary>
    /// <param name="includeInactive">Include inactive categories in export</param>
    /// <returns>CSV file download</returns>
    [HttpGet("export")]
    [RequirePermission("ExpenseCategory:Export")]
    public async Task<ActionResult> ExportCategories([FromQuery] bool includeInactive = false)
    {
        try
        {
            var societyScope = await GetSocietyScopeAsync();
            if (societyScope == null)
            {
                return Unauthorized("Society scope not found");
            }

            var result = await _expenseCategoryService.GetSocietyCategoriesAsync(societyScope.Value, includeInactive, societyScope);

            if (!result.Success || result.Categories == null)
            {
                return BadRequest("Failed to retrieve categories for export");
            }

            var csv = GenerateCsvContent(result.Categories);
            var fileName = $"expense_categories_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";

            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting expense categories");
            return StatusCode(500, "An unexpected error occurred while exporting categories");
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

    private static string GenerateCsvContent(List<ExpenseCategoryDto> categories)
    {
        var csv = new System.Text.StringBuilder();
        
        // Add header
        csv.AppendLine("CategoryId,Name,CategoryCode,CategoryType,AccountingCode,DefaultAmount,MinAmount,MaxAmount,IsActive,IsSystemDefined,RequiresApproval,DisplayOrder,UsageCount,TotalAmount,CreatedAt,CreatedByName");

        // Add data rows
        foreach (var category in categories)
        {
            csv.AppendLine($"\"{category.CategoryId}\"," +
                          $"\"{category.Name}\"," +
                          $"\"{category.CategoryCode}\"," +
                          $"\"{category.CategoryType}\"," +
                          $"\"{category.AccountingCode}\"," +
                          $"{category.DefaultAmount}," +
                          $"{category.MinAmount}," +
                          $"{category.MaxAmount}," +
                          $"{category.IsActive}," +
                          $"{category.IsSystemDefined}," +
                          $"{category.RequiresApproval}," +
                          $"{category.DisplayOrder}," +
                          $"{category.UsageCount}," +
                          $"{category.TotalAmount}," +
                          $"\"{category.CreatedAt:yyyy-MM-dd HH:mm:ss}\"," +
                          $"\"{category.CreatedByName}\"");
        }

        return csv.ToString();
    }

    #endregion
}

/// <summary>
/// DTO for category reorder operations
/// </summary>
public class CategoryReorderDto
{
    public Guid CategoryId { get; set; }
    public int DisplayOrder { get; set; }
}