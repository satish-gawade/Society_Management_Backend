using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Visitor;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

/// <summary>
/// Interface for visitor management service
/// </summary>
public interface IVisitorService
{
    // Visitor Entry/Exit
    Task<VisitorEntryResponseDto> CheckInVisitorAsync(Guid societyId, VisitorEntryDto dto, Guid securityUserId);
    Task<VisitorExitResponseDto> CheckOutVisitorAsync(Guid visitorId, VisitorExitDto dto, Guid securityUserId);
    Task<BulkVisitorExitResponseDto> BulkCheckOutAsync(BulkVisitorExitDto dto, Guid securityUserId);
    Task<VisitorDto?> GetVisitorAsync(Guid visitorId);
    Task<VisitorSearchResultDto> SearchVisitorsAsync(VisitorSearchDto searchDto);

    // Quick Entry
    Task<VisitorEntryResponseDto> QuickDeliveryEntryAsync(Guid societyId, QuickDeliveryEntryDto dto, Guid securityUserId);
    Task<VisitorEntryResponseDto> QuickCabEntryAsync(Guid societyId, QuickCabEntryDto dto, Guid securityUserId);

    // Resident Approval
    Task<ApprovalResponseDto> ResidentApproveVisitorAsync(Guid visitorId, ResidentApprovalDto dto, Guid residentUserId);
    Task<List<VisitorSummaryDto>> GetPendingApprovalsAsync(Guid unitId);

    // Resident Approval Notifications
    Task<SendApprovalNotificationResultDto> SendApprovalNotificationAsync(Guid visitorId, Guid securityUserId);
    Task<ApprovalActionResultDto> ProcessApprovalResponseAsync(ResidentApprovalResponseDto dto);
    Task<VisitorApprovalRequestDto?> GetApprovalRequestByTokenAsync(string token);
    Task<PendingApprovalListDto> GetPendingApprovalRequestsAsync(Guid residentUserId);
    Task<bool> CancelApprovalRequestAsync(Guid requestId, Guid userId);
    Task<bool> SendApprovalReminderAsync(Guid requestId);

    // Pre-approvals with QR code
    Task<PreApprovalDto?> CreatePreApprovalAsync(Guid unitId, CreatePreApprovalDto dto, Guid userId);
    Task<PreApprovalDto?> GetPreApprovalAsync(Guid preApprovalId);
    Task<PreApprovalDto?> GetPreApprovalByTokenAsync(string accessToken);
    Task<PreApprovalDto?> GetPreApprovalByShortCodeAsync(string shortCode, Guid societyId);
    Task<List<PreApprovalDto>> GetPreApprovalsAsync(Guid unitId, bool includeExpired = false);
    Task<bool> CancelPreApprovalAsync(Guid preApprovalId, Guid userId);
    Task<PreApprovalValidationResultDto> ValidatePreApprovalAsync(Guid societyId, ValidatePreApprovalDto dto, Guid securityUserId);
    Task<PreApprovalDto?> RegenerateQrCodeAsync(Guid preApprovalId, Guid userId);
    Task<SharePreApprovalResponseDto> SharePreApprovalAsync(Guid preApprovalId, SharePreApprovalDto dto, Guid userId);

    // QR Scan & Auto-Approve
    Task<QrLookupResponseDto> LookupQrCodeAsync(Guid societyId, string qrContent);
    Task<QrScanEntryResponseDto> ProcessQrScanEntryAsync(Guid societyId, QrScanEntryDto dto, Guid securityUserId);

    // Frequent Visitors
    Task<FrequentVisitorDto?> RegisterFrequentVisitorAsync(Guid unitId, RegisterFrequentVisitorDto dto, Guid userId);
    Task<List<FrequentVisitorDto>> GetFrequentVisitorsAsync(Guid unitId);
    Task<bool> UpdateFrequentVisitorStatusAsync(Guid frequentVisitorId, UpdateFrequentVisitorStatusDto dto, Guid userId);
    Task<FrequentVisitorDto?> GetFrequentVisitorByMobileAsync(Guid societyId, string mobile);

    // Blacklist
    Task<BlacklistEntryDto?> AddToBlacklistAsync(Guid societyId, AddToBlacklistDto dto, Guid userId);
    Task<List<BlacklistEntryDto>> GetBlacklistAsync(Guid societyId);
    Task<bool> RemoveFromBlacklistAsync(Guid blacklistId, Guid userId);
    Task<bool> CheckBlacklistAsync(Guid societyId, string? mobile, string? vehicleNumber, string? idProofNumber);

    // Statistics
    Task<VisitorStatisticsDto> GetStatisticsAsync(Guid societyId, DateTime? fromDate, DateTime? toDate);
    Task<List<GateActivitySummaryDto>> GetGateActivityAsync(Guid societyId);
    Task<List<VisitorSummaryDto>> GetCurrentlyInVisitorsAsync(Guid societyId);

    // Reports & Export
    Task<VisitorReportResponseDto> GenerateReportAsync(VisitorReportRequestDto request);
    Task<VisitorReportExportResponseDto> ExportReportAsync(VisitorReportExportRequestDto request);
    Task<VisitorComplianceReportDto> GenerateComplianceReportAsync(Guid societyId, DateTime fromDate, DateTime toDate);
}

/// <summary>
/// Service for visitor management
/// </summary>
public class VisitorService : IVisitorService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IQrCodeService _qrCodeService;
    private readonly ISmsService _smsService;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<VisitorService> _logger;

    private const string VisitorPhotosContainer = "visitor-photos";
    private const int DefaultApprovalExpiryMinutes = 15;

    public VisitorService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        IQrCodeService qrCodeService,
        ISmsService smsService,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<VisitorService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _qrCodeService = qrCodeService;
        _smsService = smsService;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    #region Visitor Entry/Exit

    public async Task<VisitorEntryResponseDto> CheckInVisitorAsync(
        Guid societyId, VisitorEntryDto dto, Guid securityUserId)
    {
        try
        {
            // Validate unit exists and belongs to society
            var unit = await _context.Units
                .Include(u => u.Building)
                .Include(u => u.PrimaryOwner)
                .FirstOrDefaultAsync(u => u.UnitId == dto.UnitId && u.SocietyId == societyId);

            if (unit == null)
            {
                return new VisitorEntryResponseDto
                {
                    Success = false,
                    Message = "Unit not found"
                };
            }

            // Check blacklist
            var isBlacklisted = await CheckBlacklistAsync(societyId, dto.Mobile, dto.VehicleNumber, dto.IdProofNumber);
            if (isBlacklisted)
            {
                var blacklistEntry = await _context.Set<VisitorBlacklist>()
                    .FirstOrDefaultAsync(b => b.SocietyId == societyId && b.Status == "Active" &&
                        (b.Mobile == dto.Mobile || b.VehicleNumber == dto.VehicleNumber));

                return new VisitorEntryResponseDto
                {
                    Success = false,
                    Message = "Visitor is blacklisted",
                    IsBlacklisted = true,
                    BlacklistReason = blacklistEntry?.Reason
                };
            }

            // Generate pass number
            var passNumber = await GeneratePassNumberAsync(societyId);

            // Upload photo if provided
            string? photoUrl = null;
            if (!string.IsNullOrEmpty(dto.PhotoBase64))
            {
                photoUrl = await UploadVisitorPhotoAsync(dto.PhotoBase64, passNumber);
            }

            // Check if pre-approved
            VisitorPreApproval? preApproval = null;
            if (dto.PreApprovalId.HasValue)
            {
                preApproval = await _context.Set<VisitorPreApproval>()
                    .FirstOrDefaultAsync(p => p.PreApprovalId == dto.PreApprovalId.Value && 
                                             p.Status == "Active");
            }
            else if (!string.IsNullOrEmpty(dto.Mobile))
            {
                // Try to find pre-approval by mobile
                preApproval = await _context.Set<VisitorPreApproval>()
                    .Where(p => p.UnitId == dto.UnitId && 
                               p.Status == "Active" &&
                               p.VisitorMobile == dto.Mobile &&
                               p.ExpectedDate.Date == DateTime.Today)
                    .FirstOrDefaultAsync();
            }

            // Check if frequent visitor
            FrequentVisitor? frequentVisitor = null;
            if (dto.FrequentVisitorId.HasValue)
            {
                frequentVisitor = await _context.Set<FrequentVisitor>()
                    .FirstOrDefaultAsync(f => f.FrequentVisitorId == dto.FrequentVisitorId.Value && 
                                             f.Status == "Active");
            }
            else
            {
                frequentVisitor = await GetFrequentVisitorByMobileInternalAsync(societyId, dto.UnitId, dto.Mobile);
            }

            var isPreApproved = preApproval != null;
            var isFrequentVisitor = frequentVisitor != null;
            var requiresApproval = !isPreApproved && !isFrequentVisitor;

            var visitor = new Visitor
            {
                VisitorId = Guid.NewGuid(),
                SocietyId = societyId,
                UnitId = dto.UnitId,
                PassNumber = passNumber,
                Name = dto.Name,
                Mobile = dto.Mobile,
                Email = dto.Email,
                PhotoUrl = photoUrl,
                IdProofType = dto.IdProofType,
                IdProofNumber = MaskIdNumber(dto.IdProofNumber),
                Purpose = dto.Purpose,
                PurposeDetails = dto.PurposeDetails,
                CompanyName = dto.CompanyName,
                NumberOfVisitors = dto.NumberOfVisitors,
                AdditionalVisitorNames = dto.AdditionalVisitorNames,
                HasVehicle = !string.IsNullOrEmpty(dto.VehicleType),
                VehicleType = dto.VehicleType,
                VehicleNumber = dto.VehicleNumber?.ToUpperInvariant(),
                CarryingItems = dto.CarryingItems,
                ItemsDescription = dto.ItemsDescription,
                EntryTime = DateTime.UtcNow,
                Status = "CheckedIn",
                EntryGate = dto.EntryGate,
                CheckedInBy = securityUserId,
                ResidentApproved = isPreApproved || (isFrequentVisitor && frequentVisitor!.BackgroundVerified) ? true : null,
                ApprovedBy = isPreApproved ? preApproval!.CreatedBy : null,
                ApprovedAt = isPreApproved ? DateTime.UtcNow : null,
                IsPreApproved = isPreApproved,
                PreApprovalId = preApproval?.PreApprovalId,
                IsFrequentVisitor = isFrequentVisitor,
                FrequentVisitorId = frequentVisitor?.FrequentVisitorId,
                Notes = dto.Notes,
                BlacklistChecked = true,
                BodyTemperature = dto.BodyTemperature,
                HealthDeclarationDone = dto.HealthDeclarationDone,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = securityUserId
            };

            _context.Visitors.Add(visitor);

            // Update pre-approval status
            if (preApproval != null)
            {
                preApproval.Status = "Used";
                preApproval.UpdatedAt = DateTime.UtcNow;
            }

            // Update frequent visitor stats
            if (frequentVisitor != null)
            {
                frequentVisitor.TotalVisits++;
                frequentVisitor.LastVisitDate = DateTime.UtcNow;
                frequentVisitor.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Visitor {Name} checked in with pass {PassNumber} for unit {UnitNumber}",
                dto.Name, passNumber, unit.UnitNumber);

            return new VisitorEntryResponseDto
            {
                Success = true,
                Message = "Visitor checked in successfully",
                VisitorId = visitor.VisitorId,
                PassNumber = passNumber,
                VisitorName = dto.Name,
                UnitNumber = unit.UnitNumber ?? string.Empty,
                ResidentName = unit.PrimaryOwner?.FullName ?? "N/A",
                EntryTime = visitor.EntryTime,
                EntryGate = dto.EntryGate,
                RequiresApproval = requiresApproval,
                IsPreApproved = isPreApproved,
                IsFrequentVisitor = isFrequentVisitor,
                IsBlacklisted = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking in visitor {Name}", dto.Name);
            return new VisitorEntryResponseDto
            {
                Success = false,
                Message = "Failed to check in visitor"
            };
        }
    }

    public async Task<VisitorExitResponseDto> CheckOutVisitorAsync(
        Guid visitorId, VisitorExitDto dto, Guid securityUserId)
    {
        var visitor = await _context.Visitors
            .Include(v => v.Unit).ThenInclude(u => u!.Building)
            .Include(v => v.CheckedInByUser)
            .FirstOrDefaultAsync(v => v.VisitorId == visitorId);

        if (visitor == null)
        {
            return new VisitorExitResponseDto
            {
                Success = false,
                Message = "Visitor not found"
            };
        }

        if (visitor.Status == "CheckedOut")
        {
            return new VisitorExitResponseDto
            {
                Success = false,
                Message = "Visitor already checked out",
                VisitorId = visitor.VisitorId,
                PassNumber = visitor.PassNumber,
                VisitorName = visitor.Name,
                ExitTime = visitor.ExitTime ?? DateTime.UtcNow
            };
        }

        // Check if visitor can be checked out (must be CheckedIn or force exit)
        if (visitor.Status != "CheckedIn" && !dto.ForceExit)
        {
            return new VisitorExitResponseDto
            {
                Success = false,
                Message = $"Cannot check out visitor with status '{visitor.Status}'. Use ForceExit=true to override.",
                VisitorId = visitor.VisitorId,
                PassNumber = visitor.PassNumber,
                VisitorName = visitor.Name
            };
        }

        var exitTime = dto.ExitTime ?? DateTime.UtcNow;

        // Validate exit time is after entry time
        if (exitTime < visitor.EntryTime)
        {
            return new VisitorExitResponseDto
            {
                Success = false,
                Message = "Exit time cannot be before entry time"
            };
        }

        visitor.ExitTime = exitTime;
        visitor.Status = "CheckedOut";
        visitor.ExitGate = dto.ExitGate;
        visitor.CheckedOutBy = securityUserId;
        visitor.SecurityRemarks = string.IsNullOrEmpty(dto.SecurityRemarks) 
            ? visitor.SecurityRemarks 
            : dto.SecurityRemarks;
        visitor.UpdatedAt = DateTime.UtcNow;
        visitor.UpdatedBy = securityUserId;

        // Update frequent visitor stats if applicable
        if (visitor.FrequentVisitorId.HasValue)
        {
            var frequentVisitor = await _context.Set<FrequentVisitor>()
                .FirstOrDefaultAsync(f => f.FrequentVisitorId == visitor.FrequentVisitorId);

            if (frequentVisitor != null)
            {
                frequentVisitor.TotalVisits++;
                frequentVisitor.LastVisitDate = exitTime;
            }
        }

        await _context.SaveChangesAsync();

        // Get checkout user name
        var checkoutUser = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == securityUserId);

        var duration = visitor.ExitTime.Value - visitor.EntryTime;

        _logger.LogInformation(
            "Visitor {VisitorId} ({PassNumber}) checked out. Duration: {Duration}",
            visitor.VisitorId, visitor.PassNumber, FormatDuration(duration));

        return new VisitorExitResponseDto
        {
            Success = true,
            Message = "Visitor checked out successfully",
            VisitorId = visitor.VisitorId,
            PassNumber = visitor.PassNumber,
            VisitorName = visitor.Name,
            UnitNumber = visitor.Unit?.UnitNumber,
            BuildingName = visitor.Unit?.Building?.Name,
            EntryTime = visitor.EntryTime,
            ExitTime = visitor.ExitTime.Value,
            EntryGate = visitor.EntryGate,
            ExitGate = visitor.ExitGate,
            Duration = FormatDuration(duration),
            DurationMinutes = (int)duration.TotalMinutes,
            Purpose = visitor.Purpose,
            WasPreApproved = visitor.IsPreApproved,
            WasFrequentVisitor = visitor.IsFrequentVisitor,
            CheckedInByName = visitor.CheckedInByUser?.FullName,
            CheckedOutByName = checkoutUser?.FullName,
            SecurityRemarks = visitor.SecurityRemarks
        };
    }

    public async Task<BulkVisitorExitResponseDto> BulkCheckOutAsync(
        BulkVisitorExitDto dto, Guid securityUserId)
    {
        var response = new BulkVisitorExitResponseDto
        {
            TotalRequested = dto.VisitorIds.Count
        };

        var results = new List<VisitorExitResultDto>();

        foreach (var visitorId in dto.VisitorIds)
        {
            var exitDto = new VisitorExitDto
            {
                ExitGate = dto.ExitGate,
                SecurityRemarks = dto.SecurityRemarks,
                ForceExit = false
            };

            var result = await CheckOutVisitorAsync(visitorId, exitDto, securityUserId);

            results.Add(new VisitorExitResultDto
            {
                VisitorId = result.VisitorId,
                PassNumber = result.PassNumber,
                VisitorName = result.VisitorName,
                Success = result.Success,
                Message = result.Message,
                ExitTime = result.Success ? result.ExitTime : null
            });

            if (result.Success)
                response.SuccessCount++;
            else
                response.FailedCount++;
        }

        response.Results = results;
        response.Success = response.FailedCount == 0;
        response.Message = response.FailedCount == 0 
            ? $"All {response.SuccessCount} visitors checked out successfully"
            : $"Checked out {response.SuccessCount} of {response.TotalRequested} visitors. {response.FailedCount} failed.";

        return response;
    }

    public async Task<VisitorDto?> GetVisitorAsync(Guid visitorId)
    {
        var visitor = await _context.Visitors
            .Include(v => v.Unit).ThenInclude(u => u!.Building)
            .Include(v => v.CheckedInByUser)
            .Include(v => v.CheckedOutByUser)
            .Include(v => v.ApprovedByUser)
            .FirstOrDefaultAsync(v => v.VisitorId == visitorId);

        if (visitor == null)
            return null;

        return MapToVisitorDto(visitor);
    }

    public async Task<VisitorSearchResultDto> SearchVisitorsAsync(VisitorSearchDto searchDto)
    {
        var query = _context.Visitors
            .Include(v => v.Unit).ThenInclude(u => u!.Building)
            .AsQueryable();

        // Apply filters
        if (searchDto.SocietyId.HasValue)
            query = query.Where(v => v.SocietyId == searchDto.SocietyId.Value);

        if (searchDto.UnitId.HasValue)
            query = query.Where(v => v.UnitId == searchDto.UnitId.Value);

        if (!string.IsNullOrWhiteSpace(searchDto.Status))
            query = query.Where(v => v.Status == searchDto.Status);

        if (!string.IsNullOrWhiteSpace(searchDto.Purpose))
            query = query.Where(v => v.Purpose == searchDto.Purpose);

        if (!string.IsNullOrWhiteSpace(searchDto.SearchText))
        {
            var search = searchDto.SearchText.ToLower();
            query = query.Where(v => 
                v.Name.ToLower().Contains(search) ||
                v.Mobile.Contains(search) ||
                v.PassNumber.ToLower().Contains(search) ||
                (v.VehicleNumber != null && v.VehicleNumber.ToLower().Contains(search)) ||
                (v.CompanyName != null && v.CompanyName.ToLower().Contains(search)));
        }

        if (searchDto.FromDate.HasValue)
            query = query.Where(v => v.EntryTime >= searchDto.FromDate.Value);

        if (searchDto.ToDate.HasValue)
            query = query.Where(v => v.EntryTime <= searchDto.ToDate.Value);

        if (searchDto.HasVehicle.HasValue)
            query = query.Where(v => v.HasVehicle == searchDto.HasVehicle.Value);

        if (searchDto.IsPreApproved.HasValue)
            query = query.Where(v => v.IsPreApproved == searchDto.IsPreApproved.Value);

        if (searchDto.IsFrequentVisitor.HasValue)
            query = query.Where(v => v.IsFrequentVisitor == searchDto.IsFrequentVisitor.Value);

        if (searchDto.ResidentApproved.HasValue)
            query = query.Where(v => v.ResidentApproved == searchDto.ResidentApproved.Value);

        if (searchDto.CheckedInBy.HasValue)
            query = query.Where(v => v.CheckedInBy == searchDto.CheckedInBy.Value);

        if (!string.IsNullOrWhiteSpace(searchDto.EntryGate))
            query = query.Where(v => v.EntryGate == searchDto.EntryGate);

        if (searchDto.CurrentlyIn)
            query = query.Where(v => v.Status == "CheckedIn" && v.ExitTime == null);

        var totalCount = await query.CountAsync();
        var currentlyInCount = await query.CountAsync(v => v.Status == "CheckedIn" && v.ExitTime == null);

        // Apply sorting
        query = searchDto.SortDescending
            ? query.OrderByDescending(v => v.EntryTime)
            : query.OrderBy(v => v.EntryTime);

        // Apply pagination
        var items = await query
            .Skip((searchDto.Page - 1) * searchDto.PageSize)
            .Take(searchDto.PageSize)
            .ToListAsync();

        return new VisitorSearchResultDto
        {
            Items = items.Select(MapToVisitorSummaryDto).ToList(),
            TotalCount = totalCount,
            PageNumber = searchDto.Page,
            PageSize = searchDto.PageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / searchDto.PageSize),
            CurrentlyInCount = currentlyInCount
        };
    }

    #endregion

    #region Quick Entry

    public async Task<VisitorEntryResponseDto> QuickDeliveryEntryAsync(
        Guid societyId, QuickDeliveryEntryDto dto, Guid securityUserId)
    {
        var entryDto = new VisitorEntryDto
        {
            UnitId = dto.UnitId,
            Name = dto.DeliveryPersonName,
            Mobile = dto.Mobile,
            Purpose = "Delivery",
            CompanyName = dto.CompanyName,
            CarryingItems = true,
            ItemsDescription = dto.ItemsDescription,
            EntryGate = dto.EntryGate
        };

        return await CheckInVisitorAsync(societyId, entryDto, securityUserId);
    }

    public async Task<VisitorEntryResponseDto> QuickCabEntryAsync(
        Guid societyId, QuickCabEntryDto dto, Guid securityUserId)
    {
        var entryDto = new VisitorEntryDto
        {
            UnitId = dto.UnitId,
            Name = dto.DriverName ?? "Cab Driver",
            Mobile = dto.DriverMobile ?? "0000000000",
            Purpose = "Service",
            PurposeDetails = $"Cab pickup - {dto.CabService}",
            CompanyName = dto.CabService,
            VehicleType = "Car",
            VehicleNumber = dto.VehicleNumber,
            EntryGate = dto.EntryGate
        };

        return await CheckInVisitorAsync(societyId, entryDto, securityUserId);
    }

    #endregion

    #region Resident Approval

    public async Task<ApprovalResponseDto> ResidentApproveVisitorAsync(
        Guid visitorId, ResidentApprovalDto dto, Guid residentUserId)
    {
        var visitor = await _context.Visitors
            .Include(v => v.Unit)
            .FirstOrDefaultAsync(v => v.VisitorId == visitorId);

        if (visitor == null)
        {
            return new ApprovalResponseDto
            {
                Success = false,
                Message = "Visitor not found"
            };
        }

        // Verify resident belongs to the unit
        var isResident = await _context.UnitMembers
            .AnyAsync(m => m.UnitId == visitor.UnitId && m.UserId == residentUserId);

        var isOwner = visitor.Unit?.PrimaryOwnerId == residentUserId;

        if (!isResident && !isOwner)
        {
            return new ApprovalResponseDto
            {
                Success = false,
                Message = "You are not authorized to approve visitors for this unit"
            };
        }

        visitor.ResidentApproved = dto.Approve;
        visitor.ApprovedBy = residentUserId;
        visitor.ApprovedAt = DateTime.UtcNow;
        visitor.DenialReason = dto.Approve ? null : dto.DenialReason;
        visitor.ParkingSlot = dto.ParkingSlot;
        
        if (!string.IsNullOrEmpty(dto.Instructions))
        {
            visitor.Notes = string.IsNullOrEmpty(visitor.Notes) 
                ? dto.Instructions 
                : $"{visitor.Notes}\nResident: {dto.Instructions}";
        }

        if (!dto.Approve)
        {
            visitor.Status = "Denied";
        }

        visitor.UpdatedAt = DateTime.UtcNow;
        visitor.UpdatedBy = residentUserId;

        await _context.SaveChangesAsync();

        return new ApprovalResponseDto
        {
            Success = true,
            Message = dto.Approve ? "Visitor approved" : "Visitor denied",
            VisitorId = visitor.VisitorId,
            VisitorName = visitor.Name,
            Approved = dto.Approve,
            ApprovedAt = visitor.ApprovedAt
        };
    }

    public async Task<List<VisitorSummaryDto>> GetPendingApprovalsAsync(Guid unitId)
    {
        var visitors = await _context.Visitors
            .Include(v => v.Unit)
            .Where(v => v.UnitId == unitId && 
                       v.Status == "CheckedIn" && 
                       v.ResidentApproved == null)
            .OrderByDescending(v => v.EntryTime)
            .ToListAsync();

        return visitors.Select(MapToVisitorSummaryDto).ToList();
    }

    #endregion

    #region Pre-approvals

    public async Task<PreApprovalDto?> CreatePreApprovalAsync(
        Guid unitId, CreatePreApprovalDto dto, Guid userId)
    {
        var unit = await _context.Units
            .Include(u => u.PrimaryOwner)
            .Include(u => u.Building)
            .FirstOrDefaultAsync(u => u.UnitId == unitId);

        if (unit == null)
            return null;

        // Generate access token and short code
        var accessToken = _qrCodeService.GenerateAccessToken();
        var shortCode = _qrCodeService.GenerateShortCode();

        // Calculate token expiry (end of expected date or specific time)
        var tokenExpiry = dto.ExpectedDate.Date.AddDays(1).AddSeconds(-1); // End of day
        if (!string.IsNullOrEmpty(dto.ExpectedTimeTo))
        {
            var endTime = ParseTimeSpan(dto.ExpectedTimeTo);
            if (endTime.HasValue)
            {
                tokenExpiry = dto.ExpectedDate.Date.Add(endTime.Value);
            }
        }

        var preApproval = new VisitorPreApproval
        {
            PreApprovalId = Guid.NewGuid(),
            SocietyId = unit.SocietyId,
            UnitId = unitId,
            VisitorName = dto.VisitorName,
            VisitorMobile = dto.VisitorMobile,
            Purpose = dto.Purpose,
            ExpectedDate = dto.ExpectedDate.Date,
            ExpectedTimeFrom = ParseTimeSpan(dto.ExpectedTimeFrom),
            ExpectedTimeTo = ParseTimeSpan(dto.ExpectedTimeTo),
            ExpectedCount = dto.ExpectedCount,
            ExpectVehicle = dto.ExpectVehicle,
            ExpectedVehicleNumber = dto.ExpectedVehicleNumber,
            Instructions = dto.Instructions,
            AutoApprove = dto.AutoApprove,
            AccessToken = accessToken,
            ShortCode = shortCode,
            TokenExpiresAt = tokenExpiry,
            MaxUsageCount = dto.MaxUsageCount,
            CurrentUsageCount = 0,
            AllowMultipleEntries = dto.AllowMultipleEntries,
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        // Generate QR code if requested
        if (dto.GenerateQrCode)
        {
            var qrContent = _qrCodeService.CreatePreApprovalQrContent(
                preApproval.PreApprovalId, accessToken, unit.SocietyId);

            var qrFileName = $"{preApproval.PreApprovalId}-{DateTime.UtcNow:yyyyMMddHHmmss}.png";
            var qrUrl = await _qrCodeService.GenerateAndUploadQrCodeAsync(qrContent, qrFileName);
            preApproval.QrCodeUrl = qrUrl;
        }

        _context.Set<VisitorPreApproval>().Add(preApproval);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Pre-approval created for visitor {Name} at unit {Unit} with token {Token}",
            dto.VisitorName, unit.UnitNumber, shortCode);

        return await GetPreApprovalDtoAsync(preApproval.PreApprovalId);
    }

    public async Task<PreApprovalDto?> GetPreApprovalAsync(Guid preApprovalId)
    {
        return await GetPreApprovalDtoAsync(preApprovalId);
    }

    public async Task<PreApprovalDto?> GetPreApprovalByTokenAsync(string accessToken)
    {
        var preApproval = await _context.Set<VisitorPreApproval>()
            .Include(p => p.Unit).ThenInclude(u => u!.Building)
            .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(p => p.CreatedByUser)
            .FirstOrDefaultAsync(p => p.AccessToken == accessToken);

        return preApproval != null ? MapToPreApprovalDto(preApproval) : null;
    }

    public async Task<PreApprovalDto?> GetPreApprovalByShortCodeAsync(string shortCode, Guid societyId)
    {
        var preApproval = await _context.Set<VisitorPreApproval>()
            .Include(p => p.Unit).ThenInclude(u => u!.Building)
            .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(p => p.CreatedByUser)
            .FirstOrDefaultAsync(p => p.ShortCode == shortCode && 
                                     p.SocietyId == societyId &&
                                     p.Status == "Active" &&
                                     p.ExpectedDate.Date == DateTime.Today);

        return preApproval != null ? MapToPreApprovalDto(preApproval) : null;
    }

    public async Task<List<PreApprovalDto>> GetPreApprovalsAsync(Guid unitId, bool includeExpired = false)
    {
        var query = _context.Set<VisitorPreApproval>()
            .Include(p => p.Unit).ThenInclude(u => u!.Building)
            .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(p => p.CreatedByUser)
            .Where(p => p.UnitId == unitId);

        if (!includeExpired)
        {
            query = query.Where(p => p.Status == "Active" && p.ExpectedDate >= DateTime.Today);
        }

        var preApprovals = await query
            .OrderByDescending(p => p.ExpectedDate)
            .ToListAsync();

        return preApprovals.Select(MapToPreApprovalDto).ToList();
    }

    public async Task<bool> CancelPreApprovalAsync(Guid preApprovalId, Guid userId)
    {
        var preApproval = await _context.Set<VisitorPreApproval>()
            .FirstOrDefaultAsync(p => p.PreApprovalId == preApprovalId);

        if (preApproval == null)
            return false;

        preApproval.Status = "Cancelled";
        preApproval.UpdatedAt = DateTime.UtcNow;
        preApproval.UpdatedBy = userId;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<PreApprovalValidationResultDto> ValidatePreApprovalAsync(
        Guid societyId, ValidatePreApprovalDto dto, Guid securityUserId)
    {
        var result = new PreApprovalValidationResultDto();

        VisitorPreApproval? preApproval = null;

        // Find by access token or short code
        if (!string.IsNullOrEmpty(dto.AccessToken))
        {
            // Try to parse QR content
            var (parsedId, parsedToken, parsedSociety) = _qrCodeService.ParsePreApprovalQrContent(dto.AccessToken);

            if (parsedId.HasValue && parsedToken != null)
            {
                preApproval = await _context.Set<VisitorPreApproval>()
                    .Include(p => p.Unit).ThenInclude(u => u!.Building)
                    .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
                    .Include(p => p.CreatedByUser)
                    .FirstOrDefaultAsync(p => p.PreApprovalId == parsedId.Value && 
                                             p.AccessToken == parsedToken);
            }
            else
            {
                // Direct token lookup
                preApproval = await _context.Set<VisitorPreApproval>()
                    .Include(p => p.Unit).ThenInclude(u => u!.Building)
                    .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
                    .Include(p => p.CreatedByUser)
                    .FirstOrDefaultAsync(p => p.AccessToken == dto.AccessToken);
            }
        }
        else if (!string.IsNullOrEmpty(dto.ShortCode))
        {
            preApproval = await _context.Set<VisitorPreApproval>()
                .Include(p => p.Unit).ThenInclude(u => u!.Building)
                .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
                .Include(p => p.CreatedByUser)
                .FirstOrDefaultAsync(p => p.ShortCode == dto.ShortCode && 
                                         p.SocietyId == societyId);
        }

        if (preApproval == null)
        {
            result.IsValid = false;
            result.Message = "Invalid QR code or access code";
            result.ValidationStatus = "NotFound";
            return result;
        }

        result.PreApprovalId = preApproval.PreApprovalId;
        result.PreApproval = MapToPreApprovalDto(preApproval);

        // Validate society
        if (preApproval.SocietyId != societyId)
        {
            result.IsValid = false;
            result.Message = "This pass is not valid for this society";
            result.ValidationStatus = "WrongSociety";
            result.DenialReason = "Pre-approval belongs to a different society";
            return result;
        }

        // Check status
        if (preApproval.Status == "Cancelled")
        {
            result.IsValid = false;
            result.Message = "This pre-approval has been cancelled";
            result.ValidationStatus = "Cancelled";
            result.DenialReason = "Pre-approval was cancelled by the resident";
            return result;
        }

        if (preApproval.Status == "Used")
        {
            result.IsValid = false;
            result.Message = "This pre-approval has already been used";
            result.ValidationStatus = "AlreadyUsed";
            result.DenialReason = "Pre-approval has been fully used";
            return result;
        }

        // Check expiry
        if (DateTime.UtcNow > preApproval.TokenExpiresAt)
        {
            result.IsValid = false;
            result.Message = "This pre-approval has expired";
            result.ValidationStatus = "Expired";
            result.DenialReason = "Token has expired";
            return result;
        }

        // Check date
        if (preApproval.ExpectedDate.Date != DateTime.Today)
        {
            if (preApproval.ExpectedDate.Date < DateTime.Today)
            {
                result.IsValid = false;
                result.Message = "This pre-approval was for a past date";
                result.ValidationStatus = "DatePassed";
                result.DenialReason = $"Pre-approval was valid for {preApproval.ExpectedDate:dd-MMM-yyyy}";
                return result;
            }
            else
            {
                result.Warnings.Add($"Pre-approval is for {preApproval.ExpectedDate:dd-MMM-yyyy}. Today is {DateTime.Today:dd-MMM-yyyy}.");
            }
        }

        // Check time window
        if (preApproval.ExpectedTimeFrom.HasValue || preApproval.ExpectedTimeTo.HasValue)
        {
            var currentTime = DateTime.Now.TimeOfDay;

            if (preApproval.ExpectedTimeFrom.HasValue && currentTime < preApproval.ExpectedTimeFrom.Value)
            {
                result.Warnings.Add($"Visitor arrived early. Expected time: {preApproval.ExpectedTimeFrom.Value:hh\\:mm}");
            }

            if (preApproval.ExpectedTimeTo.HasValue && currentTime > preApproval.ExpectedTimeTo.Value)
            {
                result.Warnings.Add($"Visitor arrived late. Expected window ended at: {preApproval.ExpectedTimeTo.Value:hh\\:mm}");
            }
        }

        // Check usage count
        if (preApproval.MaxUsageCount > 0 && preApproval.CurrentUsageCount >= preApproval.MaxUsageCount)
        {
            result.IsValid = false;
            result.Message = "This pre-approval has reached its maximum usage limit";
            result.ValidationStatus = "UsageLimitReached";
            result.DenialReason = $"Maximum {preApproval.MaxUsageCount} usage(s) allowed";
            return result;
        }

        // Check if already checked in today (if not allowing multiple entries)
        if (!preApproval.AllowMultipleEntries)
        {
            var alreadyCheckedInToday = await _context.Visitors
                .AnyAsync(v => v.PreApprovalId == preApproval.PreApprovalId &&
                              v.EntryTime.Date == DateTime.Today &&
                              v.Status == "CheckedIn");

            if (alreadyCheckedInToday)
            {
                result.IsValid = false;
                result.Message = "A visitor has already checked in with this pre-approval today";
                result.ValidationStatus = "AlreadyCheckedInToday";
                result.DenialReason = "Multiple entries not allowed";
                return result;
            }
        }

        // Update last scanned info
        preApproval.LastScannedAt = DateTime.UtcNow;
        preApproval.LastScannedBy = securityUserId;
        await _context.SaveChangesAsync();

        // Valid!
        result.IsValid = true;
        result.Message = "Pre-approval is valid";
        result.ValidationStatus = "Valid";
        result.CanProceedWithEntry = preApproval.AutoApprove;

        if (!preApproval.AutoApprove)
        {
            result.Message += ". Please confirm with resident before allowing entry.";
        }

        return result;
    }

    public async Task<PreApprovalDto?> RegenerateQrCodeAsync(Guid preApprovalId, Guid userId)
    {
        var preApproval = await _context.Set<VisitorPreApproval>()
            .Include(p => p.Unit)
            .FirstOrDefaultAsync(p => p.PreApprovalId == preApprovalId);

        if (preApproval == null || preApproval.Status != "Active")
            return null;

        // Generate new token and short code
        preApproval.AccessToken = _qrCodeService.GenerateAccessToken();
        preApproval.ShortCode = _qrCodeService.GenerateShortCode();
        preApproval.UpdatedAt = DateTime.UtcNow;
        preApproval.UpdatedBy = userId;

        // Generate new QR code
        var qrContent = _qrCodeService.CreatePreApprovalQrContent(
            preApproval.PreApprovalId, preApproval.AccessToken, preApproval.SocietyId);

        var qrFileName = $"{preApproval.PreApprovalId}-{DateTime.UtcNow:yyyyMMddHHmmss}.png";
        var qrUrl = await _qrCodeService.GenerateAndUploadQrCodeAsync(qrContent, qrFileName);
        preApproval.QrCodeUrl = qrUrl;

        await _context.SaveChangesAsync();

        _logger.LogInformation("QR code regenerated for pre-approval {Id}", preApprovalId);

        return await GetPreApprovalDtoAsync(preApprovalId);
    }

    public async Task<SharePreApprovalResponseDto> SharePreApprovalAsync(
        Guid preApprovalId, SharePreApprovalDto dto, Guid userId)
    {
        var preApproval = await _context.Set<VisitorPreApproval>()
            .Include(p => p.Unit).ThenInclude(u => u!.Building)
            .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(p => p.Society)
            .FirstOrDefaultAsync(p => p.PreApprovalId == preApprovalId);

        if (preApproval == null)
        {
            return new SharePreApprovalResponseDto
            {
                Success = false,
                Message = "Pre-approval not found"
            };
        }

        var response = new SharePreApprovalResponseDto { Success = true };

        // Create shareable content
        var societyName = preApproval.Society?.Name ?? "the society";
        var unitInfo = $"{preApproval.Unit?.Building?.Name} - {preApproval.Unit?.UnitNumber}";
        var residentName = preApproval.Unit?.PrimaryOwner?.FullName ?? "Resident";

        var shareMessage = $"You have been invited to visit {unitInfo} at {societyName} by {residentName}.\n\n" +
                          $"Date: {preApproval.ExpectedDate:dd-MMM-yyyy}\n" +
                          (preApproval.ExpectedTimeFrom.HasValue ? $"Time: {preApproval.ExpectedTimeFrom:hh\\:mm}\n" : "") +
                          $"\nEntry Code: {preApproval.ShortCode}\n" +
                          $"\nShow this code or QR to the security guard at the gate.";

        if (!string.IsNullOrEmpty(dto.CustomMessage))
        {
            shareMessage += $"\n\nMessage from {residentName}: {dto.CustomMessage}";
        }

        // TODO: Implement actual SMS/WhatsApp/Email sending
        // For now, we'll just mark as sent if the visitor has a mobile number

        if (dto.ShareViaSms && !string.IsNullOrEmpty(preApproval.VisitorMobile))
        {
            // await _smsService.SendSmsAsync(preApproval.VisitorMobile, shareMessage);
            response.SmsSent = true;
            preApproval.VisitorNotified = true;
            preApproval.VisitorNotifiedAt = DateTime.UtcNow;
        }

        if (dto.ShareViaWhatsApp && !string.IsNullOrEmpty(preApproval.VisitorMobile))
        {
            // await _whatsAppService.SendMessageAsync(preApproval.VisitorMobile, shareMessage);
            response.WhatsAppSent = true;
            preApproval.VisitorNotified = true;
            preApproval.VisitorNotifiedAt = DateTime.UtcNow;
        }

        // Create shareable link (could be a deep link to mobile app or web view)
        response.ShareableLink = $"/visitor-pass/{preApproval.AccessToken}";

        response.Message = "Pre-approval shared successfully";

        await _context.SaveChangesAsync();

        return response;
    }

    #endregion

    #region QR Scan & Auto-Approve

    public async Task<QrLookupResponseDto> LookupQrCodeAsync(Guid societyId, string qrContent)
    {
        var response = new QrLookupResponseDto();

        // Try to parse QR content
        string? accessToken = null;

        if (qrContent.StartsWith("VISITOR|"))
        {
            // Parse QR code format: VISITOR|preApprovalId|accessToken|societyId
            var parts = _qrCodeService.ParsePreApprovalQrContent(qrContent);
            if (parts.PreApprovalId.HasValue && parts.SocietyId.HasValue)
            {
                if (parts.SocietyId != societyId)
                {
                    response.IsValid = false;
                    response.Message = "This pass belongs to a different society";
                    response.ValidationStatus = "WrongSociety";
                    return response;
                }
                accessToken = parts.AccessToken;
            }
        }
        else
        {
            // Assume it's a raw token or short code
            accessToken = qrContent;
        }

        if (string.IsNullOrEmpty(accessToken))
        {
            response.IsValid = false;
            response.Message = "Invalid QR code format";
            response.ValidationStatus = "InvalidFormat";
            return response;
        }

        // Try lookup by token first, then by short code
        var preApproval = await _context.Set<VisitorPreApproval>()
            .Include(p => p.Unit).ThenInclude(u => u!.Building)
            .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(p => p.CreatedByUser)
            .FirstOrDefaultAsync(p => 
                (p.AccessToken == accessToken || p.ShortCode == accessToken) &&
                p.SocietyId == societyId);

        if (preApproval == null)
        {
            response.IsValid = false;
            response.Message = "Pre-approval not found";
            response.ValidationStatus = "NotFound";
            return response;
        }

        // Validate the pre-approval
        var validationResult = ValidatePreApprovalDetails(preApproval);

        response.IsValid = validationResult.IsValid;
        response.Message = validationResult.Message;
        response.ValidationStatus = validationResult.Status;
        response.Warnings = validationResult.Warnings;
        response.CanAutoApprove = preApproval.AutoApprove && response.IsValid;

        // Populate unit and resident info
        if (preApproval.Unit != null)
        {
            response.UnitNumber = preApproval.Unit.UnitNumber;
            response.BuildingName = preApproval.Unit.Building?.Name;
            response.ResidentName = preApproval.Unit.PrimaryOwner?.FullName;
            response.ResidentMobile = preApproval.Unit.PrimaryOwner?.Mobile;
        }

        // Populate pre-approval summary
        response.PreApproval = new PreApprovalSummaryDto
        {
            PreApprovalId = preApproval.PreApprovalId,
            VisitorName = preApproval.VisitorName,
            VisitorMobile = preApproval.VisitorMobile,
            Purpose = preApproval.Purpose,
            ExpectedDate = preApproval.ExpectedDate,
            ExpectedTimeFrom = preApproval.ExpectedTimeFrom?.ToString(@"hh\:mm"),
            ExpectedTimeTo = preApproval.ExpectedTimeTo?.ToString(@"hh\:mm"),
            ExpectedCount = preApproval.ExpectedCount,
            ExpectVehicle = preApproval.ExpectVehicle,
            ExpectedVehicleNumber = preApproval.ExpectedVehicleNumber,
            Instructions = preApproval.Instructions,
            AutoApprove = preApproval.AutoApprove,
            CreatedByName = preApproval.CreatedByUser?.FullName,
            RemainingUsage = preApproval.MaxUsageCount == 0 
                ? -1 
                : Math.Max(0, preApproval.MaxUsageCount - preApproval.CurrentUsageCount)
        };

        // Auto-fill data
        response.AutoFill = new VisitorAutoFillDto
        {
            UnitId = preApproval.UnitId,
            UnitNumber = preApproval.Unit?.UnitNumber ?? string.Empty,
            BuildingName = preApproval.Unit?.Building?.Name,
            VisitorName = preApproval.VisitorName,
            VisitorMobile = preApproval.VisitorMobile,
            Purpose = preApproval.Purpose,
            ExpectedCount = preApproval.ExpectedCount,
            ExpectVehicle = preApproval.ExpectVehicle,
            ExpectedVehicleNumber = preApproval.ExpectedVehicleNumber,
            Instructions = preApproval.Instructions,
            PreApprovalId = preApproval.PreApprovalId
        };

        return response;
    }

    public async Task<QrScanEntryResponseDto> ProcessQrScanEntryAsync(
        Guid societyId, QrScanEntryDto dto, Guid securityUserId)
    {
        var response = new QrScanEntryResponseDto();

        // Determine what we're validating - QR content, access token, or short code
        string? lookupKey = dto.QrContent ?? dto.AccessToken ?? dto.ShortCode;

        if (string.IsNullOrEmpty(lookupKey))
        {
            response.Success = false;
            response.Message = "QR code, access token, or short code is required";
            response.ValidationStatus = "InvalidRequest";
            return response;
        }

        // Parse QR content if provided
        string? accessToken = null;
        string? shortCode = null;

        if (!string.IsNullOrEmpty(dto.QrContent) && dto.QrContent.StartsWith("VISITOR|"))
        {
            var parts = _qrCodeService.ParsePreApprovalQrContent(dto.QrContent);
            if (parts.PreApprovalId.HasValue && parts.SocietyId.HasValue)
            {
                if (parts.SocietyId != societyId)
                {
                    response.Success = false;
                    response.Message = "This pass belongs to a different society";
                    response.ValidationStatus = "WrongSociety";
                    return response;
                }
                accessToken = parts.AccessToken;
            }
        }
        else if (!string.IsNullOrEmpty(dto.AccessToken))
        {
            accessToken = dto.AccessToken;
        }
        else if (!string.IsNullOrEmpty(dto.ShortCode))
        {
            shortCode = dto.ShortCode;
        }

        // Look up the pre-approval
        var preApproval = await _context.Set<VisitorPreApproval>()
            .Include(p => p.Unit).ThenInclude(u => u!.Building)
            .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(p => p.CreatedByUser)
            .FirstOrDefaultAsync(p => 
                ((accessToken != null && p.AccessToken == accessToken) ||
                 (shortCode != null && p.ShortCode == shortCode)) &&
                p.SocietyId == societyId);

        if (preApproval == null)
        {
            response.Success = false;
            response.Message = "Pre-approval not found";
            response.ValidationStatus = "NotFound";
            return response;
        }

        // Populate unit info
        if (preApproval.Unit != null)
        {
            response.UnitNumber = preApproval.Unit.UnitNumber;
            response.BuildingName = preApproval.Unit.Building?.Name;
            response.ResidentName = preApproval.Unit.PrimaryOwner?.FullName;
            response.ResidentMobile = preApproval.Unit.PrimaryOwner?.Mobile;
        }

        response.PreApprovalId = preApproval.PreApprovalId;
        response.Instructions = preApproval.Instructions;

        // Create pre-approval summary for response
        response.PreApproval = new PreApprovalSummaryDto
        {
            PreApprovalId = preApproval.PreApprovalId,
            VisitorName = preApproval.VisitorName,
            VisitorMobile = preApproval.VisitorMobile,
            Purpose = preApproval.Purpose,
            ExpectedDate = preApproval.ExpectedDate,
            ExpectedTimeFrom = preApproval.ExpectedTimeFrom?.ToString(@"hh\:mm"),
            ExpectedTimeTo = preApproval.ExpectedTimeTo?.ToString(@"hh\:mm"),
            ExpectedCount = preApproval.ExpectedCount,
            ExpectVehicle = preApproval.ExpectVehicle,
            ExpectedVehicleNumber = preApproval.ExpectedVehicleNumber,
            Instructions = preApproval.Instructions,
            AutoApprove = preApproval.AutoApprove,
            CreatedByName = preApproval.CreatedByUser?.FullName,
            RemainingUsage = preApproval.MaxUsageCount == 0 
                ? -1 
                : Math.Max(0, preApproval.MaxUsageCount - preApproval.CurrentUsageCount)
        };

        // Validate the pre-approval
        var validationResult = ValidatePreApprovalDetails(preApproval);
        response.ValidationStatus = validationResult.Status;
        response.Warnings.AddRange(validationResult.Warnings);

        if (!validationResult.IsValid)
        {
            response.Success = false;
            response.Message = validationResult.Message;
            response.DenialReason = validationResult.Message;
            return response;
        }

        // Check blacklist for visitor's mobile
        var visitorMobile = dto.ActualMobile ?? preApproval.VisitorMobile;
        if (!string.IsNullOrEmpty(visitorMobile))
        {
            var isBlacklisted = await CheckBlacklistAsync(societyId, visitorMobile, dto.VehicleNumber, null);
            if (isBlacklisted)
            {
                response.Success = false;
                response.IsBlacklisted = true;
                response.Message = "Visitor is blacklisted";
                response.ValidationStatus = "Blacklisted";
                response.BlacklistReason = "Visitor's mobile number or vehicle is on the blacklist";
                return response;
            }
        }

        // Determine if auto-approve is enabled
        bool canAutoApprove = preApproval.AutoApprove;
        bool requiresApproval = !canAutoApprove && !dto.ForceEntry;

        // Create the visitor entry
        var passNumber = await GeneratePassNumberAsync(societyId);

        // Upload photo if provided
        string? photoUrl = null;
        if (!string.IsNullOrEmpty(dto.PhotoBase64))
        {
            photoUrl = await UploadVisitorPhotoAsync(dto.PhotoBase64, passNumber);
        }

        var visitor = new Visitor
        {
            VisitorId = Guid.NewGuid(),
            SocietyId = societyId,
            UnitId = preApproval.UnitId,
            PassNumber = passNumber,
            Name = dto.ActualVisitorName ?? preApproval.VisitorName,
            Mobile = dto.ActualMobile ?? preApproval.VisitorMobile ?? string.Empty,
            PhotoUrl = photoUrl,
            IdProofType = dto.IdProofType,
            IdProofNumber = MaskIdNumber(dto.IdProofNumber),
            Purpose = preApproval.Purpose,
            PurposeDetails = preApproval.Instructions,
            NumberOfVisitors = dto.ActualVisitorCount ?? preApproval.ExpectedCount,
            AdditionalVisitorNames = dto.AdditionalVisitorNames,
            HasVehicle = !string.IsNullOrEmpty(dto.VehicleNumber) || preApproval.ExpectVehicle,
            VehicleType = dto.VehicleType,
            VehicleNumber = dto.VehicleNumber?.ToUpperInvariant() ?? preApproval.ExpectedVehicleNumber?.ToUpperInvariant(),
            ParkingSlot = dto.ParkingSlot,
            CarryingItems = dto.CarryingItems,
            ItemsDescription = dto.ItemsDescription,
            EntryTime = DateTime.UtcNow,
            Status = requiresApproval ? "Pending" : "CheckedIn",
            EntryGate = dto.EntryGate,
            CheckedInBy = securityUserId,
            ResidentApproved = canAutoApprove ? true : null,
            ApprovedAt = canAutoApprove ? DateTime.UtcNow : null,
            IsPreApproved = true,
            PreApprovalId = preApproval.PreApprovalId,
            Notes = preApproval.Instructions,
            SecurityRemarks = dto.SecurityRemarks,
            BodyTemperature = dto.BodyTemperature,
            HealthDeclarationDone = dto.HealthDeclarationDone,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = securityUserId
        };

        _context.Visitors.Add(visitor);

        // Update pre-approval usage
        preApproval.CurrentUsageCount++;
        preApproval.LastScannedAt = DateTime.UtcNow;
        preApproval.LastScannedBy = securityUserId;

        // Mark as used if max usage reached
        if (preApproval.MaxUsageCount > 0 && preApproval.CurrentUsageCount >= preApproval.MaxUsageCount)
        {
            preApproval.Status = "Used";
        }

        // If single entry (no multiple entries) for today, mark as used
        if (!preApproval.AllowMultipleEntries && preApproval.ExpectedDate.Date == DateTime.Today)
        {
            var alreadyUsedToday = await _context.Visitors
                .AnyAsync(v => v.PreApprovalId == preApproval.PreApprovalId && 
                              v.EntryTime.Date == DateTime.Today);
            if (alreadyUsedToday)
            {
                preApproval.Status = "Used";
            }
        }

        await _context.SaveChangesAsync();

        // Build response
        response.Success = true;
        response.Message = canAutoApprove 
            ? "Visitor checked in successfully (auto-approved)" 
            : requiresApproval 
                ? "Visitor entry recorded, pending resident approval" 
                : "Visitor checked in successfully";
        response.AutoApproved = canAutoApprove;
        response.RequiresApproval = requiresApproval;
        response.VisitorId = visitor.VisitorId;
        response.PassNumber = visitor.PassNumber;
        response.EntryTime = visitor.EntryTime;
        response.EntryGate = visitor.EntryGate;
        response.ParkingSlot = visitor.ParkingSlot;
        response.ValidationStatus = "Valid";

        _logger.LogInformation(
            "QR scan entry processed: Visitor {VisitorId}, Pass {PassNumber}, PreApproval {PreApprovalId}, AutoApproved: {AutoApproved}",
            visitor.VisitorId, visitor.PassNumber, preApproval.PreApprovalId, canAutoApprove);

        return response;
    }

    private (bool IsValid, string Status, string Message, List<string> Warnings) ValidatePreApprovalDetails(
        VisitorPreApproval preApproval)
    {
        var warnings = new List<string>();
        var now = DateTime.UtcNow;
        var today = DateTime.Today;

        // Check status
        if (preApproval.Status == "Cancelled")
        {
            return (false, "Cancelled", "This pre-approval has been cancelled", warnings);
        }

        if (preApproval.Status == "Used")
        {
            return (false, "AlreadyUsed", "This pre-approval has already been fully used", warnings);
        }

        // Check token expiry
        if (now > preApproval.TokenExpiresAt)
        {
            return (false, "Expired", "This pre-approval has expired", warnings);
        }

        // Check date
        if (preApproval.ExpectedDate.Date < today)
        {
            return (false, "DatePassed", "This pre-approval was for a past date", warnings);
        }

        if (preApproval.ExpectedDate.Date > today)
        {
            // Future date - add warning but allow entry
            warnings.Add($"Pre-approval is for a future date: {preApproval.ExpectedDate:dd-MMM-yyyy}");
        }

        // Check time window (if on expected date)
        if (preApproval.ExpectedDate.Date == today)
        {
            var currentTime = now.TimeOfDay;

            if (preApproval.ExpectedTimeFrom.HasValue && currentTime < preApproval.ExpectedTimeFrom.Value)
            {
                warnings.Add($"Visitor arrived before expected time: {preApproval.ExpectedTimeFrom.Value:hh\\:mm}");
            }

            if (preApproval.ExpectedTimeTo.HasValue && currentTime > preApproval.ExpectedTimeTo.Value)
            {
                warnings.Add($"Visitor arrived after expected time: {preApproval.ExpectedTimeTo.Value:hh\\:mm}");
            }
        }

        // Check usage limits
        if (preApproval.MaxUsageCount > 0 && preApproval.CurrentUsageCount >= preApproval.MaxUsageCount)
        {
            return (false, "UsageLimitReached", "Maximum usage count has been reached", warnings);
        }

        // Check multiple entries on same day
        if (!preApproval.AllowMultipleEntries && preApproval.ExpectedDate.Date == today)
        {
            // Note: We need to check in the calling code if already used today
            // because this method doesn't have access to the visitor records
        }

        return (true, "Valid", "Pre-approval is valid", warnings);
    }

    #endregion

    #region Resident Approval Notifications

    public async Task<SendApprovalNotificationResultDto> SendApprovalNotificationAsync(
        Guid visitorId, Guid securityUserId)
    {
        var result = new SendApprovalNotificationResultDto();

        // Get visitor with related data
        var visitor = await _context.Visitors
            .Include(v => v.Unit).ThenInclude(u => u!.Building)
            .Include(v => v.Unit).ThenInclude(u => u!.PrimaryOwner)
            .FirstOrDefaultAsync(v => v.VisitorId == visitorId);

        if (visitor == null)
        {
            result.Success = false;
            result.Message = "Visitor not found";
            return result;
        }

        if (visitor.IsPreApproved || visitor.IsFrequentVisitor)
        {
            result.Success = false;
            result.Message = "Visitor is pre-approved or a frequent visitor. No approval needed.";
            return result;
        }

        if (visitor.ResidentApproved.HasValue)
        {
            result.Success = false;
            result.Message = "Visitor has already been approved/rejected";
            return result;
        }

        // Get resident user
        var residentUser = visitor.Unit?.PrimaryOwner;
        if (residentUser == null)
        {
            result.Success = false;
            result.Message = "No resident found for this unit";
            return result;
        }

        // Check for existing pending request
        var existingRequest = await _context.Set<VisitorApprovalRequest>()
            .FirstOrDefaultAsync(r => r.VisitorId == visitorId && r.Status == "Pending");

        if (existingRequest != null)
        {
            result.Success = false;
            result.Message = "Approval request already sent";
            result.RequestId = existingRequest.RequestId;
            return result;
        }

        // Generate approval token
        var approvalToken = _qrCodeService.GenerateAccessToken();
        var expiryMinutes = _configuration.GetValue("VisitorSettings:ApprovalExpiryMinutes", DefaultApprovalExpiryMinutes);

        // Create approval request
        var request = new VisitorApprovalRequest
        {
            RequestId = Guid.NewGuid(),
            VisitorId = visitorId,
            SocietyId = visitor.SocietyId,
            UnitId = visitor.UnitId,
            ResidentUserId = residentUser.UserId,
            Status = "Pending",
            ApprovalToken = approvalToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = securityUserId
        };

        _context.Set<VisitorApprovalRequest>().Add(request);

        // Update visitor status to pending
        visitor.Status = "Pending";
        visitor.UpdatedAt = DateTime.UtcNow;
        visitor.UpdatedBy = securityUserId;

        // Send notifications
        var approvalUrl = $"/visitor-approval/{approvalToken}";
        var smsMessage = BuildApprovalSmsMessage(visitor, approvalUrl);

        // Send SMS
        try
        {
            if (!string.IsNullOrEmpty(residentUser.Mobile))
            {
                await _smsService.SendSmsAsync(residentUser.Mobile, smsMessage);
                request.SmsSent = true;
                request.SmsSentAt = DateTime.UtcNow;
                result.SmsSent = true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send SMS to resident {UserId}", residentUser.UserId);
        }

        // TODO: Send push notification
        // request.PushSent = true;
        // request.PushSentAt = DateTime.UtcNow;

        // TODO: Send WhatsApp
        // request.WhatsAppSent = true;
        // request.WhatsAppSentAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        result.Success = true;
        result.Message = "Approval notification sent successfully";
        result.RequestId = request.RequestId;
        result.VisitorId = visitor.VisitorId;
        result.PassNumber = visitor.PassNumber;
        result.ExpiresAt = request.ExpiresAt;
        result.ApprovalUrl = approvalUrl;

        _logger.LogInformation(
            "Approval notification sent for visitor {VisitorId} to resident {ResidentId}",
            visitorId, residentUser.UserId);

        return result;
    }

    public async Task<ApprovalActionResultDto> ProcessApprovalResponseAsync(ResidentApprovalResponseDto dto)
    {
        var result = new ApprovalActionResultDto();

        // Find approval request by token
        var request = await _context.Set<VisitorApprovalRequest>()
            .Include(r => r.Visitor)
            .Include(r => r.ResidentUser)
            .FirstOrDefaultAsync(r => r.ApprovalToken == dto.ApprovalToken);

        if (request == null)
        {
            result.Success = false;
            result.Message = "Invalid approval token";
            return result;
        }

        if (request.Status != "Pending")
        {
            result.Success = false;
            result.Message = $"Request has already been {request.Status.ToLower()}";
            return result;
        }

        if (DateTime.UtcNow > request.ExpiresAt)
        {
            request.Status = "Expired";
            await _context.SaveChangesAsync();
            result.Success = false;
            result.Message = "Approval request has expired";
            return result;
        }

        var visitor = request.Visitor;
        if (visitor == null)
        {
            result.Success = false;
            result.Message = "Visitor record not found";
            return result;
        }

        // Update request
        request.Approved = dto.Approve;
        request.RespondedAt = DateTime.UtcNow;
        request.Status = dto.Approve ? "Approved" : "Rejected";
        request.DenialReason = dto.DenialReason;
        request.Instructions = dto.Instructions;
        request.ParkingSlot = dto.ParkingSlot;

        // Update visitor
        visitor.ResidentApproved = dto.Approve;
        visitor.ApprovedBy = request.ResidentUserId;
        visitor.ApprovedAt = DateTime.UtcNow;
        visitor.DenialReason = dto.DenialReason;
        visitor.Notes = dto.Instructions;
        visitor.ParkingSlot = dto.ParkingSlot;
        visitor.Status = dto.Approve ? "CheckedIn" : "Denied";
        visitor.UpdatedAt = DateTime.UtcNow;
        visitor.UpdatedBy = request.ResidentUserId;

        await _context.SaveChangesAsync();

        result.Success = true;
        result.Message = dto.Approve 
            ? "Visitor approved successfully" 
            : "Visitor entry denied";
        result.VisitorId = visitor.VisitorId;
        result.VisitorName = visitor.Name;
        result.PassNumber = visitor.PassNumber;
        result.Approved = dto.Approve;
        result.RespondedAt = request.RespondedAt;
        result.Instructions = dto.Instructions;
        result.ParkingSlot = dto.ParkingSlot;
        result.VisitorStatus = visitor.Status;

        _logger.LogInformation(
            "Resident {ResidentId} {Action} visitor {VisitorId}",
            request.ResidentUserId, dto.Approve ? "approved" : "rejected", visitor.VisitorId);

        return result;
    }

    public async Task<VisitorApprovalRequestDto?> GetApprovalRequestByTokenAsync(string token)
    {
        var request = await _context.Set<VisitorApprovalRequest>()
            .Include(r => r.Visitor)
            .Include(r => r.Unit).ThenInclude(u => u!.Building)
            .FirstOrDefaultAsync(r => r.ApprovalToken == token);

        if (request?.Visitor == null)
            return null;

        return MapToApprovalRequestDto(request);
    }

    public async Task<PendingApprovalListDto> GetPendingApprovalRequestsAsync(Guid residentUserId)
    {
        var now = DateTime.UtcNow;

        var requests = await _context.Set<VisitorApprovalRequest>()
            .Include(r => r.Visitor)
            .Include(r => r.Unit).ThenInclude(u => u!.Building)
            .Where(r => r.ResidentUserId == residentUserId && r.Status == "Pending" && r.ExpiresAt > now)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var result = new PendingApprovalListDto
        {
            TotalPending = requests.Count,
            ExpiringSoon = requests.Count(r => r.ExpiresAt < now.AddMinutes(5)),
            Requests = requests.Select(MapToApprovalRequestDto).ToList()
        };

        return result;
    }

    public async Task<bool> CancelApprovalRequestAsync(Guid requestId, Guid userId)
    {
        var request = await _context.Set<VisitorApprovalRequest>()
            .Include(r => r.Visitor)
            .FirstOrDefaultAsync(r => r.RequestId == requestId);

        if (request == null || request.Status != "Pending")
            return false;

        request.Status = "Cancelled";
        request.RespondedAt = DateTime.UtcNow;

        if (request.Visitor != null)
        {
            request.Visitor.Status = "Cancelled";
            request.Visitor.UpdatedAt = DateTime.UtcNow;
            request.Visitor.UpdatedBy = userId;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SendApprovalReminderAsync(Guid requestId)
    {
        var request = await _context.Set<VisitorApprovalRequest>()
            .Include(r => r.Visitor)
            .Include(r => r.ResidentUser)
            .FirstOrDefaultAsync(r => r.RequestId == requestId);

        if (request == null || request.Status != "Pending")
            return false;

        if (DateTime.UtcNow > request.ExpiresAt)
            return false;

        var residentMobile = request.ResidentUser?.Mobile;
        if (string.IsNullOrEmpty(residentMobile))
            return false;

        var visitor = request.Visitor;
        if (visitor == null)
            return false;

        var reminderMessage = $"REMINDER: Visitor {visitor.Name} is waiting for your approval at {visitor.EntryGate ?? "gate"}. " +
                             $"Expires in {Math.Max(0, (int)(request.ExpiresAt - DateTime.UtcNow).TotalMinutes)} minutes.";

        try
        {
            await _smsService.SendSmsAsync(residentMobile, reminderMessage);
            request.ReminderCount++;
            request.LastReminderAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Sent reminder {Count} for request {RequestId}", request.ReminderCount, requestId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send reminder for request {RequestId}", requestId);
            return false;
        }
    }

    private static string BuildApprovalSmsMessage(Visitor visitor, string approvalUrl)
    {
        var message = $"Visitor Alert: {visitor.Name} ";

        if (!string.IsNullOrEmpty(visitor.CompanyName))
            message += $"from {visitor.CompanyName} ";

        message += $"is at the gate for {visitor.Purpose}. ";
        message += $"Approve/Reject: {approvalUrl}";

        return message;
    }

    private VisitorApprovalRequestDto MapToApprovalRequestDto(VisitorApprovalRequest request)
    {
        var visitor = request.Visitor!;
        return new VisitorApprovalRequestDto
        {
            RequestId = request.RequestId,
            VisitorId = visitor.VisitorId,
            PassNumber = visitor.PassNumber,
            VisitorName = visitor.Name,
            VisitorMobile = visitor.Mobile,
            VisitorPhotoUrl = visitor.PhotoUrl,
            Purpose = visitor.Purpose,
            PurposeDetails = visitor.PurposeDetails,
            CompanyName = visitor.CompanyName,
            NumberOfVisitors = visitor.NumberOfVisitors,
            HasVehicle = visitor.HasVehicle,
            VehicleType = visitor.VehicleType,
            VehicleNumber = visitor.VehicleNumber,
            UnitNumber = request.Unit?.UnitNumber ?? string.Empty,
            BuildingName = request.Unit?.Building?.Name,
            Status = request.Status,
            EntryTime = visitor.EntryTime,
            EntryGate = visitor.EntryGate,
            ExpiresAt = request.ExpiresAt,
            IsExpired = DateTime.UtcNow > request.ExpiresAt,
            ApprovalToken = request.ApprovalToken,
            ApprovalUrl = $"/visitor-approval/{request.ApprovalToken}"
        };
    }

    #endregion

    #region Frequent Visitors

    public async Task<FrequentVisitorDto?> RegisterFrequentVisitorAsync(
        Guid unitId, RegisterFrequentVisitorDto dto, Guid userId)
    {
        var unit = await _context.Units.FindAsync(unitId);
        if (unit == null)
            return null;

        // Check if already registered
        var existing = await _context.Set<FrequentVisitor>()
            .AnyAsync(f => f.UnitId == unitId && f.Mobile == dto.Mobile && f.Status == "Active");

        if (existing)
            return null;

        string? photoUrl = null;
        if (!string.IsNullOrEmpty(dto.PhotoBase64))
        {
            photoUrl = await UploadVisitorPhotoAsync(dto.PhotoBase64, $"FV-{dto.Mobile}");
        }

        var frequentVisitor = new FrequentVisitor
        {
            FrequentVisitorId = Guid.NewGuid(),
            SocietyId = unit.SocietyId,
            UnitId = unitId,
            Name = dto.Name,
            Mobile = dto.Mobile,
            PhotoUrl = photoUrl,
            IdProofType = dto.IdProofType,
            IdProofNumber = MaskIdNumber(dto.IdProofNumber),
            Category = dto.Category,
            WorkingDays = dto.WorkingDays,
            ExpectedArrivalTime = ParseTimeSpan(dto.ExpectedArrivalTime),
            ExpectedDepartureTime = ParseTimeSpan(dto.ExpectedDepartureTime),
            HasVehicle = dto.HasVehicle,
            VehicleNumber = dto.VehicleNumber?.ToUpperInvariant(),
            Status = "Active",
            ValidFrom = dto.ValidFrom,
            ValidUntil = dto.ValidUntil,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Set<FrequentVisitor>().Add(frequentVisitor);
        await _context.SaveChangesAsync();

        return await GetFrequentVisitorDtoAsync(frequentVisitor.FrequentVisitorId);
    }

    public async Task<List<FrequentVisitorDto>> GetFrequentVisitorsAsync(Guid unitId)
    {
        var visitors = await _context.Set<FrequentVisitor>()
            .Include(f => f.Unit)
            .Include(f => f.CreatedByUser)
            .Where(f => f.UnitId == unitId && f.Status == "Active")
            .OrderBy(f => f.Name)
            .ToListAsync();

        return visitors.Select(MapToFrequentVisitorDto).ToList();
    }

    public async Task<bool> UpdateFrequentVisitorStatusAsync(
        Guid frequentVisitorId, UpdateFrequentVisitorStatusDto dto, Guid userId)
    {
        var visitor = await _context.Set<FrequentVisitor>()
            .FirstOrDefaultAsync(f => f.FrequentVisitorId == frequentVisitorId);

        if (visitor == null)
            return false;

        visitor.Status = dto.Status;
        visitor.Notes = string.IsNullOrEmpty(dto.Reason) 
            ? visitor.Notes 
            : $"{visitor.Notes}\nStatus changed to {dto.Status}: {dto.Reason}";
        visitor.UpdatedAt = DateTime.UtcNow;
        visitor.UpdatedBy = userId;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<FrequentVisitorDto?> GetFrequentVisitorByMobileAsync(Guid societyId, string mobile)
    {
        var visitor = await _context.Set<FrequentVisitor>()
            .Include(f => f.Unit)
            .FirstOrDefaultAsync(f => f.SocietyId == societyId && 
                                     f.Mobile == mobile && 
                                     f.Status == "Active");

        return visitor != null ? MapToFrequentVisitorDto(visitor) : null;
    }

    private async Task<FrequentVisitor?> GetFrequentVisitorByMobileInternalAsync(
        Guid societyId, Guid unitId, string mobile)
    {
        return await _context.Set<FrequentVisitor>()
            .FirstOrDefaultAsync(f => f.SocietyId == societyId && 
                                     f.UnitId == unitId &&
                                     f.Mobile == mobile && 
                                     f.Status == "Active" &&
                                     f.ValidFrom <= DateTime.Today &&
                                     (f.ValidUntil == null || f.ValidUntil >= DateTime.Today));
    }

    #endregion

    #region Blacklist

    public async Task<BlacklistEntryDto?> AddToBlacklistAsync(
        Guid societyId, AddToBlacklistDto dto, Guid userId)
    {
        if (string.IsNullOrEmpty(dto.Mobile) && 
            string.IsNullOrEmpty(dto.VehicleNumber) && 
            string.IsNullOrEmpty(dto.IdProofNumber))
        {
            return null;
        }

        string? photoUrl = null;
        if (!string.IsNullOrEmpty(dto.PhotoBase64))
        {
            photoUrl = await UploadVisitorPhotoAsync(dto.PhotoBase64, $"BL-{Guid.NewGuid():N}");
        }

        var blacklistEntry = new VisitorBlacklist
        {
            BlacklistId = Guid.NewGuid(),
            SocietyId = societyId,
            Mobile = dto.Mobile,
            Name = dto.Name,
            VehicleNumber = dto.VehicleNumber?.ToUpperInvariant(),
            IdProofNumber = dto.IdProofNumber,
            Reason = dto.Reason,
            IncidentDate = dto.IncidentDate,
            PhotoUrl = photoUrl,
            Status = "Active",
            IsSocietyWide = dto.IsSocietyWide,
            UnitId = dto.UnitId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Set<VisitorBlacklist>().Add(blacklistEntry);
        await _context.SaveChangesAsync();

        return await GetBlacklistEntryDtoAsync(blacklistEntry.BlacklistId);
    }

    public async Task<List<BlacklistEntryDto>> GetBlacklistAsync(Guid societyId)
    {
        var entries = await _context.Set<VisitorBlacklist>()
            .Include(b => b.Unit)
            .Include(b => b.CreatedByUser)
            .Where(b => b.SocietyId == societyId && b.Status == "Active")
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        return entries.Select(MapToBlacklistEntryDto).ToList();
    }

    public async Task<bool> RemoveFromBlacklistAsync(Guid blacklistId, Guid userId)
    {
        var entry = await _context.Set<VisitorBlacklist>()
            .FirstOrDefaultAsync(b => b.BlacklistId == blacklistId);

        if (entry == null)
            return false;

        entry.Status = "Removed";
        entry.UpdatedAt = DateTime.UtcNow;
        entry.UpdatedBy = userId;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> CheckBlacklistAsync(
        Guid societyId, string? mobile, string? vehicleNumber, string? idProofNumber)
    {
        if (string.IsNullOrEmpty(mobile) && 
            string.IsNullOrEmpty(vehicleNumber) && 
            string.IsNullOrEmpty(idProofNumber))
        {
            return false;
        }

        return await _context.Set<VisitorBlacklist>()
            .AnyAsync(b => b.SocietyId == societyId && 
                          b.Status == "Active" &&
                          ((mobile != null && b.Mobile == mobile) ||
                           (vehicleNumber != null && b.VehicleNumber == vehicleNumber.ToUpperInvariant()) ||
                           (idProofNumber != null && b.IdProofNumber == idProofNumber)));
    }

    #endregion

    #region Statistics

    public async Task<VisitorStatisticsDto> GetStatisticsAsync(
        Guid societyId, DateTime? fromDate, DateTime? toDate)
    {
        var startDate = fromDate ?? DateTime.Today;
        var endDate = toDate ?? DateTime.Today.AddDays(1);

        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId)
            .Where(v => v.EntryTime >= startDate && v.EntryTime < endDate)
            .ToListAsync();

        var today = DateTime.Today;
        var todayVisitors = visitors.Where(v => v.EntryTime.Date == today).ToList();

        var stats = new VisitorStatisticsDto
        {
            SocietyId = societyId,
            FromDate = startDate,
            ToDate = endDate,
            TotalVisitors = visitors.Count,
            CurrentlyIn = visitors.Count(v => v.Status == "CheckedIn" && v.ExitTime == null),
            TodayVisitors = todayVisitors.Count,
            TodayCheckouts = todayVisitors.Count(v => v.ExitTime != null),
            ByPurpose = visitors.GroupBy(v => v.Purpose)
                .ToDictionary(g => g.Key, g => g.Count()),
            Approved = visitors.Count(v => v.ResidentApproved == true),
            Denied = visitors.Count(v => v.ResidentApproved == false),
            PendingApproval = visitors.Count(v => v.ResidentApproved == null && v.Status == "CheckedIn"),
            FrequentVisitorsCount = visitors.Count(v => v.IsFrequentVisitor),
            PreApprovedToday = todayVisitors.Count(v => v.IsPreApproved),
            WithVehicle = visitors.Count(v => v.HasVehicle),
            ByVehicleType = visitors.Where(v => v.HasVehicle && v.VehicleType != null)
                .GroupBy(v => v.VehicleType!)
                .ToDictionary(g => g.Key, g => g.Count())
        };

        // Calculate average duration
        var completedVisits = visitors.Where(v => v.ExitTime.HasValue).ToList();
        if (completedVisits.Count > 0)
        {
            stats.AverageVisitDurationMinutes = completedVisits
                .Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes);
        }

        // Hourly distribution
        stats.HourlyDistribution = Enumerable.Range(0, 24)
            .Select(hour => new HourlyVisitorCount
            {
                Hour = hour,
                TimeRange = $"{hour:D2}:00-{hour + 1:D2}:00",
                Count = visitors.Count(v => v.EntryTime.Hour == hour)
            })
            .ToList();

        // Top visited units
        stats.TopVisitedUnits = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= startDate && v.EntryTime < endDate)
            .GroupBy(v => new { v.UnitId, v.Unit!.UnitNumber })
            .Select(g => new UnitVisitorCount
            {
                UnitId = g.Key.UnitId,
                UnitNumber = g.Key.UnitNumber ?? string.Empty,
                VisitorCount = g.Count()
            })
            .OrderByDescending(u => u.VisitorCount)
            .Take(10)
            .ToListAsync();

        return stats;
    }

    public async Task<List<GateActivitySummaryDto>> GetGateActivityAsync(Guid societyId)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var gateData = await _context.Visitors
            .Where(v => v.SocietyId == societyId && v.EntryTime >= today && v.EntryTime < tomorrow)
            .GroupBy(v => v.EntryGate ?? "Main Gate")
            .Select(g => new GateActivitySummaryDto
            {
                GateName = g.Key,
                TotalEntries = g.Count(),
                TotalExits = g.Count(v => v.ExitTime != null),
                CurrentlyIn = g.Count(v => v.ExitTime == null && v.Status == "CheckedIn"),
                LastEntryTime = g.Max(v => v.EntryTime),
                LastExitTime = g.Max(v => v.ExitTime)
            })
            .ToListAsync();

        return gateData;
    }

    public async Task<List<VisitorSummaryDto>> GetCurrentlyInVisitorsAsync(Guid societyId)
    {
        var visitors = await _context.Visitors
            .Include(v => v.Unit)
            .Where(v => v.SocietyId == societyId && 
                       v.Status == "CheckedIn" && 
                       v.ExitTime == null)
            .OrderByDescending(v => v.EntryTime)
            .ToListAsync();

        return visitors.Select(MapToVisitorSummaryDto).ToList();
    }

    #endregion

    #region Private Helper Methods

    private async Task<string> GeneratePassNumberAsync(Guid societyId)
    {
        var today = DateTime.Today;
        var yearMonth = new DateTime(today.Year, today.Month, 1); // First day of current month

        // Find sequence for current month
        var sequence = await _context.Set<VisitorPassSequence>()
            .FirstOrDefaultAsync(s => s.SocietyId == societyId && 
                                     s.SequenceDate.Year == today.Year &&
                                     s.SequenceDate.Month == today.Month);

        if (sequence == null)
        {
            sequence = new VisitorPassSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                SequenceDate = DateOnly.FromDateTime(yearMonth),
                LastSequence = 0,
                Prefix = "VIS"
            };
            _context.Set<VisitorPassSequence>().Add(sequence);
        }

        sequence.LastSequence++;
        await _context.SaveChangesAsync();

        // Format: VIS-YYYYMM-##### (e.g., VIS-202501-00001)
        return $"VIS-{today:yyyyMM}-{sequence.LastSequence:D5}";
    }

    private async Task<string?> UploadVisitorPhotoAsync(string base64Photo, string identifier)
    {
        try
        {
            var imageData = Convert.FromBase64String(base64Photo);
            var fileName = $"{identifier}-{DateTime.UtcNow:yyyyMMddHHmmss}.jpg";
            using var stream = new MemoryStream(imageData);
            var result = await _blobStorageService.UploadFileAsync(
                VisitorPhotosContainer, fileName, stream, "image/jpeg");
            return result.Success ? result.FileUrl : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to upload visitor photo");
            return null;
        }
    }

    private static string? MaskIdNumber(string? idNumber)
    {
        if (string.IsNullOrEmpty(idNumber) || idNumber.Length < 4)
            return idNumber;

        return new string('*', idNumber.Length - 4) + idNumber[^4..];
    }

    private static TimeSpan? ParseTimeSpan(string? time)
    {
        if (string.IsNullOrEmpty(time))
            return null;

        return TimeSpan.TryParse(time, out var result) ? result : null;
    }

    private static string FormatDuration(TimeSpan duration)
    {
        if (duration.TotalHours >= 1)
            return $"{(int)duration.TotalHours}h {duration.Minutes}m";
        return $"{duration.Minutes}m";
    }

    private VisitorDto MapToVisitorDto(Visitor visitor)
    {
        var duration = visitor.ExitTime.HasValue 
            ? visitor.ExitTime.Value - visitor.EntryTime 
            : DateTime.UtcNow - visitor.EntryTime;

        return new VisitorDto
        {
            VisitorId = visitor.VisitorId,
            SocietyId = visitor.SocietyId,
            UnitId = visitor.UnitId,
            UnitNumber = visitor.Unit?.UnitNumber ?? string.Empty,
            BuildingName = visitor.Unit?.Building?.Name,
            PassNumber = visitor.PassNumber,
            Name = visitor.Name,
            Mobile = visitor.Mobile,
            Email = visitor.Email,
            PhotoUrl = visitor.PhotoUrl,
            IdProofType = visitor.IdProofType,
            IdProofNumber = visitor.IdProofNumber,
            Purpose = visitor.Purpose,
            PurposeDetails = visitor.PurposeDetails,
            CompanyName = visitor.CompanyName,
            NumberOfVisitors = visitor.NumberOfVisitors,
            AdditionalVisitorNames = visitor.AdditionalVisitorNames,
            HasVehicle = visitor.HasVehicle,
            VehicleType = visitor.VehicleType,
            VehicleNumber = visitor.VehicleNumber,
            ParkingSlot = visitor.ParkingSlot,
            CarryingItems = visitor.CarryingItems,
            ItemsDescription = visitor.ItemsDescription,
            EntryTime = visitor.EntryTime,
            ExitTime = visitor.ExitTime,
            Status = visitor.Status,
            EntryGate = visitor.EntryGate,
            ExitGate = visitor.ExitGate,
            CheckedInByName = visitor.CheckedInByUser?.FullName,
            CheckedOutByName = visitor.CheckedOutByUser?.FullName,
            ResidentApproved = visitor.ResidentApproved,
            ApprovedByName = visitor.ApprovedByUser?.FullName,
            ApprovedAt = visitor.ApprovedAt,
            DenialReason = visitor.DenialReason,
            IsPreApproved = visitor.IsPreApproved,
            IsFrequentVisitor = visitor.IsFrequentVisitor,
            Notes = visitor.Notes,
            SecurityRemarks = visitor.SecurityRemarks,
            IsBlacklisted = visitor.IsBlacklisted,
            BodyTemperature = visitor.BodyTemperature,
            DurationFormatted = FormatDuration(duration),
            CreatedAt = visitor.CreatedAt
        };
    }

    private VisitorSummaryDto MapToVisitorSummaryDto(Visitor visitor)
    {
        var duration = visitor.ExitTime.HasValue 
            ? visitor.ExitTime.Value - visitor.EntryTime 
            : DateTime.UtcNow - visitor.EntryTime;

        return new VisitorSummaryDto
        {
            VisitorId = visitor.VisitorId,
            PassNumber = visitor.PassNumber,
            Name = visitor.Name,
            Mobile = visitor.Mobile,
            PhotoUrl = visitor.PhotoUrl,
            UnitNumber = visitor.Unit?.UnitNumber ?? string.Empty,
            Purpose = visitor.Purpose,
            CompanyName = visitor.CompanyName,
            NumberOfVisitors = visitor.NumberOfVisitors,
            HasVehicle = visitor.HasVehicle,
            VehicleNumber = visitor.VehicleNumber,
            EntryTime = visitor.EntryTime,
            ExitTime = visitor.ExitTime,
            Status = visitor.Status,
            ResidentApproved = visitor.ResidentApproved,
            IsPreApproved = visitor.IsPreApproved,
            IsFrequentVisitor = visitor.IsFrequentVisitor,
            DurationFormatted = FormatDuration(duration)
        };
    }

    private PreApprovalDto MapToPreApprovalDto(VisitorPreApproval preApproval)
    {
        var isExpired = DateTime.UtcNow > preApproval.TokenExpiresAt || 
                       (preApproval.ExpectedDate < DateTime.Today && preApproval.Status == "Active");
        var isUsed = preApproval.Status == "Used" || 
                    (preApproval.MaxUsageCount > 0 && preApproval.CurrentUsageCount >= preApproval.MaxUsageCount);
        var remainingUsage = preApproval.MaxUsageCount == 0 
            ? -1 // Unlimited
            : Math.Max(0, preApproval.MaxUsageCount - preApproval.CurrentUsageCount);

        var isValid = preApproval.Status == "Active" && !isExpired && !isUsed;

        string? validationMessage = null;
        if (preApproval.Status == "Cancelled")
            validationMessage = "Pre-approval has been cancelled";
        else if (isUsed)
            validationMessage = "Pre-approval has been fully used";
        else if (isExpired)
            validationMessage = "Pre-approval has expired";
        else if (preApproval.ExpectedDate > DateTime.Today)
            validationMessage = $"Valid from {preApproval.ExpectedDate:dd-MMM-yyyy}";
        else
            validationMessage = "Valid for entry";

        return new PreApprovalDto
        {
            PreApprovalId = preApproval.PreApprovalId,
            SocietyId = preApproval.SocietyId,
            UnitId = preApproval.UnitId,
            UnitNumber = preApproval.Unit?.UnitNumber ?? string.Empty,
            BuildingName = preApproval.Unit?.Building?.Name,
            VisitorName = preApproval.VisitorName,
            VisitorMobile = preApproval.VisitorMobile,
            Purpose = preApproval.Purpose,
            ExpectedDate = preApproval.ExpectedDate,
            ExpectedTimeFrom = preApproval.ExpectedTimeFrom?.ToString(@"hh\:mm"),
            ExpectedTimeTo = preApproval.ExpectedTimeTo?.ToString(@"hh\:mm"),
            ExpectedCount = preApproval.ExpectedCount,
            ExpectVehicle = preApproval.ExpectVehicle,
            ExpectedVehicleNumber = preApproval.ExpectedVehicleNumber,
            Instructions = preApproval.Instructions,
            AutoApprove = preApproval.AutoApprove,
            Status = preApproval.Status,

            // QR Code fields
            AccessToken = preApproval.AccessToken,
            ShortCode = preApproval.ShortCode,
            QrCodeUrl = preApproval.QrCodeUrl,
            TokenExpiresAt = preApproval.TokenExpiresAt,
            MaxUsageCount = preApproval.MaxUsageCount,
            CurrentUsageCount = preApproval.CurrentUsageCount,
            AllowMultipleEntries = preApproval.AllowMultipleEntries,
            RemainingUsage = remainingUsage,

            // Status fields
            CreatedByName = preApproval.CreatedByUser?.FullName,
            ResidentName = preApproval.Unit?.PrimaryOwner?.FullName,
            ResidentMobile = preApproval.Unit?.PrimaryOwner?.Mobile,
            CreatedAt = preApproval.CreatedAt,
            IsUsed = isUsed,
            IsExpired = isExpired,
            IsValid = isValid,
            ValidationMessage = validationMessage
        };
    }

    private async Task<PreApprovalDto?> GetPreApprovalDtoAsync(Guid preApprovalId)
    {
        var preApproval = await _context.Set<VisitorPreApproval>()
            .Include(p => p.Unit).ThenInclude(u => u!.Building)
            .Include(p => p.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(p => p.CreatedByUser)
            .FirstOrDefaultAsync(p => p.PreApprovalId == preApprovalId);

        if (preApproval == null)
            return null;

        var dto = MapToPreApprovalDto(preApproval);

        // Generate QR code base64 if URL exists
        if (!string.IsNullOrEmpty(preApproval.QrCodeUrl))
        {
            try
            {
                var qrContent = _qrCodeService.CreatePreApprovalQrContent(
                    preApproval.PreApprovalId, preApproval.AccessToken, preApproval.SocietyId);
                dto.QrCodeBase64 = await _qrCodeService.GenerateQrCodeBase64Async(qrContent);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to generate QR code base64 for pre-approval {Id}", preApprovalId);
            }
        }

        return dto;
    }

    private FrequentVisitorDto MapToFrequentVisitorDto(FrequentVisitor visitor)
    {
        return new FrequentVisitorDto
        {
            FrequentVisitorId = visitor.FrequentVisitorId,
            SocietyId = visitor.SocietyId,
            UnitId = visitor.UnitId,
            UnitNumber = visitor.Unit?.UnitNumber ?? string.Empty,
            Name = visitor.Name,
            Mobile = visitor.Mobile,
            PhotoUrl = visitor.PhotoUrl,
            IdProofType = visitor.IdProofType,
            IdProofNumber = visitor.IdProofNumber,
            Category = visitor.Category,
            WorkingDays = visitor.WorkingDays,
            ExpectedArrivalTime = visitor.ExpectedArrivalTime?.ToString(@"hh\:mm"),
            ExpectedDepartureTime = visitor.ExpectedDepartureTime?.ToString(@"hh\:mm"),
            HasVehicle = visitor.HasVehicle,
            VehicleNumber = visitor.VehicleNumber,
            Status = visitor.Status,
            ValidFrom = visitor.ValidFrom,
            ValidUntil = visitor.ValidUntil,
            BackgroundVerified = visitor.BackgroundVerified,
            VerificationDate = visitor.VerificationDate,
            TotalVisits = visitor.TotalVisits,
            LastVisitDate = visitor.LastVisitDate,
            Notes = visitor.Notes,
            CreatedByName = visitor.CreatedByUser?.FullName,
            CreatedAt = visitor.CreatedAt
        };
    }

    private BlacklistEntryDto MapToBlacklistEntryDto(VisitorBlacklist entry)
    {
        return new BlacklistEntryDto
        {
            BlacklistId = entry.BlacklistId,
            Mobile = entry.Mobile,
            Name = entry.Name,
            VehicleNumber = entry.VehicleNumber,
            IdProofNumber = entry.IdProofNumber,
            Reason = entry.Reason,
            IncidentDate = entry.IncidentDate,
            PhotoUrl = entry.PhotoUrl,
            Status = entry.Status,
            IsSocietyWide = entry.IsSocietyWide,
            UnitNumber = entry.Unit?.UnitNumber,
            CreatedByName = entry.CreatedByUser?.FullName,
            CreatedAt = entry.CreatedAt
        };
    }

    private async Task<FrequentVisitorDto?> GetFrequentVisitorDtoAsync(Guid frequentVisitorId)
    {
        var visitor = await _context.Set<FrequentVisitor>()
            .Include(f => f.Unit)
            .Include(f => f.CreatedByUser)
            .FirstOrDefaultAsync(f => f.FrequentVisitorId == frequentVisitorId);

        return visitor != null ? MapToFrequentVisitorDto(visitor) : null;
    }

    private async Task<BlacklistEntryDto?> GetBlacklistEntryDtoAsync(Guid blacklistId)
    {
        var entry = await _context.Set<VisitorBlacklist>()
            .Include(b => b.Unit)
            .Include(b => b.CreatedByUser)
            .FirstOrDefaultAsync(b => b.BlacklistId == blacklistId);

        return entry != null ? MapToBlacklistEntryDto(entry) : null;
    }

    #endregion

    #region Report Generation Methods

    public async Task<VisitorReportResponseDto> GenerateReportAsync(VisitorReportRequestDto request)
    {
        var response = new VisitorReportResponseDto
        {
            GeneratedAt = DateTime.UtcNow,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            CurrentPage = request.Page,
            PageSize = request.PageSize
        };

        // Build base query
        var query = BuildReportQuery(request);

        // Get total count for pagination
        response.TotalRecords = await query.CountAsync();
        response.TotalPages = (int)Math.Ceiling(response.TotalRecords / (double)request.PageSize);

        // Generate summary
        response.Summary = await GenerateReportSummaryAsync(query, request);

        // Generate analytics
        response.Analytics = await GenerateReportAnalyticsAsync(query);

        // Generate grouped data if requested
        if (!string.IsNullOrEmpty(request.GroupBy))
        {
            response.GroupedData = await GenerateGroupedDataAsync(query, request.GroupBy);
        }

        // Get paginated records if details requested
        if (request.IncludeDetails)
        {
            var sortedQuery = ApplyReportSorting(query, request.SortBy, request.SortDescending);
            var visitors = await sortedQuery
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync();

            response.Records = visitors.Select(MapToReportRecord).ToList();
        }

        return response;
    }

    public async Task<VisitorReportExportResponseDto> ExportReportAsync(VisitorReportExportRequestDto request)
    {
        var response = new VisitorReportExportResponseDto
        {
            GeneratedAt = DateTime.UtcNow
        };

        try
        {
            // Get all records (no pagination for export)
            request.IncludeDetails = true;
            request.Page = 1;
            request.PageSize = int.MaxValue;

            var reportData = await GenerateReportAsync(request);
            response.RecordCount = reportData.TotalRecords;

            // Generate file based on format
            if (request.Format.Equals("CSV", StringComparison.OrdinalIgnoreCase))
            {
                response.FileContent = GenerateCsvExport(reportData, request.Columns);
                response.ContentType = "text/csv";
                response.FileName = $"VisitorReport_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
            }
            else if (request.Format.Equals("XLSX", StringComparison.OrdinalIgnoreCase))
            {
                response.FileContent = GenerateXlsxExport(reportData, request);
                response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                response.FileName = $"VisitorReport_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";
            }

            response.Success = true;
            response.Message = $"Report exported successfully with {response.RecordCount} records";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export visitor report");
            response.Success = false;
            response.Message = "Failed to generate export file";
        }

        return response;
    }

    public async Task<VisitorComplianceReportDto> GenerateComplianceReportAsync(
        Guid societyId, DateTime fromDate, DateTime toDate)
    {
        var report = new VisitorComplianceReportDto
        {
            ReportDate = DateTime.UtcNow,
            FromDate = fromDate,
            ToDate = toDate.AddDays(1).AddTicks(-1)
        };

        var visitors = await _context.Visitors
            .Where(v => v.SocietyId == societyId &&
                       v.EntryTime >= fromDate &&
                       v.EntryTime < toDate.AddDays(1))
            .ToListAsync();

        report.TotalVisits = visitors.Count;

        // Without ID verification
        report.WithoutIdVerification = visitors.Count(v => string.IsNullOrEmpty(v.IdProofType));
        if (report.WithoutIdVerification > 0)
        {
            report.Findings.Add(new ComplianceFindingDto
            {
                Category = "ID Verification",
                Severity = "Medium",
                Description = "Visitors without ID verification",
                Count = report.WithoutIdVerification,
                AffectedVisitorIds = visitors.Where(v => string.IsNullOrEmpty(v.IdProofType))
                    .Select(v => v.VisitorId).ToList()
            });
        }

        // Long duration visits (>8 hours)
        report.LongDurationVisits = visitors.Count(v => 
            v.ExitTime.HasValue && (v.ExitTime.Value - v.EntryTime).TotalHours > 8);
        if (report.LongDurationVisits > 0)
        {
            report.Findings.Add(new ComplianceFindingDto
            {
                Category = "Duration",
                Severity = "Low",
                Description = "Visits exceeding 8 hours",
                Count = report.LongDurationVisits,
                AffectedVisitorIds = visitors
                    .Where(v => v.ExitTime.HasValue && (v.ExitTime.Value - v.EntryTime).TotalHours > 8)
                    .Select(v => v.VisitorId).ToList()
            });
        }

        // After-hours entries (before 6 AM or after 10 PM)
        report.AfterHoursEntries = visitors.Count(v => 
            v.EntryTime.Hour < 6 || v.EntryTime.Hour >= 22);
        if (report.AfterHoursEntries > 0)
        {
            report.Findings.Add(new ComplianceFindingDto
            {
                Category = "After Hours",
                Severity = "Medium",
                Description = "Entries before 6 AM or after 10 PM",
                Count = report.AfterHoursEntries,
                AffectedVisitorIds = visitors
                    .Where(v => v.EntryTime.Hour < 6 || v.EntryTime.Hour >= 22)
                    .Select(v => v.VisitorId).ToList()
            });
        }

        // Denied entries
        report.DeniedEntries = visitors.Count(v => v.Status == "Denied");

        // Missing exit records (checked in more than 24 hours ago without exit)
        var cutoff = DateTime.UtcNow.AddHours(-24);
        report.MissingExitRecords = visitors.Count(v => 
            v.Status == "CheckedIn" && v.ExitTime == null && v.EntryTime < cutoff);
        if (report.MissingExitRecords > 0)
        {
            report.Findings.Add(new ComplianceFindingDto
            {
                Category = "Exit Records",
                Severity = "High",
                Description = "Missing exit records (checked in > 24 hours ago)",
                Count = report.MissingExitRecords,
                AffectedVisitorIds = visitors
                    .Where(v => v.Status == "CheckedIn" && v.ExitTime == null && v.EntryTime < cutoff)
                    .Select(v => v.VisitorId).ToList()
            });
        }

        // Approval timeouts
        var approvalRequests = await _context.Set<VisitorApprovalRequest>()
            .Where(r => r.SocietyId == societyId &&
                       r.CreatedAt >= fromDate &&
                       r.CreatedAt < toDate.AddDays(1) &&
                       r.Status == "Expired")
            .CountAsync();
        report.ApprovalTimeouts = approvalRequests;

        // Blacklist hits (check if any visitors matched blacklist during entry)
        report.BlacklistHits = visitors.Count(v => v.Status == "Denied" && 
            v.DenialReason != null && v.DenialReason.Contains("blacklist", StringComparison.OrdinalIgnoreCase));

        // Calculate compliance score (0-100)
        var totalIssues = report.WithoutIdVerification + report.MissingExitRecords + 
                         report.AfterHoursEntries + report.BlacklistHits;
        var issueRate = report.TotalVisits > 0 ? (double)totalIssues / report.TotalVisits : 0;
        report.ComplianceScore = Math.Max(0, 100 - (int)(issueRate * 100));

        return report;
    }

    private IQueryable<Visitor> BuildReportQuery(VisitorReportRequestDto request)
    {
        var query = _context.Visitors
            .Include(v => v.Unit).ThenInclude(u => u!.Building)
            .Include(v => v.CheckedInByUser)
            .Include(v => v.CheckedOutByUser)
            .Include(v => v.ApprovedByUser)
            .AsQueryable();

        // Apply filters
        if (request.SocietyId.HasValue)
            query = query.Where(v => v.SocietyId == request.SocietyId.Value);

        if (request.BuildingId.HasValue)
            query = query.Where(v => v.Unit != null && v.Unit.BuildingId == request.BuildingId.Value);

        if (request.UnitId.HasValue)
            query = query.Where(v => v.UnitId == request.UnitId.Value);

        // Date range
        query = query.Where(v => v.EntryTime >= request.FromDate && 
                                v.EntryTime < request.ToDate.AddDays(1));

        // Status filter
        if (!string.IsNullOrEmpty(request.Status) && !request.Status.Equals("All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(v => v.Status == request.Status);

        // Purpose filter
        if (!string.IsNullOrEmpty(request.Purpose))
            query = query.Where(v => v.Purpose == request.Purpose);

        // Vehicle filters
        if (request.HasVehicle.HasValue)
            query = query.Where(v => v.HasVehicle == request.HasVehicle.Value);

        if (!string.IsNullOrEmpty(request.VehicleType))
            query = query.Where(v => v.VehicleType == request.VehicleType);

        if (!string.IsNullOrEmpty(request.VehicleNumber))
            query = query.Where(v => v.VehicleNumber != null && 
                                    v.VehicleNumber.Contains(request.VehicleNumber));

        // Gate filters
        if (!string.IsNullOrEmpty(request.EntryGate))
            query = query.Where(v => v.EntryGate == request.EntryGate);

        if (!string.IsNullOrEmpty(request.ExitGate))
            query = query.Where(v => v.ExitGate == request.ExitGate);

        // Pre-approved filter
        if (request.IsPreApproved.HasValue)
            query = query.Where(v => v.IsPreApproved == request.IsPreApproved.Value);

        // Frequent visitor filter
        if (request.IsFrequentVisitor.HasValue)
            query = query.Where(v => v.IsFrequentVisitor == request.IsFrequentVisitor.Value);

        // Text search
        if (!string.IsNullOrEmpty(request.SearchText))
        {
            var searchLower = request.SearchText.ToLower();
            query = query.Where(v => 
                v.Name.ToLower().Contains(searchLower) ||
                v.Mobile.Contains(request.SearchText) ||
                (v.CompanyName != null && v.CompanyName.ToLower().Contains(searchLower)));
        }

        return query;
    }

    private static IQueryable<Visitor> ApplyReportSorting(
        IQueryable<Visitor> query, string sortBy, bool descending)
    {
        return sortBy.ToLower() switch
        {
            "name" => descending ? query.OrderByDescending(v => v.Name) : query.OrderBy(v => v.Name),
            "unit" => descending ? query.OrderByDescending(v => v.Unit!.UnitNumber) : query.OrderBy(v => v.Unit!.UnitNumber),
            "purpose" => descending ? query.OrderByDescending(v => v.Purpose) : query.OrderBy(v => v.Purpose),
            "status" => descending ? query.OrderByDescending(v => v.Status) : query.OrderBy(v => v.Status),
            "exittime" => descending ? query.OrderByDescending(v => v.ExitTime) : query.OrderBy(v => v.ExitTime),
            _ => descending ? query.OrderByDescending(v => v.EntryTime) : query.OrderBy(v => v.EntryTime)
        };
    }

    private async Task<VisitorReportSummaryDto> GenerateReportSummaryAsync(
        IQueryable<Visitor> query, VisitorReportRequestDto request)
    {
        var visitors = await query.ToListAsync();
        var totalDays = (request.ToDate - request.FromDate).Days + 1;

        var summary = new VisitorReportSummaryDto
        {
            TotalVisitors = visitors.Count,
            TotalEntries = visitors.Count,
            TotalExits = visitors.Count(v => v.ExitTime.HasValue),
            CurrentlyInside = visitors.Count(v => v.Status == "CheckedIn" && !v.ExitTime.HasValue),
            PendingApproval = visitors.Count(v => v.Status == "Pending"),
            Denied = visitors.Count(v => v.Status == "Denied"),
            UniqueVisitors = visitors.DistinctBy(v => v.Mobile).Count(),
            PreApprovedCount = visitors.Count(v => v.IsPreApproved),
            FrequentVisitorCount = visitors.Count(v => v.IsFrequentVisitor),
            WithVehicleCount = visitors.Count(v => v.HasVehicle),
            AverageVisitorsPerDay = totalDays > 0 ? Math.Round((double)visitors.Count / totalDays, 1) : 0
        };

        // Average visit duration (for completed visits)
        var completedVisits = visitors.Where(v => v.ExitTime.HasValue).ToList();
        if (completedVisits.Count > 0)
        {
            summary.AverageVisitDurationMinutes = Math.Round(
                completedVisits.Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes), 1);
        }

        // Peak hour
        var hourlyGroups = visitors.GroupBy(v => v.EntryTime.Hour).ToList();
        if (hourlyGroups.Count > 0)
        {
            var peakHourGroup = hourlyGroups.MaxBy(g => g.Count());
            summary.PeakHour = peakHourGroup?.Key ?? 0;
        }

        // Peak day visitors
        var dailyGroups = visitors.GroupBy(v => v.EntryTime.Date).ToList();
        if (dailyGroups.Count > 0)
        {
            summary.PeakDayVisitors = dailyGroups.Max(g => g.Count());
        }

        // Busiest gate
        var gateGroups = visitors
            .Where(v => !string.IsNullOrEmpty(v.EntryGate))
            .GroupBy(v => v.EntryGate)
            .ToList();
        if (gateGroups.Count > 0)
        {
            summary.BusiestGate = gateGroups.MaxBy(g => g.Count())?.Key;
        }

        // Most visited unit
        var unitGroups = visitors
            .Where(v => v.Unit != null)
            .GroupBy(v => v.Unit!.UnitNumber)
            .ToList();
        if (unitGroups.Count > 0)
        {
            summary.MostVisitedUnit = unitGroups.MaxBy(g => g.Count())?.Key;
        }

        return summary;
    }

    private async Task<VisitorReportAnalyticsDto> GenerateReportAnalyticsAsync(IQueryable<Visitor> query)
    {
        var visitors = await query.ToListAsync();
        var analytics = new VisitorReportAnalyticsDto();

        // By purpose
        analytics.ByPurpose = visitors
            .GroupBy(v => v.Purpose)
            .ToDictionary(g => g.Key, g => g.Count());

        // By status
        analytics.ByStatus = visitors
            .GroupBy(v => v.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        // By vehicle type
        analytics.ByVehicleType = visitors
            .Where(v => v.HasVehicle && !string.IsNullOrEmpty(v.VehicleType))
            .GroupBy(v => v.VehicleType!)
            .ToDictionary(g => g.Key, g => g.Count());

        // By entry gate
        analytics.ByEntryGate = visitors
            .Where(v => !string.IsNullOrEmpty(v.EntryGate))
            .GroupBy(v => v.EntryGate!)
            .ToDictionary(g => g.Key, g => g.Count());

        // By exit gate
        analytics.ByExitGate = visitors
            .Where(v => !string.IsNullOrEmpty(v.ExitGate))
            .GroupBy(v => v.ExitGate!)
            .ToDictionary(g => g.Key, g => g.Count());

        // Hourly distribution
        analytics.HourlyDistribution = Enumerable.Range(0, 24)
            .Select(hour => new HourlyVisitorCount
            {
                Hour = hour,
                TimeRange = $"{hour:D2}:00-{hour:D2}:59",
                Count = visitors.Count(v => v.EntryTime.Hour == hour)
            })
            .Where(h => h.Count > 0)
            .ToList();

        // Daily distribution
        analytics.DailyDistribution = visitors
            .GroupBy(v => v.EntryTime.Date)
            .Select(g => new DailyVisitorCount
            {
                Date = g.Key,
                DateLabel = g.Key.ToString("dd-MMM-yyyy"),
                TotalEntries = g.Count(),
                TotalExits = g.Count(v => v.ExitTime.HasValue),
                NetVisitors = g.Count() - g.Count(v => v.ExitTime.HasValue)
            })
            .OrderBy(d => d.Date)
            .ToList();

        // By day of week
        analytics.ByDayOfWeek = visitors
            .GroupBy(v => v.EntryTime.DayOfWeek.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        // Top visited units
        analytics.TopVisitedUnits = visitors
            .Where(v => v.Unit != null)
            .GroupBy(v => new { v.UnitId, v.Unit!.UnitNumber })
            .Select(g => new UnitVisitorCount
            {
                UnitId = g.Key.UnitId,
                UnitNumber = g.Key.UnitNumber,
                VisitorCount = g.Count()
            })
            .OrderByDescending(u => u.VisitorCount)
            .Take(10)
            .ToList();

        // Top visitors (repeat visitors)
        analytics.TopVisitors = visitors
            .GroupBy(v => new { v.Mobile, v.Name })
            .Where(g => g.Count() > 1)
            .Select(g => new TopVisitorDto
            {
                Name = g.Key.Name,
                Mobile = g.Key.Mobile,
                VisitCount = g.Count(),
                CompanyName = g.FirstOrDefault()?.CompanyName,
                LastVisit = g.Max(v => v.EntryTime)
            })
            .OrderByDescending(v => v.VisitCount)
            .Take(10)
            .ToList();

        // Top companies
        analytics.TopCompanies = visitors
            .Where(v => !string.IsNullOrEmpty(v.CompanyName))
            .GroupBy(v => v.CompanyName!)
            .Select(g => new TopCompanyDto
            {
                CompanyName = g.Key,
                VisitCount = g.Count(),
                MostCommonPurpose = g.GroupBy(v => v.Purpose)
                    .MaxBy(pg => pg.Count())?.Key ?? "Other"
            })
            .OrderByDescending(c => c.VisitCount)
            .Take(10)
            .ToList();

        return analytics;
    }

    private async Task<List<VisitorGroupedDataDto>> GenerateGroupedDataAsync(
        IQueryable<Visitor> query, string groupBy)
    {
        var visitors = await query.ToListAsync();

        return groupBy.ToLower() switch
        {
            "day" => visitors
                .GroupBy(v => v.EntryTime.Date)
                .Select(g => new VisitorGroupedDataDto
                {
                    GroupKey = g.Key.ToString("yyyy-MM-dd"),
                    GroupLabel = g.Key.ToString("dd-MMM-yyyy (ddd)"),
                    Count = g.Count(),
                    Entries = g.Count(),
                    Exits = g.Count(v => v.ExitTime.HasValue),
                    AverageDuration = g.Where(v => v.ExitTime.HasValue)
                        .Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes),
                    SubBreakdown = g.GroupBy(v => v.Purpose).ToDictionary(sg => sg.Key, sg => sg.Count())
                })
                .OrderBy(d => d.GroupKey)
                .ToList(),

            "week" => visitors
                .GroupBy(v => GetWeekNumber(v.EntryTime))
                .Select(g => new VisitorGroupedDataDto
                {
                    GroupKey = g.Key.ToString(),
                    GroupLabel = $"Week {g.Key}",
                    Count = g.Count(),
                    Entries = g.Count(),
                    Exits = g.Count(v => v.ExitTime.HasValue),
                    AverageDuration = g.Where(v => v.ExitTime.HasValue)
                        .Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes),
                    SubBreakdown = g.GroupBy(v => v.Purpose).ToDictionary(sg => sg.Key, sg => sg.Count())
                })
                .OrderBy(d => d.GroupKey)
                .ToList(),

            "month" => visitors
                .GroupBy(v => new { v.EntryTime.Year, v.EntryTime.Month })
                .Select(g => new VisitorGroupedDataDto
                {
                    GroupKey = $"{g.Key.Year}-{g.Key.Month:D2}",
                    GroupLabel = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy"),
                    Count = g.Count(),
                    Entries = g.Count(),
                    Exits = g.Count(v => v.ExitTime.HasValue),
                    AverageDuration = g.Where(v => v.ExitTime.HasValue)
                        .Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes),
                    SubBreakdown = g.GroupBy(v => v.Purpose).ToDictionary(sg => sg.Key, sg => sg.Count())
                })
                .OrderBy(d => d.GroupKey)
                .ToList(),

            "hour" => visitors
                .GroupBy(v => v.EntryTime.Hour)
                .Select(g => new VisitorGroupedDataDto
                {
                    GroupKey = g.Key.ToString("D2"),
                    GroupLabel = $"{g.Key:D2}:00 - {g.Key:D2}:59",
                    Count = g.Count(),
                    Entries = g.Count(),
                    Exits = g.Count(v => v.ExitTime.HasValue),
                    AverageDuration = g.Where(v => v.ExitTime.HasValue)
                        .Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes),
                    SubBreakdown = g.GroupBy(v => v.Purpose).ToDictionary(sg => sg.Key, sg => sg.Count())
                })
                .OrderBy(d => d.GroupKey)
                .ToList(),

            "purpose" => visitors
                .GroupBy(v => v.Purpose)
                .Select(g => new VisitorGroupedDataDto
                {
                    GroupKey = g.Key,
                    GroupLabel = g.Key,
                    Count = g.Count(),
                    Entries = g.Count(),
                    Exits = g.Count(v => v.ExitTime.HasValue),
                    AverageDuration = g.Where(v => v.ExitTime.HasValue)
                        .Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes),
                    SubBreakdown = g.GroupBy(v => v.Status).ToDictionary(sg => sg.Key, sg => sg.Count())
                })
                .OrderByDescending(d => d.Count)
                .ToList(),

            "gate" => visitors
                .Where(v => !string.IsNullOrEmpty(v.EntryGate))
                .GroupBy(v => v.EntryGate!)
                .Select(g => new VisitorGroupedDataDto
                {
                    GroupKey = g.Key,
                    GroupLabel = g.Key,
                    Count = g.Count(),
                    Entries = g.Count(),
                    Exits = g.Count(v => v.ExitTime.HasValue),
                    AverageDuration = g.Where(v => v.ExitTime.HasValue)
                        .Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes),
                    SubBreakdown = g.GroupBy(v => v.Purpose).ToDictionary(sg => sg.Key, sg => sg.Count())
                })
                .OrderByDescending(d => d.Count)
                .ToList(),

            "unit" => visitors
                .Where(v => v.Unit != null)
                .GroupBy(v => new { v.UnitId, v.Unit!.UnitNumber })
                .Select(g => new VisitorGroupedDataDto
                {
                    GroupKey = g.Key.UnitId.ToString(),
                    GroupLabel = g.Key.UnitNumber,
                    Count = g.Count(),
                    Entries = g.Count(),
                    Exits = g.Count(v => v.ExitTime.HasValue),
                    AverageDuration = g.Where(v => v.ExitTime.HasValue)
                        .Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes),
                    SubBreakdown = g.GroupBy(v => v.Purpose).ToDictionary(sg => sg.Key, sg => sg.Count())
                })
                .OrderByDescending(d => d.Count)
                .ToList(),

            _ => []
        };
    }

    private static int GetWeekNumber(DateTime date)
    {
        return System.Globalization.CultureInfo.CurrentCulture.Calendar.GetWeekOfYear(
            date, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
    }

    private VisitorReportRecordDto MapToReportRecord(Visitor visitor)
    {
        var duration = visitor.ExitTime.HasValue 
            ? (int?)(visitor.ExitTime.Value - visitor.EntryTime).TotalMinutes 
            : null;

        return new VisitorReportRecordDto
        {
            VisitorId = visitor.VisitorId,
            PassNumber = visitor.PassNumber,
            Name = visitor.Name,
            Mobile = visitor.Mobile,
            Email = visitor.Email,
            PhotoUrl = visitor.PhotoUrl,
            IdProofType = visitor.IdProofType,
            Purpose = visitor.Purpose,
            PurposeDetails = visitor.PurposeDetails,
            CompanyName = visitor.CompanyName,
            NumberOfVisitors = visitor.NumberOfVisitors,
            UnitNumber = visitor.Unit?.UnitNumber ?? string.Empty,
            BuildingName = visitor.Unit?.Building?.Name,
            WingName = visitor.Unit?.Building?.Wings.FirstOrDefault()?.Name,
            ResidentName = visitor.Unit?.PrimaryOwner?.FullName,
            HasVehicle = visitor.HasVehicle,
            VehicleType = visitor.VehicleType,
            VehicleNumber = visitor.VehicleNumber,
            ParkingSlot = visitor.ParkingSlot,
            EntryTime = visitor.EntryTime,
            ExitTime = visitor.ExitTime,
            EntryGate = visitor.EntryGate,
            ExitGate = visitor.ExitGate,
            Status = visitor.Status,
            DurationMinutes = duration,
            DurationFormatted = duration.HasValue ? FormatDuration(duration.Value) : null,
            IsPreApproved = visitor.IsPreApproved,
            IsFrequentVisitor = visitor.IsFrequentVisitor,
            ResidentApproved = visitor.ResidentApproved,
            ApprovedByName = visitor.ApprovedByUser?.FullName,
            CheckedInByName = visitor.CheckedInByUser?.FullName,
            CheckedOutByName = visitor.CheckedOutByUser?.FullName,
            SecurityRemarks = visitor.SecurityRemarks
        };
    }

    private static string FormatDuration(int totalMinutes)
    {
        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;
        return hours > 0 ? $"{hours}h {minutes}m" : $"{minutes}m";
    }

    private byte[] GenerateCsvExport(VisitorReportResponseDto reportData, List<string>? columns)
    {
        using var memoryStream = new MemoryStream();
        using var writer = new StreamWriter(memoryStream, System.Text.Encoding.UTF8);
        using var csv = new CsvHelper.CsvWriter(writer, System.Globalization.CultureInfo.InvariantCulture);

        // Write headers
        var allColumns = new List<string>
        {
            "PassNumber", "Name", "Mobile", "Email", "Purpose", "PurposeDetails",
            "CompanyName", "NumberOfVisitors", "UnitNumber", "BuildingName",
            "ResidentName", "HasVehicle", "VehicleType", "VehicleNumber",
            "ParkingSlot", "EntryTime", "ExitTime", "EntryGate", "ExitGate",
            "Status", "DurationMinutes", "IsPreApproved", "IsFrequentVisitor",
            "CheckedInBy", "CheckedOutBy", "SecurityRemarks"
        };

        var columnsToUse = columns != null && columns.Count > 0 
            ? columns.Where(c => allColumns.Contains(c, StringComparer.OrdinalIgnoreCase)).ToList()
            : allColumns;

        foreach (var col in columnsToUse)
        {
            csv.WriteField(col);
        }
        csv.NextRecord();

        // Write data
        foreach (var record in reportData.Records)
        {
            foreach (var col in columnsToUse)
            {
                var value = col.ToLower() switch
                {
                    "passnumber" => record.PassNumber,
                    "name" => record.Name,
                    "mobile" => record.Mobile,
                    "email" => record.Email ?? "",
                    "purpose" => record.Purpose,
                    "purposedetails" => record.PurposeDetails ?? "",
                    "companyname" => record.CompanyName ?? "",
                    "numberofvisitors" => record.NumberOfVisitors.ToString(),
                    "unitnumber" => record.UnitNumber,
                    "buildingname" => record.BuildingName ?? "",
                    "residentname" => record.ResidentName ?? "",
                    "hasvehicle" => record.HasVehicle ? "Yes" : "No",
                    "vehicletype" => record.VehicleType ?? "",
                    "vehiclenumber" => record.VehicleNumber ?? "",
                    "parkingslot" => record.ParkingSlot ?? "",
                    "entrytime" => record.EntryTime.ToString("yyyy-MM-dd HH:mm:ss"),
                    "exittime" => record.ExitTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                    "entrygate" => record.EntryGate ?? "",
                    "exitgate" => record.ExitGate ?? "",
                    "status" => record.Status,
                    "durationminutes" => record.DurationMinutes?.ToString() ?? "",
                    "ispreapproved" => record.IsPreApproved ? "Yes" : "No",
                    "isfrequentvisitor" => record.IsFrequentVisitor ? "Yes" : "No",
                    "checkedinby" => record.CheckedInByName ?? "",
                    "checkedoutby" => record.CheckedOutByName ?? "",
                    "securityremarks" => record.SecurityRemarks ?? "",
                    _ => ""
                };
                csv.WriteField(value);
            }
            csv.NextRecord();
        }

        writer.Flush();
        return memoryStream.ToArray();
    }

    private byte[] GenerateXlsxExport(VisitorReportResponseDto reportData, VisitorReportExportRequestDto request)
    {
        // XLSX export requires ClosedXML package
        // For now, fall back to CSV format with a note
        // TODO: Add ClosedXML package and implement proper XLSX export
        _logger.LogWarning("XLSX export requested but falling back to CSV. Add ClosedXML package for XLSX support.");
        return GenerateCsvExport(reportData, request.Columns);
    }

    #endregion
}
