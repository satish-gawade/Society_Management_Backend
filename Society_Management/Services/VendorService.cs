using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Vendor;
using Society_Management.Models.Entities;
using System.Text.Json;

namespace Society_Management.Services;

/// <summary>
/// Interface for vendor management service
/// </summary>
public interface IVendorService
{
    // Vendor CRUD
    Task<RegisterVendorResponseDto> RegisterVendorAsync(Guid societyId, RegisterVendorDto dto, Guid userId);
    Task<VendorDetailDto?> GetVendorAsync(Guid vendorId);
    Task<VendorDto?> UpdateVendorAsync(Guid vendorId, UpdateVendorDto dto, Guid userId);
    Task<bool> UpdateVendorStatusAsync(Guid vendorId, UpdateVendorStatusDto dto, Guid userId);
    Task<bool> DeleteVendorAsync(Guid vendorId, Guid userId);
    Task<VendorSearchResultDto> SearchVendorsAsync(Guid societyId, VendorSearchDto searchDto);
    Task<bool> VerifyVendorAsync(Guid vendorId, Guid userId);

    // Contracts
    Task<CreateContractResponseDto> CreateContractAsync(Guid vendorId, CreateVendorContractDto dto, Guid userId);
    Task<VendorContractDto?> GetContractAsync(Guid contractId);
    Task<VendorContractDto?> UpdateContractAsync(Guid contractId, UpdateVendorContractDto dto, Guid userId);
    Task<bool> ActivateContractAsync(Guid contractId, Guid userId);
    Task<bool> TerminateContractAsync(Guid contractId, TerminateContractDto dto, Guid userId);
    Task<CreateContractResponseDto> RenewContractAsync(Guid contractId, RenewContractDto dto, Guid userId);
    Task<List<VendorContractDto>> GetVendorContractsAsync(Guid vendorId);
    Task<bool> UploadSignedContractAsync(Guid contractId, string base64File, string fileName, Guid userId);

    // Documents
    Task<UploadDocumentResponseDto> UploadDocumentAsync(Guid vendorId, UploadVendorDocumentDto dto, Guid userId);
    Task<VendorDocumentDto?> GetDocumentAsync(Guid documentId);
    Task<List<VendorDocumentDto>> GetVendorDocumentsAsync(Guid vendorId, string? documentType = null);
    Task<bool> VerifyDocumentAsync(Guid documentId, VerifyDocumentDto dto, Guid userId);
    Task<bool> DeleteDocumentAsync(Guid documentId, Guid userId);

    // Ratings
    Task<VendorRatingDto?> RateVendorAsync(Guid vendorId, RateVendorDto dto, Guid userId, Guid? unitId);
    Task<List<VendorRatingDto>> GetVendorRatingsAsync(Guid vendorId, int limit = 10);
    Task<bool> RespondToRatingAsync(Guid ratingId, RespondToRatingDto dto);

    // Work Orders
    Task<CreateWorkOrderResponseDto> CreateWorkOrderAsync(Guid societyId, CreateWorkOrderDto dto, Guid userId);
    Task<CreateWorkOrderResponseDto> CreateWorkOrderFromComplaintAsync(Guid societyId, CreateWorkOrderFromComplaintDto dto, Guid userId);
    Task<WorkOrderDto?> GetWorkOrderAsync(Guid workOrderId);
    Task<WorkOrderDetailDto?> GetWorkOrderDetailAsync(Guid workOrderId);
    Task<WorkOrderDto?> UpdateWorkOrderStatusAsync(Guid workOrderId, UpdateWorkOrderStatusDto dto, Guid userId);
    Task<WorkOrderSearchResultDto> SearchWorkOrdersAsync(Guid societyId, WorkOrderSearchDto searchDto);
    Task<bool> VerifyWorkOrderAsync(Guid workOrderId, VerifyWorkOrderDto dto, Guid userId);
    Task<WorkOrderOperationResponseDto> CompleteWorkOrderAsync(Guid workOrderId, CompleteWorkOrderDto dto, Guid userId);
    Task<WorkOrderOperationResponseDto> ReassignWorkOrderAsync(Guid workOrderId, ReassignWorkOrderDto dto, Guid userId);
    Task<WorkOrderOperationResponseDto> HoldWorkOrderAsync(Guid workOrderId, HoldWorkOrderDto dto, Guid userId);
    Task<WorkOrderOperationResponseDto> CancelWorkOrderAsync(Guid workOrderId, CancelWorkOrderDto dto, Guid userId);
    Task<WorkOrderOperationResponseDto> RescheduleWorkOrderAsync(Guid workOrderId, RescheduleWorkOrderDto dto, Guid userId);
    Task<WorkOrderMaterialDto?> AddMaterialAsync(Guid workOrderId, AddWorkOrderMaterialDto dto, Guid userId);
    Task<WorkOrderLaborDto?> AddLaborEntryAsync(Guid workOrderId, AddWorkOrderLaborDto dto, Guid userId);
    Task<List<WorkOrderStatusHistoryDto>> GetWorkOrderHistoryAsync(Guid workOrderId);
    Task<WorkOrderTrackingDto?> GetWorkOrderTrackingAsync(Guid workOrderId);
    Task<WorkOrderDashboardDto> GetWorkOrderDashboardAsync(Guid societyId);
    Task<BulkWorkOrderOperationResponseDto> BulkWorkOrderOperationAsync(Guid societyId, BulkWorkOrderOperationDto dto, Guid userId);

    // Renewal Reminders
    Task<List<VendorRenewalReminderDto>> GetPendingRemindersAsync(Guid societyId);
    Task<bool> AcknowledgeReminderAsync(Guid reminderId, AcknowledgeReminderDto dto, Guid userId);
    Task<ExpiringItemsDashboardDto> GetExpiringItemsAsync(Guid societyId, int daysThreshold = 30);
    Task SendDueRemindersAsync(Guid societyId);

    // Dashboard & Statistics
    Task<VendorDashboardDto> GetDashboardAsync(Guid societyId);
    Task<VendorStatsDto> GetVendorStatsAsync(Guid vendorId);
    Task<List<VendorCategoryDto>> GetCategoriesAsync(Guid societyId);

    // AMC Tracking
    Task<AmcDashboardDto> GetAmcDashboardAsync(Guid societyId);
    Task<AmcComplianceReportDto> GetComplianceReportAsync(Guid societyId);
    Task<AmcRenewalHistoryDto?> GetContractRenewalHistoryAsync(Guid contractId);
    Task<AmcCalendarDto> GetAmcCalendarAsync(Guid societyId, int year, int month);
    Task<BulkRenewalResponseDto> BulkRenewContractsAsync(Guid societyId, BulkRenewalRequestDto dto, Guid userId);
    Task<List<AmcUrgencyItemDto>> GetUrgentItemsAsync(Guid societyId, string urgencyLevel);

    // Performance Metrics
    Task<VendorPerformanceMetricsDto> GetPerformanceMetricsAsync(Guid vendorId, PerformanceMetricsQueryDto query);
    Task<VendorPerformanceReportDto> GetPerformanceReportAsync(Guid vendorId, PerformanceMetricsQueryDto query);
    Task<VendorComparisonDto> CompareVendorsAsync(Guid societyId, List<Guid>? vendorIds, string? category, DateTime? fromDate, DateTime? toDate);
    Task<PerformanceTrendsDto> GetPerformanceTrendsAsync(Guid vendorId, DateTime? fromDate, DateTime? toDate, string granularity = "Weekly");
    Task<VendorLeaderboardDto> GetLeaderboardAsync(Guid societyId, DateTime? fromDate, DateTime? toDate, int topN = 10);
    Task<PerformanceAlertsResponseDto> GetPerformanceAlertsAsync(Guid societyId, string? severity = null, bool unacknowledgedOnly = false);
    Task<PerformanceReportExportResponseDto> ExportPerformanceReportAsync(Guid societyId, PerformanceReportExportDto dto);
}

/// <summary>
/// Service for vendor management
/// </summary>
public class VendorService : IVendorService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ISmsService _smsService;
    private readonly IPushNotificationService _pushNotificationService;
    private readonly ILogger<VendorService> _logger;

    private const string VendorPhotosContainer = "vendor-photos";
    private const string VendorDocumentsContainer = "vendor-documents";
    private const string ContractsContainer = "vendor-contracts";
    private const string WorkOrderPhotosContainer = "work-order-photos";

    public VendorService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        ISmsService smsService,
        IPushNotificationService pushNotificationService,
        ILogger<VendorService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _smsService = smsService;
        _pushNotificationService = pushNotificationService;
        _logger = logger;
    }

    #region Vendor CRUD

    public async Task<RegisterVendorResponseDto> RegisterVendorAsync(
        Guid societyId, RegisterVendorDto dto, Guid userId)
    {
        var response = new RegisterVendorResponseDto();

        try
        {
            // Check for duplicate
            var exists = await _context.Set<Vendor>()
                .AnyAsync(v => v.SocietyId == societyId &&
                              v.Name == dto.Name &&
                              !v.IsDeleted);

            if (exists)
            {
                response.Success = false;
                response.Message = "A vendor with this name already exists";
                return response;
            }

            // Generate vendor code
            var vendorCode = await GenerateVendorCodeAsync(societyId);

            // Upload photos
            string? profilePhotoUrl = null;
            string? logoUrl = null;

            if (!string.IsNullOrEmpty(dto.ProfilePhotoBase64))
            {
                profilePhotoUrl = await UploadFileAsync(
                    dto.ProfilePhotoBase64, $"profile-{vendorCode}", VendorPhotosContainer, "image/jpeg");
            }

            if (!string.IsNullOrEmpty(dto.LogoBase64))
            {
                logoUrl = await UploadFileAsync(
                    dto.LogoBase64, $"logo-{vendorCode}", VendorPhotosContainer, "image/png");
            }

            var vendor = new Vendor
            {
                VendorId = Guid.NewGuid(),
                SocietyId = societyId,
                Name = dto.Name,
                VendorCode = vendorCode,
                Category = dto.Category,
                SubCategory = dto.SubCategory,
                ServicesOffered = dto.ServicesOffered.Count > 0 ? JsonSerializer.Serialize(dto.ServicesOffered) : null,
                VendorType = dto.VendorType,
                ContactPerson = dto.ContactPerson,
                Designation = dto.Designation,
                PrimaryPhone = dto.PrimaryPhone,
                SecondaryPhone = dto.SecondaryPhone,
                Email = dto.Email,
                Website = dto.Website,
                Address = dto.Address,
                City = dto.City,
                State = dto.State,
                PinCode = dto.PinCode,
                GstNumber = dto.GstNumber,
                PanNumber = dto.PanNumber,
                RegistrationNumber = dto.RegistrationNumber,
                BusinessStartDate = dto.BusinessStartDate,
                BankName = dto.BankName,
                BankBranch = dto.BankBranch,
                AccountNumber = dto.AccountNumber,
                IfscCode = dto.IfscCode,
                AccountHolderName = dto.AccountHolderName,
                EmergencyContactName = dto.EmergencyContactName,
                EmergencyContactPhone = dto.EmergencyContactPhone,
                IsAvailable24x7 = dto.IsAvailable24x7,
                WorkingHours = dto.WorkingHours != null ? JsonSerializer.Serialize(dto.WorkingHours) : null,
                ServiceAreas = dto.ServiceAllBuildings ? "All" :
                    (dto.ServiceAreaBuildingIds?.Count > 0 ? JsonSerializer.Serialize(dto.ServiceAreaBuildingIds) : null),
                EnableSmsNotifications = dto.EnableSmsNotifications,
                EnableEmailNotifications = dto.EnableEmailNotifications,
                RenewalReminderDays = dto.RenewalReminderDays,
                Notes = dto.Notes,
                SpecialInstructions = dto.SpecialInstructions,
                ProfilePhotoUrl = profilePhotoUrl,
                LogoUrl = logoUrl,
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId
            };

            _context.Set<Vendor>().Add(vendor);
            await _context.SaveChangesAsync();

            response.Success = true;
            response.Message = "Vendor registered successfully";
            response.VendorId = vendor.VendorId;
            response.VendorCode = vendor.VendorCode;
            response.Status = vendor.Status;

            _logger.LogInformation("Vendor {VendorCode} registered for society {SocietyId}", vendorCode, societyId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering vendor");
            response.Success = false;
            response.Message = "Error registering vendor";
        }

        return response;
    }

    public async Task<VendorDetailDto?> GetVendorAsync(Guid vendorId)
    {
        var vendor = await _context.Set<Vendor>()
            .Include(v => v.CreatedByUser)
            .Include(v => v.VerifiedByUser)
            .Include(v => v.Contracts.Where(c => c.Status != "Cancelled"))
            .Include(v => v.Documents.Where(d => !d.IsDeleted))
            .Include(v => v.Ratings.OrderByDescending(r => r.CreatedAt).Take(5))
                .ThenInclude(r => r.RatedByUser)
            .Include(v => v.WorkOrders.OrderByDescending(w => w.CreatedAt).Take(5))
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
            return null;

        var dto = MapToVendorDetailDto(vendor);

        // Get statistics
        dto.Statistics = await GetVendorStatsAsync(vendorId);

        return dto;
    }

    public async Task<VendorDto?> UpdateVendorAsync(Guid vendorId, UpdateVendorDto dto, Guid userId)
    {
        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
            return null;

        // Update fields
        if (!string.IsNullOrEmpty(dto.Name)) vendor.Name = dto.Name;
        if (!string.IsNullOrEmpty(dto.Category)) vendor.Category = dto.Category;
        if (dto.SubCategory != null) vendor.SubCategory = dto.SubCategory;
        if (dto.ServicesOffered != null)
            vendor.ServicesOffered = dto.ServicesOffered.Count > 0 ? JsonSerializer.Serialize(dto.ServicesOffered) : null;
        if (!string.IsNullOrEmpty(dto.VendorType)) vendor.VendorType = dto.VendorType;
        if (dto.ContactPerson != null) vendor.ContactPerson = dto.ContactPerson;
        if (dto.Designation != null) vendor.Designation = dto.Designation;
        if (dto.PrimaryPhone != null) vendor.PrimaryPhone = dto.PrimaryPhone;
        if (dto.SecondaryPhone != null) vendor.SecondaryPhone = dto.SecondaryPhone;
        if (dto.Email != null) vendor.Email = dto.Email;
        if (dto.Website != null) vendor.Website = dto.Website;
        if (dto.Address != null) vendor.Address = dto.Address;
        if (dto.City != null) vendor.City = dto.City;
        if (dto.State != null) vendor.State = dto.State;
        if (dto.PinCode != null) vendor.PinCode = dto.PinCode;
        if (dto.GstNumber != null) vendor.GstNumber = dto.GstNumber;
        if (dto.PanNumber != null) vendor.PanNumber = dto.PanNumber;
        if (dto.RegistrationNumber != null) vendor.RegistrationNumber = dto.RegistrationNumber;
        if (dto.BusinessStartDate.HasValue) vendor.BusinessStartDate = dto.BusinessStartDate;
        if (dto.BankName != null) vendor.BankName = dto.BankName;
        if (dto.BankBranch != null) vendor.BankBranch = dto.BankBranch;
        if (dto.AccountNumber != null) vendor.AccountNumber = dto.AccountNumber;
        if (dto.IfscCode != null) vendor.IfscCode = dto.IfscCode;
        if (dto.AccountHolderName != null) vendor.AccountHolderName = dto.AccountHolderName;
        if (dto.EmergencyContactName != null) vendor.EmergencyContactName = dto.EmergencyContactName;
        if (dto.EmergencyContactPhone != null) vendor.EmergencyContactPhone = dto.EmergencyContactPhone;
        if (dto.IsAvailable24x7.HasValue) vendor.IsAvailable24x7 = dto.IsAvailable24x7.Value;
        if (dto.WorkingHours != null) vendor.WorkingHours = JsonSerializer.Serialize(dto.WorkingHours);
        if (dto.ServiceAllBuildings.HasValue && dto.ServiceAllBuildings.Value)
            vendor.ServiceAreas = "All";
        else if (dto.ServiceAreaBuildingIds != null)
            vendor.ServiceAreas = JsonSerializer.Serialize(dto.ServiceAreaBuildingIds);
        if (dto.EnableSmsNotifications.HasValue) vendor.EnableSmsNotifications = dto.EnableSmsNotifications.Value;
        if (dto.EnableEmailNotifications.HasValue) vendor.EnableEmailNotifications = dto.EnableEmailNotifications.Value;
        if (dto.RenewalReminderDays.HasValue) vendor.RenewalReminderDays = dto.RenewalReminderDays.Value;
        if (dto.Notes != null) vendor.Notes = dto.Notes;
        if (dto.SpecialInstructions != null) vendor.SpecialInstructions = dto.SpecialInstructions;

        // Handle photo uploads
        if (!string.IsNullOrEmpty(dto.ProfilePhotoBase64))
        {
            vendor.ProfilePhotoUrl = await UploadFileAsync(
                dto.ProfilePhotoBase64, $"profile-{vendor.VendorCode}", VendorPhotosContainer, "image/jpeg");
        }
        if (!string.IsNullOrEmpty(dto.LogoBase64))
        {
            vendor.LogoUrl = await UploadFileAsync(
                dto.LogoBase64, $"logo-{vendor.VendorCode}", VendorPhotosContainer, "image/png");
        }

        vendor.UpdatedAt = DateTime.UtcNow;
        vendor.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        return MapToVendorDto(vendor);
    }

    public async Task<bool> UpdateVendorStatusAsync(Guid vendorId, UpdateVendorStatusDto dto, Guid userId)
    {
        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
            return false;

        var validStatuses = new[] { "Active", "Inactive", "Blacklisted", "Suspended", "PendingApproval" };
        if (!validStatuses.Contains(dto.Status))
            return false;

        vendor.Status = dto.Status;
        vendor.UpdatedAt = DateTime.UtcNow;
        vendor.UpdatedBy = userId;

        if (!string.IsNullOrEmpty(dto.Reason))
        {
            vendor.Notes = string.IsNullOrEmpty(vendor.Notes)
                ? $"[{DateTime.UtcNow:yyyy-MM-dd}] Status changed to {dto.Status}: {dto.Reason}"
                : $"{vendor.Notes}\n[{DateTime.UtcNow:yyyy-MM-dd}] Status changed to {dto.Status}: {dto.Reason}";
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteVendorAsync(Guid vendorId, Guid userId)
    {
        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
            return false;

        // Check for active contracts
        var hasActiveContracts = await _context.Set<VendorContract>()
            .AnyAsync(c => c.VendorId == vendorId && c.Status == "Active");

        if (hasActiveContracts)
            return false; // Cannot delete vendor with active contracts

        vendor.IsDeleted = true;
        vendor.DeletedAt = DateTime.UtcNow;
        vendor.DeletedBy = userId;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<VendorSearchResultDto> SearchVendorsAsync(Guid societyId, VendorSearchDto searchDto)
    {
        var query = _context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId && !v.IsDeleted)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(searchDto.SearchText))
        {
            var search = searchDto.SearchText.ToLower();
            query = query.Where(v =>
                v.Name.ToLower().Contains(search) ||
                (v.VendorCode != null && v.VendorCode.ToLower().Contains(search)) ||
                (v.ContactPerson != null && v.ContactPerson.ToLower().Contains(search)) ||
                (v.PrimaryPhone != null && v.PrimaryPhone.Contains(search)));
        }

        if (!string.IsNullOrEmpty(searchDto.Category))
            query = query.Where(v => v.Category == searchDto.Category);

        if (!string.IsNullOrEmpty(searchDto.SubCategory))
            query = query.Where(v => v.SubCategory == searchDto.SubCategory);

        if (!string.IsNullOrEmpty(searchDto.VendorType))
            query = query.Where(v => v.VendorType == searchDto.VendorType);

        if (!string.IsNullOrEmpty(searchDto.Status))
            query = query.Where(v => v.Status == searchDto.Status);

        if (searchDto.IsVerified.HasValue)
            query = query.Where(v => v.IsVerified == searchDto.IsVerified.Value);

        if (searchDto.HasActiveContract.HasValue)
        {
            if (searchDto.HasActiveContract.Value)
                query = query.Where(v => v.ActiveContractId != null);
            else
                query = query.Where(v => v.ActiveContractId == null);
        }

        if (searchDto.MinRating.HasValue)
            query = query.Where(v => v.Rating >= searchDto.MinRating.Value);

        if (!string.IsNullOrEmpty(searchDto.City))
            query = query.Where(v => v.City == searchDto.City);

        var totalCount = await query.CountAsync();

        // Get category and status counts
        var allVendors = await query.ToListAsync();
        var categoryCounts = allVendors.GroupBy(v => v.Category).ToDictionary(g => g.Key, g => g.Count());
        var statusCounts = allVendors.GroupBy(v => v.Status).ToDictionary(g => g.Key, g => g.Count());

        // Apply sorting
        query = searchDto.SortBy?.ToLower() switch
        {
            "category" => searchDto.SortDescending
                ? query.OrderByDescending(v => v.Category)
                : query.OrderBy(v => v.Category),
            "rating" => searchDto.SortDescending
                ? query.OrderByDescending(v => v.Rating)
                : query.OrderBy(v => v.Rating),
            "completedjobs" => searchDto.SortDescending
                ? query.OrderByDescending(v => v.CompletedJobs)
                : query.OrderBy(v => v.CompletedJobs),
            "createdat" => searchDto.SortDescending
                ? query.OrderByDescending(v => v.CreatedAt)
                : query.OrderBy(v => v.CreatedAt),
            _ => searchDto.SortDescending
                ? query.OrderByDescending(v => v.Name)
                : query.OrderBy(v => v.Name)
        };

        // Apply pagination
        var vendors = await query
            .Skip((searchDto.Page - 1) * searchDto.PageSize)
            .Take(searchDto.PageSize)
            .ToListAsync();

        return new VendorSearchResultDto
        {
            Vendors = vendors.Select(MapToVendorSummaryDto).ToList(),
            TotalCount = totalCount,
            Page = searchDto.Page,
            PageSize = searchDto.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)searchDto.PageSize),
            CategoryCounts = categoryCounts,
            StatusCounts = statusCounts
        };
    }

    public async Task<bool> VerifyVendorAsync(Guid vendorId, Guid userId)
    {
        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
            return false;

        vendor.IsVerified = true;
        vendor.VerifiedAt = DateTime.UtcNow;
        vendor.VerifiedBy = userId;
        vendor.UpdatedAt = DateTime.UtcNow;
        vendor.UpdatedBy = userId;

        await _context.SaveChangesAsync();
        return true;
    }

    #endregion

    #region Contracts

    public async Task<CreateContractResponseDto> CreateContractAsync(
        Guid vendorId, CreateVendorContractDto dto, Guid userId)
    {
        var response = new CreateContractResponseDto();

        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
        {
            response.Success = false;
            response.Message = "Vendor not found";
            return response;
        }

        // Generate contract number
        var contractNumber = await GenerateContractNumberAsync(vendor.SocietyId);

        // Calculate duration
        var durationMonths = (int)((dto.EndDate - dto.StartDate).TotalDays / 30);

        // Upload contract document
        string? documentUrl = null;
        if (!string.IsNullOrEmpty(dto.ContractDocumentBase64))
        {
            documentUrl = await UploadFileAsync(
                dto.ContractDocumentBase64,
                dto.ContractDocumentFileName ?? $"contract-{contractNumber}",
                ContractsContainer,
                "application/pdf");
        }

        var contract = new VendorContract
        {
            ContractId = Guid.NewGuid(),
            VendorId = vendorId,
            SocietyId = vendor.SocietyId,
            ContractTitle = dto.ContractTitle,
            ContractNumber = contractNumber,
            ContractType = dto.ContractType,
            Description = dto.Description,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            DurationMonths = durationMonths,
            AutoRenew = dto.AutoRenew,
            ContractValue = dto.ContractValue,
            PaymentFrequency = dto.PaymentFrequency,
            PaymentAmount = dto.PaymentAmount ?? (dto.ContractValue / durationMonths),
            PaymentDueDay = dto.PaymentDueDay,
            SecurityDeposit = dto.SecurityDeposit,
            PaymentTerms = dto.PaymentTerms,
            ScopeOfWork = dto.ScopeOfWork,
            Deliverables = dto.Deliverables,
            TermsAndConditions = dto.TermsAndConditions,
            PenaltyClause = dto.PenaltyClause,
            SlaTerms = dto.SlaTerms,
            ResponseTimeHours = dto.ResponseTimeHours,
            ResolutionTimeHours = dto.ResolutionTimeHours,
            ContractDocumentUrl = documentUrl,
            Notes = dto.Notes,
            Status = dto.ActivateImmediately ? "Active" : "Draft",
            ActivatedAt = dto.ActivateImmediately ? DateTime.UtcNow : null,
            ActivatedBy = dto.ActivateImmediately ? userId : null,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Set<VendorContract>().Add(contract);

        // Update vendor's active contract if activating
        if (dto.ActivateImmediately)
        {
            vendor.ActiveContractId = contract.ContractId;
            vendor.ContractStartDate = contract.StartDate;
            vendor.ContractEndDate = contract.EndDate;
            vendor.ContractValue = contract.ContractValue;
            vendor.PaymentTerms = contract.PaymentFrequency;
        }

        // Schedule renewal reminder
        await ScheduleRenewalReminderAsync(vendor, contract);

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Contract created successfully";
        response.ContractId = contract.ContractId;
        response.ContractNumber = contract.ContractNumber;
        response.Status = contract.Status;
        response.StartDate = contract.StartDate;
        response.EndDate = contract.EndDate;

        return response;
    }

    public async Task<VendorContractDto?> GetContractAsync(Guid contractId)
    {
        var contract = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .Include(c => c.CreatedByUser)
            .FirstOrDefaultAsync(c => c.ContractId == contractId);

        return contract != null ? MapToContractDto(contract) : null;
    }

    public async Task<VendorContractDto?> UpdateContractAsync(
        Guid contractId, UpdateVendorContractDto dto, Guid userId)
    {
        var contract = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .FirstOrDefaultAsync(c => c.ContractId == contractId);

        if (contract == null)
            return null;

        if (contract.Status == "Terminated" || contract.Status == "Cancelled")
            return null;

        if (!string.IsNullOrEmpty(dto.ContractTitle)) contract.ContractTitle = dto.ContractTitle;
        if (dto.Description != null) contract.Description = dto.Description;
        if (dto.EndDate.HasValue)
        {
            contract.EndDate = dto.EndDate.Value;
            contract.DurationMonths = (int)((dto.EndDate.Value - contract.StartDate).TotalDays / 30);
        }
        if (dto.AutoRenew.HasValue) contract.AutoRenew = dto.AutoRenew.Value;
        if (dto.ContractValue.HasValue) contract.ContractValue = dto.ContractValue.Value;
        if (dto.PaymentAmount.HasValue) contract.PaymentAmount = dto.PaymentAmount.Value;
        if (dto.PaymentDueDay.HasValue) contract.PaymentDueDay = dto.PaymentDueDay.Value;
        if (dto.SecurityDeposit.HasValue) contract.SecurityDeposit = dto.SecurityDeposit.Value;
        if (dto.PaymentTerms != null) contract.PaymentTerms = dto.PaymentTerms;
        if (dto.ScopeOfWork != null) contract.ScopeOfWork = dto.ScopeOfWork;
        if (dto.Deliverables != null) contract.Deliverables = dto.Deliverables;
        if (dto.TermsAndConditions != null) contract.TermsAndConditions = dto.TermsAndConditions;
        if (dto.SlaTerms != null) contract.SlaTerms = dto.SlaTerms;
        if (dto.ResponseTimeHours.HasValue) contract.ResponseTimeHours = dto.ResponseTimeHours.Value;
        if (dto.ResolutionTimeHours.HasValue) contract.ResolutionTimeHours = dto.ResolutionTimeHours.Value;
        if (dto.Notes != null) contract.Notes = dto.Notes;

        contract.UpdatedAt = DateTime.UtcNow;
        contract.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        return MapToContractDto(contract);
    }

    public async Task<bool> ActivateContractAsync(Guid contractId, Guid userId)
    {
        var contract = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .FirstOrDefaultAsync(c => c.ContractId == contractId);

        if (contract == null || contract.Status != "Draft")
            return false;

        contract.Status = "Active";
        contract.ActivatedAt = DateTime.UtcNow;
        contract.ActivatedBy = userId;
        contract.UpdatedAt = DateTime.UtcNow;
        contract.UpdatedBy = userId;

        // Update vendor's active contract
        if (contract.Vendor != null)
        {
            contract.Vendor.ActiveContractId = contract.ContractId;
            contract.Vendor.ContractStartDate = contract.StartDate;
            contract.Vendor.ContractEndDate = contract.EndDate;
            contract.Vendor.ContractValue = contract.ContractValue;
            contract.Vendor.PaymentTerms = contract.PaymentFrequency;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> TerminateContractAsync(Guid contractId, TerminateContractDto dto, Guid userId)
    {
        var contract = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .FirstOrDefaultAsync(c => c.ContractId == contractId);

        if (contract == null || contract.Status != "Active")
            return false;

        contract.Status = "Terminated";
        contract.TerminatedAt = dto.EffectiveDate ?? DateTime.UtcNow;
        contract.TerminatedBy = userId;
        contract.TerminationReason = dto.Reason;
        contract.UpdatedAt = DateTime.UtcNow;
        contract.UpdatedBy = userId;

        // Clear vendor's active contract if this was it
        if (contract.Vendor != null && contract.Vendor.ActiveContractId == contract.ContractId)
        {
            contract.Vendor.ActiveContractId = null;
            contract.Vendor.ContractStartDate = null;
            contract.Vendor.ContractEndDate = null;
            contract.Vendor.ContractValue = null;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<CreateContractResponseDto> RenewContractAsync(
        Guid contractId, RenewContractDto dto, Guid userId)
    {
        var response = new CreateContractResponseDto();

        var oldContract = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .FirstOrDefaultAsync(c => c.ContractId == contractId);

        if (oldContract == null)
        {
            response.Success = false;
            response.Message = "Contract not found";
            return response;
        }

        // Generate new contract number
        var contractNumber = await GenerateContractNumberAsync(oldContract.SocietyId);
        var durationMonths = (int)((dto.NewEndDate - dto.NewStartDate).TotalDays / 30);

        // Upload new document if provided
        string? documentUrl = oldContract.ContractDocumentUrl;
        if (!string.IsNullOrEmpty(dto.NewContractDocumentBase64))
        {
            documentUrl = await UploadFileAsync(
                dto.NewContractDocumentBase64,
                $"contract-{contractNumber}",
                ContractsContainer,
                "application/pdf");
        }

        var newContract = new VendorContract
        {
            ContractId = Guid.NewGuid(),
            VendorId = oldContract.VendorId,
            SocietyId = oldContract.SocietyId,
            ContractTitle = $"{oldContract.ContractTitle} (Renewed)",
            ContractNumber = contractNumber,
            ContractType = oldContract.ContractType,
            Description = oldContract.Description,
            StartDate = dto.NewStartDate,
            EndDate = dto.NewEndDate,
            DurationMonths = durationMonths,
            AutoRenew = oldContract.AutoRenew,
            ContractValue = dto.NewContractValue ?? oldContract.ContractValue,
            PaymentFrequency = oldContract.PaymentFrequency,
            PaymentAmount = dto.NewPaymentAmount ?? oldContract.PaymentAmount,
            PaymentDueDay = oldContract.PaymentDueDay,
            SecurityDeposit = oldContract.SecurityDeposit,
            SecurityDepositPaid = oldContract.SecurityDepositPaid,
            PaymentTerms = oldContract.PaymentTerms,
            ScopeOfWork = dto.CopyTerms ? oldContract.ScopeOfWork : dto.UpdatedTerms,
            Deliverables = dto.CopyTerms ? oldContract.Deliverables : null,
            TermsAndConditions = dto.CopyTerms ? oldContract.TermsAndConditions : null,
            PenaltyClause = dto.CopyTerms ? oldContract.PenaltyClause : null,
            SlaTerms = dto.CopyTerms ? oldContract.SlaTerms : null,
            ResponseTimeHours = oldContract.ResponseTimeHours,
            ResolutionTimeHours = oldContract.ResolutionTimeHours,
            ContractDocumentUrl = documentUrl,
            Status = "Active",
            ActivatedAt = DateTime.UtcNow,
            ActivatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Set<VendorContract>().Add(newContract);

        // Update old contract
        oldContract.Status = "Renewed";
        oldContract.RenewedContractId = newContract.ContractId;
        oldContract.UpdatedAt = DateTime.UtcNow;
        oldContract.UpdatedBy = userId;

        // Update vendor's active contract
        if (oldContract.Vendor != null)
        {
            oldContract.Vendor.ActiveContractId = newContract.ContractId;
            oldContract.Vendor.ContractStartDate = newContract.StartDate;
            oldContract.Vendor.ContractEndDate = newContract.EndDate;
            oldContract.Vendor.ContractValue = newContract.ContractValue;
        }

        // Schedule new renewal reminder
        if (oldContract.Vendor != null)
        {
            await ScheduleRenewalReminderAsync(oldContract.Vendor, newContract);
        }

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Contract renewed successfully";
        response.ContractId = newContract.ContractId;
        response.ContractNumber = newContract.ContractNumber;
        response.Status = newContract.Status;
        response.StartDate = newContract.StartDate;
        response.EndDate = newContract.EndDate;

        return response;
    }

    public async Task<List<VendorContractDto>> GetVendorContractsAsync(Guid vendorId)
    {
        var contracts = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .Include(c => c.CreatedByUser)
            .Where(c => c.VendorId == vendorId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return contracts.Select(MapToContractDto).ToList();
    }

    public async Task<bool> UploadSignedContractAsync(
        Guid contractId, string base64File, string fileName, Guid userId)
    {
        var contract = await _context.Set<VendorContract>()
            .FirstOrDefaultAsync(c => c.ContractId == contractId);

        if (contract == null)
            return false;

        var signedCopyUrl = await UploadFileAsync(base64File, $"signed-{fileName}", ContractsContainer, "application/pdf");

        contract.SignedCopyUrl = signedCopyUrl;
        contract.UpdatedAt = DateTime.UtcNow;
        contract.UpdatedBy = userId;

        await _context.SaveChangesAsync();
        return true;
    }

    #endregion

    #region Documents

    public async Task<UploadDocumentResponseDto> UploadDocumentAsync(
        Guid vendorId, UploadVendorDocumentDto dto, Guid userId)
    {
        var response = new UploadDocumentResponseDto();

        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
        {
            response.Success = false;
            response.Message = "Vendor not found";
            return response;
        }

        // Determine content type
        var extension = Path.GetExtension(dto.FileName).ToLower();
        var contentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".doc" or ".docx" => "application/msword",
            _ => "application/octet-stream"
        };

        // Upload file
        var fileUrl = await UploadFileAsync(dto.FileBase64, dto.FileName, VendorDocumentsContainer, contentType);

        if (string.IsNullOrEmpty(fileUrl))
        {
            response.Success = false;
            response.Message = "Failed to upload file";
            return response;
        }

        var document = new VendorDocument
        {
            DocumentId = Guid.NewGuid(),
            VendorId = vendorId,
            ContractId = dto.ContractId,
            DocumentName = dto.DocumentName,
            DocumentType = dto.DocumentType,
            Description = dto.Description,
            FileUrl = fileUrl,
            FileName = dto.FileName,
            FileType = contentType,
            FileSizeBytes = Convert.FromBase64String(dto.FileBase64).Length,
            IssueDate = dto.IssueDate,
            ExpiryDate = dto.ExpiryDate,
            HasExpiry = dto.ExpiryDate.HasValue,
            UploadedAt = DateTime.UtcNow,
            UploadedBy = userId
        };

        _context.Set<VendorDocument>().Add(document);

        // Schedule expiry reminder if has expiry
        if (dto.ExpiryDate.HasValue)
        {
            await ScheduleDocumentExpiryReminderAsync(vendor, document);
            response.ExpiryReminderScheduled = true;
        }

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Document uploaded successfully";
        response.DocumentId = document.DocumentId;
        response.FileUrl = document.FileUrl;

        return response;
    }

    public async Task<VendorDocumentDto?> GetDocumentAsync(Guid documentId)
    {
        var document = await _context.Set<VendorDocument>()
            .Include(d => d.UploadedByUser)
            .FirstOrDefaultAsync(d => d.DocumentId == documentId && !d.IsDeleted);

        return document != null ? MapToDocumentDto(document) : null;
    }

    public async Task<List<VendorDocumentDto>> GetVendorDocumentsAsync(Guid vendorId, string? documentType = null)
    {
        var query = _context.Set<VendorDocument>()
            .Include(d => d.UploadedByUser)
            .Where(d => d.VendorId == vendorId && !d.IsDeleted);

        if (!string.IsNullOrEmpty(documentType))
            query = query.Where(d => d.DocumentType == documentType);

        var documents = await query
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync();

        return documents.Select(MapToDocumentDto).ToList();
    }

    public async Task<bool> VerifyDocumentAsync(Guid documentId, VerifyDocumentDto dto, Guid userId)
    {
        var document = await _context.Set<VendorDocument>()
            .FirstOrDefaultAsync(d => d.DocumentId == documentId && !d.IsDeleted);

        if (document == null)
            return false;

        document.IsVerified = dto.IsVerified;
        document.VerifiedAt = DateTime.UtcNow;
        document.VerifiedBy = userId;
        document.VerificationNotes = dto.Notes;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteDocumentAsync(Guid documentId, Guid userId)
    {
        var document = await _context.Set<VendorDocument>()
            .FirstOrDefaultAsync(d => d.DocumentId == documentId && !d.IsDeleted);

        if (document == null)
            return false;

        document.IsDeleted = true;
        await _context.SaveChangesAsync();
        return true;
    }

    #endregion

    #region Ratings

    public async Task<VendorRatingDto?> RateVendorAsync(
        Guid vendorId, RateVendorDto dto, Guid userId, Guid? unitId)
    {
        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
            return null;

        var rating = new VendorRating
        {
            RatingId = Guid.NewGuid(),
            VendorId = vendorId,
            SocietyId = vendor.SocietyId,
            WorkOrderId = dto.WorkOrderId,
            RatedBy = userId,
            UnitId = unitId,
            OverallRating = dto.OverallRating,
            QualityRating = dto.QualityRating,
            TimelinessRating = dto.TimelinessRating,
            CommunicationRating = dto.CommunicationRating,
            ValueForMoneyRating = dto.ValueForMoneyRating,
            Review = dto.Review,
            Pros = dto.Pros,
            Cons = dto.Cons,
            WouldRecommend = dto.WouldRecommend,
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<VendorRating>().Add(rating);

        // Update vendor's average rating
        var allRatings = await _context.Set<VendorRating>()
            .Where(r => r.VendorId == vendorId && r.IsApproved)
            .Select(r => r.OverallRating)
            .ToListAsync();

        allRatings.Add(dto.OverallRating);
        vendor.Rating = (decimal)allRatings.Average();
        vendor.TotalRatings = allRatings.Count;

        await _context.SaveChangesAsync();

        return await GetRatingDtoAsync(rating.RatingId);
    }

    public async Task<List<VendorRatingDto>> GetVendorRatingsAsync(Guid vendorId, int limit = 10)
    {
        var ratings = await _context.Set<VendorRating>()
            .Include(r => r.RatedByUser)
            .Include(r => r.Unit)
            .Include(r => r.WorkOrder)
            .Where(r => r.VendorId == vendorId && r.IsVisible)
            .OrderByDescending(r => r.CreatedAt)
            .Take(limit)
            .ToListAsync();

        return ratings.Select(MapToRatingDto).ToList();
    }

    public async Task<bool> RespondToRatingAsync(Guid ratingId, RespondToRatingDto dto)
    {
        var rating = await _context.Set<VendorRating>()
            .FirstOrDefaultAsync(r => r.RatingId == ratingId);

        if (rating == null)
            return false;

        rating.VendorResponse = dto.Response;
        rating.RespondedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    private async Task<VendorRatingDto?> GetRatingDtoAsync(Guid ratingId)
    {
        var rating = await _context.Set<VendorRating>()
            .Include(r => r.RatedByUser)
            .Include(r => r.Unit)
            .Include(r => r.WorkOrder)
            .Include(r => r.Vendor)
            .FirstOrDefaultAsync(r => r.RatingId == ratingId);

        return rating != null ? MapToRatingDto(rating) : null;
    }

    #endregion

    #region Work Orders

    public async Task<CreateWorkOrderResponseDto> CreateWorkOrderAsync(
        Guid societyId, CreateWorkOrderDto dto, Guid userId)
    {
        var response = new CreateWorkOrderResponseDto();

        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == dto.VendorId && !v.IsDeleted);

        if (vendor == null)
        {
            response.Success = false;
            response.Message = "Vendor not found";
            return response;
        }

        // Generate work order number
        var workOrderNumber = await GenerateWorkOrderNumberAsync(societyId);

        // Upload before photo if provided
        string? beforePhotoUrl = null;
        if (!string.IsNullOrEmpty(dto.BeforePhotoBase64))
        {
            beforePhotoUrl = await UploadFileAsync(
                dto.BeforePhotoBase64, $"before-{workOrderNumber}", WorkOrderPhotosContainer, "image/jpeg");
        }

        var workOrder = new VendorWorkOrder
        {
            WorkOrderId = Guid.NewGuid(),
            VendorId = dto.VendorId,
            SocietyId = societyId,
            ContractId = dto.ContractId,
            ComplaintId = dto.ComplaintId,
            WorkOrderNumber = workOrderNumber,
            Title = dto.Title,
            Description = dto.Description,
            WorkType = dto.WorkType,
            Priority = dto.Priority,
            BuildingId = dto.BuildingId,
            UnitId = dto.UnitId,
            Location = dto.Location,
            ScheduledDate = dto.ScheduledDate,
            ScheduledTime = !string.IsNullOrEmpty(dto.ScheduledTime)
                ? TimeSpan.Parse(dto.ScheduledTime)
                : null,
            EstimatedHours = dto.EstimatedHours,
            EstimatedCost = dto.EstimatedCost,
            BeforePhotoUrl = beforePhotoUrl,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Set<VendorWorkOrder>().Add(workOrder);
        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Work order created successfully";
        response.WorkOrderId = workOrder.WorkOrderId;
        response.WorkOrderNumber = workOrder.WorkOrderNumber;
        response.Status = workOrder.Status;

        return response;
    }

    public async Task<WorkOrderDto?> GetWorkOrderAsync(Guid workOrderId)
    {
        var workOrder = await _context.Set<VendorWorkOrder>()
            .Include(w => w.Vendor)
            .Include(w => w.Building)
            .Include(w => w.Unit)
            .Include(w => w.CreatedByUser)
            .Include(w => w.Rating)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        return workOrder != null ? MapToWorkOrderDto(workOrder) : null;
    }

    public async Task<WorkOrderDto?> UpdateWorkOrderStatusAsync(
        Guid workOrderId, UpdateWorkOrderStatusDto dto, Guid userId)
    {
        var workOrder = await _context.Set<VendorWorkOrder>()
            .Include(w => w.Vendor)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
            return null;

        var validStatuses = new[] { "Pending", "Assigned", "InProgress", "OnHold", "Completed", "Cancelled", "Verified" };
        if (!validStatuses.Contains(dto.Status))
            return null;

        workOrder.Status = dto.Status;
        workOrder.StatusNotes = dto.Notes;
        workOrder.UpdatedAt = DateTime.UtcNow;
        workOrder.UpdatedBy = userId;

        if (dto.Status == "InProgress" && !workOrder.StartedAt.HasValue)
        {
            workOrder.StartedAt = DateTime.UtcNow;
        }

        if (dto.Status == "Completed")
        {
            workOrder.CompletedAt = DateTime.UtcNow;
            workOrder.ActualHours = dto.ActualHours;
            workOrder.ActualCost = dto.ActualCost;
            workOrder.MaterialCost = dto.MaterialCost;
            workOrder.LaborCost = dto.LaborCost;
            workOrder.WorkDoneDescription = dto.WorkDoneDescription;

            if (!string.IsNullOrEmpty(dto.AfterPhotoBase64))
            {
                workOrder.AfterPhotoUrl = await UploadFileAsync(
                    dto.AfterPhotoBase64, $"after-{workOrder.WorkOrderNumber}", WorkOrderPhotosContainer, "image/jpeg");
            }

            // Update vendor's completed jobs count
            if (workOrder.Vendor != null)
            {
                workOrder.Vendor.CompletedJobs++;
            }
        }

        await _context.SaveChangesAsync();

        return await GetWorkOrderAsync(workOrderId);
    }

    public async Task<WorkOrderSearchResultDto> SearchWorkOrdersAsync(Guid societyId, WorkOrderSearchDto searchDto)
    {
        var query = _context.Set<VendorWorkOrder>()
            .Include(w => w.Vendor)
            .Include(w => w.Building)
            .Include(w => w.Unit)
            .Where(w => w.SocietyId == societyId)
            .AsQueryable();

        if (searchDto.VendorId.HasValue)
            query = query.Where(w => w.VendorId == searchDto.VendorId.Value);

        if (!string.IsNullOrEmpty(searchDto.Status))
            query = query.Where(w => w.Status == searchDto.Status);

        if (!string.IsNullOrEmpty(searchDto.WorkType))
            query = query.Where(w => w.WorkType == searchDto.WorkType);

        if (!string.IsNullOrEmpty(searchDto.Priority))
            query = query.Where(w => w.Priority == searchDto.Priority);

        if (searchDto.BuildingId.HasValue)
            query = query.Where(w => w.BuildingId == searchDto.BuildingId.Value);

        if (searchDto.UnitId.HasValue)
            query = query.Where(w => w.UnitId == searchDto.UnitId.Value);

        if (searchDto.FromDate.HasValue)
            query = query.Where(w => w.CreatedAt >= searchDto.FromDate.Value);

        if (searchDto.ToDate.HasValue)
            query = query.Where(w => w.CreatedAt < searchDto.ToDate.Value.AddDays(1));

        if (!string.IsNullOrEmpty(searchDto.SearchText))
        {
            var search = searchDto.SearchText.ToLower();
            query = query.Where(w =>
                w.WorkOrderNumber.ToLower().Contains(search) ||
                w.Title.ToLower().Contains(search));
        }

        query = searchDto.SortBy?.ToLower() switch
        {
            "scheduleddate" => searchDto.SortDescending
                ? query.OrderByDescending(w => w.ScheduledDate)
                : query.OrderBy(w => w.ScheduledDate),
            "status" => searchDto.SortDescending
                ? query.OrderByDescending(w => w.Status)
                : query.OrderBy(w => w.Status),
            "priority" => searchDto.SortDescending
                ? query.OrderByDescending(w => w.Priority)
                : query.OrderBy(w => w.Priority),
            _ => searchDto.SortDescending
                ? query.OrderByDescending(w => w.CreatedAt)
                : query.OrderBy(w => w.CreatedAt)
        };

        var workOrders = await query
            .Skip((searchDto.Page - 1) * searchDto.PageSize)
            .Take(searchDto.PageSize)
            .ToListAsync();

        var totalCount = await _context.Set<VendorWorkOrder>()
            .Where(w => w.SocietyId == societyId)
            .CountAsync();

        return new WorkOrderSearchResultDto
        {
            WorkOrders = workOrders.Select(MapToWorkOrderDto).ToList(),
            TotalCount = totalCount,
            Page = searchDto.Page,
            PageSize = searchDto.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)searchDto.PageSize)
        };
    }

    public async Task<bool> VerifyWorkOrderAsync(Guid workOrderId, VerifyWorkOrderDto dto, Guid userId)
    {
        var workOrder = await _context.Set<VendorWorkOrder>()
            .Include(w => w.Complaint)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null || workOrder.Status != "Completed")
            return false;

        var oldStatus = workOrder.Status;

        if (dto.IsApproved)
        {
            workOrder.IsVerified = true;
            workOrder.VerifiedAt = DateTime.UtcNow;
            workOrder.VerifiedBy = userId;
            workOrder.VerificationNotes = dto.Notes;
            workOrder.Status = "Verified";

            // Update complaint status if linked
            if (dto.UpdateComplaintStatus && workOrder.Complaint != null)
            {
                workOrder.Complaint.Status = "Resolved";
                workOrder.Complaint.ResolvedAt = DateTime.UtcNow;
                workOrder.Complaint.ResolvedBy = userId;
                workOrder.Complaint.ResolutionNotes = $"Work order {workOrder.WorkOrderNumber} completed and verified";
            }
        }
        else
        {
            workOrder.Status = "InProgress";
            workOrder.VerificationNotes = dto.RejectionReason;
        }

        workOrder.UpdatedAt = DateTime.UtcNow;
        workOrder.UpdatedBy = userId;

        AddWorkOrderStatusHistory(workOrder.WorkOrderId, oldStatus, workOrder.Status, dto.Notes ?? dto.RejectionReason, userId);

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<CreateWorkOrderResponseDto> CreateWorkOrderFromComplaintAsync(
        Guid societyId, CreateWorkOrderFromComplaintDto dto, Guid userId)
    {
        var response = new CreateWorkOrderResponseDto();

        // Get complaint details
        var complaint = await _context.Complaints
            .Include(c => c.Unit).ThenInclude(u => u!.Building)
            .Include(c => c.Category)
            .FirstOrDefaultAsync(c => c.ComplaintId == dto.ComplaintId);

        if (complaint == null)
        {
            response.Success = false;
            response.Message = "Complaint not found";
            return response;
        }

        // Check if work order already exists for this complaint
        var existingWorkOrder = await _context.Set<VendorWorkOrder>()
            .FirstOrDefaultAsync(w => w.ComplaintId == dto.ComplaintId && w.Status != "Cancelled");

        if (existingWorkOrder != null)
        {
            response.Success = false;
            response.Message = $"Work order {existingWorkOrder.WorkOrderNumber} already exists for this complaint";
            return response;
        }

        // Create work order
        var createDto = new CreateWorkOrderDto
        {
            VendorId = dto.VendorId,
            ContractId = dto.ContractId,
            ComplaintId = dto.ComplaintId,
            Title = dto.CustomTitle ?? complaint.Subject,
            Description = $"{complaint.Description}\n\n{dto.AdditionalDescription ?? ""}".Trim(),
            WorkType = dto.WorkType,
            Priority = complaint.Urgency,
            BuildingId = complaint.BuildingId,
            UnitId = complaint.UnitId,
            Location = complaint.Location,
            ScheduledDate = dto.ScheduledDate ?? complaint.ScheduledVisitDate,
            ScheduledTime = dto.ScheduledTime,
            EstimatedHours = dto.EstimatedHours,
            EstimatedCost = dto.EstimatedCost,
            BeforePhotoBase64 = dto.BeforePhotoBase64
        };

        response = await CreateWorkOrderAsync(societyId, createDto, userId);

        if (response.Success)
        {
            // Update complaint
            complaint.AssignedVendorId = dto.VendorId;
            complaint.AssignmentType = "Vendor";
            complaint.AssignedAt = DateTime.UtcNow;
            complaint.Status = "InProgress";
            complaint.SubStatus = "VendorAssigned";
            complaint.AssignmentNotes = $"Work order {response.WorkOrderNumber} created";

            await _context.SaveChangesAsync();
        }

        return response;
    }

    public async Task<WorkOrderDetailDto?> GetWorkOrderDetailAsync(Guid workOrderId)
    {
        var workOrder = await _context.Set<VendorWorkOrder>()
            .Include(w => w.Vendor)
            .Include(w => w.Contract)
            .Include(w => w.Complaint).ThenInclude(c => c!.Category)
            .Include(w => w.Building)
            .Include(w => w.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(w => w.CreatedByUser)
            .Include(w => w.Rating)
            .Include(w => w.StatusHistory).ThenInclude(h => h.ChangedByUser)
            .Include(w => w.Materials)
            .Include(w => w.LaborEntries)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
            return null;

        var verifiedByUser = workOrder.VerifiedBy.HasValue
            ? await _context.Users.FindAsync(workOrder.VerifiedBy.Value)
            : null;

        var detail = new WorkOrderDetailDto
        {
            WorkOrderId = workOrder.WorkOrderId,
            VendorId = workOrder.VendorId,
            VendorName = workOrder.Vendor?.Name ?? string.Empty,
            VendorPhone = workOrder.Vendor?.PrimaryPhone,
            VendorEmail = workOrder.Vendor?.Email,
            VendorCategory = workOrder.Vendor?.Category,
            ContractId = workOrder.ContractId,
            ContractTitle = workOrder.Contract?.ContractTitle,
            ContractNumber = workOrder.Contract?.ContractNumber,
            ComplaintId = workOrder.ComplaintId,
            ComplaintNumber = workOrder.Complaint?.ComplaintNumber,
            ComplaintSubject = workOrder.Complaint?.Subject,
            ComplaintStatus = workOrder.Complaint?.Status,
            ComplaintUrgency = workOrder.Complaint?.Urgency,
            WorkOrderNumber = workOrder.WorkOrderNumber,
            Title = workOrder.Title,
            Description = workOrder.Description,
            WorkType = workOrder.WorkType,
            Priority = workOrder.Priority,
            BuildingId = workOrder.BuildingId,
            BuildingName = workOrder.Building?.Name,
            UnitId = workOrder.UnitId,
            UnitNumber = workOrder.Unit?.UnitNumber,
            ResidentName = workOrder.Unit?.PrimaryOwner?.FullName,
            ResidentPhone = workOrder.Unit?.PrimaryOwner?.Mobile,
            Location = workOrder.Location,
            ScheduledDate = workOrder.ScheduledDate,
            ScheduledTime = workOrder.ScheduledTime,
            StartedAt = workOrder.StartedAt,
            CompletedAt = workOrder.CompletedAt,
            EstimatedHours = workOrder.EstimatedHours,
            ActualHours = workOrder.ActualHours,
            EstimatedCost = workOrder.EstimatedCost,
            ActualCost = workOrder.ActualCost,
            MaterialCost = workOrder.MaterialCost,
            LaborCost = workOrder.LaborCost,
            Status = workOrder.Status,
            StatusNotes = workOrder.StatusNotes,
            WorkDoneDescription = workOrder.WorkDoneDescription,
            BeforePhotoUrl = workOrder.BeforePhotoUrl,
            AfterPhotoUrl = workOrder.AfterPhotoUrl,
            IsVerified = workOrder.IsVerified,
            VerifiedAt = workOrder.VerifiedAt,
            VerifiedByName = verifiedByUser?.FullName,
            HasRating = workOrder.Rating != null,
            Rating = workOrder.Rating?.OverallRating,
            CreatedAt = workOrder.CreatedAt,
            CreatedByName = workOrder.CreatedByUser?.FullName,
            Materials = workOrder.Materials.Select(m => new WorkOrderMaterialDto
            {
                MaterialId = m.MaterialId,
                MaterialName = m.MaterialName,
                Description = m.Description,
                Quantity = m.Quantity,
                Unit = m.Unit,
                UnitCost = m.UnitCost,
                TotalCost = m.TotalCost,
                IsProvidedByVendor = m.IsProvidedByVendor,
                InvoiceNumber = m.InvoiceNumber,
                InvoiceUrl = m.InvoiceUrl,
                CreatedAt = m.CreatedAt
            }).ToList(),
            LaborEntries = workOrder.LaborEntries.Select(l => new WorkOrderLaborDto
            {
                LaborId = l.LaborId,
                WorkerName = l.WorkerName,
                WorkerRole = l.WorkerRole,
                WorkerContact = l.WorkerContact,
                WorkDate = l.WorkDate,
                StartTime = l.StartTime,
                EndTime = l.EndTime,
                HoursWorked = l.HoursWorked,
                HourlyRate = l.HourlyRate,
                TotalCost = l.TotalCost,
                WorkDescription = l.WorkDescription
            }).ToList(),
            TotalMaterialCost = workOrder.Materials.Sum(m => m.TotalCost),
            TotalLaborCost = workOrder.LaborEntries.Sum(l => l.TotalCost),
            StatusHistory = workOrder.StatusHistory
                .OrderByDescending(h => h.ChangedAt)
                .Select(h => new WorkOrderStatusHistoryDto
                {
                    HistoryId = h.HistoryId,
                    FromStatus = h.FromStatus,
                    ToStatus = h.ToStatus,
                    Notes = h.Notes,
                    Location = h.Location,
                    HoursWorked = h.HoursWorked,
                    CostIncurred = h.CostIncurred,
                    PhotoUrl = h.PhotoUrl,
                    ChangedAt = h.ChangedAt,
                    ChangedByName = h.ChangedByUser?.FullName
                }).ToList()
        };

        return detail;
    }

    public async Task<WorkOrderOperationResponseDto> CompleteWorkOrderAsync(
        Guid workOrderId, CompleteWorkOrderDto dto, Guid userId)
    {
        var response = new WorkOrderOperationResponseDto { WorkOrderId = workOrderId };

        var workOrder = await _context.Set<VendorWorkOrder>()
            .Include(w => w.Vendor)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
        {
            response.Success = false;
            response.Message = "Work order not found";
            return response;
        }

        if (workOrder.Status == "Completed" || workOrder.Status == "Verified" || workOrder.Status == "Cancelled")
        {
            response.Success = false;
            response.Message = $"Cannot complete work order in {workOrder.Status} status";
            return response;
        }

        response.PreviousStatus = workOrder.Status;

        workOrder.Status = "Completed";
        workOrder.CompletedAt = DateTime.UtcNow;
        workOrder.ActualHours = dto.ActualHours;
        workOrder.ActualCost = dto.ActualCost;
        workOrder.MaterialCost = dto.MaterialCost;
        workOrder.LaborCost = dto.LaborCost;
        workOrder.WorkDoneDescription = dto.WorkDoneDescription;
        workOrder.StatusNotes = dto.CompletionNotes;
        workOrder.UpdatedAt = DateTime.UtcNow;
        workOrder.UpdatedBy = userId;

        if (!string.IsNullOrEmpty(dto.AfterPhotoBase64))
        {
            workOrder.AfterPhotoUrl = await UploadFileAsync(
                dto.AfterPhotoBase64, $"after-{workOrder.WorkOrderNumber}", WorkOrderPhotosContainer, "image/jpeg");
        }

        // Add materials if provided
        if (dto.Materials != null)
        {
            foreach (var material in dto.Materials)
            {
                await AddMaterialAsync(workOrderId, material, userId);
            }
        }

        // Add labor entries if provided
        if (dto.LaborEntries != null)
        {
            foreach (var labor in dto.LaborEntries)
            {
                await AddLaborEntryAsync(workOrderId, labor, userId);
            }
        }

        // Update vendor's completed jobs count
        if (workOrder.Vendor != null)
        {
            workOrder.Vendor.CompletedJobs++;
        }

        AddWorkOrderStatusHistory(workOrder.WorkOrderId, response.PreviousStatus, "Completed",
            dto.CompletionNotes ?? "Work order completed", userId);

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Work order completed successfully";
        response.WorkOrderNumber = workOrder.WorkOrderNumber;
        response.NewStatus = workOrder.Status;
        response.UpdatedAt = DateTime.UtcNow;

        return response;
    }

    public async Task<WorkOrderOperationResponseDto> ReassignWorkOrderAsync(
        Guid workOrderId, ReassignWorkOrderDto dto, Guid userId)
    {
        var response = new WorkOrderOperationResponseDto { WorkOrderId = workOrderId };

        var workOrder = await _context.Set<VendorWorkOrder>()
            .Include(w => w.Vendor)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
        {
            response.Success = false;
            response.Message = "Work order not found";
            return response;
        }

        if (workOrder.Status == "Completed" || workOrder.Status == "Verified" || workOrder.Status == "Cancelled")
        {
            response.Success = false;
            response.Message = $"Cannot reassign work order in {workOrder.Status} status";
            return response;
        }

        var newVendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == dto.NewVendorId);

        if (newVendor == null)
        {
            response.Success = false;
            response.Message = "New vendor not found";
            return response;
        }

        var oldVendorName = workOrder.Vendor?.Name;
        response.PreviousStatus = workOrder.Status;

        workOrder.VendorId = dto.NewVendorId;
        workOrder.ContractId = dto.NewContractId;
        workOrder.Status = "Assigned";
        workOrder.UpdatedAt = DateTime.UtcNow;
        workOrder.UpdatedBy = userId;

        if (dto.NewScheduledDate.HasValue)
        {
            workOrder.ScheduledDate = dto.NewScheduledDate;
        }

        if (!string.IsNullOrEmpty(dto.NewScheduledTime) && TimeSpan.TryParse(dto.NewScheduledTime, out var time))
        {
            workOrder.ScheduledTime = time;
        }

        AddWorkOrderStatusHistory(workOrder.WorkOrderId, response.PreviousStatus, "Assigned",
            $"Reassigned from {oldVendorName} to {newVendor.Name}. Reason: {dto.Reason}", userId);

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = $"Work order reassigned to {newVendor.Name}";
        response.WorkOrderNumber = workOrder.WorkOrderNumber;
        response.NewStatus = workOrder.Status;
        response.UpdatedAt = DateTime.UtcNow;

        return response;
    }

    public async Task<WorkOrderOperationResponseDto> HoldWorkOrderAsync(
        Guid workOrderId, HoldWorkOrderDto dto, Guid userId)
    {
        var response = new WorkOrderOperationResponseDto { WorkOrderId = workOrderId };

        var workOrder = await _context.Set<VendorWorkOrder>()
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
        {
            response.Success = false;
            response.Message = "Work order not found";
            return response;
        }

        if (workOrder.Status == "Completed" || workOrder.Status == "Verified" || workOrder.Status == "Cancelled")
        {
            response.Success = false;
            response.Message = $"Cannot hold work order in {workOrder.Status} status";
            return response;
        }

        response.PreviousStatus = workOrder.Status;

        workOrder.Status = "OnHold";
        workOrder.StatusNotes = dto.Reason;
        workOrder.UpdatedAt = DateTime.UtcNow;
        workOrder.UpdatedBy = userId;

        AddWorkOrderStatusHistory(workOrder.WorkOrderId, response.PreviousStatus, "OnHold", dto.Reason, userId);

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Work order put on hold";
        response.WorkOrderNumber = workOrder.WorkOrderNumber;
        response.NewStatus = workOrder.Status;
        response.UpdatedAt = DateTime.UtcNow;

        return response;
    }

    public async Task<WorkOrderOperationResponseDto> CancelWorkOrderAsync(
        Guid workOrderId, CancelWorkOrderDto dto, Guid userId)
    {
        var response = new WorkOrderOperationResponseDto { WorkOrderId = workOrderId };

        var workOrder = await _context.Set<VendorWorkOrder>()
            .Include(w => w.Complaint)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
        {
            response.Success = false;
            response.Message = "Work order not found";
            return response;
        }

        if (workOrder.Status == "Completed" || workOrder.Status == "Verified")
        {
            response.Success = false;
            response.Message = $"Cannot cancel work order in {workOrder.Status} status";
            return response;
        }

        response.PreviousStatus = workOrder.Status;

        workOrder.Status = "Cancelled";
        workOrder.StatusNotes = dto.Reason;
        workOrder.UpdatedAt = DateTime.UtcNow;
        workOrder.UpdatedBy = userId;

        // Update complaint if linked
        if (dto.UpdateComplaintStatus && workOrder.Complaint != null)
        {
            workOrder.Complaint.AssignedVendorId = null;
            workOrder.Complaint.AssignmentType = null;
            workOrder.Complaint.Status = "Open";
            workOrder.Complaint.SubStatus = "AwaitingAssignment";
        }

        AddWorkOrderStatusHistory(workOrder.WorkOrderId, response.PreviousStatus, "Cancelled", dto.Reason, userId);

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Work order cancelled";
        response.WorkOrderNumber = workOrder.WorkOrderNumber;
        response.NewStatus = workOrder.Status;
        response.UpdatedAt = DateTime.UtcNow;

        return response;
    }

    public async Task<WorkOrderOperationResponseDto> RescheduleWorkOrderAsync(
        Guid workOrderId, RescheduleWorkOrderDto dto, Guid userId)
    {
        var response = new WorkOrderOperationResponseDto { WorkOrderId = workOrderId };

        var workOrder = await _context.Set<VendorWorkOrder>()
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
        {
            response.Success = false;
            response.Message = "Work order not found";
            return response;
        }

        if (workOrder.Status == "Completed" || workOrder.Status == "Verified" || workOrder.Status == "Cancelled")
        {
            response.Success = false;
            response.Message = $"Cannot reschedule work order in {workOrder.Status} status";
            return response;
        }

        var oldDate = workOrder.ScheduledDate;
        response.PreviousStatus = workOrder.Status;

        workOrder.ScheduledDate = dto.NewScheduledDate;

        if (!string.IsNullOrEmpty(dto.NewScheduledTime) && TimeSpan.TryParse(dto.NewScheduledTime, out var time))
        {
            workOrder.ScheduledTime = time;
        }

        workOrder.UpdatedAt = DateTime.UtcNow;
        workOrder.UpdatedBy = userId;

        AddWorkOrderStatusHistory(workOrder.WorkOrderId, response.PreviousStatus, workOrder.Status,
            $"Rescheduled from {oldDate:yyyy-MM-dd} to {dto.NewScheduledDate:yyyy-MM-dd}. {dto.Reason}", userId);

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = $"Work order rescheduled to {dto.NewScheduledDate:yyyy-MM-dd}";
        response.WorkOrderNumber = workOrder.WorkOrderNumber;
        response.NewStatus = workOrder.Status;
        response.UpdatedAt = DateTime.UtcNow;

        return response;
    }

    public async Task<WorkOrderMaterialDto?> AddMaterialAsync(
        Guid workOrderId, AddWorkOrderMaterialDto dto, Guid userId)
    {
        var workOrder = await _context.Set<VendorWorkOrder>()
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
            return null;

        string? invoiceUrl = null;
        if (!string.IsNullOrEmpty(dto.InvoiceBase64))
        {
            invoiceUrl = await UploadFileAsync(dto.InvoiceBase64,
                $"invoice-{workOrder.WorkOrderNumber}-{Guid.NewGuid():N}",
                WorkOrderPhotosContainer, "application/pdf");
        }

        var material = new WorkOrderMaterial
        {
            MaterialId = Guid.NewGuid(),
            WorkOrderId = workOrderId,
            MaterialName = dto.MaterialName,
            Description = dto.Description,
            Quantity = dto.Quantity,
            Unit = dto.Unit,
            UnitCost = dto.UnitCost,
            TotalCost = dto.Quantity * dto.UnitCost,
            IsProvidedByVendor = dto.IsProvidedByVendor,
            InvoiceNumber = dto.InvoiceNumber,
            InvoiceUrl = invoiceUrl,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Set<WorkOrderMaterial>().Add(material);

        // Update work order material cost
        workOrder.MaterialCost = (workOrder.MaterialCost ?? 0) + material.TotalCost;
        workOrder.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new WorkOrderMaterialDto
        {
            MaterialId = material.MaterialId,
            MaterialName = material.MaterialName,
            Description = material.Description,
            Quantity = material.Quantity,
            Unit = material.Unit,
            UnitCost = material.UnitCost,
            TotalCost = material.TotalCost,
            IsProvidedByVendor = material.IsProvidedByVendor,
            InvoiceNumber = material.InvoiceNumber,
            InvoiceUrl = material.InvoiceUrl,
            CreatedAt = material.CreatedAt
        };
    }

    public async Task<WorkOrderLaborDto?> AddLaborEntryAsync(
        Guid workOrderId, AddWorkOrderLaborDto dto, Guid userId)
    {
        var workOrder = await _context.Set<VendorWorkOrder>()
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
            return null;

        TimeSpan? startTime = null;
        TimeSpan? endTime = null;

        if (!string.IsNullOrEmpty(dto.StartTime) && TimeSpan.TryParse(dto.StartTime, out var st))
            startTime = st;
        if (!string.IsNullOrEmpty(dto.EndTime) && TimeSpan.TryParse(dto.EndTime, out var et))
            endTime = et;

        var labor = new WorkOrderLabor
        {
            LaborId = Guid.NewGuid(),
            WorkOrderId = workOrderId,
            WorkerName = dto.WorkerName,
            WorkerRole = dto.WorkerRole,
            WorkerContact = dto.WorkerContact,
            WorkDate = dto.WorkDate,
            StartTime = startTime,
            EndTime = endTime,
            HoursWorked = dto.HoursWorked,
            HourlyRate = dto.HourlyRate,
            TotalCost = dto.HoursWorked * dto.HourlyRate,
            WorkDescription = dto.WorkDescription,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Set<WorkOrderLabor>().Add(labor);

        // Update work order labor cost
        workOrder.LaborCost = (workOrder.LaborCost ?? 0) + labor.TotalCost;
        workOrder.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new WorkOrderLaborDto
        {
            LaborId = labor.LaborId,
            WorkerName = labor.WorkerName,
            WorkerRole = labor.WorkerRole,
            WorkerContact = labor.WorkerContact,
            WorkDate = labor.WorkDate,
            StartTime = labor.StartTime,
            EndTime = labor.EndTime,
            HoursWorked = labor.HoursWorked,
            HourlyRate = labor.HourlyRate,
            TotalCost = labor.TotalCost,
            WorkDescription = labor.WorkDescription
        };
    }

    public async Task<List<WorkOrderStatusHistoryDto>> GetWorkOrderHistoryAsync(Guid workOrderId)
    {
        var history = await _context.Set<WorkOrderStatusHistory>()
            .Include(h => h.ChangedByUser)
            .Where(h => h.WorkOrderId == workOrderId)
            .OrderByDescending(h => h.ChangedAt)
            .ToListAsync();

        return history.Select(h => new WorkOrderStatusHistoryDto
        {
            HistoryId = h.HistoryId,
            FromStatus = h.FromStatus,
            ToStatus = h.ToStatus,
            Notes = h.Notes,
            Location = h.Location,
            HoursWorked = h.HoursWorked,
            CostIncurred = h.CostIncurred,
            PhotoUrl = h.PhotoUrl,
            ChangedAt = h.ChangedAt,
            ChangedByName = h.ChangedByUser?.FullName
        }).ToList();
    }

    public async Task<WorkOrderTrackingDto?> GetWorkOrderTrackingAsync(Guid workOrderId)
    {
        var workOrder = await _context.Set<VendorWorkOrder>()
            .Include(w => w.Vendor)
            .Include(w => w.StatusHistory).ThenInclude(h => h.ChangedByUser)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId);

        if (workOrder == null)
            return null;

        var tracking = new WorkOrderTrackingDto
        {
            WorkOrderId = workOrder.WorkOrderId,
            WorkOrderNumber = workOrder.WorkOrderNumber,
            CurrentStatus = workOrder.Status,
            StatusDescription = GetWorkOrderStatusDescription(workOrder.Status),
            VendorName = workOrder.Vendor?.Name,
            VendorPhone = workOrder.Vendor?.PrimaryPhone,
            ScheduledDate = workOrder.ScheduledDate,
            ScheduledTime = workOrder.ScheduledTime,
            StartedAt = workOrder.StartedAt,
            CompletedAt = workOrder.CompletedAt,
            CanBeCancelled = !new[] { "Completed", "Verified", "Cancelled" }.Contains(workOrder.Status),
            CanBeRescheduled = !new[] { "Completed", "Verified", "Cancelled" }.Contains(workOrder.Status),
            Timeline = workOrder.StatusHistory
                .OrderBy(h => h.ChangedAt)
                .Select(h => new WorkOrderTimelineEventDto
                {
                    EventId = h.HistoryId,
                    EventType = "StatusChange",
                    Description = $"Status changed to {h.ToStatus}",
                    Status = h.ToStatus,
                    Timestamp = h.ChangedAt,
                    PerformedByName = h.ChangedByUser?.FullName,
                    PhotoUrl = h.PhotoUrl
                }).ToList()
        };

        return tracking;
    }

    public async Task<WorkOrderDashboardDto> GetWorkOrderDashboardAsync(Guid societyId)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var workOrders = await _context.Set<VendorWorkOrder>()
            .Include(w => w.Vendor)
            .Where(w => w.SocietyId == societyId)
            .ToListAsync();

        var dashboard = new WorkOrderDashboardDto
        {
            SocietyId = societyId,
            GeneratedAt = DateTime.UtcNow,
            TotalWorkOrders = workOrders.Count,
            TodayWorkOrders = workOrders.Count(w => w.ScheduledDate?.Date == today),
            PendingWorkOrders = workOrders.Count(w => w.Status == "Pending"),
            InProgressWorkOrders = workOrders.Count(w => w.Status == "InProgress"),
            CompletedToday = workOrders.Count(w => w.CompletedAt?.Date == today),
            AwaitingVerification = workOrders.Count(w => w.Status == "Completed" && !w.IsVerified),
            OnHold = workOrders.Count(w => w.Status == "OnHold"),
            Overdue = workOrders.Count(w => w.ScheduledDate < today && 
                !new[] { "Completed", "Verified", "Cancelled" }.Contains(w.Status)),
            TotalEstimatedCost = workOrders.Sum(w => w.EstimatedCost ?? 0),
            TotalActualCost = workOrders.Sum(w => w.ActualCost ?? 0),
            TotalEstimatedHours = workOrders.Sum(w => w.EstimatedHours ?? 0),
            TotalActualHours = workOrders.Sum(w => w.ActualHours ?? 0),
            ByStatus = workOrders.GroupBy(w => w.Status).ToDictionary(g => g.Key, g => g.Count()),
            ByWorkType = workOrders.GroupBy(w => w.WorkType).ToDictionary(g => g.Key, g => g.Count()),
            ByPriority = workOrders.GroupBy(w => w.Priority).ToDictionary(g => g.Key, g => g.Count())
        };

        dashboard.CostVariance = dashboard.TotalActualCost - dashboard.TotalEstimatedCost;
        dashboard.CostVariancePercentage = dashboard.TotalEstimatedCost > 0
            ? Math.Round((dashboard.CostVariance / dashboard.TotalEstimatedCost) * 100, 2)
            : 0;

        var completedWorkOrders = workOrders.Where(w => w.CompletedAt.HasValue && w.StartedAt.HasValue).ToList();
        if (completedWorkOrders.Count > 0)
        {
            dashboard.AverageCompletionTimeHours = completedWorkOrders
                .Average(w => (w.CompletedAt!.Value - w.StartedAt!.Value).TotalHours);
        }

        // Top vendors
        dashboard.TopVendors = workOrders
            .Where(w => w.Vendor != null)
            .GroupBy(w => w.Vendor!)
            .Select(g => new VendorWorkOrderSummaryDto
            {
                VendorId = g.Key.VendorId,
                VendorName = g.Key.Name,
                Category = g.Key.Category,
                TotalWorkOrders = g.Count(),
                Completed = g.Count(w => w.Status == "Completed" || w.Status == "Verified"),
                InProgress = g.Count(w => w.Status == "InProgress"),
                Pending = g.Count(w => w.Status == "Pending"),
                TotalCost = g.Sum(w => w.ActualCost ?? 0)
            })
            .OrderByDescending(v => v.TotalWorkOrders)
            .Take(10)
            .ToList();

        // Recent work orders
        dashboard.RecentWorkOrders = workOrders
            .OrderByDescending(w => w.CreatedAt)
            .Take(10)
            .Select(MapToWorkOrderDto)
            .ToList();

        // Overdue work orders
        dashboard.OverdueWorkOrders = workOrders
            .Where(w => w.ScheduledDate < today && !new[] { "Completed", "Verified", "Cancelled" }.Contains(w.Status))
            .OrderBy(w => w.ScheduledDate)
            .Take(10)
            .Select(MapToWorkOrderDto)
            .ToList();

        // Upcoming scheduled
        dashboard.UpcomingScheduled = workOrders
            .Where(w => w.ScheduledDate >= today && w.ScheduledDate < today.AddDays(7))
            .OrderBy(w => w.ScheduledDate)
            .Take(10)
            .Select(MapToWorkOrderDto)
            .ToList();

        return dashboard;
    }

    public async Task<BulkWorkOrderOperationResponseDto> BulkWorkOrderOperationAsync(
        Guid societyId, BulkWorkOrderOperationDto dto, Guid userId)
    {
        var response = new BulkWorkOrderOperationResponseDto
        {
            TotalRequested = dto.WorkOrderIds.Count
        };

        foreach (var workOrderId in dto.WorkOrderIds)
        {
            var operationResponse = dto.Operation.ToLower() switch
            {
                "cancel" => await CancelWorkOrderAsync(workOrderId, new CancelWorkOrderDto
                {
                    Reason = dto.Notes ?? "Bulk cancellation",
                    NotifyVendor = dto.NotifyVendors,
                    NotifyResident = dto.NotifyResidents
                }, userId),
                "hold" => await HoldWorkOrderAsync(workOrderId, new HoldWorkOrderDto
                {
                    Reason = dto.Notes ?? "Bulk hold",
                    NotifyResident = dto.NotifyResidents
                }, userId),
                "assign" when dto.VendorId.HasValue => await ReassignWorkOrderAsync(workOrderId, new ReassignWorkOrderDto
                {
                    NewVendorId = dto.VendorId.Value,
                    Reason = dto.Notes,
                    NotifyNewVendor = dto.NotifyVendors,
                    NotifyResident = dto.NotifyResidents
                }, userId),
                _ => new WorkOrderOperationResponseDto
                {
                    Success = false,
                    Message = $"Unknown operation: {dto.Operation}"
                }
            };

            response.Results.Add(operationResponse);

            if (operationResponse.Success)
                response.SuccessCount++;
            else
                response.FailedCount++;
        }

        response.Success = response.SuccessCount > 0;
        response.Message = $"Processed {response.SuccessCount}/{response.TotalRequested} work orders";

        return response;
    }

    private void AddWorkOrderStatusHistory(Guid workOrderId, string? fromStatus, string toStatus, string? notes, Guid changedBy)
    {
        var history = new WorkOrderStatusHistory
        {
            HistoryId = Guid.NewGuid(),
            WorkOrderId = workOrderId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Notes = notes,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = changedBy
        };

        _context.Set<WorkOrderStatusHistory>().Add(history);
    }

    private static string GetWorkOrderStatusDescription(string status)
    {
        return status switch
        {
            "Pending" => "Work order created and pending assignment",
            "Assigned" => "Work order assigned to vendor",
            "InProgress" => "Work is in progress",
            "OnHold" => "Work order is on hold",
            "Completed" => "Work completed, awaiting verification",
            "Verified" => "Work verified and approved",
            "Cancelled" => "Work order cancelled",
            _ => status
        };
    }

    #endregion

    #region Renewal Reminders

    public async Task<List<VendorRenewalReminderDto>> GetPendingRemindersAsync(Guid societyId)
    {
        var reminders = await _context.Set<VendorRenewalReminder>()
            .Include(r => r.Vendor)
            .Include(r => r.Contract)
            .Include(r => r.Document)
            .Where(r => r.SocietyId == societyId &&
                       r.Status == "Pending" &&
                       r.ReminderDate <= DateTime.Today.AddDays(7))
            .OrderBy(r => r.ExpiryDate)
            .ToListAsync();

        return reminders.Select(MapToReminderDto).ToList();
    }

    public async Task<bool> AcknowledgeReminderAsync(Guid reminderId, AcknowledgeReminderDto dto, Guid userId)
    {
        var reminder = await _context.Set<VendorRenewalReminder>()
            .FirstOrDefaultAsync(r => r.ReminderId == reminderId);

        if (reminder == null)
            return false;

        reminder.IsAcknowledged = true;
        reminder.AcknowledgedAt = DateTime.UtcNow;
        reminder.AcknowledgedBy = userId;
        reminder.ActionTaken = dto.ActionTaken;
        reminder.Status = "Acknowledged";

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<ExpiringItemsDashboardDto> GetExpiringItemsAsync(Guid societyId, int daysThreshold = 30)
    {
        var threshold = DateTime.Today.AddDays(daysThreshold);
        var weekThreshold = DateTime.Today.AddDays(7);

        var expiringContracts = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .Where(c => c.SocietyId == societyId &&
                       c.Status == "Active" &&
                       c.EndDate <= threshold)
            .OrderBy(c => c.EndDate)
            .ToListAsync();

        var expiringDocuments = await _context.Set<VendorDocument>()
            .Include(d => d.Vendor)
            .Where(d => d.Vendor!.SocietyId == societyId &&
                       d.HasExpiry &&
                       d.ExpiryDate <= threshold &&
                       !d.IsDeleted)
            .OrderBy(d => d.ExpiryDate)
            .ToListAsync();

        return new ExpiringItemsDashboardDto
        {
            ExpiringContracts = expiringContracts.Select(c => new ExpiringContractDto
            {
                ContractId = c.ContractId,
                VendorId = c.VendorId,
                VendorName = c.Vendor?.Name ?? string.Empty,
                ContractTitle = c.ContractTitle,
                EndDate = c.EndDate,
                DaysUntilExpiry = (int)(c.EndDate - DateTime.Today).TotalDays,
                ContractValue = c.ContractValue,
                AutoRenew = c.AutoRenew,
                ReminderSent = c.RenewalReminderSent
            }).ToList(),
            ExpiringDocuments = expiringDocuments.Select(d => new ExpiringDocumentDto
            {
                DocumentId = d.DocumentId,
                VendorId = d.VendorId,
                VendorName = d.Vendor?.Name ?? string.Empty,
                DocumentName = d.DocumentName,
                DocumentType = d.DocumentType,
                ExpiryDate = d.ExpiryDate!.Value,
                DaysUntilExpiry = (int)(d.ExpiryDate!.Value - DateTime.Today).TotalDays,
                ReminderSent = d.ExpiryReminderSent
            }).ToList(),
            TotalExpiringContracts = expiringContracts.Count,
            TotalExpiringDocuments = expiringDocuments.Count,
            ContractsExpiringThisWeek = expiringContracts.Count(c => c.EndDate <= weekThreshold),
            ContractsExpiringThisMonth = expiringContracts.Count,
            DocumentsExpiringThisWeek = expiringDocuments.Count(d => d.ExpiryDate <= weekThreshold),
            DocumentsExpiringThisMonth = expiringDocuments.Count
        };
    }

    public async Task SendDueRemindersAsync(Guid societyId)
    {
        var today = DateTime.Today;

        var dueReminders = await _context.Set<VendorRenewalReminder>()
            .Include(r => r.Vendor)
            .Include(r => r.Contract)
            .Include(r => r.Document)
            .Where(r => r.SocietyId == societyId &&
                       !r.IsSent &&
                       r.ReminderDate <= today)
            .ToListAsync();

        foreach (var reminder in dueReminders)
        {
            try
            {
                var vendor = reminder.Vendor;
                if (vendor == null) continue;

                var channels = new List<string>();

                // Send SMS
                if (vendor.EnableSmsNotifications && !string.IsNullOrEmpty(vendor.PrimaryPhone))
                {
                    var message = $"Reminder: {reminder.ItemName} for {vendor.Name} expires on {reminder.ExpiryDate:dd-MMM-yyyy}. Please take action.";
                    await _smsService.SendSmsAsync(vendor.PrimaryPhone, message);
                    channels.Add("SMS");
                }

                // Send Email notification via push service (as email is integrated there)
                if (vendor.EnableEmailNotifications && !string.IsNullOrEmpty(vendor.Email))
                {
                    channels.Add("Email");
                }

                reminder.IsSent = true;
                reminder.SentAt = DateTime.UtcNow;
                reminder.SentChannels = string.Join(",", channels);
                reminder.Status = "Sent";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send reminder {ReminderId}", reminder.ReminderId);
            }
        }

        await _context.SaveChangesAsync();
    }

    private async Task ScheduleRenewalReminderAsync(Vendor vendor, VendorContract contract)
    {
        var reminderDate = contract.EndDate.AddDays(-vendor.RenewalReminderDays);

        var reminder = new VendorRenewalReminder
        {
            ReminderId = Guid.NewGuid(),
            VendorId = vendor.VendorId,
            SocietyId = vendor.SocietyId,
            ContractId = contract.ContractId,
            ReminderType = "ContractExpiry",
            ItemName = contract.ContractTitle,
            ExpiryDate = contract.EndDate,
            ReminderDate = reminderDate,
            DaysBefore = vendor.RenewalReminderDays,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<VendorRenewalReminder>().Add(reminder);
    }

    private async Task ScheduleDocumentExpiryReminderAsync(Vendor vendor, VendorDocument document)
    {
        if (!document.ExpiryDate.HasValue) return;

        var reminderDate = document.ExpiryDate.Value.AddDays(-vendor.RenewalReminderDays);

        var reminder = new VendorRenewalReminder
        {
            ReminderId = Guid.NewGuid(),
            VendorId = vendor.VendorId,
            SocietyId = vendor.SocietyId,
            DocumentId = document.DocumentId,
            ReminderType = document.DocumentType switch
            {
                "License" => "LicenseExpiry",
                "Insurance" => "InsuranceExpiry",
                _ => "DocumentExpiry"
            },
            ItemName = document.DocumentName,
            ExpiryDate = document.ExpiryDate.Value,
            ReminderDate = reminderDate,
            DaysBefore = vendor.RenewalReminderDays,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<VendorRenewalReminder>().Add(reminder);
        await Task.CompletedTask;
    }

    #endregion

    #region Dashboard & Statistics

    public async Task<VendorDashboardDto> GetDashboardAsync(Guid societyId)
    {
        var vendors = await _context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId && !v.IsDeleted)
            .ToListAsync();

        var contracts = await _context.Set<VendorContract>()
            .Where(c => c.SocietyId == societyId)
            .ToListAsync();

        var workOrders = await _context.Set<VendorWorkOrder>()
            .Where(w => w.SocietyId == societyId)
            .ToListAsync();

        var today = DateTime.Today;
        var expiryThreshold = today.AddDays(30);

        var dashboard = new VendorDashboardDto
        {
            SocietyId = societyId,
            TotalVendors = vendors.Count,
            ActiveVendors = vendors.Count(v => v.Status == "Active"),
            InactiveVendors = vendors.Count(v => v.Status == "Inactive"),
            BlacklistedVendors = vendors.Count(v => v.Status == "Blacklisted"),
            PendingApprovalVendors = vendors.Count(v => v.Status == "PendingApproval"),
            VerifiedVendors = vendors.Count(v => v.IsVerified),
            TotalContracts = contracts.Count,
            ActiveContracts = contracts.Count(c => c.Status == "Active"),
            ExpiringContracts = contracts.Count(c => c.Status == "Active" && c.EndDate <= expiryThreshold),
            ExpiredContracts = contracts.Count(c => c.Status == "Expired"),
            TotalContractValue = contracts.Where(c => c.Status == "Active").Sum(c => c.ContractValue),
            TotalWorkOrders = workOrders.Count,
            PendingWorkOrders = workOrders.Count(w => w.Status == "Pending"),
            InProgressWorkOrders = workOrders.Count(w => w.Status == "InProgress"),
            CompletedWorkOrders = workOrders.Count(w => w.Status == "Completed" || w.Status == "Verified"),
            OverdueWorkOrders = workOrders.Count(w =>
                w.ScheduledDate.HasValue &&
                w.ScheduledDate.Value < today &&
                w.Status != "Completed" && w.Status != "Verified" && w.Status != "Cancelled"),
            VendorsByCategory = vendors.GroupBy(v => v.Category).ToDictionary(g => g.Key, g => g.Count()),
            VendorsByStatus = vendors.GroupBy(v => v.Status).ToDictionary(g => g.Key, g => g.Count()),
            WorkOrdersByStatus = workOrders.GroupBy(w => w.Status).ToDictionary(g => g.Key, g => g.Count()),
            TopRatedVendors = vendors
                .Where(v => v.Rating.HasValue)
                .OrderByDescending(v => v.Rating)
                .Take(5)
                .Select(MapToVendorSummaryDto)
                .ToList(),
            MostActiveVendors = vendors
                .OrderByDescending(v => v.CompletedJobs)
                .Take(5)
                .Select(MapToVendorSummaryDto)
                .ToList(),
            GeneratedAt = DateTime.UtcNow
        };

        // Get expiring contracts
        var expiringContracts = await GetExpiringItemsAsync(societyId, 30);
        dashboard.UpcomingExpirations = expiringContracts.ExpiringContracts.Take(5).ToList();

        // Get pending reminders
        dashboard.PendingReminders = await GetPendingRemindersAsync(societyId);

        return dashboard;
    }

    public async Task<VendorStatsDto> GetVendorStatsAsync(Guid vendorId)
    {
        var workOrders = await _context.Set<VendorWorkOrder>()
            .Where(w => w.VendorId == vendorId)
            .ToListAsync();

        var ratings = await _context.Set<VendorRating>()
            .Where(r => r.VendorId == vendorId && r.IsApproved)
            .ToListAsync();

        var contracts = await _context.Set<VendorContract>()
            .Where(c => c.VendorId == vendorId)
            .ToListAsync();

        var completedWorkOrders = workOrders.Where(w => w.Status == "Completed" || w.Status == "Verified").ToList();

        return new VendorStatsDto
        {
            TotalWorkOrders = workOrders.Count,
            CompletedWorkOrders = completedWorkOrders.Count,
            PendingWorkOrders = workOrders.Count(w => w.Status == "Pending" || w.Status == "Assigned" || w.Status == "InProgress"),
            CancelledWorkOrders = workOrders.Count(w => w.Status == "Cancelled"),
            CompletionRate = workOrders.Count > 0
                ? Math.Round((decimal)completedWorkOrders.Count / workOrders.Count * 100, 1)
                : 0,
            TotalEarnings = completedWorkOrders.Sum(w => w.ActualCost ?? 0),
            AverageRating = ratings.Count > 0 ? (decimal)ratings.Average(r => r.OverallRating) : 0,
            TotalRatings = ratings.Count,
            FiveStarRatings = ratings.Count(r => r.OverallRating == 5),
            OneStarRatings = ratings.Count(r => r.OverallRating == 1),
            RecommendationCount = ratings.Count(r => r.WouldRecommend),
            RecommendationRate = ratings.Count > 0
                ? Math.Round((decimal)ratings.Count(r => r.WouldRecommend) / ratings.Count * 100, 1)
                : 0,
            AverageResponseTimeHours = completedWorkOrders.Count > 0
                ? completedWorkOrders
                    .Where(w => w.StartedAt.HasValue)
                    .Select(w => (w.StartedAt!.Value - w.CreatedAt).TotalHours)
                    .DefaultIfEmpty(0)
                    .Average()
                : 0,
            AverageCompletionTimeHours = completedWorkOrders.Count > 0
                ? completedWorkOrders
                    .Where(w => w.CompletedAt.HasValue && w.StartedAt.HasValue)
                    .Select(w => (w.CompletedAt!.Value - w.StartedAt!.Value).TotalHours)
                    .DefaultIfEmpty(0)
                    .Average()
                : 0,
            TotalContracts = contracts.Count,
            ActiveContracts = contracts.Count(c => c.Status == "Active")
        };
    }

    public async Task<List<VendorCategoryDto>> GetCategoriesAsync(Guid societyId)
    {
        var vendors = await _context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId && !v.IsDeleted)
            .ToListAsync();

        var categories = vendors
            .GroupBy(v => v.Category)
            .Select(g => new VendorCategoryDto
            {
                Category = g.Key,
                SubCategories = g
                    .Where(v => !string.IsNullOrEmpty(v.SubCategory))
                    .Select(v => v.SubCategory!)
                    .Distinct()
                    .ToList(),
                VendorCount = g.Count()
            })
            .OrderBy(c => c.Category)
            .ToList();

        return categories;
    }

    #endregion

    #region Private Helper Methods

    private async Task<string> GenerateVendorCodeAsync(Guid societyId)
    {
        var year = DateTime.UtcNow.Year;

        var sequence = await _context.Set<VendorSequence>()
            .FirstOrDefaultAsync(s => s.SocietyId == societyId &&
                                     s.SequenceType == "VendorCode" &&
                                     s.Year == year);

        if (sequence == null)
        {
            sequence = new VendorSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                SequenceType = "VendorCode",
                Prefix = "VND",
                CurrentValue = 0,
                Year = year,
                Month = DateTime.UtcNow.Month,
                LastUpdated = DateTime.UtcNow
            };
            _context.Set<VendorSequence>().Add(sequence);
        }

        sequence.CurrentValue++;
        sequence.LastUpdated = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return $"{sequence.Prefix ?? "VND"}{year % 100:D2}{sequence.CurrentValue:D4}";
    }

    private async Task<string> GenerateContractNumberAsync(Guid societyId)
    {
        var year = DateTime.UtcNow.Year;

        var sequence = await _context.Set<VendorSequence>()
            .FirstOrDefaultAsync(s => s.SocietyId == societyId &&
                                     s.SequenceType == "Contract" &&
                                     s.Year == year);

        if (sequence == null)
        {
            sequence = new VendorSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                SequenceType = "Contract",
                Prefix = "CTR",
                CurrentValue = 0,
                Year = year,
                Month = DateTime.UtcNow.Month,
                LastUpdated = DateTime.UtcNow
            };
            _context.Set<VendorSequence>().Add(sequence);
        }

        sequence.CurrentValue++;
        sequence.LastUpdated = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return $"{sequence.Prefix ?? "CTR"}{year % 100:D2}{sequence.CurrentValue:D4}";
    }

    private async Task<string> GenerateWorkOrderNumberAsync(Guid societyId)
    {
        var year = DateTime.UtcNow.Year;
        var month = DateTime.UtcNow.Month;

        var sequence = await _context.Set<VendorSequence>()
            .FirstOrDefaultAsync(s => s.SocietyId == societyId &&
                                     s.SequenceType == "WorkOrder" &&
                                     s.Year == year &&
                                     s.Month == month);

        if (sequence == null)
        {
            sequence = new VendorSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                SequenceType = "WorkOrder",
                Prefix = "WO",
                CurrentValue = 0,
                Year = year,
                Month = month,
                LastUpdated = DateTime.UtcNow
            };
            _context.Set<VendorSequence>().Add(sequence);
        }

        sequence.CurrentValue++;
        sequence.LastUpdated = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return $"{sequence.Prefix ?? "WO"}{year % 100:D2}{month:D2}-{sequence.CurrentValue:D4}";
    }

    private async Task<string?> UploadFileAsync(string base64Data, string fileName, string container, string contentType)
    {
        try
        {
            var data = Convert.FromBase64String(base64Data);
            var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            var finalFileName = $"{fileName}-{timestamp}{GetExtension(contentType)}";

            using var stream = new MemoryStream(data);
            var result = await _blobStorageService.UploadFileAsync(container, finalFileName, stream, contentType);
            return result.Success ? result.FileUrl : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to upload file");
            return null;
        }
    }

    private static string GetExtension(string contentType) => contentType switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "application/pdf" => ".pdf",
        "application/msword" => ".doc",
        _ => ""
    };

    private static string FormatFileSize(long? bytes)
    {
        if (!bytes.HasValue) return "";
        var size = bytes.Value;
        string[] sizes = ["B", "KB", "MB", "GB"];
        int order = 0;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }

    #endregion

    #region Mapping Methods

    private VendorDto MapToVendorDto(Vendor vendor)
    {
        return new VendorDto
        {
            VendorId = vendor.VendorId,
            Name = vendor.Name,
            VendorCode = vendor.VendorCode,
            Category = vendor.Category,
            SubCategory = vendor.SubCategory,
            ServicesOffered = !string.IsNullOrEmpty(vendor.ServicesOffered)
                ? JsonSerializer.Deserialize<List<string>>(vendor.ServicesOffered) ?? []
                : [],
            VendorType = vendor.VendorType,
            ContactPerson = vendor.ContactPerson,
            Designation = vendor.Designation,
            PrimaryPhone = vendor.PrimaryPhone,
            SecondaryPhone = vendor.SecondaryPhone,
            Email = vendor.Email,
            Website = vendor.Website,
            Address = vendor.Address,
            City = vendor.City,
            State = vendor.State,
            PinCode = vendor.PinCode,
            GstNumber = vendor.GstNumber,
            PanNumber = vendor.PanNumber,
            RegistrationNumber = vendor.RegistrationNumber,
            BusinessStartDate = vendor.BusinessStartDate,
            Status = vendor.Status,
            Rating = vendor.Rating,
            TotalRatings = vendor.TotalRatings,
            CompletedJobs = vendor.CompletedJobs,
            IsVerified = vendor.IsVerified,
            VerifiedAt = vendor.VerifiedAt,
            ProfilePhotoUrl = vendor.ProfilePhotoUrl,
            LogoUrl = vendor.LogoUrl,
            IsAvailable24x7 = vendor.IsAvailable24x7,
            WorkingHours = !string.IsNullOrEmpty(vendor.WorkingHours)
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(vendor.WorkingHours)
                : null,
            Notes = vendor.Notes,
            SpecialInstructions = vendor.SpecialInstructions,
            HasActiveContract = vendor.ActiveContractId.HasValue,
            ContractEndDate = vendor.ContractEndDate,
            DaysUntilContractExpiry = vendor.ContractEndDate.HasValue
                ? (int)(vendor.ContractEndDate.Value - DateTime.Today).TotalDays
                : null,
            CreatedAt = vendor.CreatedAt,
            CreatedByName = vendor.CreatedByUser?.FullName
        };
    }

    private VendorDetailDto MapToVendorDetailDto(Vendor vendor)
    {
        var dto = new VendorDetailDto
        {
            VendorId = vendor.VendorId,
            Name = vendor.Name,
            VendorCode = vendor.VendorCode,
            Category = vendor.Category,
            SubCategory = vendor.SubCategory,
            ServicesOffered = !string.IsNullOrEmpty(vendor.ServicesOffered)
                ? JsonSerializer.Deserialize<List<string>>(vendor.ServicesOffered) ?? []
                : [],
            VendorType = vendor.VendorType,
            ContactPerson = vendor.ContactPerson,
            Designation = vendor.Designation,
            PrimaryPhone = vendor.PrimaryPhone,
            SecondaryPhone = vendor.SecondaryPhone,
            Email = vendor.Email,
            Website = vendor.Website,
            Address = vendor.Address,
            City = vendor.City,
            State = vendor.State,
            PinCode = vendor.PinCode,
            GstNumber = vendor.GstNumber,
            PanNumber = vendor.PanNumber,
            RegistrationNumber = vendor.RegistrationNumber,
            BusinessStartDate = vendor.BusinessStartDate,
            Status = vendor.Status,
            Rating = vendor.Rating,
            TotalRatings = vendor.TotalRatings,
            CompletedJobs = vendor.CompletedJobs,
            IsVerified = vendor.IsVerified,
            VerifiedAt = vendor.VerifiedAt,
            ProfilePhotoUrl = vendor.ProfilePhotoUrl,
            LogoUrl = vendor.LogoUrl,
            IsAvailable24x7 = vendor.IsAvailable24x7,
            WorkingHours = !string.IsNullOrEmpty(vendor.WorkingHours)
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(vendor.WorkingHours)
                : null,
            Notes = vendor.Notes,
            SpecialInstructions = vendor.SpecialInstructions,
            HasActiveContract = vendor.ActiveContractId.HasValue,
            ContractEndDate = vendor.ContractEndDate,
            DaysUntilContractExpiry = vendor.ContractEndDate.HasValue
                ? (int)(vendor.ContractEndDate.Value - DateTime.Today).TotalDays
                : null,
            CreatedAt = vendor.CreatedAt,
            CreatedByName = vendor.CreatedByUser?.FullName,
            BankName = vendor.BankName,
            BankBranch = vendor.BankBranch,
            AccountNumber = vendor.AccountNumber,
            IfscCode = vendor.IfscCode,
            AccountHolderName = vendor.AccountHolderName,
            EmergencyContactName = vendor.EmergencyContactName,
            EmergencyContactPhone = vendor.EmergencyContactPhone,
            ServiceAllBuildings = vendor.ServiceAreas == "All",
            EnableSmsNotifications = vendor.EnableSmsNotifications,
            EnableEmailNotifications = vendor.EnableEmailNotifications,
            RenewalReminderDays = vendor.RenewalReminderDays,
            Contracts = vendor.Contracts.Select(MapToContractDto).ToList(),
            Documents = vendor.Documents.Select(MapToDocumentDto).ToList(),
            RecentRatings = vendor.Ratings.Select(MapToRatingDto).ToList(),
            RecentWorkOrders = vendor.WorkOrders.Select(MapToWorkOrderDto).ToList()
        };

        // Set active contract
        dto.ActiveContract = dto.Contracts.FirstOrDefault(c => c.Status == "Active");

        return dto;
    }

    private VendorSummaryDto MapToVendorSummaryDto(Vendor vendor)
    {
        return new VendorSummaryDto
        {
            VendorId = vendor.VendorId,
            Name = vendor.Name,
            VendorCode = vendor.VendorCode,
            Category = vendor.Category,
            SubCategory = vendor.SubCategory,
            VendorType = vendor.VendorType,
            ContactPerson = vendor.ContactPerson,
            PrimaryPhone = vendor.PrimaryPhone,
            Email = vendor.Email,
            Status = vendor.Status,
            Rating = vendor.Rating,
            TotalRatings = vendor.TotalRatings,
            CompletedJobs = vendor.CompletedJobs,
            IsVerified = vendor.IsVerified,
            ProfilePhotoUrl = vendor.ProfilePhotoUrl,
            HasActiveContract = vendor.ActiveContractId.HasValue,
            ContractEndDate = vendor.ContractEndDate,
            IsContractExpiringSoon = vendor.ContractEndDate.HasValue &&
                                    (vendor.ContractEndDate.Value - DateTime.Today).TotalDays <= 30
        };
    }

    private VendorContractDto MapToContractDto(VendorContract contract)
    {
        return new VendorContractDto
        {
            ContractId = contract.ContractId,
            VendorId = contract.VendorId,
            VendorName = contract.Vendor?.Name ?? string.Empty,
            ContractTitle = contract.ContractTitle,
            ContractNumber = contract.ContractNumber,
            ContractType = contract.ContractType,
            Description = contract.Description,
            StartDate = contract.StartDate,
            EndDate = contract.EndDate,
            DurationMonths = contract.DurationMonths,
            AutoRenew = contract.AutoRenew,
            ContractValue = contract.ContractValue,
            PaymentFrequency = contract.PaymentFrequency,
            PaymentAmount = contract.PaymentAmount,
            PaymentDueDay = contract.PaymentDueDay,
            SecurityDeposit = contract.SecurityDeposit,
            SecurityDepositPaid = contract.SecurityDepositPaid,
            PaymentTerms = contract.PaymentTerms,
            ScopeOfWork = contract.ScopeOfWork,
            Deliverables = contract.Deliverables,
            SlaTerms = contract.SlaTerms,
            ResponseTimeHours = contract.ResponseTimeHours,
            ResolutionTimeHours = contract.ResolutionTimeHours,
            Status = contract.Status,
            ActivatedAt = contract.ActivatedAt,
            TerminatedAt = contract.TerminatedAt,
            TerminationReason = contract.TerminationReason,
            ContractDocumentUrl = contract.ContractDocumentUrl,
            SignedCopyUrl = contract.SignedCopyUrl,
            DaysUntilExpiry = (int)(contract.EndDate - DateTime.Today).TotalDays,
            IsExpiringSoon = (contract.EndDate - DateTime.Today).TotalDays <= 30,
            Notes = contract.Notes,
            CreatedAt = contract.CreatedAt,
            CreatedByName = contract.CreatedByUser?.FullName
        };
    }

    private VendorDocumentDto MapToDocumentDto(VendorDocument document)
    {
        var daysUntilExpiry = document.ExpiryDate.HasValue
            ? (int)(document.ExpiryDate.Value - DateTime.Today).TotalDays
            : (int?)null;

        return new VendorDocumentDto
        {
            DocumentId = document.DocumentId,
            VendorId = document.VendorId,
            ContractId = document.ContractId,
            DocumentName = document.DocumentName,
            DocumentType = document.DocumentType,
            Description = document.Description,
            FileUrl = document.FileUrl,
            FileName = document.FileName,
            FileType = document.FileType,
            FileSizeBytes = document.FileSizeBytes,
            FileSizeFormatted = FormatFileSize(document.FileSizeBytes),
            IssueDate = document.IssueDate,
            ExpiryDate = document.ExpiryDate,
            HasExpiry = document.HasExpiry,
            IsExpired = document.ExpiryDate.HasValue && document.ExpiryDate.Value < DateTime.Today,
            IsExpiringSoon = daysUntilExpiry.HasValue && daysUntilExpiry.Value <= 30 && daysUntilExpiry.Value > 0,
            DaysUntilExpiry = daysUntilExpiry,
            IsVerified = document.IsVerified,
            VerifiedAt = document.VerifiedAt,
            VerifiedByName = null, // Would need join
            UploadedAt = document.UploadedAt,
            UploadedByName = document.UploadedByUser?.FullName
        };
    }

    private VendorRatingDto MapToRatingDto(VendorRating rating)
    {
        return new VendorRatingDto
        {
            RatingId = rating.RatingId,
            VendorId = rating.VendorId,
            VendorName = rating.Vendor?.Name ?? string.Empty,
            WorkOrderId = rating.WorkOrderId,
            WorkOrderNumber = rating.WorkOrder?.WorkOrderNumber,
            OverallRating = rating.OverallRating,
            QualityRating = rating.QualityRating,
            TimelinessRating = rating.TimelinessRating,
            CommunicationRating = rating.CommunicationRating,
            ValueForMoneyRating = rating.ValueForMoneyRating,
            Review = rating.Review,
            Pros = rating.Pros,
            Cons = rating.Cons,
            WouldRecommend = rating.WouldRecommend,
            VendorResponse = rating.VendorResponse,
            RespondedAt = rating.RespondedAt,
            RatedByName = rating.RatedByUser?.FullName ?? string.Empty,
            UnitNumber = rating.Unit?.UnitNumber,
            CreatedAt = rating.CreatedAt
        };
    }

    private WorkOrderDto MapToWorkOrderDto(VendorWorkOrder workOrder)
    {
        return new WorkOrderDto
        {
            WorkOrderId = workOrder.WorkOrderId,
            VendorId = workOrder.VendorId,
            VendorName = workOrder.Vendor?.Name ?? string.Empty,
            ContractId = workOrder.ContractId,
            ComplaintId = workOrder.ComplaintId,
            WorkOrderNumber = workOrder.WorkOrderNumber,
            Title = workOrder.Title,
            Description = workOrder.Description,
            WorkType = workOrder.WorkType,
            Priority = workOrder.Priority,
            BuildingId = workOrder.BuildingId,
            BuildingName = workOrder.Building?.Name,
            UnitId = workOrder.UnitId,
            UnitNumber = workOrder.Unit?.UnitNumber,
            Location = workOrder.Location,
            ScheduledDate = workOrder.ScheduledDate,
            ScheduledTime = workOrder.ScheduledTime,
            StartedAt = workOrder.StartedAt,
            CompletedAt = workOrder.CompletedAt,
            EstimatedHours = workOrder.EstimatedHours,
            ActualHours = workOrder.ActualHours,
            EstimatedCost = workOrder.EstimatedCost,
            ActualCost = workOrder.ActualCost,
            MaterialCost = workOrder.MaterialCost,
            LaborCost = workOrder.LaborCost,
            Status = workOrder.Status,
            StatusNotes = workOrder.StatusNotes,
            WorkDoneDescription = workOrder.WorkDoneDescription,
            BeforePhotoUrl = workOrder.BeforePhotoUrl,
            AfterPhotoUrl = workOrder.AfterPhotoUrl,
            IsVerified = workOrder.IsVerified,
            VerifiedAt = workOrder.VerifiedAt,
            VerifiedByName = null,
            HasRating = workOrder.Rating != null,
            Rating = workOrder.Rating?.OverallRating,
            CreatedAt = workOrder.CreatedAt,
            CreatedByName = workOrder.CreatedByUser?.FullName
        };
    }

    private VendorRenewalReminderDto MapToReminderDto(VendorRenewalReminder reminder)
    {
        return new VendorRenewalReminderDto
        {
            ReminderId = reminder.ReminderId,
            VendorId = reminder.VendorId,
            VendorName = reminder.Vendor?.Name ?? string.Empty,
            ContractId = reminder.ContractId,
            ContractTitle = reminder.Contract?.ContractTitle,
            DocumentId = reminder.DocumentId,
            DocumentName = reminder.Document?.DocumentName,
            ReminderType = reminder.ReminderType,
            ItemName = reminder.ItemName,
            ExpiryDate = reminder.ExpiryDate,
            ReminderDate = reminder.ReminderDate,
            DaysBefore = reminder.DaysBefore,
            DaysUntilExpiry = (int)(reminder.ExpiryDate - DateTime.Today).TotalDays,
            IsSent = reminder.IsSent,
            SentAt = reminder.SentAt,
            IsAcknowledged = reminder.IsAcknowledged,
            AcknowledgedAt = reminder.AcknowledgedAt,
            ActionTaken = reminder.ActionTaken,
            Status = reminder.Status
        };
    }

    #endregion

    #region AMC Tracking

    public async Task<AmcDashboardDto> GetAmcDashboardAsync(Guid societyId)
    {
        var today = DateTime.Today;
        var thisWeek = today.AddDays(7);
        var thisMonth = today.AddDays(30);
        var next90Days = today.AddDays(90);

        var vendors = await _context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId && !v.IsDeleted)
            .ToListAsync();

        var contracts = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .Where(c => c.SocietyId == societyId)
            .ToListAsync();

        var documents = await _context.Set<VendorDocument>()
            .Include(d => d.Vendor)
            .Where(d => d.Vendor!.SocietyId == societyId && !d.IsDeleted)
            .ToListAsync();

        var reminders = await _context.Set<VendorRenewalReminder>()
            .Where(r => r.SocietyId == societyId)
            .ToListAsync();

        var activeContracts = contracts.Where(c => c.Status == "Active").ToList();

        var dashboard = new AmcDashboardDto
        {
            SocietyId = societyId,
            GeneratedAt = DateTime.UtcNow,

            // Contract Overview
            TotalAmcContracts = contracts.Count(c => c.ContractType == "AMC" || c.ContractType == "Maintenance"),
            ActiveAmcContracts = activeContracts.Count,
            ExpiringThisWeek = activeContracts.Count(c => c.EndDate <= thisWeek && c.EndDate >= today),
            ExpiringThisMonth = activeContracts.Count(c => c.EndDate <= thisMonth && c.EndDate >= today),
            ExpiringNext90Days = activeContracts.Count(c => c.EndDate <= next90Days && c.EndDate >= today),
            ExpiredContracts = contracts.Count(c => c.Status == "Expired"),
            PendingRenewalContracts = contracts.Count(c => c.Status == "Active" && c.EndDate < today && c.AutoRenew),
            TotalAmcValue = activeContracts.Sum(c => c.ContractValue),
            MonthlyAmcValue = activeContracts.Sum(c => c.PaymentAmount ?? 0),

            // Compliance
            ComplianceScore = CalculateComplianceScoreInternal(vendors, contracts, documents),
            VendorsWithValidContracts = vendors.Count(v => v.ActiveContractId.HasValue && v.ContractEndDate >= today),
            VendorsWithExpiredContracts = vendors.Count(v => v.ContractEndDate.HasValue && v.ContractEndDate < today),
            VendorsWithoutContracts = vendors.Count(v => !v.ActiveContractId.HasValue),
            DocumentsExpiringSoon = documents.Count(d => d.HasExpiry && d.ExpiryDate <= thisMonth && d.ExpiryDate >= today),
            ExpiredDocuments = documents.Count(d => d.HasExpiry && d.ExpiryDate < today),

            // Auto-Renewal
            AutoRenewalEnabledContracts = activeContracts.Count(c => c.AutoRenew),
            PendingAutoRenewalApprovals = contracts.Count(c => c.Status == "Active" && c.AutoRenew && c.EndDate < today),

            // Reminders
            PendingReminders = reminders.Count(r => r.Status == "Pending"),
            SentRemindersThisMonth = reminders.Count(r => r.IsSent && r.SentAt >= today.AddDays(-30)),
            AcknowledgedReminders = reminders.Count(r => r.IsAcknowledged),
            UnacknowledgedReminders = reminders.Count(r => r.IsSent && !r.IsAcknowledged)
        };

        // Breakdown by Category
        var categoryGroups = activeContracts
            .Where(c => c.Vendor != null)
            .GroupBy(c => c.Vendor!.Category);

        foreach (var group in categoryGroups)
        {
            dashboard.ByCategory[group.Key] = new AmcCategorySummaryDto
            {
                Category = group.Key,
                TotalContracts = group.Count(),
                ActiveContracts = group.Count(c => c.Status == "Active"),
                ExpiringContracts = group.Count(c => c.EndDate <= thisMonth && c.EndDate >= today),
                TotalValue = group.Sum(c => c.ContractValue),
                MonthlyValue = group.Sum(c => c.PaymentAmount ?? 0)
            };
        }

        // Critical Items (expiring in 7 days)
        dashboard.CriticalItems = await GetUrgentItemsAsync(societyId, "Critical");

        // High Priority Items (expiring in 30 days)
        dashboard.HighPriorityItems = await GetUrgentItemsAsync(societyId, "High");

        // Medium Priority Items (expiring in 60 days)
        dashboard.MediumPriorityItems = await GetUrgentItemsAsync(societyId, "Medium");

        // Monthly Trends (last 12 months)
        dashboard.MonthlyTrends = await GetMonthlyTrendsAsync(societyId);

        // Top Vendors by AMC Value
        dashboard.TopVendorsByValue = vendors
            .Where(v => v.ActiveContractId.HasValue)
            .OrderByDescending(v => v.ContractValue ?? 0)
            .Take(10)
            .Select(v => new AmcVendorSummaryDto
            {
                VendorId = v.VendorId,
                VendorName = v.Name,
                VendorCode = v.VendorCode,
                Category = v.Category,
                ActiveContracts = contracts.Count(c => c.VendorId == v.VendorId && c.Status == "Active"),
                TotalContractValue = v.ContractValue ?? 0,
                NearestExpiry = v.ContractEndDate,
                DaysUntilExpiry = v.ContractEndDate.HasValue
                    ? (int)(v.ContractEndDate.Value - today).TotalDays
                    : null,
                HasExpiringSoon = v.ContractEndDate.HasValue && v.ContractEndDate.Value <= thisMonth
            })
            .ToList();

        return dashboard;
    }

    public async Task<List<AmcUrgencyItemDto>> GetUrgentItemsAsync(Guid societyId, string urgencyLevel)
    {
        var today = DateTime.Today;
        var (minDays, maxDays) = urgencyLevel switch
        {
            "Critical" => (0, 7),
            "High" => (8, 30),
            "Medium" => (31, 60),
            _ => (0, 90)
        };

        var urgentItems = new List<AmcUrgencyItemDto>();

        // Get expiring contracts
        var contracts = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .Where(c => c.SocietyId == societyId &&
                       c.Status == "Active" &&
                       c.EndDate >= today.AddDays(minDays) &&
                       c.EndDate <= today.AddDays(maxDays))
            .ToListAsync();

        foreach (var contract in contracts)
        {
            var daysUntilExpiry = (contract.EndDate - today).Days;
            var reminder = await _context.Set<VendorRenewalReminder>()
                .FirstOrDefaultAsync(r => r.ContractId == contract.ContractId);

            urgentItems.Add(new AmcUrgencyItemDto
            {
                ItemId = contract.ContractId,
                ItemType = "Contract",
                ItemName = contract.ContractTitle,
                VendorId = contract.VendorId,
                VendorName = contract.Vendor?.Name ?? string.Empty,
                Category = contract.Vendor?.Category ?? string.Empty,
                ExpiryDate = contract.EndDate,
                DaysUntilExpiry = daysUntilExpiry,
                UrgencyLevel = urgencyLevel,
                ContractValue = contract.ContractValue,
                ReminderSent = reminder?.IsSent ?? false,
                Acknowledged = reminder?.IsAcknowledged ?? false,
                ActionRequired = contract.AutoRenew ? "Review and approve auto-renewal" : "Initiate renewal process"
            });
        }

        // Get expiring documents
        var documents = await _context.Set<VendorDocument>()
            .Include(d => d.Vendor)
            .Where(d => d.Vendor!.SocietyId == societyId &&
                       d.HasExpiry &&
                       d.ExpiryDate >= today.AddDays(minDays) &&
                       d.ExpiryDate <= today.AddDays(maxDays) &&
                       !d.IsDeleted)
            .ToListAsync();

        foreach (var document in documents)
        {
            var daysUntilExpiry = (document.ExpiryDate!.Value - today).Days;

            urgentItems.Add(new AmcUrgencyItemDto
            {
                ItemId = document.DocumentId,
                ItemType = "Document",
                ItemName = document.DocumentName,
                VendorId = document.VendorId,
                VendorName = document.Vendor?.Name ?? string.Empty,
                Category = document.DocumentType,
                ExpiryDate = document.ExpiryDate.Value,
                DaysUntilExpiry = daysUntilExpiry,
                UrgencyLevel = urgencyLevel,
                ReminderSent = document.ExpiryReminderSent,
                ActionRequired = "Upload renewed document"
            });
        }

        return urgentItems.OrderBy(i => i.DaysUntilExpiry).ToList();
    }

    public async Task<AmcComplianceReportDto> GetComplianceReportAsync(Guid societyId)
    {
        var today = DateTime.Today;

        var vendors = await _context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId && !v.IsDeleted)
            .ToListAsync();

        var contracts = await _context.Set<VendorContract>()
            .Where(c => c.SocietyId == societyId)
            .ToListAsync();

        var documents = await _context.Set<VendorDocument>()
            .Include(d => d.Vendor)
            .Where(d => d.Vendor!.SocietyId == societyId && !d.IsDeleted)
            .ToListAsync();

        var report = new AmcComplianceReportDto
        {
            SocietyId = societyId,
            GeneratedAt = DateTime.UtcNow,
            ReportPeriodStart = today.AddDays(-30),
            ReportPeriodEnd = today
        };

        // Calculate component scores
        report.VerificationComplianceScore = vendors.Count > 0
            ? (int)((double)vendors.Count(v => v.IsVerified) / vendors.Count * 100)
            : 100;

        var activeVendors = vendors.Where(v => v.Status == "Active").ToList();
        report.ContractComplianceScore = activeVendors.Count > 0
            ? (int)((double)activeVendors.Count(v => v.ActiveContractId.HasValue && v.ContractEndDate >= today) / activeVendors.Count * 100)
            : 100;

        var documentsWithExpiry = documents.Where(d => d.HasExpiry).ToList();
        report.DocumentComplianceScore = documentsWithExpiry.Count > 0
            ? (int)((double)documentsWithExpiry.Count(d => d.ExpiryDate >= today) / documentsWithExpiry.Count * 100)
            : 100;

        var renewableContracts = contracts.Where(c => c.EndDate < today.AddDays(90)).ToList();
        report.RenewalComplianceScore = renewableContracts.Count > 0
            ? (int)((double)renewableContracts.Count(c => c.RenewalReminderSent) / renewableContracts.Count * 100)
            : 100;

        // Overall score
        report.OverallComplianceScore = (report.VerificationComplianceScore +
                                         report.ContractComplianceScore +
                                         report.DocumentComplianceScore +
                                         report.RenewalComplianceScore) / 4;

        report.ComplianceStatus = report.OverallComplianceScore switch
        {
            >= 90 => "Excellent",
            >= 75 => "Good",
            >= 60 => "Fair",
            >= 40 => "Poor",
            _ => "Critical"
        };

        // Identify issues
        foreach (var vendor in vendors.Where(v => !v.IsVerified))
        {
            report.WarningIssues.Add(new AmcComplianceIssueDto
            {
                IssueType = "UnverifiedVendor",
                Severity = "Warning",
                Description = $"Vendor '{vendor.Name}' is not verified",
                VendorId = vendor.VendorId,
                VendorName = vendor.Name,
                RecommendedAction = "Complete vendor verification process"
            });
        }

        foreach (var vendor in activeVendors.Where(v => !v.ActiveContractId.HasValue))
        {
            report.CriticalIssues.Add(new AmcComplianceIssueDto
            {
                IssueType = "MissingContract",
                Severity = "Critical",
                Description = $"Active vendor '{vendor.Name}' has no contract",
                VendorId = vendor.VendorId,
                VendorName = vendor.Name,
                RecommendedAction = "Create or assign a contract"
            });
        }

        foreach (var doc in documents.Where(d => d.HasExpiry && d.ExpiryDate < today))
        {
            report.CriticalIssues.Add(new AmcComplianceIssueDto
            {
                IssueType = "ExpiredDocument",
                Severity = "Critical",
                Description = $"Document '{doc.DocumentName}' has expired",
                VendorId = doc.VendorId,
                VendorName = doc.Vendor?.Name,
                DocumentId = doc.DocumentId,
                DocumentName = doc.DocumentName,
                DueDate = doc.ExpiryDate,
                RecommendedAction = "Upload renewed document"
            });
        }

        // Vendor compliance details
        foreach (var vendor in vendors)
        {
            var vendorDocs = documents.Where(d => d.VendorId == vendor.VendorId).ToList();
            var vendorContract = contracts.FirstOrDefault(c => c.VendorId == vendor.VendorId && c.Status == "Active");

            var issues = new List<string>();
            if (!vendor.IsVerified) issues.Add("Not verified");
            if (vendorContract == null && vendor.Status == "Active") issues.Add("No active contract");
            var expiredDocs = vendorDocs.Count(d => d.HasExpiry && d.ExpiryDate < today);
            if (expiredDocs > 0) issues.Add($"{expiredDocs} expired document(s)");

            var vendorScore = 100;
            if (!vendor.IsVerified) vendorScore -= 20;
            if (vendorContract == null && vendor.Status == "Active") vendorScore -= 40;
            if (expiredDocs > 0) vendorScore -= Math.Min(expiredDocs * 10, 40);

            report.VendorCompliance.Add(new VendorComplianceDto
            {
                VendorId = vendor.VendorId,
                VendorName = vendor.Name,
                Category = vendor.Category,
                ComplianceScore = Math.Max(0, vendorScore),
                HasActiveContract = vendorContract != null,
                IsVerified = vendor.IsVerified,
                ValidDocuments = vendorDocs.Count(d => !d.HasExpiry || d.ExpiryDate >= today),
                ExpiredDocuments = expiredDocs,
                TotalDocuments = vendorDocs.Count,
                Issues = issues
            });
        }

        // Sort by compliance score
        report.VendorCompliance = report.VendorCompliance.OrderBy(v => v.ComplianceScore).ToList();

        // Recommendations
        if (report.VerificationComplianceScore < 80)
            report.Recommendations.Add("Complete verification for all registered vendors");
        if (report.ContractComplianceScore < 80)
            report.Recommendations.Add("Ensure all active vendors have valid contracts");
        if (report.DocumentComplianceScore < 80)
            report.Recommendations.Add("Review and renew expired vendor documents");
        if (report.RenewalComplianceScore < 80)
            report.Recommendations.Add("Set up automated renewal reminders for contracts");

        return report;
    }

    public async Task<AmcRenewalHistoryDto?> GetContractRenewalHistoryAsync(Guid contractId)
    {
        var contract = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .FirstOrDefaultAsync(c => c.ContractId == contractId);

        if (contract == null)
            return null;

        // Find all related contracts (renewal chain)
        var allContracts = new List<VendorContract> { contract };
        var currentContract = contract;

        // Go back through renewed contracts
        while (currentContract.RenewedContractId.HasValue)
        {
            var renewedFrom = await _context.Set<VendorContract>()
                .FirstOrDefaultAsync(c => c.ContractId == currentContract.RenewedContractId);
            if (renewedFrom != null)
            {
                allContracts.Add(renewedFrom);
                currentContract = renewedFrom;
            }
            else break;
        }

        // Find contracts that renewed from this one
        var renewedContracts = await _context.Set<VendorContract>()
            .Where(c => c.VendorId == contract.VendorId && allContracts.Select(ac => ac.ContractId).Contains(c.RenewedContractId ?? Guid.Empty))
            .ToListAsync();

        allContracts.AddRange(renewedContracts);
        allContracts = allContracts.DistinctBy(c => c.ContractId).OrderBy(c => c.StartDate).ToList();

        var history = new AmcRenewalHistoryDto
        {
            ContractId = contract.ContractId,
            ContractTitle = contract.ContractTitle,
            VendorId = contract.VendorId,
            VendorName = contract.Vendor?.Name ?? string.Empty,
            RenewalCount = allContracts.Count - 1,
            OriginalStartDate = allContracts.First().StartDate,
            CurrentEndDate = allContracts.Last().EndDate,
            TotalDurationYears = (int)((allContracts.Last().EndDate - allContracts.First().StartDate).TotalDays / 365)
        };

        decimal? previousValue = null;
        foreach (var c in allContracts)
        {
            var entry = new ContractRenewalEntryDto
            {
                ContractId = c.ContractId,
                ContractNumber = c.ContractNumber,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                ContractValue = c.ContractValue,
                Status = c.Status
            };

            if (previousValue.HasValue)
            {
                entry.ValueChange = c.ContractValue - previousValue.Value;
                entry.PercentageChange = previousValue.Value > 0
                    ? Math.Round((c.ContractValue - previousValue.Value) / previousValue.Value * 100, 2)
                    : 0;
            }

            previousValue = c.ContractValue;
            history.RenewalHistory.Add(entry);
        }

        return history;
    }

    public async Task<AmcCalendarDto> GetAmcCalendarAsync(Guid societyId, int year, int month)
    {
        var startDate = new DateTime(year, month, 1);
        var endDate = startDate.AddMonths(1).AddDays(-1);

        var calendar = new AmcCalendarDto
        {
            Year = year,
            Month = month,
            Events = []
        };

        // Get contract events
        var contracts = await _context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .Where(c => c.SocietyId == societyId &&
                       ((c.StartDate >= startDate && c.StartDate <= endDate) ||
                        (c.EndDate >= startDate && c.EndDate <= endDate)))
            .ToListAsync();

        foreach (var contract in contracts)
        {
            var today = DateTime.Today;

            if (contract.StartDate >= startDate && contract.StartDate <= endDate)
            {
                calendar.Events.Add(new AmcCalendarEventDto
                {
                    Date = contract.StartDate,
                    EventType = "ContractStart",
                    EntityId = contract.ContractId,
                    EntityName = contract.ContractTitle,
                    VendorId = contract.VendorId,
                    VendorName = contract.Vendor?.Name ?? string.Empty,
                    Description = $"Contract starts: {contract.ContractTitle}",
                    UrgencyLevel = "Info",
                    Value = contract.ContractValue
                });
            }

            if (contract.EndDate >= startDate && contract.EndDate <= endDate)
            {
                var daysUntil = (contract.EndDate - today).Days;
                calendar.Events.Add(new AmcCalendarEventDto
                {
                    Date = contract.EndDate,
                    EventType = "ContractExpiry",
                    EntityId = contract.ContractId,
                    EntityName = contract.ContractTitle,
                    VendorId = contract.VendorId,
                    VendorName = contract.Vendor?.Name ?? string.Empty,
                    Description = $"Contract expires: {contract.ContractTitle}",
                    UrgencyLevel = daysUntil <= 7 ? "Critical" : (daysUntil <= 30 ? "High" : "Medium"),
                    Value = contract.ContractValue
                });
            }
        }

        // Get document expiry events
        var documents = await _context.Set<VendorDocument>()
            .Include(d => d.Vendor)
            .Where(d => d.Vendor!.SocietyId == societyId &&
                       d.HasExpiry &&
                       d.ExpiryDate >= startDate &&
                       d.ExpiryDate <= endDate &&
                       !d.IsDeleted)
            .ToListAsync();

        foreach (var doc in documents)
        {
            var daysUntil = (doc.ExpiryDate!.Value - DateTime.Today).Days;
            calendar.Events.Add(new AmcCalendarEventDto
            {
                Date = doc.ExpiryDate.Value,
                EventType = "DocumentExpiry",
                EntityId = doc.DocumentId,
                EntityName = doc.DocumentName,
                VendorId = doc.VendorId,
                VendorName = doc.Vendor?.Name ?? string.Empty,
                Description = $"Document expires: {doc.DocumentName} ({doc.DocumentType})",
                UrgencyLevel = daysUntil <= 7 ? "Critical" : (daysUntil <= 30 ? "High" : "Medium")
            });
        }

        // Get reminder events
        var reminders = await _context.Set<VendorRenewalReminder>()
            .Include(r => r.Vendor)
            .Where(r => r.SocietyId == societyId &&
                       r.ReminderDate >= startDate &&
                       r.ReminderDate <= endDate &&
                       r.Status == "Pending")
            .ToListAsync();

        foreach (var reminder in reminders)
        {
            calendar.Events.Add(new AmcCalendarEventDto
            {
                Date = reminder.ReminderDate,
                EventType = "ReminderDue",
                EntityId = reminder.ReminderId,
                EntityName = reminder.ItemName ?? string.Empty,
                VendorId = reminder.VendorId,
                VendorName = reminder.Vendor?.Name ?? string.Empty,
                Description = $"Renewal reminder: {reminder.ItemName}",
                UrgencyLevel = "High"
            });
        }

        // Sort by date
        calendar.Events = calendar.Events.OrderBy(e => e.Date).ToList();

        return calendar;
    }

    public async Task<BulkRenewalResponseDto> BulkRenewContractsAsync(
        Guid societyId, BulkRenewalRequestDto dto, Guid userId)
    {
        var response = new BulkRenewalResponseDto
        {
            TotalRequested = dto.ContractIds.Count
        };

        foreach (var contractId in dto.ContractIds)
        {
            try
            {
                var contract = await _context.Set<VendorContract>()
                    .Include(c => c.Vendor)
                    .FirstOrDefaultAsync(c => c.ContractId == contractId && c.SocietyId == societyId);

                if (contract == null)
                {
                    response.Results.Add(new BulkRenewalResultDto
                    {
                        OldContractId = contractId,
                        Success = false,
                        Message = "Contract not found"
                    });
                    response.FailedCount++;
                    continue;
                }

                // Calculate new values
                var newStartDate = contract.EndDate.AddDays(1);
                var newEndDate = newStartDate.AddMonths(dto.ExtensionMonths).AddDays(-1);
                var newValue = contract.ContractValue;

                if (dto.ValueAdjustmentPercentage.HasValue)
                {
                    newValue = contract.ContractValue * (1 + dto.ValueAdjustmentPercentage.Value / 100);
                }

                var renewDto = new RenewContractDto
                {
                    NewStartDate = newStartDate,
                    NewEndDate = newEndDate,
                    NewContractValue = newValue,
                    CopyTerms = dto.CopyExistingTerms
                };

                var renewResult = await RenewContractAsync(contractId, renewDto, userId);

                response.Results.Add(new BulkRenewalResultDto
                {
                    OldContractId = contractId,
                    NewContractId = renewResult.ContractId,
                    ContractTitle = contract.ContractTitle,
                    VendorName = contract.Vendor?.Name ?? string.Empty,
                    Success = renewResult.Success,
                    Message = renewResult.Message,
                    NewEndDate = renewResult.EndDate,
                    NewValue = newValue
                });

                if (renewResult.Success)
                    response.SuccessCount++;
                else
                    response.FailedCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error renewing contract {ContractId}", contractId);
                response.Results.Add(new BulkRenewalResultDto
                {
                    OldContractId = contractId,
                    Success = false,
                    Message = ex.Message
                });
                response.FailedCount++;
            }
        }

        response.Success = response.SuccessCount > 0;
        response.Message = $"Renewed {response.SuccessCount}/{response.TotalRequested} contracts";

        return response;
    }

    private async Task<List<AmcMonthlyTrendDto>> GetMonthlyTrendsAsync(Guid societyId)
    {
        var trends = new List<AmcMonthlyTrendDto>();
        var today = DateTime.Today;

        for (int i = 11; i >= 0; i--)
        {
            var monthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var contracts = await _context.Set<VendorContract>()
                .Where(c => c.SocietyId == societyId)
                .ToListAsync();

            trends.Add(new AmcMonthlyTrendDto
            {
                Year = monthStart.Year,
                Month = monthStart.Month,
                MonthName = monthStart.ToString("MMM yyyy"),
                NewContracts = contracts.Count(c => c.CreatedAt >= monthStart && c.CreatedAt <= monthEnd),
                RenewedContracts = contracts.Count(c => c.Status == "Renewed" &&
                                                       c.UpdatedAt >= monthStart && c.UpdatedAt <= monthEnd),
                ExpiredContracts = contracts.Count(c => c.Status == "Expired" &&
                                                       c.EndDate >= monthStart && c.EndDate <= monthEnd),
                TerminatedContracts = contracts.Count(c => c.Status == "Terminated" &&
                                                          c.TerminatedAt >= monthStart && c.TerminatedAt <= monthEnd),
                TotalValue = contracts.Where(c => c.Status == "Active" && c.CreatedAt <= monthEnd)
                                      .Sum(c => c.ContractValue)
            });
        }

        return trends;
    }

    private static int CalculateComplianceScoreInternal(
        List<Vendor> vendors, List<VendorContract> contracts, List<VendorDocument> documents)
    {
        if (vendors.Count == 0) return 100;

        var today = DateTime.Today;
        var totalPoints = 0;
        var maxPoints = 0;

        // Verification score (30 points)
        maxPoints += 30;
        var verifiedPercentage = vendors.Count > 0
            ? (double)vendors.Count(v => v.IsVerified) / vendors.Count
            : 0;
        totalPoints += (int)(verifiedPercentage * 30);

        // Active contract score (40 points)
        maxPoints += 40;
        var activeVendors = vendors.Where(v => v.Status == "Active").ToList();
        if (activeVendors.Count > 0)
        {
            var withActiveContract = activeVendors.Count(v => v.ActiveContractId.HasValue);
            totalPoints += (int)((double)withActiveContract / activeVendors.Count * 40);
        }
        else
        {
            totalPoints += 40;
        }

        // Document validity score (30 points)
        maxPoints += 30;
        var documentsWithExpiry = documents.Where(d => d.HasExpiry).ToList();
        if (documentsWithExpiry.Count > 0)
        {
            var validDocuments = documentsWithExpiry.Count(d => d.ExpiryDate >= today);
            totalPoints += (int)((double)validDocuments / documentsWithExpiry.Count * 30);
        }
        else
        {
            totalPoints += 30;
        }

        return maxPoints > 0 ? (int)((double)totalPoints / maxPoints * 100) : 100;
    }

    #endregion

    #region Performance Metrics

    public async Task<VendorPerformanceMetricsDto> GetPerformanceMetricsAsync(
        Guid vendorId, PerformanceMetricsQueryDto query)
    {
        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
            throw new InvalidOperationException("Vendor not found");

        // Determine date range
        var (fromDate, toDate) = GetDateRange(query);

        var metrics = new VendorPerformanceMetricsDto
        {
            VendorId = vendorId,
            VendorName = vendor.Name,
            VendorCode = vendor.VendorCode,
            Category = vendor.Category,
            FromDate = fromDate,
            ToDate = toDate,
            GeneratedAt = DateTime.UtcNow
        };

        // Get all work orders for the vendor in the date range
        var workOrders = await _context.Set<VendorWorkOrder>()
            .Include(w => w.StatusHistory)
            .Include(w => w.Materials)
            .Include(w => w.LaborEntries)
            .Where(w => w.VendorId == vendorId &&
                       w.CreatedAt >= fromDate &&
                       w.CreatedAt < toDate.AddDays(1))
            .ToListAsync();

        // Get all ratings for the vendor in the date range
        var ratings = await _context.Set<VendorRating>()
            .Where(r => r.VendorId == vendorId &&
                       r.IsApproved &&
                       r.CreatedAt >= fromDate &&
                       r.CreatedAt < toDate.AddDays(1))
            .ToListAsync();

        // Get contracts
        var contracts = await _context.Set<VendorContract>()
            .Where(c => c.VendorId == vendorId)
            .ToListAsync();

        // Get linked complaints
        var complaintIds = workOrders
            .Where(w => w.ComplaintId.HasValue)
            .Select(w => w.ComplaintId!.Value)
            .Distinct()
            .ToList();

        var complaints = await _context.Set<Complaint>()
            .Where(c => complaintIds.Contains(c.ComplaintId))
            .ToListAsync();

        // Calculate all metrics
        metrics.WorkOrderMetrics = CalculateWorkOrderMetrics(workOrders);
        metrics.RatingMetrics = CalculateRatingMetrics(ratings, fromDate, toDate);
        metrics.TimeMetrics = CalculateTimeMetrics(workOrders);
        metrics.ComplaintMetrics = CalculateComplaintMetrics(workOrders, complaints);
        metrics.FinancialMetrics = CalculateFinancialMetrics(workOrders, contracts);
        metrics.ContractMetrics = CalculateContractMetrics(contracts);

        // Calculate score breakdown
        metrics.ScoreBreakdown = CalculateScoreBreakdown(metrics);

        // Calculate overall score
        metrics.OverallScore = CalculateOverallScore(metrics.ScoreBreakdown);
        metrics.PerformanceGrade = GetPerformanceGrade(metrics.OverallScore);
        metrics.PerformanceRating = GetPerformanceRating(metrics.OverallScore);

        return metrics;
    }

    public async Task<VendorPerformanceReportDto> GetPerformanceReportAsync(
        Guid vendorId, PerformanceMetricsQueryDto query)
    {
        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
            throw new InvalidOperationException("Vendor not found");

        var (fromDate, toDate) = GetDateRange(query);
        var periodDays = (toDate - fromDate).Days;

        var report = new VendorPerformanceReportDto
        {
            VendorId = vendorId,
            VendorName = vendor.Name,
            VendorCode = vendor.VendorCode,
            Category = vendor.Category,
            ReportDate = DateTime.UtcNow,
            ReportPeriod = GetPeriodLabel(query.Period, periodDays),
            FromDate = fromDate,
            ToDate = toDate
        };

        // Get current period metrics
        report.CurrentPeriod = await GetPerformanceMetricsAsync(vendorId, query);

        // Get previous period metrics for comparison
        if (query.IncludeComparison)
        {
            var previousFromDate = fromDate.AddDays(-periodDays);
            var previousToDate = fromDate.AddDays(-1);

            var previousQuery = new PerformanceMetricsQueryDto
            {
                FromDate = previousFromDate,
                ToDate = previousToDate,
                IncludeComparison = false,
                IncludeTrends = false
            };

            report.PreviousPeriod = await GetPerformanceMetricsAsync(vendorId, previousQuery);
            report.PeriodComparison = CalculatePeriodComparison(report.CurrentPeriod, report.PreviousPeriod);
        }

        // Get performance trends
        if (query.IncludeTrends)
        {
            var granularity = periodDays <= 30 ? "Daily" : periodDays <= 90 ? "Weekly" : "Monthly";
            var trends = await GetPerformanceTrendsAsync(vendorId, fromDate, toDate, granularity);
            report.PerformanceTrends = trends.DataPoints;
        }

        // Generate insights
        report.Strengths = GenerateStrengths(report.CurrentPeriod);
        report.AreasForImprovement = GenerateAreasForImprovement(report.CurrentPeriod);
        report.Alerts = GenerateAlerts(report.CurrentPeriod);
        report.Recommendations = GenerateRecommendations(report.CurrentPeriod, report.PeriodComparison);

        return report;
    }

    public async Task<VendorComparisonDto> CompareVendorsAsync(
        Guid societyId, List<Guid>? vendorIds, string? category, DateTime? fromDate, DateTime? toDate)
    {
        var from = fromDate ?? DateTime.Today.AddDays(-30);
        var to = toDate ?? DateTime.Today;

        var vendorsQuery = _context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId && !v.IsDeleted && v.Status == "Active");

        if (vendorIds != null && vendorIds.Count > 0)
        {
            vendorsQuery = vendorsQuery.Where(v => vendorIds.Contains(v.VendorId));
        }

        if (!string.IsNullOrEmpty(category))
        {
            vendorsQuery = vendorsQuery.Where(v => v.Category == category);
        }

        var vendors = await vendorsQuery.ToListAsync();

        var comparison = new VendorComparisonDto
        {
            SocietyId = societyId,
            FromDate = from,
            ToDate = to,
            Category = category,
            GeneratedAt = DateTime.UtcNow,
            TotalVendorsCompared = vendors.Count
        };

        var vendorMetrics = new List<(Vendor Vendor, VendorPerformanceMetricsDto Metrics)>();

        foreach (var vendor in vendors)
        {
            var query = new PerformanceMetricsQueryDto
            {
                FromDate = from,
                ToDate = to,
                IncludeComparison = false,
                IncludeTrends = false
            };

            var metrics = await GetPerformanceMetricsAsync(vendor.VendorId, query);
            vendorMetrics.Add((vendor, metrics));
        }

        // Sort by overall score and assign ranks
        var ranked = vendorMetrics
            .OrderByDescending(vm => vm.Metrics.OverallScore)
            .ToList();

        for (int i = 0; i < ranked.Count; i++)
        {
            var (vendor, metrics) = ranked[i];
            comparison.Vendors.Add(new VendorComparisonItemDto
            {
                VendorId = vendor.VendorId,
                VendorName = vendor.Name,
                VendorCode = vendor.VendorCode,
                Category = vendor.Category,
                OverallScore = metrics.OverallScore,
                Grade = metrics.PerformanceGrade,
                Rank = i + 1,
                RankChange = 0, // Would need historical data
                TotalWorkOrders = metrics.WorkOrderMetrics.TotalWorkOrders,
                CompletedWorkOrders = metrics.WorkOrderMetrics.CompletedOnTime + metrics.WorkOrderMetrics.CompletedLate,
                CompletionRate = metrics.WorkOrderMetrics.CompletionRate,
                OnTimeRate = metrics.WorkOrderMetrics.OnTimeCompletionRate,
                AverageRating = metrics.RatingMetrics.AverageOverallRating,
                TotalRatings = metrics.RatingMetrics.TotalRatings,
                AvgResponseTimeHours = metrics.TimeMetrics.AverageResponseTimeHours,
                AvgCompletionTimeHours = metrics.TimeMetrics.AverageCompletionTimeHours,
                ComplaintsHandled = metrics.ComplaintMetrics.TotalComplaintsHandled,
                ComplaintResolutionRate = metrics.ComplaintMetrics.ResolutionRate,
                TotalEarnings = metrics.FinancialMetrics.TotalEarnings,
                Badges = GenerateBadges(metrics)
            });
        }

        // Calculate summary
        if (comparison.Vendors.Count > 0)
        {
            var scores = comparison.Vendors.Select(v => v.OverallScore).ToList();
            comparison.Summary = new VendorComparisonSummaryDto
            {
                AverageScore = scores.Average(),
                HighestScore = scores.Max(),
                LowestScore = scores.Min(),
                MedianScore = scores.OrderBy(s => s).ElementAt(scores.Count / 2),
                TopPerformers = comparison.Vendors.Count(v => v.OverallScore >= 80),
                AveragePerformers = comparison.Vendors.Count(v => v.OverallScore >= 60 && v.OverallScore < 80),
                BelowAveragePerformers = comparison.Vendors.Count(v => v.OverallScore < 60),
                TopScoringVendorId = comparison.Vendors.First().VendorId,
                TopScoringVendorName = comparison.Vendors.First().VendorName
            };
        }

        // Generate rankings for different categories
        comparison.Rankings = GenerateRankings(comparison.Vendors);

        return comparison;
    }

    public async Task<PerformanceTrendsDto> GetPerformanceTrendsAsync(
        Guid vendorId, DateTime? fromDate, DateTime? toDate, string granularity = "Weekly")
    {
        var from = fromDate ?? DateTime.Today.AddDays(-90);
        var to = toDate ?? DateTime.Today;

        var vendor = await _context.Set<Vendor>()
            .FirstOrDefaultAsync(v => v.VendorId == vendorId && !v.IsDeleted);

        if (vendor == null)
            throw new InvalidOperationException("Vendor not found");

        var trends = new PerformanceTrendsDto
        {
            VendorId = vendorId,
            VendorName = vendor.Name,
            FromDate = from,
            ToDate = to,
            TrendGranularity = granularity
        };

        // Get all data for the period
        var workOrders = await _context.Set<VendorWorkOrder>()
            .Where(w => w.VendorId == vendorId &&
                       w.CreatedAt >= from &&
                       w.CreatedAt < to.AddDays(1))
            .ToListAsync();

        var ratings = await _context.Set<VendorRating>()
            .Where(r => r.VendorId == vendorId &&
                       r.IsApproved &&
                       r.CreatedAt >= from &&
                       r.CreatedAt < to.AddDays(1))
            .ToListAsync();

        // Generate data points based on granularity
        var periods = GeneratePeriods(from, to, granularity);

        foreach (var (periodStart, periodEnd, periodLabel) in periods)
        {
            var periodWorkOrders = workOrders
                .Where(w => w.CreatedAt >= periodStart && w.CreatedAt < periodEnd)
                .ToList();

            var periodRatings = ratings
                .Where(r => r.CreatedAt >= periodStart && r.CreatedAt < periodEnd)
                .ToList();

            var completed = periodWorkOrders.Where(w => w.Status == "Completed" || w.Status == "Verified").ToList();

            var dataPoint = new PerformanceTrendPointDto
            {
                Date = periodStart,
                Period = periodLabel,
                WorkOrderCount = periodWorkOrders.Count,
                WorkOrderCompletionRate = periodWorkOrders.Count > 0
                    ? Math.Round((decimal)completed.Count / periodWorkOrders.Count * 100, 1)
                    : 0,
                AverageRating = periodRatings.Count > 0
                    ? Math.Round((decimal)periodRatings.Average(r => r.OverallRating), 2)
                    : 0,
                AvgCompletionTimeHours = completed.Count > 0
                    ? Math.Round(completed
                        .Where(w => w.CompletedAt.HasValue && w.StartedAt.HasValue)
                        .Select(w => (w.CompletedAt!.Value - w.StartedAt!.Value).TotalHours)
                        .DefaultIfEmpty(0)
                        .Average(), 1)
                    : 0,
                ComplaintsHandled = periodWorkOrders.Count(w => w.ComplaintId.HasValue)
            };

            // Calculate simple overall score for this period
            dataPoint.OverallScore = CalculateSimplePeriodScore(dataPoint);

            trends.DataPoints.Add(dataPoint);
        }

        // Analyze trends
        if (trends.DataPoints.Count >= 2)
        {
            trends.OverallScoreTrend = AnalyzeTrend("Overall Score", 
                trends.DataPoints.Select(d => d.OverallScore).ToList());
            trends.CompletionRateTrend = AnalyzeTrend("Completion Rate", 
                trends.DataPoints.Select(d => d.WorkOrderCompletionRate).ToList());
            trends.RatingTrend = AnalyzeTrend("Average Rating", 
                trends.DataPoints.Select(d => d.AverageRating).ToList());
            trends.ResponseTimeTrend = AnalyzeTrend("Avg Completion Time", 
                trends.DataPoints.Select(d => (decimal)d.AvgCompletionTimeHours).ToList());

            // Predict next period
            trends.PredictedNextPeriodScore = PredictNextValue(
                trends.DataPoints.Select(d => d.OverallScore).ToList());

            trends.PerformanceOutlook = trends.OverallScoreTrend.Direction == "Up" 
                ? "Improving" 
                : trends.OverallScoreTrend.Direction == "Down" 
                    ? "At Risk" 
                    : "Stable";
        }

        return trends;
    }

    public async Task<VendorLeaderboardDto> GetLeaderboardAsync(
        Guid societyId, DateTime? fromDate, DateTime? toDate, int topN = 10)
    {
        var from = fromDate ?? DateTime.Today.AddDays(-30);
        var to = toDate ?? DateTime.Today;

        var leaderboard = new VendorLeaderboardDto
        {
            SocietyId = societyId,
            FromDate = from,
            ToDate = to,
            Period = $"{from:MMM dd} - {to:MMM dd, yyyy}",
            GeneratedAt = DateTime.UtcNow
        };

        // Get active vendors
        var vendors = await _context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId && !v.IsDeleted && v.Status == "Active")
            .ToListAsync();

        var vendorMetrics = new List<(Vendor Vendor, VendorPerformanceMetricsDto Metrics)>();

        foreach (var vendor in vendors)
        {
            var query = new PerformanceMetricsQueryDto
            {
                FromDate = from,
                ToDate = to,
                IncludeComparison = false,
                IncludeTrends = false
            };

            var metrics = await GetPerformanceMetricsAsync(vendor.VendorId, query);
            vendorMetrics.Add((vendor, metrics));
        }

        // Overall leaderboard (by overall score)
        leaderboard.OverallLeaderboard = vendorMetrics
            .OrderByDescending(vm => vm.Metrics.OverallScore)
            .Take(topN)
            .Select((vm, index) => CreateLeaderboardEntry(vm.Vendor, vm.Metrics, index + 1, "Overall"))
            .ToList();

        // Quality leaderboard (by rating)
        leaderboard.QualityLeaderboard = vendorMetrics
            .Where(vm => vm.Metrics.RatingMetrics.TotalRatings > 0)
            .OrderByDescending(vm => vm.Metrics.RatingMetrics.AverageOverallRating)
            .Take(topN)
            .Select((vm, index) => CreateLeaderboardEntry(vm.Vendor, vm.Metrics, index + 1, "Quality"))
            .ToList();

        // Speed leaderboard (by avg completion time - lower is better)
        leaderboard.SpeedLeaderboard = vendorMetrics
            .Where(vm => vm.Metrics.TimeMetrics.AverageCompletionTimeHours > 0)
            .OrderBy(vm => vm.Metrics.TimeMetrics.AverageCompletionTimeHours)
            .Take(topN)
            .Select((vm, index) => CreateLeaderboardEntry(vm.Vendor, vm.Metrics, index + 1, "Speed"))
            .ToList();

        // Volume leaderboard (by completed work orders)
        leaderboard.VolumeLeaderboard = vendorMetrics
            .OrderByDescending(vm => vm.Metrics.WorkOrderMetrics.CompletedOnTime + vm.Metrics.WorkOrderMetrics.CompletedLate)
            .Take(topN)
            .Select((vm, index) => CreateLeaderboardEntry(vm.Vendor, vm.Metrics, index + 1, "Volume"))
            .ToList();

        // By category
        var categories = vendors.Select(v => v.Category).Distinct();
        foreach (var category in categories)
        {
            var categoryLeaderboard = vendorMetrics
                .Where(vm => vm.Vendor.Category == category)
                .OrderByDescending(vm => vm.Metrics.OverallScore)
                .Take(topN)
                .Select((vm, index) => CreateLeaderboardEntry(vm.Vendor, vm.Metrics, index + 1, category))
                .ToList();

            leaderboard.ByCategory[category] = categoryLeaderboard;
        }

        return leaderboard;
    }

    public async Task<PerformanceAlertsResponseDto> GetPerformanceAlertsAsync(
        Guid societyId, string? severity = null, bool unacknowledgedOnly = false)
    {
        var response = new PerformanceAlertsResponseDto { SocietyId = societyId };

        // Get active vendors
        var vendors = await _context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId && !v.IsDeleted && v.Status == "Active")
            .ToListAsync();

        var fromDate = DateTime.Today.AddDays(-30);
        var toDate = DateTime.Today;

        foreach (var vendor in vendors)
        {
            var query = new PerformanceMetricsQueryDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                IncludeComparison = true,
                IncludeTrends = false
            };

            var metrics = await GetPerformanceMetricsAsync(vendor.VendorId, query);
            var alerts = GeneratePerformanceAlerts(vendor, metrics);
            response.Alerts.AddRange(alerts);
        }

        // Filter by severity if specified
        if (!string.IsNullOrEmpty(severity))
        {
            response.Alerts = response.Alerts.Where(a => a.Severity.Equals(severity, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        // Filter unacknowledged if requested
        if (unacknowledgedOnly)
        {
            response.Alerts = response.Alerts.Where(a => !a.IsAcknowledged).ToList();
        }

        // Calculate counts
        response.TotalAlerts = response.Alerts.Count;
        response.CriticalCount = response.Alerts.Count(a => a.Severity == "Critical");
        response.HighCount = response.Alerts.Count(a => a.Severity == "High");
        response.MediumCount = response.Alerts.Count(a => a.Severity == "Medium");
        response.LowCount = response.Alerts.Count(a => a.Severity == "Low");
        response.UnacknowledgedCount = response.Alerts.Count(a => !a.IsAcknowledged);

        // Sort by severity
        response.Alerts = response.Alerts
            .OrderBy(a => a.Severity switch
            {
                "Critical" => 0,
                "High" => 1,
                "Medium" => 2,
                _ => 3
            })
            .ThenByDescending(a => a.DetectedAt)
            .ToList();

        return response;
    }

    public async Task<PerformanceReportExportResponseDto> ExportPerformanceReportAsync(
        Guid societyId, PerformanceReportExportDto dto)
    {
        var response = new PerformanceReportExportResponseDto();

        try
        {
            var from = dto.FromDate ?? DateTime.Today.AddDays(-30);
            var to = dto.ToDate ?? DateTime.Today;

            byte[] fileContent;
            string contentType;
            string fileName;

            if (dto.VendorId.HasValue)
            {
                // Single vendor report
                var query = new PerformanceMetricsQueryDto
                {
                    FromDate = from,
                    ToDate = to,
                    IncludeComparison = dto.IncludeComparison,
                    IncludeTrends = dto.IncludeTrends
                };

                var report = await GetPerformanceReportAsync(dto.VendorId.Value, query);
                fileName = $"vendor_performance_{report.VendorCode}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.{dto.Format}";
                (fileContent, contentType) = GenerateSingleVendorExport(report, dto);
            }
            else
            {
                // Comparison report for all/category vendors
                var comparison = await CompareVendorsAsync(societyId, null, dto.Category, from, to);
                fileName = $"vendor_comparison_{dto.Category ?? "all"}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.{dto.Format}";
                (fileContent, contentType) = GenerateComparisonExport(comparison, dto);
            }

            // Upload to blob storage
            using var stream = new MemoryStream(fileContent);
            var uploadResult = await _blobStorageService.UploadFileAsync(
                "vendor-reports", fileName, stream, contentType);

            if (!uploadResult.Success)
            {
                response.Success = false;
                response.Message = "Failed to save export file";
                return response;
            }

            response.Success = true;
            response.FileName = fileName;
            response.FileUrl = uploadResult.FileUrl;
            response.ContentType = contentType;
            response.FileSizeBytes = fileContent.Length;
            response.GeneratedAt = DateTime.UtcNow;
            response.ExpiresAt = DateTime.UtcNow.AddHours(24);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export performance report for society {SocietyId}", societyId);
            response.Success = false;
            response.Message = "Export failed: " + ex.Message;
        }

        return response;
    }

    #endregion

    #region Performance Metrics Helper Methods

    private static (DateTime fromDate, DateTime toDate) GetDateRange(PerformanceMetricsQueryDto query)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue)
        {
            return (query.FromDate.Value.Date, query.ToDate.Value.Date);
        }

        var today = DateTime.Today;
        return query.Period?.ToLower() switch
        {
            "last7days" => (today.AddDays(-7), today),
            "last30days" => (today.AddDays(-30), today),
            "lastquarter" => (today.AddMonths(-3), today),
            "lastyear" => (today.AddYears(-1), today),
            "thismonth" => (new DateTime(today.Year, today.Month, 1), today),
            "thisquarter" => (GetQuarterStart(today), today),
            "thisyear" => (new DateTime(today.Year, 1, 1), today),
            _ => (today.AddDays(-30), today)
        };
    }

    private static DateTime GetQuarterStart(DateTime date)
    {
        var quarter = (date.Month - 1) / 3;
        return new DateTime(date.Year, quarter * 3 + 1, 1);
    }

    private static string GetPeriodLabel(string? period, int days)
    {
        if (!string.IsNullOrEmpty(period))
        {
            return period.ToLower() switch
            {
                "last7days" => "Last 7 Days",
                "last30days" => "Last 30 Days",
                "lastquarter" => "Last Quarter",
                "lastyear" => "Last Year",
                "thismonth" => "This Month",
                "thisquarter" => "This Quarter",
                "thisyear" => "This Year",
                _ => $"Last {days} Days"
            };
        }
        return $"Last {days} Days";
    }

    private static WorkOrderPerformanceDto CalculateWorkOrderMetrics(List<VendorWorkOrder> workOrders)
    {
        var completed = workOrders.Where(w => w.Status == "Completed" || w.Status == "Verified").ToList();
        var onTime = completed.Where(w => 
            !w.ScheduledDate.HasValue || 
            (w.CompletedAt.HasValue && w.CompletedAt.Value.Date <= w.ScheduledDate.Value.Date)).ToList();

        return new WorkOrderPerformanceDto
        {
            TotalWorkOrders = workOrders.Count,
            CompletedOnTime = onTime.Count,
            CompletedLate = completed.Count - onTime.Count,
            PendingWorkOrders = workOrders.Count(w => w.Status == "Pending" || w.Status == "Assigned" || w.Status == "InProgress"),
            CancelledWorkOrders = workOrders.Count(w => w.Status == "Cancelled"),
            RejectedWorkOrders = workOrders.Count(w => w.Status == "Rejected"),
            ReworkRequired = workOrders.Count(w => w.Status == "Rework"),
            CompletionRate = workOrders.Count > 0 
                ? Math.Round((decimal)completed.Count / workOrders.Count * 100, 1) 
                : 0,
            OnTimeCompletionRate = completed.Count > 0 
                ? Math.Round((decimal)onTime.Count / completed.Count * 100, 1) 
                : 0,
            ReworkRate = completed.Count > 0 
                ? Math.Round((decimal)workOrders.Count(w => w.Status == "Rework") / completed.Count * 100, 1) 
                : 0,
            CancellationRate = workOrders.Count > 0 
                ? Math.Round((decimal)workOrders.Count(w => w.Status == "Cancelled") / workOrders.Count * 100, 1) 
                : 0,
            FirstTimeFixCount = completed.Count(w => !w.StatusHistory.Any(h => h.ToStatus == "Rework")),
            FirstTimeFixRate = completed.Count > 0 
                ? Math.Round((decimal)completed.Count(w => !w.StatusHistory.Any(h => h.ToStatus == "Rework")) / completed.Count * 100, 1) 
                : 0,
            ByPriority = workOrders.GroupBy(w => w.Priority).ToDictionary(g => g.Key, g => g.Count()),
            ByWorkType = workOrders.GroupBy(w => w.WorkType).ToDictionary(g => g.Key, g => g.Count()),
            ByStatus = workOrders.GroupBy(w => w.Status).ToDictionary(g => g.Key, g => g.Count())
        };
    }

    private static RatingPerformanceDto CalculateRatingMetrics(List<VendorRating> ratings, DateTime fromDate, DateTime toDate)
    {
        var metrics = new RatingPerformanceDto
        {
            TotalRatings = ratings.Count,
            AverageOverallRating = ratings.Count > 0 ? Math.Round((decimal)ratings.Average(r => r.OverallRating), 2) : 0,
            AverageQualityRating = ratings.Count > 0 ? Math.Round((decimal)ratings.Average(r => r.QualityRating ?? r.OverallRating), 2) : 0,
            AverageTimelinessRating = ratings.Count > 0 ? Math.Round((decimal)ratings.Average(r => r.TimelinessRating ?? r.OverallRating), 2) : 0,
            AverageCommunicationRating = ratings.Count > 0 ? Math.Round((decimal)ratings.Average(r => r.CommunicationRating ?? r.OverallRating), 2) : 0,
            AverageProfessionalismRating = ratings.Count > 0 ? Math.Round((decimal)ratings.Average(r => r.CommunicationRating ?? r.OverallRating), 2) : 0, // Using Communication as proxy
            AverageValueRating = ratings.Count > 0 ? Math.Round((decimal)ratings.Average(r => r.ValueForMoneyRating ?? r.OverallRating), 2) : 0,
            FiveStarCount = ratings.Count(r => r.OverallRating == 5),
            FourStarCount = ratings.Count(r => r.OverallRating == 4),
            ThreeStarCount = ratings.Count(r => r.OverallRating == 3),
            TwoStarCount = ratings.Count(r => r.OverallRating == 2),
            OneStarCount = ratings.Count(r => r.OverallRating == 1),
            WouldRecommendCount = ratings.Count(r => r.WouldRecommend)
        };

        metrics.FiveStarPercentage = ratings.Count > 0 
            ? Math.Round((decimal)metrics.FiveStarCount / ratings.Count * 100, 1)
            : 0;
        metrics.NegativeRatingPercentage = ratings.Count > 0 
            ? Math.Round((decimal)(metrics.OneStarCount + metrics.TwoStarCount) / ratings.Count * 100, 1) 
            : 0;
        metrics.RecommendationRate = ratings.Count > 0 
            ? Math.Round((decimal)metrics.WouldRecommendCount / ratings.Count * 100, 1) 
            : 0;

        // Monthly distribution
        var months = Enumerable.Range(0, 12)
            .Select(i => fromDate.AddMonths(i))
            .Where(d => d <= toDate)
            .ToList();

        foreach (var month in months)
        {
            var monthRatings = ratings.Where(r => r.CreatedAt.Year == month.Year && r.CreatedAt.Month == month.Month).ToList();
            if (monthRatings.Count > 0)
            {
                metrics.MonthlyDistribution.Add(new RatingDistributionDto
                {
                    Year = month.Year,
                    Month = month.Month,
                    MonthName = month.ToString("MMM yyyy"),
                    AverageRating = Math.Round((decimal)monthRatings.Average(r => r.OverallRating), 2),
                    RatingCount = monthRatings.Count
                });
            }
        }

        // Calculate trend
        if (metrics.MonthlyDistribution.Count >= 2)
        {
            var first = metrics.MonthlyDistribution.First().AverageRating;
            var last = metrics.MonthlyDistribution.Last().AverageRating;
            metrics.RatingTrend = last - first;
            metrics.TrendDirection = metrics.RatingTrend > 0.1m ? "Improving" : metrics.RatingTrend < -0.1m ? "Declining" : "Stable";
        }
        else
        {
            metrics.TrendDirection = "Stable";
        }

        return metrics;
    }

    private static TimePerformanceDto CalculateTimeMetrics(List<VendorWorkOrder> workOrders)
    {
        var completed = workOrders.Where(w => w.Status == "Completed" || w.Status == "Verified").ToList();
        var withTimes = completed.Where(w => w.StartedAt.HasValue && w.CompletedAt.HasValue).ToList();

        var responseTimes = completed
            .Where(w => w.StartedAt.HasValue)
            .Select(w => (w.StartedAt!.Value - w.CreatedAt).TotalHours)
            .ToList();

        var completionTimes = withTimes
            .Select(w => (w.CompletedAt!.Value - w.StartedAt!.Value).TotalHours)
            .ToList();

        var turnaroundTimes = withTimes
            .Select(w => (w.CompletedAt!.Value - w.CreatedAt).TotalHours)
            .ToList();

        return new TimePerformanceDto
        {
            AverageResponseTimeHours = responseTimes.Count > 0 ? Math.Round(responseTimes.Average(), 1) : 0,
            MinResponseTimeHours = responseTimes.Count > 0 ? Math.Round(responseTimes.Min(), 1) : 0,
            MaxResponseTimeHours = responseTimes.Count > 0 ? Math.Round(responseTimes.Max(), 1) : 0,
            MedianResponseTimeHours = responseTimes.Count > 0 ? Math.Round(responseTimes.OrderBy(t => t).ElementAt(responseTimes.Count / 2), 1) : 0,
            AverageCompletionTimeHours = completionTimes.Count > 0 ? Math.Round(completionTimes.Average(), 1) : 0,
            MinCompletionTimeHours = completionTimes.Count > 0 ? Math.Round(completionTimes.Min(), 1) : 0,
            MaxCompletionTimeHours = completionTimes.Count > 0 ? Math.Round(completionTimes.Max(), 1) : 0,
            MedianCompletionTimeHours = completionTimes.Count > 0 ? Math.Round(completionTimes.OrderBy(t => t).ElementAt(completionTimes.Count / 2), 1) : 0,
            AverageTurnaroundTimeHours = turnaroundTimes.Count > 0 ? Math.Round(turnaroundTimes.Average(), 1) : 0,
            AvgCompletionTimeByPriority = completed
                .Where(w => w.CompletedAt.HasValue && w.StartedAt.HasValue)
                .GroupBy(w => w.Priority)
                .ToDictionary(g => g.Key, g => Math.Round(g.Average(w => (w.CompletedAt!.Value - w.StartedAt!.Value).TotalHours), 1)),
            AvgResponseTimeByPriority = completed
                .Where(w => w.StartedAt.HasValue)
                .GroupBy(w => w.Priority)
                .ToDictionary(g => g.Key, g => Math.Round(g.Average(w => (w.StartedAt!.Value - w.CreatedAt).TotalHours), 1))
        };
    }

    private static ComplaintHandlingMetricsDto CalculateComplaintMetrics(List<VendorWorkOrder> workOrders, List<Complaint> complaints)
    {
        var complaintWorkOrders = workOrders.Where(w => w.ComplaintId.HasValue).ToList();

        return new ComplaintHandlingMetricsDto
        {
            TotalComplaintsHandled = complaintWorkOrders.Count,
            ComplaintsResolved = complaintWorkOrders.Count(w => w.Status == "Completed" || w.Status == "Verified"),
            ComplaintsPending = complaintWorkOrders.Count(w => w.Status == "Pending" || w.Status == "Assigned" || w.Status == "InProgress"),
            ComplaintsEscalated = complaints.Count(c => c.IsEscalated),
            ResolutionRate = complaintWorkOrders.Count > 0
                ? Math.Round((decimal)complaintWorkOrders.Count(w => w.Status == "Completed" || w.Status == "Verified") / complaintWorkOrders.Count * 100, 1)
                : 0,
            AverageResolutionTimeHours = complaintWorkOrders
                .Where(w => w.CompletedAt.HasValue)
                .Select(w => (w.CompletedAt!.Value - w.CreatedAt).TotalHours)
                .DefaultIfEmpty(0)
                .Average()
        };
    }

    private static FinancialPerformanceDto CalculateFinancialMetrics(List<VendorWorkOrder> workOrders, List<VendorContract> contracts)
    {
        var completed = workOrders.Where(w => w.Status == "Completed" || w.Status == "Verified").ToList();

        return new FinancialPerformanceDto
        {
            TotalContractValue = contracts.Where(c => c.Status == "Active").Sum(c => c.ContractValue),
            TotalWorkOrderValue = workOrders.Sum(w => w.EstimatedCost ?? 0),
            TotalEarnings = completed.Sum(w => w.ActualCost ?? 0),
            TotalEstimatedCost = completed.Sum(w => w.EstimatedCost ?? 0),
            TotalActualCost = completed.Sum(w => w.ActualCost ?? 0),
            CostVariance = completed.Sum(w => (w.ActualCost ?? 0) - (w.EstimatedCost ?? 0)),
            CostVariancePercentage = completed.Sum(w => w.EstimatedCost ?? 0) > 0
                ? Math.Round((completed.Sum(w => (w.ActualCost ?? 0) - (w.EstimatedCost ?? 0)) / completed.Sum(w => w.EstimatedCost ?? 0)) * 100, 1)
                : 0,
            TotalMaterialCost = workOrders.SelectMany(w => w.Materials ?? []).Sum(m => m.TotalCost),
            TotalLaborCost = workOrders.SelectMany(w => w.LaborEntries ?? []).Sum(l => l.TotalCost),
            AverageWorkOrderValue = completed.Count > 0 ? completed.Average(w => w.ActualCost ?? 0) : 0,
            CostOverrunCount = completed.Count(w => (w.ActualCost ?? 0) > (w.EstimatedCost ?? 0) * 1.1m),
            CostUnderrunCount = completed.Count(w => (w.ActualCost ?? 0) < (w.EstimatedCost ?? 0) * 0.9m),
            CostAccuracyRate = completed.Count > 0
                ? Math.Round((decimal)completed.Count(w => Math.Abs((w.ActualCost ?? 0) - (w.EstimatedCost ?? 0)) <= (w.EstimatedCost ?? 0) * 0.1m) / completed.Count * 100, 1)
                : 0
        };
    }

    private static ContractPerformanceDto CalculateContractMetrics(List<VendorContract> contracts)
    {
        var today = DateTime.Today;
        var renewedCount = contracts.Count(c => c.RenewedContractId.HasValue || c.Status == "Renewed");
        return new ContractPerformanceDto
        {
            TotalContracts = contracts.Count,
            ActiveContracts = contracts.Count(c => c.Status == "Active"),
            CompletedContracts = contracts.Count(c => c.Status == "Completed"),
            TerminatedContracts = contracts.Count(c => c.Status == "Terminated"),
            RenewedContracts = renewedCount,
            ContractRenewalRate = contracts.Count > 0
                ? Math.Round((decimal)renewedCount / contracts.Count * 100, 1)
                : 0,
            ContractTerminationRate = contracts.Count > 0
                ? Math.Round((decimal)contracts.Count(c => c.Status == "Terminated") / contracts.Count * 100, 1)
                : 0,
            ContractsExpiringSoon = contracts.Count(c => c.Status == "Active" && c.EndDate <= today.AddDays(30))
        };
    }

    private static PerformanceScoreBreakdownDto CalculateScoreBreakdown(VendorPerformanceMetricsDto metrics)
    {
        var breakdown = new PerformanceScoreBreakdownDto();

        // Work Order Score (based on completion rate, on-time rate, first-time fix rate)
        breakdown.WorkOrderScore = Math.Min(100, 
            (metrics.WorkOrderMetrics.CompletionRate * 0.4m) +
            (metrics.WorkOrderMetrics.OnTimeCompletionRate * 0.4m) +
            (metrics.WorkOrderMetrics.FirstTimeFixRate * 0.2m));

        // Rating Score (based on average rating, 5-star %, recommendation rate)
        breakdown.RatingScore = Math.Min(100,
            (metrics.RatingMetrics.AverageOverallRating / 5 * 100 * 0.5m) +
            (metrics.RatingMetrics.FiveStarPercentage * 0.25m) +
            (metrics.RatingMetrics.RecommendationRate * 0.25m));

        // Timeliness Score (inversely related to completion time, higher for faster)
        var avgCompletionHours = metrics.TimeMetrics.AverageCompletionTimeHours;
        breakdown.TimelinessScore = avgCompletionHours > 0 
            ? Math.Max(0, Math.Min(100, (decimal)(100 - avgCompletionHours * 2))) 
            : 80; // Default if no data

        // Complaint Score (resolution rate, low escalation rate)
        breakdown.ComplaintScore = metrics.ComplaintMetrics.ResolutionRate;

        // Financial Score (cost accuracy rate)
        breakdown.FinancialScore = metrics.FinancialMetrics.CostAccuracyRate;

        // Contract Score (based on active contracts, renewal rate)
        breakdown.ContractScore = metrics.ContractMetrics.ActiveContracts > 0 
            ? Math.Min(100, 50 + metrics.ContractMetrics.ContractRenewalRate * 0.5m) 
            : 50;

        // Calculate weighted contributions
        breakdown.WorkOrderContribution = breakdown.WorkOrderScore * breakdown.WorkOrderWeight / 100;
        breakdown.RatingContribution = breakdown.RatingScore * breakdown.RatingWeight / 100;
        breakdown.TimelinessContribution = breakdown.TimelinessScore * breakdown.TimelinessWeight / 100;
        breakdown.ComplaintContribution = breakdown.ComplaintScore * breakdown.ComplaintWeight / 100;
        breakdown.FinancialContribution = breakdown.FinancialScore * breakdown.FinancialWeight / 100;
        breakdown.ContractContribution = breakdown.ContractScore * breakdown.ContractWeight / 100;

        return breakdown;
    }

    private static decimal CalculateOverallScore(PerformanceScoreBreakdownDto breakdown)
    {
        return Math.Round(
            breakdown.WorkOrderContribution +
            breakdown.RatingContribution +
            breakdown.TimelinessContribution +
            breakdown.ComplaintContribution +
            breakdown.FinancialContribution +
            breakdown.ContractContribution, 1);
    }

    private static string GetPerformanceGrade(decimal score) => score switch
    {
        >= 90 => "A+",
        >= 85 => "A",
        >= 80 => "A-",
        >= 75 => "B+",
        >= 70 => "B",
        >= 65 => "B-",
        >= 60 => "C+",
        >= 55 => "C",
        >= 50 => "C-",
        >= 45 => "D+",
        >= 40 => "D",
        _ => "F"
    };

    private static string GetPerformanceRating(decimal score) => score switch
    {
        >= 85 => "Excellent",
        >= 70 => "Good",
        >= 55 => "Average",
        >= 40 => "Below Average",
        _ => "Poor"
    };

    private static PerformanceComparisonDto CalculatePeriodComparison(
        VendorPerformanceMetricsDto current, VendorPerformanceMetricsDto previous)
    {
        var comparison = new PerformanceComparisonDto
        {
            OverallScoreChange = current.OverallScore - previous.OverallScore,
            CompletionRateChange = current.WorkOrderMetrics.CompletionRate - previous.WorkOrderMetrics.CompletionRate,
            RatingChange = current.RatingMetrics.AverageOverallRating - previous.RatingMetrics.AverageOverallRating,
            ResponseTimeChange = current.TimeMetrics.AverageResponseTimeHours - previous.TimeMetrics.AverageResponseTimeHours,
            CompletionTimeChange = current.TimeMetrics.AverageCompletionTimeHours - previous.TimeMetrics.AverageCompletionTimeHours,
            WorkOrderCountChange = current.WorkOrderMetrics.TotalWorkOrders - previous.WorkOrderMetrics.TotalWorkOrders,
            EarningsChange = current.FinancialMetrics.TotalEarnings - previous.FinancialMetrics.TotalEarnings
        };

        // Determine overall trend
        comparison.OverallTrend = comparison.OverallScoreChange > 5 ? "Improving" :
            comparison.OverallScoreChange < -5 ? "Declining" : "Stable";

        // Find improvement areas
        if (comparison.CompletionRateChange > 5) comparison.ImprovementAreas.Add("Work Order Completion");
        if (comparison.RatingChange > 0.2m) comparison.ImprovementAreas.Add("Customer Ratings");
        if (comparison.ResponseTimeChange < -2) comparison.ImprovementAreas.Add("Response Time");
        if (comparison.CompletionTimeChange < -2) comparison.ImprovementAreas.Add("Completion Speed");

        // Find decline areas
        if (comparison.CompletionRateChange < -5) comparison.DeclineAreas.Add("Work Order Completion");
        if (comparison.RatingChange < -0.2m) comparison.DeclineAreas.Add("Customer Ratings");
        if (comparison.ResponseTimeChange > 2) comparison.DeclineAreas.Add("Response Time");
        if (comparison.CompletionTimeChange > 2) comparison.DeclineAreas.Add("Completion Speed");

        return comparison;
    }

    private static List<string> GenerateStrengths(VendorPerformanceMetricsDto metrics)
    {
        var strengths = new List<string>();

        if (metrics.WorkOrderMetrics.CompletionRate >= 90)
            strengths.Add($"High work order completion rate ({metrics.WorkOrderMetrics.CompletionRate}%)");
        if (metrics.WorkOrderMetrics.OnTimeCompletionRate >= 85)
            strengths.Add($"Excellent on-time delivery ({metrics.WorkOrderMetrics.OnTimeCompletionRate}%)");
        if (metrics.RatingMetrics.AverageOverallRating >= 4.5m)
            strengths.Add($"Outstanding customer ratings ({metrics.RatingMetrics.AverageOverallRating:F1}/5)");
        if (metrics.RatingMetrics.RecommendationRate >= 90)
            strengths.Add($"High recommendation rate ({metrics.RatingMetrics.RecommendationRate}%)");
        if (metrics.TimeMetrics.AverageResponseTimeHours <= 4)
            strengths.Add($"Quick response time ({metrics.TimeMetrics.AverageResponseTimeHours:F1} hours avg)");
        if (metrics.WorkOrderMetrics.FirstTimeFixRate >= 90)
            strengths.Add($"Excellent first-time fix rate ({metrics.WorkOrderMetrics.FirstTimeFixRate}%)");
        if (metrics.FinancialMetrics.CostAccuracyRate >= 90)
            strengths.Add($"Accurate cost estimates ({metrics.FinancialMetrics.CostAccuracyRate}%)");

        return strengths;
    }

    private static List<string> GenerateAreasForImprovement(VendorPerformanceMetricsDto metrics)
    {
        var areas = new List<string>();

        if (metrics.WorkOrderMetrics.CompletionRate < 70)
            areas.Add($"Work order completion rate needs improvement ({metrics.WorkOrderMetrics.CompletionRate}%)");
        if (metrics.WorkOrderMetrics.OnTimeCompletionRate < 70)
            areas.Add($"On-time delivery rate below target ({metrics.WorkOrderMetrics.OnTimeCompletionRate}%)");
        if (metrics.RatingMetrics.AverageOverallRating < 3.5m)
            areas.Add($"Customer ratings need attention ({metrics.RatingMetrics.AverageOverallRating:F1}/5)");
        if (metrics.RatingMetrics.NegativeRatingPercentage > 15)
            areas.Add($"High percentage of negative ratings ({metrics.RatingMetrics.NegativeRatingPercentage}%)");
        if (metrics.TimeMetrics.AverageResponseTimeHours > 24)
            areas.Add($"Response time exceeds 24 hours ({metrics.TimeMetrics.AverageResponseTimeHours:F1} hours)");
        if (metrics.WorkOrderMetrics.ReworkRate > 10)
            areas.Add($"Rework rate is high ({metrics.WorkOrderMetrics.ReworkRate}%)");
        if (metrics.WorkOrderMetrics.CancellationRate > 15)
            areas.Add($"High cancellation rate ({metrics.WorkOrderMetrics.CancellationRate}%)");

        return areas;
    }

    private static List<string> GenerateAlerts(VendorPerformanceMetricsDto metrics)
    {
        var alerts = new List<string>();

        if (metrics.OverallScore < 50)
            alerts.Add("⚠️ Overall performance score is below acceptable threshold");
        if (metrics.RatingMetrics.TrendDirection == "Declining")
            alerts.Add("⚠️ Customer ratings are trending downward");
        if (metrics.ContractMetrics.ContractsExpiringSoon > 0)
            alerts.Add($"📋 {metrics.ContractMetrics.ContractsExpiringSoon} contract(s) expiring within 30 days");
        if (metrics.WorkOrderMetrics.PendingWorkOrders > 10)
            alerts.Add($"📝 {metrics.WorkOrderMetrics.PendingWorkOrders} work orders pending");

        return alerts;
    }

    private static List<string> GenerateRecommendations(
        VendorPerformanceMetricsDto current, PerformanceComparisonDto? comparison)
    {
        var recommendations = new List<string>();

        if (current.WorkOrderMetrics.CompletionRate < 80)
            recommendations.Add("Focus on completing pending work orders to improve completion rate");
        if (current.TimeMetrics.AverageResponseTimeHours > 12)
            recommendations.Add("Implement faster acknowledgment process to reduce response time");
        if (current.RatingMetrics.AverageOverallRating < 4.0m)
            recommendations.Add("Review customer feedback and address common complaints");
        if (current.WorkOrderMetrics.ReworkRate > 5)
            recommendations.Add("Implement quality checks to reduce rework requirements");
        if (current.FinancialMetrics.CostVariancePercentage > 15)
            recommendations.Add("Improve cost estimation accuracy for better budget planning");

        if (comparison != null)
        {
            if (comparison.OverallTrend == "Declining")
                recommendations.Add("Schedule a performance review meeting to address declining metrics");
            foreach (var area in comparison.DeclineAreas)
            {
                recommendations.Add($"Investigate and address decline in {area}");
            }
        }

        return recommendations;
    }

    private static List<string> GenerateBadges(VendorPerformanceMetricsDto metrics)
    {
        var badges = new List<string>();

        if (metrics.OverallScore >= 90) badges.Add("🏆 Top Performer");
        if (metrics.RatingMetrics.AverageOverallRating >= 4.8m) badges.Add("⭐ Highly Rated");
        if (metrics.TimeMetrics.AverageResponseTimeHours <= 2) badges.Add("⚡ Quick Response");
        if (metrics.WorkOrderMetrics.FirstTimeFixRate >= 95) badges.Add("🎯 First-Time Fix Champion");
        if (metrics.RatingMetrics.RecommendationRate >= 95) badges.Add("👍 Most Recommended");
        if (metrics.WorkOrderMetrics.TotalWorkOrders >= 50) badges.Add("📦 High Volume Handler");

        return badges;
    }

    private static List<VendorRankingDto> GenerateRankings(List<VendorComparisonItemDto> vendors)
    {
        var rankings = new List<VendorRankingDto>();

        // Overall ranking (already sorted)
        if (vendors.Count > 0)
        {
            var topOverall = vendors.First();
            rankings.Add(new VendorRankingDto
            {
                Category = "Overall",
                VendorId = topOverall.VendorId,
                VendorName = topOverall.VendorName,
                Rank = 1,
                Score = topOverall.OverallScore,
                Metric = "Overall Score"
            });
        }

        // Best rating
        var topRated = vendors.Where(v => v.TotalRatings > 0).OrderByDescending(v => v.AverageRating).FirstOrDefault();
        if (topRated != null)
        {
            rankings.Add(new VendorRankingDto
            {
                Category = "Quality",
                VendorId = topRated.VendorId,
                VendorName = topRated.VendorName,
                Rank = 1,
                Score = topRated.AverageRating,
                Metric = "Average Rating"
            });
        }

        // Fastest response
        var fastest = vendors.Where(v => v.AvgResponseTimeHours > 0).OrderBy(v => v.AvgResponseTimeHours).FirstOrDefault();
        if (fastest != null)
        {
            rankings.Add(new VendorRankingDto
            {
                Category = "Speed",
                VendorId = fastest.VendorId,
                VendorName = fastest.VendorName,
                Rank = 1,
                Score = (decimal)fastest.AvgResponseTimeHours,
                Metric = "Avg Response Time (Hours)"
            });
        }

        // Highest volume
        var highestVolume = vendors.OrderByDescending(v => v.CompletedWorkOrders).FirstOrDefault();
        if (highestVolume != null)
        {
            rankings.Add(new VendorRankingDto
            {
                Category = "Volume",
                VendorId = highestVolume.VendorId,
                VendorName = highestVolume.VendorName,
                Rank = 1,
                Score = highestVolume.CompletedWorkOrders,
                Metric = "Completed Work Orders"
            });
        }

        return rankings;
    }

    private static List<(DateTime Start, DateTime End, string Label)> GeneratePeriods(
        DateTime from, DateTime to, string granularity)
    {
        var periods = new List<(DateTime, DateTime, string)>();

        switch (granularity.ToLower())
        {
            case "daily":
                for (var date = from; date <= to; date = date.AddDays(1))
                {
                    periods.Add((date, date.AddDays(1), date.ToString("MMM dd")));
                }
                break;

            case "weekly":
                var weekStart = from;
                while (weekStart <= to)
                {
                    var weekEnd = weekStart.AddDays(7) > to ? to : weekStart.AddDays(7);
                    periods.Add((weekStart, weekEnd, $"Week of {weekStart:MMM dd}"));
                    weekStart = weekStart.AddDays(7);
                }
                break;

            case "monthly":
            default:
                var monthStart = new DateTime(from.Year, from.Month, 1);
                while (monthStart <= to)
                {
                    var monthEnd = monthStart.AddMonths(1);
                    periods.Add((monthStart, monthEnd > to ? to : monthEnd, monthStart.ToString("MMM yyyy")));
                    monthStart = monthStart.AddMonths(1);
                }
                break;
        }

        return periods;
    }

    private static decimal CalculateSimplePeriodScore(PerformanceTrendPointDto point)
    {
        // Simple weighted score for trend point
        var completionScore = point.WorkOrderCompletionRate * 0.4m;
        var ratingScore = point.AverageRating / 5 * 100 * 0.4m;
        var speedScore = point.AvgCompletionTimeHours > 0 
            ? Math.Max(0, (decimal)(100 - point.AvgCompletionTimeHours * 2)) * 0.2m 
            : 80 * 0.2m;

        return Math.Round(completionScore + ratingScore + speedScore, 1);
    }

    private static TrendAnalysisDto AnalyzeTrend(string metricName, List<decimal> values)
    {
        if (values.Count < 2)
        {
            return new TrendAnalysisDto { MetricName = metricName, Direction = "Insufficient Data" };
        }

        var first = values.First();
        var last = values.Last();
        var change = last - first;
        var changePercent = first != 0 ? (change / first) * 100 : 0;

        return new TrendAnalysisDto
        {
            MetricName = metricName,
            StartValue = first,
            EndValue = last,
            ChangeAmount = Math.Round(change, 2),
            ChangePercentage = Math.Round(changePercent, 1),
            Direction = change > 0.5m ? "Up" : change < -0.5m ? "Down" : "Stable",
            Significance = Math.Abs(changePercent) > 20 ? "Significant" : Math.Abs(changePercent) > 10 ? "Moderate" : "Minimal",
            AverageValue = Math.Round(values.Average(), 2),
            MaxValue = values.Max(),
            MinValue = values.Min()
        };
    }

    private static decimal? PredictNextValue(List<decimal> values)
    {
        if (values.Count < 3) return null;

        // Simple linear regression
        var n = values.Count;
        var sumX = (decimal)(n * (n - 1) / 2);
        var sumY = values.Sum();
        var sumXY = values.Select((v, i) => v * i).Sum();
        var sumX2 = Enumerable.Range(0, n).Select(i => (decimal)(i * i)).Sum();

        var denominator = n * sumX2 - sumX * sumX;
        if (denominator == 0) return values.Last();

        var slope = (n * sumXY - sumX * sumY) / denominator;
        var intercept = (sumY - slope * sumX) / n;

        return Math.Round(intercept + slope * n, 1);
    }

    private LeaderboardEntryDto CreateLeaderboardEntry(
        Vendor vendor, VendorPerformanceMetricsDto metrics, int rank, string category)
    {
        return new LeaderboardEntryDto
        {
            Rank = rank,
            PreviousRank = rank, // Would need historical data
            RankChange = 0,
            RankChangeIcon = "→",
            VendorId = vendor.VendorId,
            VendorName = vendor.Name,
            VendorCode = vendor.VendorCode,
            Category = vendor.Category,
            Score = metrics.OverallScore,
            Grade = metrics.PerformanceGrade,
            WorkOrdersCompleted = metrics.WorkOrderMetrics.CompletedOnTime + metrics.WorkOrderMetrics.CompletedLate,
            AverageRating = metrics.RatingMetrics.AverageOverallRating,
            AvgCompletionHours = metrics.TimeMetrics.AverageCompletionTimeHours,
            Badges = GenerateBadges(metrics)
        };
    }

    private static List<PerformanceAlertDto> GeneratePerformanceAlerts(
        Vendor vendor, VendorPerformanceMetricsDto metrics)
    {
        var alerts = new List<PerformanceAlertDto>();

        // Low overall score
        if (metrics.OverallScore < 50)
        {
            alerts.Add(new PerformanceAlertDto
            {
                AlertId = Guid.NewGuid(),
                VendorId = vendor.VendorId,
                VendorName = vendor.Name,
                AlertType = "LowScore",
                Severity = "Critical",
                Title = "Critical Performance Alert",
                Description = $"Overall performance score ({metrics.OverallScore}) is below acceptable threshold",
                MetricName = "Overall Score",
                CurrentValue = metrics.OverallScore,
                ThresholdValue = 50,
                DetectedAt = DateTime.UtcNow
            });
        }
        else if (metrics.OverallScore < 60)
        {
            alerts.Add(new PerformanceAlertDto
            {
                AlertId = Guid.NewGuid(),
                VendorId = vendor.VendorId,
                VendorName = vendor.Name,
                AlertType = "LowScore",
                Severity = "High",
                Title = "Low Performance Warning",
                Description = $"Overall performance score ({metrics.OverallScore}) is below target",
                MetricName = "Overall Score",
                CurrentValue = metrics.OverallScore,
                ThresholdValue = 60,
                DetectedAt = DateTime.UtcNow
            });
        }

        // Low rating
        if (metrics.RatingMetrics.AverageOverallRating < 3.0m && metrics.RatingMetrics.TotalRatings >= 5)
        {
            alerts.Add(new PerformanceAlertDto
            {
                AlertId = Guid.NewGuid(),
                VendorId = vendor.VendorId,
                VendorName = vendor.Name,
                AlertType = "LowRating",
                Severity = "High",
                Title = "Low Customer Rating",
                Description = $"Average rating ({metrics.RatingMetrics.AverageOverallRating:F1}) is below acceptable level",
                MetricName = "Average Rating",
                CurrentValue = metrics.RatingMetrics.AverageOverallRating,
                ThresholdValue = 3.0m,
                DetectedAt = DateTime.UtcNow
            });
        }

        // High cancellation rate
        if (metrics.WorkOrderMetrics.CancellationRate > 20)
        {
            alerts.Add(new PerformanceAlertDto
            {
                AlertId = Guid.NewGuid(),
                VendorId = vendor.VendorId,
                VendorName = vendor.Name,
                AlertType = "HighCancellation",
                Severity = "Medium",
                Title = "High Cancellation Rate",
                Description = $"Work order cancellation rate ({metrics.WorkOrderMetrics.CancellationRate}%) exceeds threshold",
                MetricName = "Cancellation Rate",
                CurrentValue = metrics.WorkOrderMetrics.CancellationRate,
                ThresholdValue = 20,
                DetectedAt = DateTime.UtcNow
            });
        }

        // Slow response time
        if (metrics.TimeMetrics.AverageResponseTimeHours > 48)
        {
            alerts.Add(new PerformanceAlertDto
            {
                AlertId = Guid.NewGuid(),
                VendorId = vendor.VendorId,
                VendorName = vendor.Name,
                AlertType = "SlowResponse",
                Severity = "Medium",
                Title = "Slow Response Time",
                Description = $"Average response time ({metrics.TimeMetrics.AverageResponseTimeHours:F1} hours) exceeds SLA",
                MetricName = "Response Time",
                CurrentValue = (decimal)metrics.TimeMetrics.AverageResponseTimeHours,
                ThresholdValue = 48,
                DetectedAt = DateTime.UtcNow
            });
        }

        return alerts;
    }

    private static (byte[] content, string contentType) GenerateSingleVendorExport(
        VendorPerformanceReportDto report, PerformanceReportExportDto dto)
    {
        // Generate CSV export
        var csv = new System.Text.StringBuilder();
        csv.AppendLine("Vendor Performance Report");
        csv.AppendLine($"Vendor,{report.VendorName}");
        csv.AppendLine($"Code,{report.VendorCode}");
        csv.AppendLine($"Category,{report.Category}");
        csv.AppendLine($"Period,{report.ReportPeriod}");
        csv.AppendLine($"From,{report.FromDate:yyyy-MM-dd}");
        csv.AppendLine($"To,{report.ToDate:yyyy-MM-dd}");
        csv.AppendLine();

        csv.AppendLine("Overall Performance");
        csv.AppendLine($"Overall Score,{report.CurrentPeriod.OverallScore}");
        csv.AppendLine($"Grade,{report.CurrentPeriod.PerformanceGrade}");
        csv.AppendLine($"Rating,{report.CurrentPeriod.PerformanceRating}");
        csv.AppendLine();

        csv.AppendLine("Work Order Metrics");
        csv.AppendLine($"Total Work Orders,{report.CurrentPeriod.WorkOrderMetrics.TotalWorkOrders}");
        csv.AppendLine($"Completion Rate,{report.CurrentPeriod.WorkOrderMetrics.CompletionRate}%");
        csv.AppendLine($"On-Time Rate,{report.CurrentPeriod.WorkOrderMetrics.OnTimeCompletionRate}%");
        csv.AppendLine();

        csv.AppendLine("Rating Metrics");
        csv.AppendLine($"Average Rating,{report.CurrentPeriod.RatingMetrics.AverageOverallRating}");
        csv.AppendLine($"Total Ratings,{report.CurrentPeriod.RatingMetrics.TotalRatings}");
        csv.AppendLine($"Recommendation Rate,{report.CurrentPeriod.RatingMetrics.RecommendationRate}%");
        csv.AppendLine();

        csv.AppendLine("Time Metrics");
        csv.AppendLine($"Avg Response Time (hours),{report.CurrentPeriod.TimeMetrics.AverageResponseTimeHours}");
        csv.AppendLine($"Avg Completion Time (hours),{report.CurrentPeriod.TimeMetrics.AverageCompletionTimeHours}");

        return (System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv");
    }

    private static (byte[] content, string contentType) GenerateComparisonExport(
        VendorComparisonDto comparison, PerformanceReportExportDto dto)
    {
        var csv = new System.Text.StringBuilder();
        csv.AppendLine("Vendor Comparison Report");
        csv.AppendLine($"Period,{comparison.FromDate:yyyy-MM-dd} to {comparison.ToDate:yyyy-MM-dd}");
        csv.AppendLine($"Category,{comparison.Category ?? "All"}");
        csv.AppendLine($"Total Vendors,{comparison.TotalVendorsCompared}");
        csv.AppendLine();

        csv.AppendLine("Rank,Vendor,Code,Category,Score,Grade,Work Orders,Completion %,Rating,Response Time");
        foreach (var vendor in comparison.Vendors)
        {
            csv.AppendLine($"{vendor.Rank},{vendor.VendorName},{vendor.VendorCode},{vendor.Category},{vendor.OverallScore},{vendor.Grade},{vendor.CompletedWorkOrders},{vendor.CompletionRate}%,{vendor.AverageRating},{vendor.AvgResponseTimeHours:F1}h");
        }

        return (System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv");
    }

    #endregion
}
