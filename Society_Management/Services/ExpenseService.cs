using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Expense;
using Society_Management.Services;
using System.Globalization;

namespace Society_Management.Services;

/// <summary>
/// Service interface for managing expenses with comprehensive business operations
/// </summary>
public interface IExpenseService
{
    Task<ExpenseResponseDto> CreateExpenseAsync(CreateExpenseDto createDto, Guid societyId, Guid currentUserId);
    Task<ExpenseResponseDto> GetExpenseAsync(Guid expenseId, Guid? societyScope = null);
    Task<ExpenseResponseDto> UpdateExpenseAsync(UpdateExpenseDto updateDto, Guid currentUserId, Guid? societyScope = null);
    Task<ExpenseResponseDto> DeleteExpenseAsync(Guid expenseId, Guid currentUserId, Guid? societyScope = null);
    Task<ExpenseResponseDto> SearchExpensesAsync(ExpenseSearchDto searchDto, Guid? societyScope = null);
    Task<ExpenseResponseDto> ApproveExpenseAsync(ExpenseApprovalDto approvalDto, Guid currentUserId, Guid? societyScope = null);
    Task<ExpenseResponseDto> RecordExpensePaymentAsync(CreateExpensePaymentDto paymentDto, Guid currentUserId, Guid? societyScope = null);
    Task<BulkExpenseResponseDto> BulkOperationAsync(BulkExpenseOperationDto bulkDto, Guid currentUserId, Guid? societyScope = null);
    Task<FileUploadResponseDto> UploadInvoiceAsync(InvoiceUploadDto uploadDto, Guid currentUserId, Guid? societyScope = null);
    Task<FileUploadResponseDto> UploadAttachmentAsync(ExpenseAttachmentUploadDto uploadDto, Guid currentUserId, Guid? societyScope = null);
    Task<ExpenseResponseDto> GetSocietyExpensesAsync(Guid societyId, ExpenseSearchDto searchDto, Guid? societyScope = null);
    Task<ExpenseResponseDto> GetExpenseStatisticsAsync(Guid? societyId = null, DateTime? fromDate = null, DateTime? toDate = null, Guid? societyScope = null);
    Task<bool> PostExpenseToLedgerAsync(Guid expenseId, Guid currentUserId);
    Task<List<ExpenseSummaryDto>> GetOverdueExpensesAsync(Guid societyId);
    Task<List<ExpenseSummaryDto>> GetPendingApprovalsAsync(Guid approverId, Guid? societyScope = null);
    Task<ExpenseResponseDto> ProcessRecurringExpensesAsync(Guid societyId);
}

/// <summary>
/// Service for managing expenses with comprehensive business operations and integration
/// </summary>
public class ExpenseService : IExpenseService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IUnitLedgerService _unitLedgerService;
    private readonly ILogger<ExpenseService> _logger;

    private readonly HashSet<string> _allowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp"
    };

    private readonly HashSet<string> _allowedDocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".txt"
    };

    public ExpenseService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        IUnitLedgerService unitLedgerService,
        ILogger<ExpenseService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _unitLedgerService = unitLedgerService;
        _logger = logger;
    }

    public async Task<ExpenseResponseDto> CreateExpenseAsync(CreateExpenseDto createDto, Guid societyId, Guid currentUserId)
    {
        try
        {
            // Validate expense category exists
            var category = await _context.ExpenseCategories
                .Where(c => c.CategoryId == createDto.ExpenseCategoryId && c.SocietyId == societyId && c.IsActive)
                .FirstOrDefaultAsync();

            if (category == null)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = "Invalid or inactive expense category"
                };
            }

            // Validate vendor if provided
            if (createDto.VendorId.HasValue)
            {
                var vendorExists = await _context.Vendors
                    .AnyAsync(v => v.VendorId == createDto.VendorId.Value && v.SocietyId == societyId);

                if (!vendorExists)
                {
                    return new ExpenseResponseDto
                    {
                        Success = false,
                        Message = "Invalid vendor"
                    };
                }
            }

            // Validate amount constraints from category
            if (category.MinAmount.HasValue && createDto.Amount < category.MinAmount.Value)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = $"Amount cannot be less than the minimum allowed amount of {category.MinAmount:C}"
                };
            }

            if (category.MaxAmount.HasValue && createDto.Amount > category.MaxAmount.Value)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = $"Amount cannot exceed the maximum allowed amount of {category.MaxAmount:C}"
                };
            }

            // Calculate tax amount if tax rate is provided
            decimal taxAmount = 0;
            if (createDto.TaxRate.HasValue && createDto.TaxRate.Value > 0)
            {
                taxAmount = (createDto.Amount * createDto.TaxRate.Value) / 100;
            }
            else if (createDto.TaxAmount.HasValue)
            {
                taxAmount = createDto.TaxAmount.Value;
            }

            var expense = new Expense
            {
                ExpenseId = Guid.NewGuid(),
                SocietyId = societyId,
                ExpenseCategoryId = createDto.ExpenseCategoryId,
                VendorId = createDto.VendorId,
                Amount = createDto.Amount,
                Title = createDto.Title.Trim(),
                Description = createDto.Description.Trim(),
                ExpenseDate = createDto.ExpenseDate,
                PaymentMethod = createDto.PaymentMethod?.Trim() ?? string.Empty,
                ReferenceNumber = createDto.ReferenceNumber?.Trim() ?? string.Empty,
                InvoiceNumber = createDto.InvoiceNumber?.Trim(),
                InvoiceDate = createDto.InvoiceDate,
                VendorName = createDto.VendorName?.Trim(),
                VendorPhone = createDto.VendorPhone?.Trim(),
                VendorEmail = createDto.VendorEmail?.Trim(),
                TaxRate = createDto.TaxRate,
                TaxAmount = taxAmount,
                TaxType = createDto.TaxType?.Trim(),
                TaxNumber = createDto.TaxNumber?.Trim(),
                Department = createDto.Department?.Trim(),
                BudgetCode = createDto.BudgetCode?.Trim(),
                IsRecurring = createDto.IsRecurring,
                RecurrencePattern = createDto.RecurrencePattern?.Trim(),
                NextRecurrenceDate = createDto.NextRecurrenceDate,
                Priority = createDto.Priority,
                IsUrgent = createDto.IsUrgent,
                DueDate = createDto.DueDate,
                Notes = createDto.Notes?.Trim(),
                Tags = createDto.Tags?.Trim(),
                RequiresApproval = createDto.RequiresApproval || category.RequiresApproval,
                CreatedBy = currentUserId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Expenses.Add(expense);

            // Create approval workflow if required
            if (expense.RequiresApproval)
            {
                var approval = new ExpenseApproval
                {
                    ExpenseApprovalId = Guid.NewGuid(),
                    ExpenseId = expense.ExpenseId,
                    ApproverId = currentUserId, // Will be updated with actual approver
                    ApprovalLevel = 1,
                    ApprovalRole = "Manager",
                    Status = "Pending",
                    CreatedAt = DateTime.UtcNow
                };

                _context.ExpenseApprovals.Add(approval);
            }
            else
            {
                expense.Status = "Approved";
                expense.ApprovedBy = currentUserId;
                expense.ApprovedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            var expenseDto = await GetExpenseDtoAsync(expense.ExpenseId);

            _logger.LogInformation("Expense created: {ExpenseId} by user: {UserId}", 
                expense.ExpenseId, currentUserId);

            return new ExpenseResponseDto
            {
                Success = true,
                Message = "Expense created successfully",
                Expense = expenseDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating expense for society: {SocietyId}", societyId);
            return new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while creating the expense"
            };
        }
    }

    public async Task<ExpenseResponseDto> GetExpenseAsync(Guid expenseId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Expenses
                .Where(e => e.ExpenseId == expenseId && !e.IsDeleted);

            if (societyScope.HasValue)
            {
                query = query.Where(e => e.SocietyId == societyScope.Value);
            }

            var expense = await query.FirstOrDefaultAsync();

            if (expense == null)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = "Expense not found"
                };
            }

            var expenseDto = await GetExpenseDtoAsync(expenseId);

            return new ExpenseResponseDto
            {
                Success = true,
                Message = "Expense retrieved successfully",
                Expense = expenseDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense: {ExpenseId}", expenseId);
            return new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving the expense"
            };
        }
    }

    public async Task<ExpenseResponseDto> UpdateExpenseAsync(UpdateExpenseDto updateDto, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Expenses
                .Where(e => e.ExpenseId == updateDto.ExpenseId && !e.IsDeleted);

            if (societyScope.HasValue)
            {
                query = query.Where(e => e.SocietyId == societyScope.Value);
            }

            var expense = await query.FirstOrDefaultAsync();

            if (expense == null)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = "Expense not found"
                };
            }

            // Check if expense can be updated
            if (expense.Status == "Paid")
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = "Cannot update paid expenses"
                };
            }

            // Validate expense category
            var category = await _context.ExpenseCategories
                .Where(c => c.CategoryId == updateDto.ExpenseCategoryId && 
                           c.SocietyId == expense.SocietyId && c.IsActive)
                .FirstOrDefaultAsync();

            if (category == null)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = "Invalid or inactive expense category"
                };
            }

            // Validate amount constraints
            if (category.MinAmount.HasValue && updateDto.Amount < category.MinAmount.Value)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = $"Amount cannot be less than the minimum allowed amount of {category.MinAmount:C}"
                };
            }

            if (category.MaxAmount.HasValue && updateDto.Amount > category.MaxAmount.Value)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = $"Amount cannot exceed the maximum allowed amount of {category.MaxAmount:C}"
                };
            }

            // Calculate tax amount
            decimal taxAmount = 0;
            if (updateDto.TaxRate.HasValue && updateDto.TaxRate.Value > 0)
            {
                taxAmount = (updateDto.Amount * updateDto.TaxRate.Value) / 100;
            }
            else if (updateDto.TaxAmount.HasValue)
            {
                taxAmount = updateDto.TaxAmount.Value;
            }

            // Update expense
            expense.ExpenseCategoryId = updateDto.ExpenseCategoryId;
            expense.VendorId = updateDto.VendorId;
            expense.Amount = updateDto.Amount;
            expense.Title = updateDto.Title.Trim();
            expense.Description = updateDto.Description.Trim();
            expense.ExpenseDate = updateDto.ExpenseDate;
            expense.PaymentMethod = updateDto.PaymentMethod?.Trim() ?? string.Empty;
            expense.ReferenceNumber = updateDto.ReferenceNumber?.Trim() ?? string.Empty;
            expense.InvoiceNumber = updateDto.InvoiceNumber?.Trim();
            expense.InvoiceDate = updateDto.InvoiceDate;
            expense.VendorName = updateDto.VendorName?.Trim();
            expense.VendorPhone = updateDto.VendorPhone?.Trim();
            expense.VendorEmail = updateDto.VendorEmail?.Trim();
            expense.TaxRate = updateDto.TaxRate;
            expense.TaxAmount = taxAmount;
            expense.TaxType = updateDto.TaxType?.Trim();
            expense.TaxNumber = updateDto.TaxNumber?.Trim();
            expense.Department = updateDto.Department?.Trim();
            expense.BudgetCode = updateDto.BudgetCode?.Trim();
            expense.IsRecurring = updateDto.IsRecurring;
            expense.RecurrencePattern = updateDto.RecurrencePattern?.Trim();
            expense.NextRecurrenceDate = updateDto.NextRecurrenceDate;
            expense.Priority = updateDto.Priority;
            expense.IsUrgent = updateDto.IsUrgent;
            expense.DueDate = updateDto.DueDate;
            expense.Notes = updateDto.Notes?.Trim();
            expense.Tags = updateDto.Tags?.Trim();
            expense.RequiresApproval = updateDto.RequiresApproval || category.RequiresApproval;
            expense.UpdatedAt = DateTime.UtcNow;
            expense.UpdatedBy = currentUserId;

            // Reset approval status if required and expense was previously approved
            if (expense.RequiresApproval && expense.Status == "Approved")
            {
                expense.Status = "Pending";
                expense.ApprovedBy = null;
                expense.ApprovedAt = null;
                expense.ApprovalNotes = null;

                // Create new approval record
                var approval = new ExpenseApproval
                {
                    ExpenseApprovalId = Guid.NewGuid(),
                    ExpenseId = expense.ExpenseId,
                    ApproverId = currentUserId,
                    ApprovalLevel = 1,
                    ApprovalRole = "Manager",
                    Status = "Pending",
                    CreatedAt = DateTime.UtcNow
                };

                _context.ExpenseApprovals.Add(approval);
            }

            await _context.SaveChangesAsync();

            var expenseDto = await GetExpenseDtoAsync(expense.ExpenseId);

            _logger.LogInformation("Expense updated: {ExpenseId} by user: {UserId}", 
                expense.ExpenseId, currentUserId);

            return new ExpenseResponseDto
            {
                Success = true,
                Message = "Expense updated successfully",
                Expense = expenseDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating expense: {ExpenseId}", updateDto.ExpenseId);
            return new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating the expense"
            };
        }
    }

    public async Task<ExpenseResponseDto> DeleteExpenseAsync(Guid expenseId, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Expenses
                .Where(e => e.ExpenseId == expenseId && !e.IsDeleted);

            if (societyScope.HasValue)
            {
                query = query.Where(e => e.SocietyId == societyScope.Value);
            }

            var expense = await query.FirstOrDefaultAsync();

            if (expense == null)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = "Expense not found"
                };
            }

            // Check if expense can be deleted
            if (expense.Status == "Paid" || expense.PaidAmount > 0)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = "Cannot delete paid expenses"
                };
            }

            if (expense.IsLedgerPosted)
            {
                return new ExpenseResponseDto
                {
                    Success = false,
                    Message = "Cannot delete expenses that have been posted to ledger"
                };
            }

            // Soft delete
            expense.IsDeleted = true;
            expense.DeletedAt = DateTime.UtcNow;
            expense.DeletedBy = currentUserId;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Expense deleted: {ExpenseId} by user: {UserId}", 
                expenseId, currentUserId);

            return new ExpenseResponseDto
            {
                Success = true,
                Message = "Expense deleted successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting expense: {ExpenseId}", expenseId);
            return new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while deleting the expense"
            };
        }
    }

    public async Task<ExpenseResponseDto> SearchExpensesAsync(ExpenseSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Expenses
                .Include(e => e.ExpenseCategory)
                .Include(e => e.Vendor)
                .Include(e => e.CreatedByUser)
                .Include(e => e.ApprovedByUser)
                .Where(e => !e.IsDeleted);

            if (societyScope.HasValue)
            {
                query = query.Where(e => e.SocietyId == societyScope.Value);
            }

            // Apply filters
            if (!string.IsNullOrWhiteSpace(searchDto.SearchTerm))
            {
                var searchTerm = searchDto.SearchTerm.ToLower();
                query = query.Where(e => 
                    e.Title.ToLower().Contains(searchTerm) ||
                    e.Description.ToLower().Contains(searchTerm) ||
                    (e.VendorName != null && e.VendorName.ToLower().Contains(searchTerm)) ||
                    (e.InvoiceNumber != null && e.InvoiceNumber.ToLower().Contains(searchTerm)));
            }

            if (searchDto.ExpenseCategoryId.HasValue)
            {
                query = query.Where(e => e.ExpenseCategoryId == searchDto.ExpenseCategoryId.Value);
            }

            if (searchDto.VendorId.HasValue)
            {
                query = query.Where(e => e.VendorId == searchDto.VendorId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchDto.Status))
            {
                query = query.Where(e => e.Status == searchDto.Status);
            }

            if (!string.IsNullOrWhiteSpace(searchDto.PaymentStatus))
            {
                query = query.Where(e => e.PaymentStatus == searchDto.PaymentStatus);
            }

            if (!string.IsNullOrWhiteSpace(searchDto.Priority))
            {
                query = query.Where(e => e.Priority == searchDto.Priority);
            }

            if (!string.IsNullOrWhiteSpace(searchDto.Department))
            {
                query = query.Where(e => e.Department == searchDto.Department);
            }

            if (searchDto.MinAmount.HasValue)
            {
                query = query.Where(e => e.Amount >= searchDto.MinAmount.Value);
            }

            if (searchDto.MaxAmount.HasValue)
            {
                query = query.Where(e => e.Amount <= searchDto.MaxAmount.Value);
            }

            if (searchDto.ExpenseFromDate.HasValue)
            {
                query = query.Where(e => e.ExpenseDate >= searchDto.ExpenseFromDate.Value);
            }

            if (searchDto.ExpenseToDate.HasValue)
            {
                query = query.Where(e => e.ExpenseDate <= searchDto.ExpenseToDate.Value);
            }

            if (searchDto.PaymentFromDate.HasValue)
            {
                query = query.Where(e => e.PaymentDate >= searchDto.PaymentFromDate.Value);
            }

            if (searchDto.PaymentToDate.HasValue)
            {
                query = query.Where(e => e.PaymentDate <= searchDto.PaymentToDate.Value);
            }

            if (searchDto.RequiresApproval.HasValue)
            {
                query = query.Where(e => e.RequiresApproval == searchDto.RequiresApproval.Value);
            }

            if (searchDto.IsRecurring.HasValue)
            {
                query = query.Where(e => e.IsRecurring == searchDto.IsRecurring.Value);
            }

            if (searchDto.IsUrgent.HasValue)
            {
                query = query.Where(e => e.IsUrgent == searchDto.IsUrgent.Value);
            }

            if (searchDto.HasInvoice.HasValue)
            {
                if (searchDto.HasInvoice.Value)
                {
                    query = query.Where(e => !string.IsNullOrEmpty(e.InvoiceFileUrl));
                }
                else
                {
                    query = query.Where(e => string.IsNullOrEmpty(e.InvoiceFileUrl));
                }
            }

            if (searchDto.IsOverdue.HasValue && searchDto.IsOverdue.Value)
            {
                var today = DateTime.Today;
                query = query.Where(e => e.DueDate.HasValue && e.DueDate.Value < today && e.PaymentStatus != "Paid");
            }

            if (searchDto.CreatedBy.HasValue)
            {
                query = query.Where(e => e.CreatedBy == searchDto.CreatedBy.Value);
            }

            if (searchDto.ApprovedBy.HasValue)
            {
                query = query.Where(e => e.ApprovedBy == searchDto.ApprovedBy.Value);
            }

            // Apply sorting
            query = searchDto.SortBy?.ToLower() switch
            {
                "title" => searchDto.SortDescending 
                    ? query.OrderByDescending(e => e.Title)
                    : query.OrderBy(e => e.Title),
                "amount" => searchDto.SortDescending 
                    ? query.OrderByDescending(e => e.Amount)
                    : query.OrderBy(e => e.Amount),
                "status" => searchDto.SortDescending 
                    ? query.OrderByDescending(e => e.Status)
                    : query.OrderBy(e => e.Status),
                "paymentstatus" => searchDto.SortDescending 
                    ? query.OrderByDescending(e => e.PaymentStatus)
                    : query.OrderBy(e => e.PaymentStatus),
                "priority" => searchDto.SortDescending 
                    ? query.OrderByDescending(e => e.Priority)
                    : query.OrderBy(e => e.Priority),
                "vendor" => searchDto.SortDescending 
                    ? query.OrderByDescending(e => e.VendorName)
                    : query.OrderBy(e => e.VendorName),
                "createdat" => searchDto.SortDescending 
                    ? query.OrderByDescending(e => e.CreatedAt)
                    : query.OrderBy(e => e.CreatedAt),
                _ => searchDto.SortDescending 
                    ? query.OrderByDescending(e => e.ExpenseDate)
                    : query.OrderBy(e => e.ExpenseDate)
            };

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)searchDto.PageSize);

            var expenses = await query
                .Skip((searchDto.PageNumber - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var expenseDtos = new List<ExpenseDto>();
            foreach (var expense in expenses)
            {
                var dto = await GetExpenseDtoAsync(expense.ExpenseId);
                if (dto != null)
                {
                    expenseDtos.Add(dto);
                }
            }

            return new ExpenseResponseDto
            {
                Success = true,
                Message = "Expenses retrieved successfully",
                Expenses = expenseDtos,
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
            _logger.LogError(ex, "Error searching expenses");
            return new ExpenseResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while searching expenses"
            };
        }
    }

    public async Task<FileUploadResponseDto> UploadInvoiceAsync(InvoiceUploadDto uploadDto, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Expenses
                .Where(e => e.ExpenseId == uploadDto.ExpenseId && !e.IsDeleted);

            if (societyScope.HasValue)
            {
                query = query.Where(e => e.SocietyId == societyScope.Value);
            }

            var expense = await query.FirstOrDefaultAsync();

            if (expense == null)
            {
                return new FileUploadResponseDto
                {
                    Success = false,
                    Message = "Expense not found"
                };
            }

            // Validate file
            var fileExtension = Path.GetExtension(uploadDto.InvoiceFile.FileName).ToLowerInvariant();
            var allowedExtensions = _allowedImageExtensions.Concat(_allowedDocumentExtensions);

            if (!allowedExtensions.Contains(fileExtension))
            {
                return new FileUploadResponseDto
                {
                    Success = false,
                    Message = "Invalid file type. Allowed types: JPG, PNG, PDF, DOC, DOCX, XLS, XLSX"
                };
            }

            if (uploadDto.InvoiceFile.Length > 10 * 1024 * 1024) // 10MB
            {
                return new FileUploadResponseDto
                {
                    Success = false,
                    Message = "File size cannot exceed 10MB"
                };
            }

            // Generate unique filename
            var fileName = $"invoice_{expense.ExpenseId}_{DateTime.UtcNow:yyyyMMdd_HHmmss}{fileExtension}";
            var containerName = "invoices";

            // Upload to blob storage
            using var stream = uploadDto.InvoiceFile.OpenReadStream();
            var contentType = uploadDto.InvoiceFile.ContentType ?? "application/octet-stream";
            var uploadResult = await _blobStorageService.UploadFileAsync(containerName, fileName, stream, contentType);

            if (!uploadResult.Success)
            {
                return new FileUploadResponseDto
                {
                    Success = false,
                    Message = "Failed to upload invoice file"
                };
            }

            // Update expense with invoice information
            expense.InvoiceFileUrl = uploadResult.FileUrl;
            expense.InvoiceFileName = uploadDto.InvoiceFile.FileName;
            expense.InvoiceFileType = fileExtension.TrimStart('.');
            expense.InvoiceFileSize = uploadDto.InvoiceFile.Length;

            if (!string.IsNullOrWhiteSpace(uploadDto.InvoiceNumber))
            {
                expense.InvoiceNumber = uploadDto.InvoiceNumber.Trim();
            }

            if (uploadDto.InvoiceDate.HasValue)
            {
                expense.InvoiceDate = uploadDto.InvoiceDate.Value;
            }

            expense.UpdatedAt = DateTime.UtcNow;
            expense.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Invoice uploaded for expense: {ExpenseId} by user: {UserId}", 
                expense.ExpenseId, currentUserId);

            return new FileUploadResponseDto
            {
                Success = true,
                Message = "Invoice uploaded successfully",
                FileUrl = uploadResult.FileUrl,
                FileName = fileName,
                FileType = fileExtension.TrimStart('.'),
                FileSize = uploadDto.InvoiceFile.Length
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading invoice for expense: {ExpenseId}", uploadDto.ExpenseId);
            return new FileUploadResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while uploading invoice"
            };
        }
    }

    #region Private Helper Methods

    private async Task<ExpenseDto?> GetExpenseDtoAsync(Guid expenseId)
    {
        var expense = await _context.Expenses
            .Include(e => e.ExpenseCategory)
            .Include(e => e.Vendor)
            .Include(e => e.CreatedByUser)
            .Include(e => e.UpdatedByUser)
            .Include(e => e.ApprovedByUser)
            .Include(e => e.Society)
            .Include(e => e.ExpenseApprovals).ThenInclude(a => a.Approver)
            .Include(e => e.ExpenseAttachments).ThenInclude(a => a.UploadedByUser)
            .Include(e => e.ExpensePayments).ThenInclude(p => p.CreatedByUser)
            .FirstOrDefaultAsync(e => e.ExpenseId == expenseId && !e.IsDeleted);

        if (expense == null) return null;

        var outstandingAmount = expense.Amount - expense.PaidAmount;
        var isOverdue = expense.DueDate.HasValue && expense.DueDate.Value < DateTime.Today && expense.PaymentStatus != "Paid";

        return new ExpenseDto
        {
            ExpenseId = expense.ExpenseId,
            SocietyId = expense.SocietyId,
            ExpenseCategoryId = expense.ExpenseCategoryId,
            ExpenseCategoryName = expense.ExpenseCategory?.Name,
            ExpenseCategoryCode = expense.ExpenseCategory?.CategoryCode,
            VendorId = expense.VendorId,
            VendorName = expense.VendorName ?? expense.Vendor?.Name,
            VendorPhone = expense.VendorPhone,
            VendorEmail = expense.VendorEmail,
            Amount = expense.Amount,
            Title = expense.Title,
            Description = expense.Description,
            ExpenseDate = expense.ExpenseDate,
            Status = expense.Status,
            PaymentMethod = expense.PaymentMethod,
            ReferenceNumber = expense.ReferenceNumber,
            PaymentStatus = expense.PaymentStatus,
            PaidAmount = expense.PaidAmount,
            PaymentDate = expense.PaymentDate,
            InvoiceNumber = expense.InvoiceNumber,
            InvoiceDate = expense.InvoiceDate,
            InvoiceFileUrl = expense.InvoiceFileUrl,
            InvoiceFileName = expense.InvoiceFileName,
            InvoiceFileType = expense.InvoiceFileType,
            InvoiceFileSize = expense.InvoiceFileSize,
            ReceiptFileUrl = expense.ReceiptFileUrl,
            ReceiptFileName = expense.ReceiptFileName,
            TaxRate = expense.TaxRate,
            TaxAmount = expense.TaxAmount,
            TaxType = expense.TaxType,
            TaxNumber = expense.TaxNumber,
            RequiresApproval = expense.RequiresApproval,
            ApprovedBy = expense.ApprovedBy,
            ApprovedByName = expense.ApprovedByUser?.FullName,
            ApprovedAt = expense.ApprovedAt,
            ApprovalNotes = expense.ApprovalNotes,
            RejectionReason = expense.RejectionReason,
            Department = expense.Department,
            BudgetCode = expense.BudgetCode,
            IsRecurring = expense.IsRecurring,
            RecurrencePattern = expense.RecurrencePattern,
            NextRecurrenceDate = expense.NextRecurrenceDate,
            Priority = expense.Priority,
            IsUrgent = expense.IsUrgent,
            DueDate = expense.DueDate,
            IsOverdue = isOverdue,
            Notes = expense.Notes,
            Tags = expense.Tags,
            LedgerEntryId = expense.LedgerEntryId,
            IsLedgerPosted = expense.IsLedgerPosted,
            LedgerPostedAt = expense.LedgerPostedAt,
            CreatedAt = expense.CreatedAt,
            CreatedBy = expense.CreatedBy,
            CreatedByName = expense.CreatedByUser?.FullName,
            UpdatedAt = expense.UpdatedAt,
            UpdatedBy = expense.UpdatedBy,
            UpdatedByName = expense.UpdatedByUser?.FullName,
            SocietyName = expense.Society?.Name,
            OutstandingAmount = outstandingAmount,
            Approvals = expense.ExpenseApprovals.Select(a => new ExpenseApprovalDto
            {
                ExpenseId = a.ExpenseId,
                Action = a.Status,
                Notes = a.Notes,
                ApprovalLevel = a.ApprovalLevel,
                ApprovalRole = a.ApprovalRole
            }).ToList(),
            Attachments = expense.ExpenseAttachments.Select(a => new ExpenseAttachmentDto
            {
                ExpenseAttachmentId = a.ExpenseAttachmentId,
                ExpenseId = a.ExpenseId,
                FileName = a.FileName,
                FileUrl = a.FileUrl,
                FileType = a.FileType,
                FileSize = a.FileSize,
                AttachmentType = a.AttachmentType,
                Description = a.Description,
                UploadedAt = a.UploadedAt,
                UploadedBy = a.UploadedBy,
                UploadedByName = a.UploadedByUser?.FullName
            }).ToList(),
            Payments = expense.ExpensePayments.Select(p => new ExpensePaymentDto
            {
                ExpensePaymentId = p.ExpensePaymentId,
                ExpenseId = p.ExpenseId,
                Amount = p.Amount,
                PaymentDate = p.PaymentDate,
                PaymentMethod = p.PaymentMethod,
                ReferenceNumber = p.ReferenceNumber,
                Notes = p.Notes,
                ReceiptFileUrl = p.ReceiptFileUrl,
                ReceiptFileName = p.ReceiptFileName,
                BankName = p.BankName,
                AccountNumber = p.AccountNumber,
                TransactionId = p.TransactionId,
                ChequeNumber = p.ChequeNumber,
                ChequeDate = p.ChequeDate,
                ChequeBankName = p.ChequeBankName,
                Status = p.Status,
                ClearedAt = p.ClearedAt,
                CreatedAt = p.CreatedAt,
                CreatedBy = p.CreatedBy,
                CreatedByName = p.CreatedByUser?.FullName
            }).ToList()
        };
    }

    #endregion

    // Additional method implementations would continue here...
    // This is a partial implementation showing the main CRUD operations and file upload functionality
    
    public async Task<ExpenseResponseDto> ApproveExpenseAsync(ExpenseApprovalDto approvalDto, Guid currentUserId, Guid? societyScope = null)
    {
        // Implementation for expense approval workflow
        throw new NotImplementedException();
    }

    public async Task<ExpenseResponseDto> RecordExpensePaymentAsync(CreateExpensePaymentDto paymentDto, Guid currentUserId, Guid? societyScope = null)
    {
        // Implementation for recording expense payments
        throw new NotImplementedException();
    }

    public async Task<BulkExpenseResponseDto> BulkOperationAsync(BulkExpenseOperationDto bulkDto, Guid currentUserId, Guid? societyScope = null)
    {
        // Implementation for bulk operations
        throw new NotImplementedException();
    }

    public async Task<FileUploadResponseDto> UploadAttachmentAsync(ExpenseAttachmentUploadDto uploadDto, Guid currentUserId, Guid? societyScope = null)
    {
        // Implementation for uploading additional attachments
        throw new NotImplementedException();
    }

    public async Task<ExpenseResponseDto> GetSocietyExpensesAsync(Guid societyId, ExpenseSearchDto searchDto, Guid? societyScope = null)
    {
        // Implementation for getting society expenses
        throw new NotImplementedException();
    }

    public async Task<ExpenseResponseDto> GetExpenseStatisticsAsync(Guid? societyId = null, DateTime? fromDate = null, DateTime? toDate = null, Guid? societyScope = null)
    {
        // Implementation for expense statistics
        throw new NotImplementedException();
    }

    public async Task<bool> PostExpenseToLedgerAsync(Guid expenseId, Guid currentUserId)
    {
        // Implementation for posting expenses to ledger
        throw new NotImplementedException();
    }

    public async Task<List<ExpenseSummaryDto>> GetOverdueExpensesAsync(Guid societyId)
    {
        // Implementation for getting overdue expenses
        throw new NotImplementedException();
    }

    public async Task<List<ExpenseSummaryDto>> GetPendingApprovalsAsync(Guid approverId, Guid? societyScope = null)
    {
        // Implementation for getting pending approvals
        throw new NotImplementedException();
    }

    public async Task<ExpenseResponseDto> ProcessRecurringExpensesAsync(Guid societyId)
    {
        // Implementation for processing recurring expenses
        throw new NotImplementedException();
    }
}