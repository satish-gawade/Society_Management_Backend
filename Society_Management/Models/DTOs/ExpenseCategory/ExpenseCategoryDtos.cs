using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.ExpenseCategory;

#region Request DTOs

/// <summary>
/// DTO for creating a new expense category
/// </summary>
public class CreateExpenseCategoryDto
{
    [Required(ErrorMessage = "Category name is required")]
    [StringLength(100, ErrorMessage = "Category name cannot exceed 100 characters")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Category code is required")]
    [StringLength(20, ErrorMessage = "Category code cannot exceed 20 characters")]
    [RegularExpression(@"^[A-Z0-9_]+$", ErrorMessage = "Category code must contain only uppercase letters, numbers, and underscores")]
    public string CategoryCode { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Category type cannot exceed 50 characters")]
    public string? CategoryType { get; set; }

    [StringLength(20, ErrorMessage = "Accounting code cannot exceed 20 characters")]
    public string? AccountingCode { get; set; }

    [Range(0, 999999.99, ErrorMessage = "Default amount must be between 0 and 999,999.99")]
    public decimal? DefaultAmount { get; set; }

    [Range(0, 999999.99, ErrorMessage = "Minimum amount must be between 0 and 999,999.99")]
    public decimal? MinAmount { get; set; }

    [Range(0, 999999.99, ErrorMessage = "Maximum amount must be between 0 and 999,999.99")]
    public decimal? MaxAmount { get; set; }

    public bool IsActive { get; set; } = true;

    public bool RequiresApproval { get; set; } = false;

    [Range(0, 9999, ErrorMessage = "Display order must be between 0 and 9999")]
    public int DisplayOrder { get; set; } = 0;

    [StringLength(500, ErrorMessage = "Approval workflow cannot exceed 500 characters")]
    public string? ApprovalWorkflow { get; set; }

    [StringLength(1000, ErrorMessage = "Usage guidelines cannot exceed 1000 characters")]
    public string? UsageGuidelines { get; set; }
}

/// <summary>
/// DTO for updating an existing expense category
/// </summary>
public class UpdateExpenseCategoryDto
{
    [Required(ErrorMessage = "Category ID is required")]
    public Guid CategoryId { get; set; }

    [Required(ErrorMessage = "Category name is required")]
    [StringLength(100, ErrorMessage = "Category name cannot exceed 100 characters")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    public string? Description { get; set; }

    [StringLength(50, ErrorMessage = "Category type cannot exceed 50 characters")]
    public string? CategoryType { get; set; }

    [StringLength(20, ErrorMessage = "Accounting code cannot exceed 20 characters")]
    public string? AccountingCode { get; set; }

    [Range(0, 999999.99, ErrorMessage = "Default amount must be between 0 and 999,999.99")]
    public decimal? DefaultAmount { get; set; }

    [Range(0, 999999.99, ErrorMessage = "Minimum amount must be between 0 and 999,999.99")]
    public decimal? MinAmount { get; set; }

    [Range(0, 999999.99, ErrorMessage = "Maximum amount must be between 0 and 999,999.99")]
    public decimal? MaxAmount { get; set; }

    public bool IsActive { get; set; } = true;

    public bool RequiresApproval { get; set; } = false;

    [Range(0, 9999, ErrorMessage = "Display order must be between 0 and 9999")]
    public int DisplayOrder { get; set; } = 0;

    [StringLength(500, ErrorMessage = "Approval workflow cannot exceed 500 characters")]
    public string? ApprovalWorkflow { get; set; }

    [StringLength(1000, ErrorMessage = "Usage guidelines cannot exceed 1000 characters")]
    public string? UsageGuidelines { get; set; }
}

/// <summary>
/// DTO for searching and filtering expense categories
/// </summary>
public class ExpenseCategorySearchDto
{
    public string? SearchTerm { get; set; }

    public string? CategoryType { get; set; }

    public bool? IsActive { get; set; }

    public bool? RequiresApproval { get; set; }

    public bool? IsSystemDefined { get; set; }

    public decimal? MinDefaultAmount { get; set; }

    public decimal? MaxDefaultAmount { get; set; }

    public DateTime? CreatedAfter { get; set; }

    public DateTime? CreatedBefore { get; set; }

    [StringLength(50)]
    public string? SortBy { get; set; } = "DisplayOrder";

    public bool SortDescending { get; set; } = false;

    [Range(1, 1000)]
    public int PageSize { get; set; } = 20;

    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;
}

/// <summary>
/// DTO for bulk operations on expense categories
/// </summary>
public class BulkExpenseCategoryOperationDto
{
    [Required]
    [MinLength(1, ErrorMessage = "At least one category ID is required")]
    public List<Guid> CategoryIds { get; set; } = new();

    [Required(ErrorMessage = "Operation type is required")]
    public string OperationType { get; set; } = string.Empty; // "activate", "deactivate", "delete", "updatetype"

    public string? NewCategoryType { get; set; }

    public bool? NewIsActive { get; set; }

    public bool? NewRequiresApproval { get; set; }

    public string? Reason { get; set; }
}

#endregion

#region Response DTOs

/// <summary>
/// DTO for expense category details
/// </summary>
public class ExpenseCategoryDto
{
    public Guid CategoryId { get; set; }

    public Guid SocietyId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string CategoryCode { get; set; } = string.Empty;

    public string? CategoryType { get; set; }

    public string? AccountingCode { get; set; }

    public decimal? DefaultAmount { get; set; }

    public decimal? MinAmount { get; set; }

    public decimal? MaxAmount { get; set; }

    public bool IsActive { get; set; }

    public bool IsSystemDefined { get; set; }

    public bool RequiresApproval { get; set; }

    public int DisplayOrder { get; set; }

    public string? ApprovalWorkflow { get; set; }

    public string? UsageGuidelines { get; set; }

    public DateTime CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public string? CreatedByName { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public string? UpdatedByName { get; set; }

    public string? SocietyName { get; set; }

    public int UsageCount { get; set; } // Number of ledger entries using this category

    public decimal TotalAmount { get; set; } // Total amount of expenses in this category
}

/// <summary>
/// DTO for expense category summary information
/// </summary>
public class ExpenseCategorySummaryDto
{
    public Guid CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string CategoryCode { get; set; } = string.Empty;

    public string? CategoryType { get; set; }

    public decimal? DefaultAmount { get; set; }

    public bool IsActive { get; set; }

    public bool IsSystemDefined { get; set; }

    public bool RequiresApproval { get; set; }

    public int DisplayOrder { get; set; }

    public int UsageCount { get; set; }

    public decimal TotalAmount { get; set; }
}

/// <summary>
/// DTO for expense category response operations
/// </summary>
public class ExpenseCategoryResponseDto
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public ExpenseCategoryDto? Category { get; set; }

    public List<ExpenseCategoryDto>? Categories { get; set; }

    public List<ExpenseCategorySummaryDto>? CategorySummaries { get; set; }

    public int TotalCount { get; set; }

    public int PageNumber { get; set; }

    public int PageSize { get; set; }

    public int TotalPages { get; set; }

    public bool HasNextPage { get; set; }

    public bool HasPreviousPage { get; set; }
}

/// <summary>
/// DTO for bulk operation results
/// </summary>
public class BulkExpenseCategoryResponseDto
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public int TotalRequested { get; set; }

    public int ProcessedSuccessfully { get; set; }

    public int Failed { get; set; }

    public List<BulkOperationResultDto> Results { get; set; } = new();

    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// DTO for individual bulk operation result
/// </summary>
public class BulkOperationResultDto
{
    public Guid CategoryId { get; set; }

    public bool Success { get; set; }

    public string? ErrorMessage { get; set; }

    public string? CategoryName { get; set; }
}

/// <summary>
/// DTO for expense category statistics
/// </summary>
public class ExpenseCategoryStatsDto
{
    public int TotalCategories { get; set; }

    public int ActiveCategories { get; set; }

    public int InactiveCategories { get; set; }

    public int SystemDefinedCategories { get; set; }

    public int CustomCategories { get; set; }

    public int CategoriesRequiringApproval { get; set; }

    public List<CategoryUsageDto> TopUsedCategories { get; set; } = new();

    public List<CategoryTypeStatsDto> CategoryTypeBreakdown { get; set; } = new();

    public decimal TotalExpenseAmount { get; set; }

    public DateTime? LastCategoryCreated { get; set; }

    public DateTime? LastCategoryUpdated { get; set; }
}

/// <summary>
/// DTO for category usage statistics
/// </summary>
public class CategoryUsageDto
{
    public Guid CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public string CategoryCode { get; set; } = string.Empty;

    public int UsageCount { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal AverageAmount { get; set; }

    public DateTime? LastUsed { get; set; }
}

/// <summary>
/// DTO for category type statistics
/// </summary>
public class CategoryTypeStatsDto
{
    public string? CategoryType { get; set; }

    public int Count { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal AverageAmount { get; set; }

    public int UsageCount { get; set; }
}

/// <summary>
/// DTO for expense category validation
/// </summary>
public class ExpenseCategoryValidationDto
{
    public bool IsValid { get; set; }

    public List<string> ValidationErrors { get; set; } = new();

    public List<string> Warnings { get; set; } = new();

    public bool CodeExists { get; set; }

    public bool NameExists { get; set; }

    public bool AmountRangeValid { get; set; }

    public bool CanDelete { get; set; }

    public int UsageCount { get; set; }

    public string? SuggestedCategoryCode { get; set; }
}

#endregion