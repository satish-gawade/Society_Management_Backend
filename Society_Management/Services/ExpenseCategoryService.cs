using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.ExpenseCategory;
using System.Text.RegularExpressions;

namespace Society_Management.Services;

/// <summary>
/// Service for managing expense categories with CRUD operations and business logic
/// </summary>
public interface IExpenseCategoryService
{
    Task<ExpenseCategoryResponseDto> CreateCategoryAsync(CreateExpenseCategoryDto createDto, Guid societyId, Guid currentUserId);
    Task<ExpenseCategoryResponseDto> GetCategoryAsync(Guid categoryId, Guid? societyScope = null);
    Task<ExpenseCategoryResponseDto> UpdateCategoryAsync(UpdateExpenseCategoryDto updateDto, Guid currentUserId, Guid? societyScope = null);
    Task<ExpenseCategoryResponseDto> DeleteCategoryAsync(Guid categoryId, Guid currentUserId, Guid? societyScope = null);
    Task<ExpenseCategoryResponseDto> SearchCategoriesAsync(ExpenseCategorySearchDto searchDto, Guid? societyScope = null);
    Task<ExpenseCategoryResponseDto> GetSocietyCategoriesAsync(Guid societyId, bool includeInactive = false, Guid? societyScope = null);
    Task<BulkExpenseCategoryResponseDto> BulkOperationAsync(BulkExpenseCategoryOperationDto bulkDto, Guid currentUserId, Guid? societyScope = null);
    Task<ExpenseCategoryValidationDto> ValidateCategoryAsync(CreateExpenseCategoryDto createDto, Guid societyId);
    Task<ExpenseCategoryValidationDto> ValidateCategoryUpdateAsync(UpdateExpenseCategoryDto updateDto, Guid? societyScope = null);
    Task<ExpenseCategoryStatsDto> GetCategoryStatsAsync(Guid? societyId = null, Guid? societyScope = null);
    Task<List<ExpenseCategorySummaryDto>> GetActiveCategoriesForSocietyAsync(Guid societyId);
    Task<bool> IsCategoryCodeUniqueAsync(string categoryCode, Guid societyId, Guid? excludeCategoryId = null);
    Task<bool> IsCategoryNameUniqueAsync(string categoryName, Guid societyId, Guid? excludeCategoryId = null);
    Task<bool> CanDeleteCategoryAsync(Guid categoryId);
    Task<ExpenseCategoryResponseDto> ToggleCategoryStatusAsync(Guid categoryId, Guid currentUserId, Guid? societyScope = null);
    Task<ExpenseCategoryResponseDto> ReorderCategoriesAsync(List<(Guid CategoryId, int DisplayOrder)> reorderData, Guid currentUserId, Guid? societyScope = null);
}

public class ExpenseCategoryService : IExpenseCategoryService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<ExpenseCategoryService> _logger;

    public ExpenseCategoryService(
        SocietyManagementDbContext context,
        ILogger<ExpenseCategoryService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ExpenseCategoryResponseDto> CreateCategoryAsync(CreateExpenseCategoryDto createDto, Guid societyId, Guid currentUserId)
    {
        try
        {
            // Validate input
            var validation = await ValidateCategoryAsync(createDto, societyId);
            if (!validation.IsValid)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = string.Join("; ", validation.ValidationErrors)
                };
            }

            // Validate amount range
            if (createDto.MinAmount.HasValue && createDto.MaxAmount.HasValue && 
                createDto.MinAmount.Value > createDto.MaxAmount.Value)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Minimum amount cannot be greater than maximum amount"
                };
            }

            if (createDto.DefaultAmount.HasValue)
            {
                if (createDto.MinAmount.HasValue && createDto.DefaultAmount.Value < createDto.MinAmount.Value)
                {
                    return new ExpenseCategoryResponseDto
                    {
                        Success = false,
                        Message = "Default amount cannot be less than minimum amount"
                    };
                }

                if (createDto.MaxAmount.HasValue && createDto.DefaultAmount.Value > createDto.MaxAmount.Value)
                {
                    return new ExpenseCategoryResponseDto
                    {
                        Success = false,
                        Message = "Default amount cannot be greater than maximum amount"
                    };
                }
            }

            var category = new ExpenseCategory
            {
                CategoryId = Guid.NewGuid(),
                SocietyId = societyId,
                Name = createDto.Name.Trim(),
                Description = createDto.Description?.Trim(),
                CategoryCode = createDto.CategoryCode.ToUpperInvariant().Trim(),
                CategoryType = createDto.CategoryType?.Trim(),
                AccountingCode = createDto.AccountingCode?.Trim(),
                DefaultAmount = createDto.DefaultAmount,
                MinAmount = createDto.MinAmount,
                MaxAmount = createDto.MaxAmount,
                IsActive = createDto.IsActive,
                RequiresApproval = createDto.RequiresApproval,
                DisplayOrder = createDto.DisplayOrder,
                ApprovalWorkflow = createDto.ApprovalWorkflow?.Trim(),
                UsageGuidelines = createDto.UsageGuidelines?.Trim(),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId
            };

            _context.ExpenseCategories.Add(category);
            await _context.SaveChangesAsync();

            var categoryDto = await GetCategoryDtoAsync(category.CategoryId);

            _logger.LogInformation("Expense category created: {CategoryId} by user: {UserId}", 
                category.CategoryId, currentUserId);

            return new ExpenseCategoryResponseDto
            {
                Success = true,
                Message = "Expense category created successfully",
                Category = categoryDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating expense category for society: {SocietyId}", societyId);
            return new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while creating the expense category"
            };
        }
    }

    public async Task<ExpenseCategoryResponseDto> GetCategoryAsync(Guid categoryId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.ExpenseCategories
                .Include(c => c.Society)
                .Include(c => c.CreatedByUser)
                .Include(c => c.UpdatedByUser)
                .Where(c => c.CategoryId == categoryId);

            if (societyScope.HasValue)
            {
                query = query.Where(c => c.SocietyId == societyScope.Value);
            }

            var category = await query.FirstOrDefaultAsync();

            if (category == null)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Expense category not found"
                };
            }

            var categoryDto = await GetCategoryDtoAsync(categoryId);

            return new ExpenseCategoryResponseDto
            {
                Success = true,
                Message = "Expense category retrieved successfully",
                Category = categoryDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense category: {CategoryId}", categoryId);
            return new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving the expense category"
            };
        }
    }

    public async Task<ExpenseCategoryResponseDto> UpdateCategoryAsync(UpdateExpenseCategoryDto updateDto, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var validation = await ValidateCategoryUpdateAsync(updateDto, societyScope);
            if (!validation.IsValid)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = string.Join("; ", validation.ValidationErrors)
                };
            }

            var query = _context.ExpenseCategories.Where(c => c.CategoryId == updateDto.CategoryId);

            if (societyScope.HasValue)
            {
                query = query.Where(c => c.SocietyId == societyScope.Value);
            }

            var category = await query.FirstOrDefaultAsync();

            if (category == null)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Expense category not found"
                };
            }

            if (category.IsSystemDefined)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Cannot update system-defined expense category"
                };
            }

            // Validate amount range
            if (updateDto.MinAmount.HasValue && updateDto.MaxAmount.HasValue && 
                updateDto.MinAmount.Value > updateDto.MaxAmount.Value)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Minimum amount cannot be greater than maximum amount"
                };
            }

            category.Name = updateDto.Name.Trim();
            category.Description = updateDto.Description?.Trim();
            category.CategoryType = updateDto.CategoryType?.Trim();
            category.AccountingCode = updateDto.AccountingCode?.Trim();
            category.DefaultAmount = updateDto.DefaultAmount;
            category.MinAmount = updateDto.MinAmount;
            category.MaxAmount = updateDto.MaxAmount;
            category.IsActive = updateDto.IsActive;
            category.RequiresApproval = updateDto.RequiresApproval;
            category.DisplayOrder = updateDto.DisplayOrder;
            category.ApprovalWorkflow = updateDto.ApprovalWorkflow?.Trim();
            category.UsageGuidelines = updateDto.UsageGuidelines?.Trim();
            category.UpdatedAt = DateTime.UtcNow;
            category.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            var categoryDto = await GetCategoryDtoAsync(category.CategoryId);

            _logger.LogInformation("Expense category updated: {CategoryId} by user: {UserId}", 
                category.CategoryId, currentUserId);

            return new ExpenseCategoryResponseDto
            {
                Success = true,
                Message = "Expense category updated successfully",
                Category = categoryDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating expense category: {CategoryId}", updateDto.CategoryId);
            return new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating the expense category"
            };
        }
    }

    public async Task<ExpenseCategoryResponseDto> DeleteCategoryAsync(Guid categoryId, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.ExpenseCategories.Where(c => c.CategoryId == categoryId);

            if (societyScope.HasValue)
            {
                query = query.Where(c => c.SocietyId == societyScope.Value);
            }

            var category = await query.FirstOrDefaultAsync();

            if (category == null)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Expense category not found"
                };
            }

            if (category.IsSystemDefined)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Cannot delete system-defined expense category"
                };
            }

            // Check if category is in use
            var canDelete = await CanDeleteCategoryAsync(categoryId);
            if (!canDelete)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Cannot delete expense category as it is being used in ledger entries"
                };
            }

            _context.ExpenseCategories.Remove(category);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Expense category deleted: {CategoryId} by user: {UserId}", 
                categoryId, currentUserId);

            return new ExpenseCategoryResponseDto
            {
                Success = true,
                Message = "Expense category deleted successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting expense category: {CategoryId}", categoryId);
            return new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while deleting the expense category"
            };
        }
    }

    public async Task<ExpenseCategoryResponseDto> SearchCategoriesAsync(ExpenseCategorySearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.ExpenseCategories
                .Include(c => c.Society)
                .Include(c => c.CreatedByUser)
                .Include(c => c.UpdatedByUser)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(c => c.SocietyId == societyScope.Value);
            }

            // Apply filters
            if (!string.IsNullOrWhiteSpace(searchDto.SearchTerm))
            {
                var searchTerm = searchDto.SearchTerm.ToLower();
                query = query.Where(c => 
                    c.Name.ToLower().Contains(searchTerm) ||
                    c.CategoryCode.ToLower().Contains(searchTerm) ||
                    (c.Description != null && c.Description.ToLower().Contains(searchTerm)));
            }

            if (!string.IsNullOrWhiteSpace(searchDto.CategoryType))
            {
                query = query.Where(c => c.CategoryType == searchDto.CategoryType);
            }

            if (searchDto.IsActive.HasValue)
            {
                query = query.Where(c => c.IsActive == searchDto.IsActive.Value);
            }

            if (searchDto.RequiresApproval.HasValue)
            {
                query = query.Where(c => c.RequiresApproval == searchDto.RequiresApproval.Value);
            }

            if (searchDto.IsSystemDefined.HasValue)
            {
                query = query.Where(c => c.IsSystemDefined == searchDto.IsSystemDefined.Value);
            }

            if (searchDto.MinDefaultAmount.HasValue)
            {
                query = query.Where(c => c.DefaultAmount >= searchDto.MinDefaultAmount.Value);
            }

            if (searchDto.MaxDefaultAmount.HasValue)
            {
                query = query.Where(c => c.DefaultAmount <= searchDto.MaxDefaultAmount.Value);
            }

            if (searchDto.CreatedAfter.HasValue)
            {
                query = query.Where(c => c.CreatedAt >= searchDto.CreatedAfter.Value);
            }

            if (searchDto.CreatedBefore.HasValue)
            {
                query = query.Where(c => c.CreatedAt <= searchDto.CreatedBefore.Value);
            }

            // Apply sorting
            query = searchDto.SortBy?.ToLower() switch
            {
                "name" => searchDto.SortDescending 
                    ? query.OrderByDescending(c => c.Name)
                    : query.OrderBy(c => c.Name),
                "categorycode" => searchDto.SortDescending 
                    ? query.OrderByDescending(c => c.CategoryCode)
                    : query.OrderBy(c => c.CategoryCode),
                "categorytype" => searchDto.SortDescending 
                    ? query.OrderByDescending(c => c.CategoryType)
                    : query.OrderBy(c => c.CategoryType),
                "createdat" => searchDto.SortDescending 
                    ? query.OrderByDescending(c => c.CreatedAt)
                    : query.OrderBy(c => c.CreatedAt),
                "defaultamount" => searchDto.SortDescending 
                    ? query.OrderByDescending(c => c.DefaultAmount)
                    : query.OrderBy(c => c.DefaultAmount),
                _ => searchDto.SortDescending 
                    ? query.OrderByDescending(c => c.DisplayOrder)
                    : query.OrderBy(c => c.DisplayOrder)
            };

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)searchDto.PageSize);

            var categories = await query
                .Skip((searchDto.PageNumber - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var categoryDtos = new List<ExpenseCategoryDto>();
            foreach (var category in categories)
            {
                var dto = await GetCategoryDtoAsync(category.CategoryId);
                if (dto != null)
                {
                    categoryDtos.Add(dto);
                }
            }

            return new ExpenseCategoryResponseDto
            {
                Success = true,
                Message = "Expense categories retrieved successfully",
                Categories = categoryDtos,
                TotalCount = totalCount,
                PageNumber = searchDto.PageNumber,
                PageSize = searchDto.PageSize,
                TotalPages = totalPages,
                HasNextPage = searchDto.PageNumber < totalPages,
                HasPreviousPage = searchDto.PageNumber > 1
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching expense categories");
            return new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while searching expense categories"
            };
        }
    }

    public async Task<ExpenseCategoryResponseDto> GetSocietyCategoriesAsync(Guid societyId, bool includeInactive = false, Guid? societyScope = null)
    {
        try
        {
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Access denied to society expense categories"
                };
            }

            var query = _context.ExpenseCategories
                .Include(c => c.Society)
                .Include(c => c.CreatedByUser)
                .Include(c => c.UpdatedByUser)
                .Where(c => c.SocietyId == societyId);

            if (!includeInactive)
            {
                query = query.Where(c => c.IsActive);
            }

            var categories = await query
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();

            var categoryDtos = new List<ExpenseCategoryDto>();
            foreach (var category in categories)
            {
                var dto = await GetCategoryDtoAsync(category.CategoryId);
                if (dto != null)
                {
                    categoryDtos.Add(dto);
                }
            }

            return new ExpenseCategoryResponseDto
            {
                Success = true,
                Message = "Society expense categories retrieved successfully",
                Categories = categoryDtos,
                TotalCount = categoryDtos.Count
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving society expense categories: {SocietyId}", societyId);
            return new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving society expense categories"
            };
        }
    }

    public async Task<BulkExpenseCategoryResponseDto> BulkOperationAsync(BulkExpenseCategoryOperationDto bulkDto, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var results = new List<BulkOperationResultDto>();
            var successCount = 0;
            var errors = new List<string>();

            foreach (var categoryId in bulkDto.CategoryIds)
            {
                try
                {
                    var query = _context.ExpenseCategories.Where(c => c.CategoryId == categoryId);

                    if (societyScope.HasValue)
                    {
                        query = query.Where(c => c.SocietyId == societyScope.Value);
                    }

                    var category = await query.FirstOrDefaultAsync();

                    if (category == null)
                    {
                        results.Add(new BulkOperationResultDto
                        {
                            CategoryId = categoryId,
                            Success = false,
                            ErrorMessage = "Category not found"
                        });
                        continue;
                    }

                    if (category.IsSystemDefined && (bulkDto.OperationType == "delete" || bulkDto.OperationType == "deactivate"))
                    {
                        results.Add(new BulkOperationResultDto
                        {
                            CategoryId = categoryId,
                            Success = false,
                            ErrorMessage = "Cannot modify system-defined category",
                            CategoryName = category.Name
                        });
                        continue;
                    }

                    var success = bulkDto.OperationType.ToLower() switch
                    {
                        "activate" => await HandleActivateCategory(category, currentUserId),
                        "deactivate" => await HandleDeactivateCategory(category, currentUserId),
                        "delete" => await HandleDeleteCategory(category, currentUserId),
                        "updatetype" => await HandleUpdateCategoryType(category, bulkDto.NewCategoryType, currentUserId),
                        _ => false
                    };

                    results.Add(new BulkOperationResultDto
                    {
                        CategoryId = categoryId,
                        Success = success,
                        ErrorMessage = success ? null : $"Failed to {bulkDto.OperationType} category",
                        CategoryName = category.Name
                    });

                    if (success) successCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in bulk operation for category: {CategoryId}", categoryId);
                    results.Add(new BulkOperationResultDto
                    {
                        CategoryId = categoryId,
                        Success = false,
                        ErrorMessage = "Unexpected error occurred"
                    });
                    errors.Add($"Category {categoryId}: {ex.Message}");
                }
            }

            await _context.SaveChangesAsync();

            return new BulkExpenseCategoryResponseDto
            {
                Success = successCount > 0,
                Message = $"Bulk operation completed. {successCount} out of {bulkDto.CategoryIds.Count} categories processed successfully",
                TotalRequested = bulkDto.CategoryIds.Count,
                ProcessedSuccessfully = successCount,
                Failed = bulkDto.CategoryIds.Count - successCount,
                Results = results,
                Errors = errors
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk expense category operation");
            return new BulkExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred during bulk operation"
            };
        }
    }

    public async Task<ExpenseCategoryValidationDto> ValidateCategoryAsync(CreateExpenseCategoryDto createDto, Guid societyId)
    {
        var validation = new ExpenseCategoryValidationDto { IsValid = true };

        try
        {
            // Check if category code exists
            validation.CodeExists = await IsCategoryCodeUniqueAsync(createDto.CategoryCode, societyId) == false;
            if (validation.CodeExists)
            {
                validation.ValidationErrors.Add("Category code already exists in this society");
                validation.IsValid = false;
            }

            // Check if category name exists
            validation.NameExists = await IsCategoryNameUniqueAsync(createDto.Name, societyId) == false;
            if (validation.NameExists)
            {
                validation.ValidationErrors.Add("Category name already exists in this society");
                validation.IsValid = false;
            }

            // Validate category code format
            if (!Regex.IsMatch(createDto.CategoryCode, @"^[A-Z0-9_]+$"))
            {
                validation.ValidationErrors.Add("Category code must contain only uppercase letters, numbers, and underscores");
                validation.IsValid = false;
            }

            // Validate amount range
            validation.AmountRangeValid = true;
            if (createDto.MinAmount.HasValue && createDto.MaxAmount.HasValue && 
                createDto.MinAmount.Value > createDto.MaxAmount.Value)
            {
                validation.ValidationErrors.Add("Minimum amount cannot be greater than maximum amount");
                validation.AmountRangeValid = false;
                validation.IsValid = false;
            }

            // Generate suggested category code if current one exists
            if (validation.CodeExists)
            {
                validation.SuggestedCategoryCode = await GenerateUniqueCategoryCodeAsync(createDto.CategoryCode, societyId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating expense category");
            validation.IsValid = false;
            validation.ValidationErrors.Add("Validation failed due to system error");
        }

        return validation;
    }

    public async Task<ExpenseCategoryValidationDto> ValidateCategoryUpdateAsync(UpdateExpenseCategoryDto updateDto, Guid? societyScope = null)
    {
        var validation = new ExpenseCategoryValidationDto { IsValid = true };

        try
        {
            var query = _context.ExpenseCategories.Where(c => c.CategoryId == updateDto.CategoryId);

            if (societyScope.HasValue)
            {
                query = query.Where(c => c.SocietyId == societyScope.Value);
            }

            var category = await query.FirstOrDefaultAsync();

            if (category == null)
            {
                validation.ValidationErrors.Add("Category not found");
                validation.IsValid = false;
                return validation;
            }

            // Check if category name exists (excluding current category)
            validation.NameExists = await IsCategoryNameUniqueAsync(updateDto.Name, category.SocietyId, updateDto.CategoryId) == false;
            if (validation.NameExists)
            {
                validation.ValidationErrors.Add("Category name already exists in this society");
                validation.IsValid = false;
            }

            // Check if category is system defined
            if (category.IsSystemDefined)
            {
                validation.Warnings.Add("This is a system-defined category. Some restrictions may apply.");
            }

            // Validate amount range
            validation.AmountRangeValid = true;
            if (updateDto.MinAmount.HasValue && updateDto.MaxAmount.HasValue && 
                updateDto.MinAmount.Value > updateDto.MaxAmount.Value)
            {
                validation.ValidationErrors.Add("Minimum amount cannot be greater than maximum amount");
                validation.AmountRangeValid = false;
                validation.IsValid = false;
            }

            // Check if category can be deleted (for reference)
            validation.CanDelete = await CanDeleteCategoryAsync(updateDto.CategoryId);
            validation.UsageCount = await GetCategoryUsageCountAsync(updateDto.CategoryId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating expense category update");
            validation.IsValid = false;
            validation.ValidationErrors.Add("Validation failed due to system error");
        }

        return validation;
    }

    public async Task<ExpenseCategoryStatsDto> GetCategoryStatsAsync(Guid? societyId = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.ExpenseCategories.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(c => c.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(c => c.SocietyId == societyId.Value);
            }

            var stats = new ExpenseCategoryStatsDto
            {
                TotalCategories = await query.CountAsync(),
                ActiveCategories = await query.CountAsync(c => c.IsActive),
                InactiveCategories = await query.CountAsync(c => !c.IsActive),
                SystemDefinedCategories = await query.CountAsync(c => c.IsSystemDefined),
                CustomCategories = await query.CountAsync(c => !c.IsSystemDefined),
                CategoriesRequiringApproval = await query.CountAsync(c => c.RequiresApproval),
                LastCategoryCreated = await query.MaxAsync(c => (DateTime?)c.CreatedAt),
                LastCategoryUpdated = await query.MaxAsync(c => c.UpdatedAt)
            };

            // Get top used categories
            var topCategories = await GetTopUsedCategoriesAsync(societyScope ?? societyId, 10);
            stats.TopUsedCategories = topCategories;

            // Get category type breakdown
            var typeBreakdown = await GetCategoryTypeStatsAsync(societyScope ?? societyId);
            stats.CategoryTypeBreakdown = typeBreakdown;

            // Calculate total expense amount
            stats.TotalExpenseAmount = await CalculateTotalExpenseAmountAsync(societyScope ?? societyId);

            return stats;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense category statistics");
            return new ExpenseCategoryStatsDto();
        }
    }

    public async Task<List<ExpenseCategorySummaryDto>> GetActiveCategoriesForSocietyAsync(Guid societyId)
    {
        try
        {
            var categories = await _context.ExpenseCategories
                .Where(c => c.SocietyId == societyId && c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .Select(c => new ExpenseCategorySummaryDto
                {
                    CategoryId = c.CategoryId,
                    Name = c.Name,
                    CategoryCode = c.CategoryCode,
                    CategoryType = c.CategoryType,
                    DefaultAmount = c.DefaultAmount,
                    IsActive = c.IsActive,
                    IsSystemDefined = c.IsSystemDefined,
                    RequiresApproval = c.RequiresApproval,
                    DisplayOrder = c.DisplayOrder
                })
                .ToListAsync();

            // Add usage statistics
            foreach (var category in categories)
            {
                category.UsageCount = await GetCategoryUsageCountAsync(category.CategoryId);
                category.TotalAmount = await GetCategoryTotalAmountAsync(category.CategoryId);
            }

            return categories;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active categories for society: {SocietyId}", societyId);
            return new List<ExpenseCategorySummaryDto>();
        }
    }

    public async Task<bool> IsCategoryCodeUniqueAsync(string categoryCode, Guid societyId, Guid? excludeCategoryId = null)
    {
        var query = _context.ExpenseCategories
            .Where(c => c.SocietyId == societyId && c.CategoryCode.ToLower() == categoryCode.ToLower());

        if (excludeCategoryId.HasValue)
        {
            query = query.Where(c => c.CategoryId != excludeCategoryId.Value);
        }

        return !await query.AnyAsync();
    }

    public async Task<bool> IsCategoryNameUniqueAsync(string categoryName, Guid societyId, Guid? excludeCategoryId = null)
    {
        var query = _context.ExpenseCategories
            .Where(c => c.SocietyId == societyId && c.Name.ToLower() == categoryName.ToLower());

        if (excludeCategoryId.HasValue)
        {
            query = query.Where(c => c.CategoryId != excludeCategoryId.Value);
        }

        return !await query.AnyAsync();
    }

    public async Task<bool> CanDeleteCategoryAsync(Guid categoryId)
    {
        // Check if category is used in any ledger entries
        var isUsed = await _context.UnitLedgers
            .AnyAsync(l => l.ExpenseCategoryId == categoryId);

        return !isUsed;
    }

    public async Task<ExpenseCategoryResponseDto> ToggleCategoryStatusAsync(Guid categoryId, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.ExpenseCategories.Where(c => c.CategoryId == categoryId);

            if (societyScope.HasValue)
            {
                query = query.Where(c => c.SocietyId == societyScope.Value);
            }

            var category = await query.FirstOrDefaultAsync();

            if (category == null)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Expense category not found"
                };
            }

            if (category.IsSystemDefined && category.IsActive)
            {
                return new ExpenseCategoryResponseDto
                {
                    Success = false,
                    Message = "Cannot deactivate system-defined expense category"
                };
            }

            category.IsActive = !category.IsActive;
            category.UpdatedAt = DateTime.UtcNow;
            category.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            var categoryDto = await GetCategoryDtoAsync(category.CategoryId);

            _logger.LogInformation("Expense category status toggled: {CategoryId} to {Status} by user: {UserId}", 
                categoryId, category.IsActive ? "Active" : "Inactive", currentUserId);

            return new ExpenseCategoryResponseDto
            {
                Success = true,
                Message = $"Expense category {(category.IsActive ? "activated" : "deactivated")} successfully",
                Category = categoryDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling expense category status: {CategoryId}", categoryId);
            return new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating category status"
            };
        }
    }

    public async Task<ExpenseCategoryResponseDto> ReorderCategoriesAsync(List<(Guid CategoryId, int DisplayOrder)> reorderData, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var categoryIds = reorderData.Select(r => r.CategoryId).ToList();
            var query = _context.ExpenseCategories.Where(c => categoryIds.Contains(c.CategoryId));

            if (societyScope.HasValue)
            {
                query = query.Where(c => c.SocietyId == societyScope.Value);
            }

            var categories = await query.ToListAsync();

            foreach (var reorderItem in reorderData)
            {
                var category = categories.FirstOrDefault(c => c.CategoryId == reorderItem.CategoryId);
                if (category != null)
                {
                    category.DisplayOrder = reorderItem.DisplayOrder;
                    category.UpdatedAt = DateTime.UtcNow;
                    category.UpdatedBy = currentUserId;
                }
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Expense categories reordered by user: {UserId}, Count: {Count}", 
                currentUserId, categories.Count);

            return new ExpenseCategoryResponseDto
            {
                Success = true,
                Message = "Expense categories reordered successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reordering expense categories");
            return new ExpenseCategoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while reordering categories"
            };
        }
    }

    #region Private Helper Methods

    private async Task<ExpenseCategoryDto?> GetCategoryDtoAsync(Guid categoryId)
    {
        var category = await _context.ExpenseCategories
            .Include(c => c.Society)
            .Include(c => c.CreatedByUser)
            .Include(c => c.UpdatedByUser)
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId);

        if (category == null) return null;

        var usageCount = await GetCategoryUsageCountAsync(categoryId);
        var totalAmount = await GetCategoryTotalAmountAsync(categoryId);

        return new ExpenseCategoryDto
        {
            CategoryId = category.CategoryId,
            SocietyId = category.SocietyId,
            Name = category.Name,
            Description = category.Description,
            CategoryCode = category.CategoryCode,
            CategoryType = category.CategoryType,
            AccountingCode = category.AccountingCode,
            DefaultAmount = category.DefaultAmount,
            MinAmount = category.MinAmount,
            MaxAmount = category.MaxAmount,
            IsActive = category.IsActive,
            IsSystemDefined = category.IsSystemDefined,
            RequiresApproval = category.RequiresApproval,
            DisplayOrder = category.DisplayOrder,
            ApprovalWorkflow = category.ApprovalWorkflow,
            UsageGuidelines = category.UsageGuidelines,
            CreatedAt = category.CreatedAt,
            CreatedBy = category.CreatedBy,
            CreatedByName = category.CreatedByUser?.FullName,
            UpdatedAt = category.UpdatedAt,
            UpdatedBy = category.UpdatedBy,
            UpdatedByName = category.UpdatedByUser?.FullName,
            SocietyName = category.Society?.Name,
            UsageCount = usageCount,
            TotalAmount = totalAmount
        };
    }

    private async Task<int> GetCategoryUsageCountAsync(Guid categoryId)
    {
        return await _context.UnitLedgers
            .CountAsync(l => l.ExpenseCategoryId == categoryId);
    }

    private async Task<decimal> GetCategoryTotalAmountAsync(Guid categoryId)
    {
        return await _context.UnitLedgers
            .Where(l => l.ExpenseCategoryId == categoryId)
            .SumAsync(l => l.Amount);
    }

    private async Task<string> GenerateUniqueCategoryCodeAsync(string baseCode, Guid societyId)
    {
        var counter = 1;
        var newCode = $"{baseCode}_{counter}";

        while (!await IsCategoryCodeUniqueAsync(newCode, societyId))
        {
            counter++;
            newCode = $"{baseCode}_{counter}";
        }

        return newCode;
    }

    private async Task<bool> HandleActivateCategory(ExpenseCategory category, Guid currentUserId)
    {
        category.IsActive = true;
        category.UpdatedAt = DateTime.UtcNow;
        category.UpdatedBy = currentUserId;
        return true;
    }

    private async Task<bool> HandleDeactivateCategory(ExpenseCategory category, Guid currentUserId)
    {
        if (category.IsSystemDefined) return false;

        category.IsActive = false;
        category.UpdatedAt = DateTime.UtcNow;
        category.UpdatedBy = currentUserId;
        return true;
    }

    private async Task<bool> HandleDeleteCategory(ExpenseCategory category, Guid currentUserId)
    {
        if (category.IsSystemDefined) return false;
        if (!await CanDeleteCategoryAsync(category.CategoryId)) return false;

        _context.ExpenseCategories.Remove(category);
        return true;
    }

    private async Task<bool> HandleUpdateCategoryType(ExpenseCategory category, string? newCategoryType, Guid currentUserId)
    {
        if (string.IsNullOrWhiteSpace(newCategoryType)) return false;

        category.CategoryType = newCategoryType.Trim();
        category.UpdatedAt = DateTime.UtcNow;
        category.UpdatedBy = currentUserId;
        return true;
    }

    private async Task<List<CategoryUsageDto>> GetTopUsedCategoriesAsync(Guid? societyId, int count)
    {
        var query = _context.UnitLedgers
            .Include(l => l.ExpenseCategory)
            .Where(l => l.ExpenseCategory != null);

        if (societyId.HasValue)
        {
            query = query.Where(l => l.ExpenseCategory!.SocietyId == societyId.Value);
        }

        return await query
            .GroupBy(l => new { l.ExpenseCategoryId, l.ExpenseCategory!.Name, l.ExpenseCategory.CategoryCode })
            .Select(g => new CategoryUsageDto
            {
                CategoryId = g.Key.ExpenseCategoryId!.Value,
                CategoryName = g.Key.Name,
                CategoryCode = g.Key.CategoryCode,
                UsageCount = g.Count(),
                TotalAmount = g.Sum(l => l.Amount),
                AverageAmount = g.Average(l => l.Amount),
                LastUsed = g.Max(l => l.CreatedAt)
            })
            .OrderByDescending(c => c.UsageCount)
            .Take(count)
            .ToListAsync();
    }

    private async Task<List<CategoryTypeStatsDto>> GetCategoryTypeStatsAsync(Guid? societyId)
    {
        var query = _context.ExpenseCategories.AsQueryable();

        if (societyId.HasValue)
        {
            query = query.Where(c => c.SocietyId == societyId.Value);
        }

        return await query
            .GroupBy(c => c.CategoryType)
            .Select(g => new CategoryTypeStatsDto
            {
                CategoryType = g.Key,
                Count = g.Count(),
                TotalAmount = g.Sum(c => c.DefaultAmount ?? 0),
                AverageAmount = g.Average(c => c.DefaultAmount ?? 0)
            })
            .ToListAsync();
    }

    private async Task<decimal> CalculateTotalExpenseAmountAsync(Guid? societyId)
    {
        var query = _context.UnitLedgers
            .Include(l => l.ExpenseCategory)
            .Where(l => l.ExpenseCategory != null);

        if (societyId.HasValue)
        {
            query = query.Where(l => l.ExpenseCategory!.SocietyId == societyId.Value);
        }

        return await query.SumAsync(l => l.Amount);
    }

    #endregion
}