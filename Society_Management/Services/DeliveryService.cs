using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Delivery;
using Society_Management.Models.Entities;
using System.Text.Json;

namespace Society_Management.Services;

/// <summary>
/// Interface for parcel/delivery management service
/// </summary>
public interface IDeliveryService
{
    // Delivery Entry/Exit
    Task<DeliveryEntryResponseDto> LogDeliveryEntryAsync(Guid societyId, DeliveryEntryDto dto, Guid securityUserId);
    Task<DeliveryExitResponseDto> LogDeliveryExitAsync(Guid deliveryId, DeliveryExitDto dto, Guid securityUserId);
    Task<DeliveryDto?> GetDeliveryAsync(Guid deliveryId);
    Task<DeliverySearchResultDto> SearchDeliveriesAsync(DeliverySearchDto searchDto);

    // Collection
    Task<DeliveryCollectionResponseDto> MarkAsCollectedAsync(Guid deliveryId, DeliveryCollectionDto dto, Guid userId);
    Task<DeliveryStorageResponseDto> StoreAtSecurityAsync(Guid deliveryId, DeliveryStorageDto dto, Guid securityUserId);

    // Pre-approvals
    Task<DeliveryPreApprovalDto?> CreatePreApprovalAsync(Guid unitId, CreateDeliveryPreApprovalDto dto, Guid userId);
    Task<DeliveryPreApprovalDto?> GetPreApprovalAsync(Guid preApprovalId);
    Task<List<DeliveryPreApprovalDto>> GetPreApprovalsAsync(Guid unitId, bool includeExpired = false);
    Task<bool> CancelPreApprovalAsync(Guid preApprovalId, Guid userId);

    // Notifications
    Task<SendDeliveryNotificationResponseDto> SendNotificationAsync(Guid deliveryId, SendDeliveryNotificationDto dto);
    Task<ResidentDeliveryResponseResultDto> ProcessResidentResponseAsync(Guid deliveryId, ResidentDeliveryResponseDto dto, Guid residentUserId);

    // Pickup Tracking
    Task<UpdateDeliveryStatusResponseDto> UpdateStatusAsync(Guid deliveryId, UpdateDeliveryStatusDto dto, Guid userId);
    Task<BulkDeliveryStatusUpdateResponseDto> BulkUpdateStatusAsync(BulkDeliveryStatusUpdateDto dto, Guid userId);
    Task<DeliveryTrackingDto?> GetTrackingInfoAsync(Guid deliveryId);
    Task<DeliveryTrackingDto?> GetTrackingByNumberAsync(string trackingNumber, Guid societyId);

    // History & Export
    Task<DeliveryHistoryResponseDto> GetHistoryAsync(Guid societyId, DeliveryHistoryQueryDto query);
    Task<UnitDeliveryHistoryDto?> GetUnitHistoryAsync(Guid unitId, int recentCount = 10);
    Task<DeliveryTrendsDto> GetTrendsAsync(Guid societyId, DateTime? fromDate, DateTime? toDate);
    Task<DeliveryHistoryExportResponseDto> ExportHistoryAsync(Guid societyId, DeliveryHistoryExportDto exportDto);

    // Statistics
    Task<DeliveryStatisticsDto> GetStatisticsAsync(Guid societyId, DateTime? fromDate, DateTime? toDate);
    Task<List<DeliverySummaryDto>> GetPendingDeliveriesAsync(Guid societyId);
    Task<List<DeliverySummaryDto>> GetStoredDeliveriesAsync(Guid societyId);
    Task<List<DeliveryStatusHistoryDto>> GetStatusHistoryAsync(Guid deliveryId);
}

/// <summary>
/// Service for parcel/delivery management
/// </summary>
public class DeliveryService : IDeliveryService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ISmsService _smsService;
    private readonly IPushNotificationService _pushNotificationService;
    private readonly ILogger<DeliveryService> _logger;

    private const string DeliveryPhotosContainer = "delivery-photos";

    public DeliveryService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        ISmsService smsService,
        IPushNotificationService pushNotificationService,
        ILogger<DeliveryService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _smsService = smsService;
        _pushNotificationService = pushNotificationService;
        _logger = logger;
    }

    #region Delivery Entry/Exit

    public async Task<DeliveryEntryResponseDto> LogDeliveryEntryAsync(
        Guid societyId, DeliveryEntryDto dto, Guid securityUserId)
    {
        var response = new DeliveryEntryResponseDto();

        try
        {
            // Validate unit exists
            var unit = await _context.Units
                .Include(u => u.Building)
                .Include(u => u.PrimaryOwner)
                .FirstOrDefaultAsync(u => u.UnitId == dto.UnitId);

            if (unit == null)
            {
                response.Success = false;
                response.Message = "Unit not found";
                return response;
            }

            // Check for pre-approval match
            DeliveryPreApproval? preApproval = null;
            if (dto.PreApprovalId.HasValue)
            {
                preApproval = await _context.Set<DeliveryPreApproval>()
                    .FirstOrDefaultAsync(p => p.PreApprovalId == dto.PreApprovalId.Value &&
                                             p.Status == "Active");
            }
            else if (!string.IsNullOrEmpty(dto.AwbNumber))
            {
                // Try to match by AWB number
                preApproval = await _context.Set<DeliveryPreApproval>()
                    .FirstOrDefaultAsync(p => p.UnitId == dto.UnitId &&
                                             p.AwbNumber == dto.AwbNumber &&
                                             p.Status == "Active" &&
                                             p.ExpectedDate.Date == DateTime.Today);
            }

            // Generate tracking number
            var trackingNumber = await GenerateTrackingNumberAsync(societyId);

            // Upload photos if provided
            string? packagePhotoUrl = null;
            string? courierPhotoUrl = null;

            if (!string.IsNullOrEmpty(dto.PackagePhotoBase64))
            {
                packagePhotoUrl = await UploadPhotoAsync(dto.PackagePhotoBase64, $"pkg-{trackingNumber}");
            }

            if (!string.IsNullOrEmpty(dto.CourierPhotoBase64))
            {
                courierPhotoUrl = await UploadPhotoAsync(dto.CourierPhotoBase64, $"courier-{trackingNumber}");
            }

            // Create delivery record
            var delivery = new Delivery
            {
                DeliveryId = Guid.NewGuid(),
                SocietyId = societyId,
                UnitId = dto.UnitId,
                TrackingNumber = trackingNumber,
                CourierCompany = dto.CourierCompany,
                CourierPersonName = dto.CourierPersonName,
                CourierMobile = dto.CourierMobile,
                AwbNumber = dto.AwbNumber,
                DeliveryType = dto.DeliveryType,
                PackageDescription = dto.PackageDescription,
                PackageCount = dto.PackageCount,
                PackageSize = dto.PackageSize,
                IsCod = dto.IsCod,
                CodAmount = dto.CodAmount,
                PackagePhotoUrl = packagePhotoUrl,
                CourierPhotoUrl = courierPhotoUrl,
                VehicleType = dto.VehicleType,
                VehicleNumber = dto.VehicleNumber,
                EntryTime = DateTime.UtcNow,
                Status = "AtGate",
                EntryGate = dto.EntryGate,
                LoggedBy = securityUserId,
                SenderName = dto.SenderName,
                SecurityRemarks = dto.SecurityRemarks,
                PreApprovalId = preApproval?.PreApprovalId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = securityUserId
            };

            // Handle pre-approval auto-accept
            if (preApproval != null && preApproval.AutoAccept)
            {
                delivery.Status = "InTransit";
                delivery.ResidentNotified = true;
                delivery.NotifiedAt = DateTime.UtcNow;
                delivery.ResidentResponse = "Accepted";
                delivery.RespondedAt = DateTime.UtcNow;
                response.AutoAccepted = true;
                response.Instructions = preApproval.Instructions;
            }

            _context.Set<Delivery>().Add(delivery);

            // Add status history
            AddStatusHistory(delivery.DeliveryId, null, delivery.Status, "Delivery logged at gate", securityUserId);

            // Update pre-approval if used
            if (preApproval != null)
            {
                preApproval.Status = "Used";
                preApproval.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            // Send notification if requested and not auto-accepted
            if (dto.NotifyResident && !response.AutoAccepted)
            {
                await SendNotificationInternalAsync(delivery, unit);
                delivery.ResidentNotified = true;
                delivery.NotifiedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                response.ResidentNotified = true;
            }

            response.Success = true;
            response.Message = "Delivery logged successfully";
            response.DeliveryId = delivery.DeliveryId;
            response.TrackingNumber = delivery.TrackingNumber;
            response.Status = delivery.Status;
            response.EntryTime = delivery.EntryTime;
            response.UnitNumber = unit.UnitNumber;
            response.BuildingName = unit.Building?.Name;
            response.ResidentName = unit.PrimaryOwner?.FullName;
            response.IsPreApproved = preApproval != null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging delivery entry");
            response.Success = false;
            response.Message = "An error occurred while logging delivery";
        }

        return response;
    }

    public async Task<DeliveryExitResponseDto> LogDeliveryExitAsync(
        Guid deliveryId, DeliveryExitDto dto, Guid securityUserId)
    {
        var response = new DeliveryExitResponseDto { DeliveryId = deliveryId };

        var delivery = await _context.Set<Delivery>()
            .Include(d => d.Unit)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
        {
            response.Success = false;
            response.Message = "Delivery not found";
            return response;
        }

        if (delivery.ExitTime.HasValue)
        {
            response.Success = false;
            response.Message = "Delivery exit already logged";
            return response;
        }

        var oldStatus = delivery.Status;
        var exitTime = dto.ExitTime ?? DateTime.UtcNow;

        delivery.ExitTime = exitTime;
        delivery.ExitGate = dto.ExitGate;
        delivery.ExitLoggedBy = securityUserId;
        delivery.UpdatedAt = DateTime.UtcNow;
        delivery.UpdatedBy = securityUserId;

        if (!string.IsNullOrEmpty(dto.SecurityRemarks))
        {
            delivery.SecurityRemarks = string.IsNullOrEmpty(delivery.SecurityRemarks)
                ? dto.SecurityRemarks
                : $"{delivery.SecurityRemarks}; {dto.SecurityRemarks}";
        }

        // Update status based on final status or collection
        if (!string.IsNullOrEmpty(dto.FinalStatus))
        {
            delivery.Status = dto.FinalStatus;
            if (dto.FinalStatus == "Returned" || dto.FinalStatus == "Rejected")
            {
                delivery.RejectionReason = dto.Reason;
            }
        }
        else if (delivery.CollectedAt.HasValue)
        {
            delivery.Status = "Delivered";
        }

        AddStatusHistory(delivery.DeliveryId, oldStatus, delivery.Status, dto.Reason ?? "Exit logged", securityUserId);

        await _context.SaveChangesAsync();

        var duration = exitTime - delivery.EntryTime;

        response.Success = true;
        response.Message = "Delivery exit logged successfully";
        response.TrackingNumber = delivery.TrackingNumber;
        response.CourierCompany = delivery.CourierCompany;
        response.UnitNumber = delivery.Unit?.UnitNumber;
        response.EntryTime = delivery.EntryTime;
        response.ExitTime = delivery.ExitTime;
        response.DurationMinutes = (int)duration.TotalMinutes;
        response.Duration = FormatDuration((int)duration.TotalMinutes);
        response.Status = delivery.Status;
        response.EntryGate = delivery.EntryGate;
        response.ExitGate = delivery.ExitGate;
        response.WasDelivered = delivery.Status == "Delivered";
        response.CollectedBy = delivery.CollectedBy;

        return response;
    }

    public async Task<DeliveryDto?> GetDeliveryAsync(Guid deliveryId)
    {
        var delivery = await _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.Building)
            .Include(d => d.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(d => d.LoggedByUser)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        return delivery != null ? MapToDeliveryDto(delivery) : null;
    }

    public async Task<DeliverySearchResultDto> SearchDeliveriesAsync(DeliverySearchDto searchDto)
    {
        var query = _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.Building)
            .AsQueryable();

        // Apply filters
        if (searchDto.SocietyId.HasValue)
            query = query.Where(d => d.SocietyId == searchDto.SocietyId.Value);

        if (searchDto.UnitId.HasValue)
            query = query.Where(d => d.UnitId == searchDto.UnitId.Value);

        if (searchDto.BuildingId.HasValue)
            query = query.Where(d => d.Unit != null && d.Unit.BuildingId == searchDto.BuildingId.Value);

        if (!string.IsNullOrEmpty(searchDto.TrackingNumber))
            query = query.Where(d => d.TrackingNumber.Contains(searchDto.TrackingNumber));

        if (!string.IsNullOrEmpty(searchDto.AwbNumber))
            query = query.Where(d => d.AwbNumber != null && d.AwbNumber.Contains(searchDto.AwbNumber));

        if (!string.IsNullOrEmpty(searchDto.CourierCompany))
            query = query.Where(d => d.CourierCompany.Contains(searchDto.CourierCompany));

        if (!string.IsNullOrEmpty(searchDto.DeliveryType))
            query = query.Where(d => d.DeliveryType == searchDto.DeliveryType);

        if (!string.IsNullOrEmpty(searchDto.Status))
            query = query.Where(d => d.Status == searchDto.Status);

        if (searchDto.FromDate.HasValue)
            query = query.Where(d => d.EntryTime >= searchDto.FromDate.Value);

        if (searchDto.ToDate.HasValue)
            query = query.Where(d => d.EntryTime < searchDto.ToDate.Value.AddDays(1));

        if (searchDto.StoredAtSecurity.HasValue)
            query = query.Where(d => d.StoredAtSecurity == searchDto.StoredAtSecurity.Value);

        if (searchDto.IsCod.HasValue)
            query = query.Where(d => d.IsCod == searchDto.IsCod.Value);

        if (!string.IsNullOrEmpty(searchDto.SearchText))
        {
            var search = searchDto.SearchText.ToLower();
            query = query.Where(d =>
                d.TrackingNumber.ToLower().Contains(search) ||
                d.CourierCompany.ToLower().Contains(search) ||
                (d.AwbNumber != null && d.AwbNumber.ToLower().Contains(search)) ||
                (d.CourierPersonName != null && d.CourierPersonName.ToLower().Contains(search)));
        }

        var totalCount = await query.CountAsync();

        // Apply sorting
        query = searchDto.SortBy.ToLower() switch
        {
            "couriercompany" => searchDto.SortDescending
                ? query.OrderByDescending(d => d.CourierCompany)
                : query.OrderBy(d => d.CourierCompany),
            "status" => searchDto.SortDescending
                ? query.OrderByDescending(d => d.Status)
                : query.OrderBy(d => d.Status),
            "unit" => searchDto.SortDescending
                ? query.OrderByDescending(d => d.Unit!.UnitNumber)
                : query.OrderBy(d => d.Unit!.UnitNumber),
            _ => searchDto.SortDescending
                ? query.OrderByDescending(d => d.EntryTime)
                : query.OrderBy(d => d.EntryTime)
        };

        // Apply pagination
        var deliveries = await query
            .Skip((searchDto.Page - 1) * searchDto.PageSize)
            .Take(searchDto.PageSize)
            .ToListAsync();

        return new DeliverySearchResultDto
        {
            Deliveries = deliveries.Select(MapToDeliverySummaryDto).ToList(),
            TotalCount = totalCount,
            Page = searchDto.Page,
            PageSize = searchDto.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)searchDto.PageSize)
        };
    }

    #endregion

    #region Collection

    public async Task<DeliveryCollectionResponseDto> MarkAsCollectedAsync(
        Guid deliveryId, DeliveryCollectionDto dto, Guid userId)
    {
        var response = new DeliveryCollectionResponseDto { DeliveryId = deliveryId };

        var delivery = await _context.Set<Delivery>()
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
        {
            response.Success = false;
            response.Message = "Delivery not found";
            return response;
        }

        if (delivery.CollectedAt.HasValue)
        {
            response.Success = false;
            response.Message = "Delivery already collected";
            return response;
        }

        // Verify OTP if required
        if (delivery.OtpSent && !delivery.OtpVerified)
        {
            if (string.IsNullOrEmpty(dto.Otp))
            {
                response.Success = false;
                response.Message = "OTP verification required";
                return response;
            }
            // TODO: Verify OTP
            delivery.OtpVerified = true;
        }

        var oldStatus = delivery.Status;

        // Upload collection proof if provided
        if (!string.IsNullOrEmpty(dto.CollectionProofBase64))
        {
            delivery.CollectionProofUrl = await UploadPhotoAsync(
                dto.CollectionProofBase64, $"proof-{delivery.TrackingNumber}");
        }

        delivery.CollectedBy = dto.CollectedBy;
        delivery.CollectorName = dto.CollectorName;
        delivery.CollectorRelation = dto.CollectorRelation;
        delivery.CollectorMobile = dto.CollectorMobile;
        delivery.CollectedAt = DateTime.UtcNow;
        delivery.Status = "Delivered";
        delivery.StoredAtSecurity = false;
        delivery.UpdatedAt = DateTime.UtcNow;
        delivery.UpdatedBy = userId;

        if (!string.IsNullOrEmpty(dto.Notes))
        {
            delivery.Notes = string.IsNullOrEmpty(delivery.Notes)
                ? dto.Notes
                : $"{delivery.Notes}; {dto.Notes}";
        }

        AddStatusHistory(delivery.DeliveryId, oldStatus, "Delivered", $"Collected by {dto.CollectedBy}", userId);

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Delivery marked as collected";
        response.TrackingNumber = delivery.TrackingNumber;
        response.Status = delivery.Status;
        response.CollectedAt = delivery.CollectedAt;
        response.CollectedBy = delivery.CollectedBy;
        response.CollectorName = delivery.CollectorName;

        return response;
    }

    public async Task<DeliveryStorageResponseDto> StoreAtSecurityAsync(
        Guid deliveryId, DeliveryStorageDto dto, Guid securityUserId)
    {
        var response = new DeliveryStorageResponseDto { DeliveryId = deliveryId };

        var delivery = await _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.PrimaryOwner)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
        {
            response.Success = false;
            response.Message = "Delivery not found";
            return response;
        }

        var oldStatus = delivery.Status;

        delivery.StoredAtSecurity = true;
        delivery.StorageLocation = dto.StorageLocation;
        delivery.StoredAt = DateTime.UtcNow;
        delivery.Status = "StoredAtSecurity";
        delivery.UpdatedAt = DateTime.UtcNow;
        delivery.UpdatedBy = securityUserId;

        if (!string.IsNullOrEmpty(dto.Notes))
        {
            delivery.Notes = string.IsNullOrEmpty(delivery.Notes)
                ? dto.Notes
                : $"{delivery.Notes}; {dto.Notes}";
        }

        AddStatusHistory(delivery.DeliveryId, oldStatus, "StoredAtSecurity",
            $"Stored at: {dto.StorageLocation}", securityUserId);

        // Send OTP if requested
        if (dto.SendCollectionOtp && delivery.Unit?.PrimaryOwner != null)
        {
            // TODO: Send OTP
            delivery.OtpSent = true;
            response.OtpSent = true;
        }

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Delivery stored at security";
        response.TrackingNumber = delivery.TrackingNumber;
        response.StorageLocation = delivery.StorageLocation;
        response.StoredAt = delivery.StoredAt;

        return response;
    }

    #endregion

    #region Pre-approvals

    public async Task<DeliveryPreApprovalDto?> CreatePreApprovalAsync(
        Guid unitId, CreateDeliveryPreApprovalDto dto, Guid userId)
    {
        var unit = await _context.Units
            .Include(u => u.Building)
            .FirstOrDefaultAsync(u => u.UnitId == unitId);

        if (unit == null)
            return null;

        var preApproval = new DeliveryPreApproval
        {
            PreApprovalId = Guid.NewGuid(),
            SocietyId = unit.SocietyId,
            UnitId = unitId,
            CourierCompany = dto.CourierCompany,
            AwbNumber = dto.AwbNumber,
            DeliveryType = dto.DeliveryType,
            Description = dto.Description,
            ExpectedDate = dto.ExpectedDate,
            ExpectedTimeFrom = ParseTimeSpan(dto.ExpectedTimeFrom),
            ExpectedTimeTo = ParseTimeSpan(dto.ExpectedTimeTo),
            SenderName = dto.SenderName,
            Instructions = dto.Instructions,
            AutoAccept = dto.AutoAccept,
            AllowSecurityCollection = dto.AllowSecurityCollection,
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Set<DeliveryPreApproval>().Add(preApproval);
        await _context.SaveChangesAsync();

        return MapToPreApprovalDto(preApproval, unit);
    }

    public async Task<DeliveryPreApprovalDto?> GetPreApprovalAsync(Guid preApprovalId)
    {
        var preApproval = await _context.Set<DeliveryPreApproval>()
            .Include(p => p.Unit).ThenInclude(u => u!.Building)
            .Include(p => p.CreatedByUser)
            .FirstOrDefaultAsync(p => p.PreApprovalId == preApprovalId);

        return preApproval != null ? MapToPreApprovalDto(preApproval, preApproval.Unit) : null;
    }

    public async Task<List<DeliveryPreApprovalDto>> GetPreApprovalsAsync(Guid unitId, bool includeExpired = false)
    {
        var query = _context.Set<DeliveryPreApproval>()
            .Include(p => p.Unit).ThenInclude(u => u!.Building)
            .Include(p => p.CreatedByUser)
            .Where(p => p.UnitId == unitId);

        if (!includeExpired)
        {
            query = query.Where(p => p.Status == "Active" && p.ExpectedDate >= DateTime.Today);
        }

        var preApprovals = await query
            .OrderByDescending(p => p.ExpectedDate)
            .ToListAsync();

        return preApprovals.Select(p => MapToPreApprovalDto(p, p.Unit)).ToList();
    }

    public async Task<bool> CancelPreApprovalAsync(Guid preApprovalId, Guid userId)
    {
        var preApproval = await _context.Set<DeliveryPreApproval>()
            .FirstOrDefaultAsync(p => p.PreApprovalId == preApprovalId);

        if (preApproval == null || preApproval.Status != "Active")
            return false;

        preApproval.Status = "Cancelled";
        preApproval.UpdatedAt = DateTime.UtcNow;
        preApproval.UpdatedBy = userId;

        await _context.SaveChangesAsync();
        return true;
    }

    #endregion

    #region Notifications

    public async Task<SendDeliveryNotificationResponseDto> SendNotificationAsync(
        Guid deliveryId, SendDeliveryNotificationDto dto)
    {
        var response = new SendDeliveryNotificationResponseDto();

        var delivery = await _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.PrimaryOwner)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
        {
            response.Success = false;
            response.Message = "Delivery not found";
            return response;
        }

        await SendNotificationInternalAsync(delivery, delivery.Unit!, dto);

        delivery.ResidentNotified = true;
        delivery.NotifiedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Notification sent successfully";
        response.SmsSent = dto.SendSms;
        response.PushSent = dto.SendPush;
        response.WhatsAppSent = dto.SendWhatsApp;
        response.NotifiedAt = delivery.NotifiedAt;

        return response;
    }

    public async Task<ResidentDeliveryResponseResultDto> ProcessResidentResponseAsync(
        Guid deliveryId, ResidentDeliveryResponseDto dto, Guid residentUserId)
    {
        var response = new ResidentDeliveryResponseResultDto { DeliveryId = deliveryId };

        var delivery = await _context.Set<Delivery>()
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
        {
            response.Success = false;
            response.Message = "Delivery not found";
            return response;
        }

        var oldStatus = delivery.Status;

        delivery.ResidentResponse = dto.Response;
        delivery.RespondedAt = DateTime.UtcNow;
        delivery.UpdatedAt = DateTime.UtcNow;
        delivery.UpdatedBy = residentUserId;

        if (dto.Response == "Accepted")
        {
            delivery.Status = "InTransit";
            if (!string.IsNullOrEmpty(dto.Instructions))
            {
                delivery.Notes = string.IsNullOrEmpty(delivery.Notes)
                    ? dto.Instructions
                    : $"{delivery.Notes}; {dto.Instructions}";
            }
        }
        else if (dto.Response == "Rejected")
        {
            delivery.Status = "Rejected";
            delivery.RejectionReason = dto.RejectionReason;
        }

        AddStatusHistory(delivery.DeliveryId, oldStatus, delivery.Status,
            $"Resident {dto.Response.ToLower()}", residentUserId);

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = $"Delivery {dto.Response.ToLower()}";
        response.Status = delivery.Status;
        response.ResidentResponse = delivery.ResidentResponse;

        return response;
    }

    #endregion

    #region Pickup Tracking

    public async Task<UpdateDeliveryStatusResponseDto> UpdateStatusAsync(
        Guid deliveryId, UpdateDeliveryStatusDto dto, Guid userId)
    {
        var response = new UpdateDeliveryStatusResponseDto { DeliveryId = deliveryId };

        var delivery = await _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.Building)
            .Include(d => d.Unit).ThenInclude(u => u!.PrimaryOwner)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
        {
            response.Success = false;
            response.Message = "Delivery not found";
            return response;
        }

        // Validate status transition
        var validationResult = ValidateStatusTransition(delivery.Status, dto.Status);
        if (!validationResult.IsValid)
        {
            response.Success = false;
            response.Message = validationResult.Message;
            return response;
        }

        if (validationResult.Warnings.Count > 0)
        {
            response.Warnings.AddRange(validationResult.Warnings);
        }

        var oldStatus = delivery.Status;
        var statusChangedAt = dto.StatusChangedAt ?? DateTime.UtcNow;

        // Update delivery status
        delivery.Status = dto.Status;
        delivery.UpdatedAt = DateTime.UtcNow;
        delivery.UpdatedBy = userId;

        // Handle specific status updates
        switch (dto.Status.ToLower())
        {
            case "received":
            case "pickedup":
            case "delivered":
                delivery.CollectedBy = string.IsNullOrEmpty(dto.RecipientRelation) ? "Resident" : dto.RecipientRelation;
                delivery.CollectorName = dto.RecipientName;
                delivery.CollectorMobile = dto.RecipientMobile;
                delivery.CollectorRelation = dto.RecipientRelation;
                delivery.CollectedAt = statusChangedAt;
                delivery.StoredAtSecurity = false;
                break;

            case "storedatsecurity":
                delivery.StoredAtSecurity = true;
                delivery.StoredAt = statusChangedAt;
                if (!string.IsNullOrEmpty(dto.Location))
                {
                    delivery.StorageLocation = dto.Location;
                }
                break;

            case "returned":
            case "rejected":
                delivery.RejectionReason = dto.Reason;
                delivery.ExitTime ??= statusChangedAt;
                break;
        }

        // Upload proof photo if provided
        if (!string.IsNullOrEmpty(dto.ProofPhotoBase64))
        {
            var proofUrl = await UploadPhotoAsync(dto.ProofPhotoBase64, $"proof-{delivery.TrackingNumber}");
            delivery.CollectionProofUrl = proofUrl;
        }

        // Add notes if provided
        if (!string.IsNullOrEmpty(dto.Notes))
        {
            delivery.Notes = string.IsNullOrEmpty(delivery.Notes)
                ? dto.Notes
                : $"{delivery.Notes}; {dto.Notes}";
        }

        // Add status history
        AddStatusHistory(delivery.DeliveryId, oldStatus, dto.Status, dto.Reason ?? $"Status changed to {dto.Status}", userId);

        await _context.SaveChangesAsync();

        // Send notification if requested
        if (dto.NotifyResident && delivery.Unit != null)
        {
            try
            {
                await SendStatusChangeNotificationAsync(delivery, oldStatus, dto.Status);
                response.NotificationSent = true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send status change notification for {TrackingNumber}", delivery.TrackingNumber);
                response.Warnings.Add("Notification could not be sent");
            }
        }

        response.Success = true;
        response.Message = $"Status updated to {dto.Status}";
        response.TrackingNumber = delivery.TrackingNumber;
        response.PreviousStatus = oldStatus;
        response.CurrentStatus = delivery.Status;
        response.StatusChangedAt = statusChangedAt;
        response.UnitNumber = delivery.Unit?.UnitNumber;
        response.CourierCompany = delivery.CourierCompany;

        return response;
    }

    public async Task<BulkDeliveryStatusUpdateResponseDto> BulkUpdateStatusAsync(
        BulkDeliveryStatusUpdateDto dto, Guid userId)
    {
        var response = new BulkDeliveryStatusUpdateResponseDto
        {
            TotalRequested = dto.DeliveryIds.Count
        };

        if (dto.DeliveryIds.Count > 100)
        {
            response.Success = false;
            response.Message = "Maximum 100 deliveries can be updated at once";
            return response;
        }

        foreach (var deliveryId in dto.DeliveryIds)
        {
            var updateDto = new UpdateDeliveryStatusDto
            {
                Status = dto.Status,
                Reason = dto.Reason,
                NotifyResident = dto.NotifyResidents
            };

            var result = await UpdateStatusAsync(deliveryId, updateDto, userId);

            response.Results.Add(new BulkStatusUpdateResultDto
            {
                DeliveryId = deliveryId,
                TrackingNumber = result.TrackingNumber,
                Success = result.Success,
                Message = result.Message,
                PreviousStatus = result.PreviousStatus,
                NewStatus = result.CurrentStatus
            });

            if (result.Success)
                response.SuccessCount++;
            else
                response.FailedCount++;
        }

        response.Success = response.SuccessCount > 0;
        response.Message = $"Updated {response.SuccessCount}/{response.TotalRequested} deliveries";

        return response;
    }

    public async Task<DeliveryTrackingDto?> GetTrackingInfoAsync(Guid deliveryId)
    {
        var delivery = await _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.Building)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return null;

        return await BuildTrackingDto(delivery);
    }

    public async Task<DeliveryTrackingDto?> GetTrackingByNumberAsync(string trackingNumber, Guid societyId)
    {
        var delivery = await _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.Building)
            .FirstOrDefaultAsync(d => d.TrackingNumber == trackingNumber && d.SocietyId == societyId);

        if (delivery == null)
            return null;

        return await BuildTrackingDto(delivery);
    }

    private async Task<DeliveryTrackingDto> BuildTrackingDto(Delivery delivery)
    {
        var history = await _context.Set<DeliveryStatusHistory>()
            .Include(h => h.ChangedByUser)
            .Where(h => h.DeliveryId == delivery.DeliveryId)
            .OrderBy(h => h.ChangedAt)
            .ToListAsync();

        var tracking = new DeliveryTrackingDto
        {
            DeliveryId = delivery.DeliveryId,
            TrackingNumber = delivery.TrackingNumber,
            CourierCompany = delivery.CourierCompany,
            AwbNumber = delivery.AwbNumber,
            DeliveryType = delivery.DeliveryType,
            UnitNumber = delivery.Unit?.UnitNumber ?? string.Empty,
            BuildingName = delivery.Unit?.Building?.Name,
            CurrentStatus = delivery.Status,
            StatusDescription = GetStatusDescription(delivery.Status),
            EntryTime = delivery.EntryTime,
            ExitTime = delivery.ExitTime,
            CollectedAt = delivery.CollectedAt,
            CollectedBy = delivery.CollectedBy,
            CollectorName = delivery.CollectorName,
            StoredAtSecurity = delivery.StoredAtSecurity,
            StorageLocation = delivery.StorageLocation,
            PackageCount = delivery.PackageCount,
            IsCod = delivery.IsCod,
            CodAmount = delivery.CodAmount,
            PackagePhotoUrl = delivery.PackagePhotoUrl
        };

        // Build timeline from history
        tracking.Timeline = history.Select(h => new DeliveryTrackingEventDto
        {
            Status = h.ToStatus,
            Description = GetStatusDescription(h.ToStatus),
            Timestamp = h.ChangedAt,
            PerformedBy = h.ChangedByUser?.FullName,
            Notes = h.Reason
        }).ToList();

        // Add entry event if not in history
        if (!tracking.Timeline.Any(t => t.Status == "AtGate"))
        {
            tracking.Timeline.Insert(0, new DeliveryTrackingEventDto
            {
                Status = "AtGate",
                Description = "Package arrived at gate",
                Timestamp = delivery.EntryTime,
                Notes = $"Courier: {delivery.CourierCompany}"
            });
        }

        return tracking;
    }

    private static (bool IsValid, string Message, List<string> Warnings) ValidateStatusTransition(string currentStatus, string newStatus)
    {
        var warnings = new List<string>();

        // Define valid status transitions
        var validTransitions = new Dictionary<string, List<string>>
        {
            ["Pending"] = ["AtGate", "Rejected", "Cancelled"],
            ["AtGate"] = ["InTransit", "StoredAtSecurity", "Received", "PickedUp", "Delivered", "Returned", "Rejected"],
            ["InTransit"] = ["Received", "PickedUp", "Delivered", "StoredAtSecurity", "Returned", "Rejected"],
            ["StoredAtSecurity"] = ["Received", "PickedUp", "Delivered", "Returned"],
            ["Received"] = ["Delivered"],
            ["PickedUp"] = ["Delivered"],
            ["Delivered"] = [], // Final state
            ["Returned"] = [], // Final state
            ["Rejected"] = [], // Final state
            ["Cancelled"] = [] // Final state
        };

        // Normalize status names
        var current = currentStatus;
        var next = newStatus;

        if (!validTransitions.ContainsKey(current))
        {
            return (false, $"Unknown current status: {current}", warnings);
        }

        if (!validTransitions[current].Contains(next, StringComparer.OrdinalIgnoreCase))
        {
            if (validTransitions[current].Count == 0)
            {
                return (false, $"Cannot change status from {current} - it's a final state", warnings);
            }

            return (false, $"Invalid status transition from {current} to {next}. Valid transitions: {string.Join(", ", validTransitions[current])}", warnings);
        }

        // Add warnings for specific transitions
        if (current == "AtGate" && next == "Delivered")
        {
            warnings.Add("Direct delivery from gate without transit tracking");
        }

        return (true, string.Empty, warnings);
    }

    private static string GetStatusDescription(string status)
    {
        return status.ToLower() switch
        {
            "pending" => "Waiting for confirmation",
            "atgate" => "Package arrived at society gate",
            "intransit" => "Courier is on the way to flat",
            "storedatsecurity" => "Package stored at security office",
            "received" => "Package received by resident",
            "pickedup" => "Package picked up from security",
            "delivered" => "Successfully delivered",
            "returned" => "Package returned to courier",
            "rejected" => "Delivery rejected",
            "cancelled" => "Delivery cancelled",
            _ => status
        };
    }

    private async Task SendStatusChangeNotificationAsync(Delivery delivery, string oldStatus, string newStatus)
    {
        if (delivery.Unit?.PrimaryOwner == null)
            return;

        var resident = delivery.Unit.PrimaryOwner;
        var statusDesc = GetStatusDescription(newStatus);

        var notificationLog = new NotificationLog
        {
            NotificationId = Guid.NewGuid(),
            SocietyId = delivery.SocietyId,
            UserId = resident.UserId,
            UnitId = delivery.UnitId,
            NotificationType = "DeliveryStatusChange",
            EntityType = "Delivery",
            EntityId = delivery.DeliveryId,
            Title = $"📦 Delivery Update: {newStatus}",
            Body = $"Your {delivery.CourierCompany} delivery ({delivery.TrackingNumber}) status changed to: {statusDesc}",
            DeepLink = $"/deliveries/{delivery.DeliveryId}",
            DataJson = JsonSerializer.Serialize(new
            {
                deliveryId = delivery.DeliveryId,
                trackingNumber = delivery.TrackingNumber,
                oldStatus,
                newStatus,
                statusDescription = statusDesc
            }),
            Priority = "Normal",
            CreatedAt = DateTime.UtcNow
        };

        // Send push notification
        try
        {
            var payload = new PushNotificationPayload
            {
                Title = notificationLog.Title,
                Body = notificationLog.Body,
                DeepLink = notificationLog.DeepLink,
                NotificationType = "DeliveryStatusChange",
                ChannelId = "delivery_notifications",
                Data = new Dictionary<string, string>
                {
                    ["deliveryId"] = delivery.DeliveryId.ToString(),
                    ["trackingNumber"] = delivery.TrackingNumber,
                    ["status"] = newStatus
                }
            };

            var results = await _pushNotificationService.SendToUserAsync(resident.UserId, payload);
            if (results.Success)
            {
                notificationLog.PushSent = true;
                notificationLog.PushSentAt = DateTime.UtcNow;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send push notification for delivery status change");
        }

        // Send SMS for important status changes
        var importantStatuses = new[] { "delivered", "received", "pickedup", "returned", "rejected" };
        if (importantStatuses.Contains(newStatus.ToLower()) && !string.IsNullOrEmpty(resident.Mobile))
        {
            try
            {
                var smsMessage = $"Delivery Update: Your {delivery.CourierCompany} package ({delivery.TrackingNumber}) - {statusDesc}";
                await _smsService.SendSmsAsync(resident.Mobile, smsMessage);
                notificationLog.SmsSent = true;
                notificationLog.SmsSentAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send SMS for delivery status change");
            }
        }

        _context.Set<NotificationLog>().Add(notificationLog);
        await _context.SaveChangesAsync();
    }

    #endregion

    #region Statistics

    public async Task<DeliveryStatisticsDto> GetStatisticsAsync(
        Guid societyId, DateTime? fromDate, DateTime? toDate)
    {
        var from = fromDate ?? DateTime.Today.AddDays(-30);
        var to = toDate ?? DateTime.Today;

        var deliveries = await _context.Set<Delivery>()
            .Where(d => d.SocietyId == societyId &&
                       d.EntryTime >= from &&
                       d.EntryTime < to.AddDays(1))
            .ToListAsync();

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var stats = new DeliveryStatisticsDto
        {
            SocietyId = societyId,
            FromDate = from,
            ToDate = to,
            TotalDeliveries = deliveries.Count,
            TodayDeliveries = deliveries.Count(d => d.EntryTime >= today && d.EntryTime < tomorrow),
            PendingAtGate = deliveries.Count(d => d.Status == "AtGate"),
            StoredAtSecurity = deliveries.Count(d => d.StoredAtSecurity),
            Delivered = deliveries.Count(d => d.Status == "Delivered"),
            Returned = deliveries.Count(d => d.Status == "Returned"),
            Rejected = deliveries.Count(d => d.Status == "Rejected"),
            CodDeliveries = deliveries.Count(d => d.IsCod),
            TotalCodAmount = deliveries.Where(d => d.IsCod && d.CodAmount.HasValue).Sum(d => d.CodAmount!.Value)
        };

        // By delivery type
        stats.ByDeliveryType = deliveries
            .GroupBy(d => d.DeliveryType)
            .ToDictionary(g => g.Key, g => g.Count());

        // By courier
        stats.ByCourier = deliveries
            .GroupBy(d => d.CourierCompany)
            .OrderByDescending(g => g.Count())
            .Take(10)
            .ToDictionary(g => g.Key, g => g.Count());

        // By status
        stats.ByStatus = deliveries
            .GroupBy(d => d.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        // Average delivery time (for completed deliveries)
        var completedDeliveries = deliveries.Where(d => d.ExitTime.HasValue).ToList();
        if (completedDeliveries.Count > 0)
        {
            stats.AverageDeliveryTimeMinutes = completedDeliveries
                .Average(d => (d.ExitTime!.Value - d.EntryTime).TotalMinutes);
        }

        // Hourly distribution
        stats.HourlyDistribution = Enumerable.Range(0, 24)
            .Select(hour => new HourlyDeliveryCount
            {
                Hour = hour,
                TimeRange = $"{hour:D2}:00-{hour:D2}:59",
                Count = deliveries.Count(d => d.EntryTime.Hour == hour)
            })
            .Where(h => h.Count > 0)
            .ToList();

        // Top units
        stats.TopUnits = await _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.Building)
            .Where(d => d.SocietyId == societyId &&
                       d.EntryTime >= from &&
                       d.EntryTime < to.AddDays(1))
            .GroupBy(d => new { d.UnitId, d.Unit!.UnitNumber, BuildingName = d.Unit.Building!.Name })
            .Select(g => new UnitDeliveryCount
            {
                UnitId = g.Key.UnitId,
                UnitNumber = g.Key.UnitNumber,
                BuildingName = g.Key.BuildingName,
                DeliveryCount = g.Count()
            })
            .OrderByDescending(u => u.DeliveryCount)
            .Take(10)
            .ToListAsync();

        return stats;
    }

    public async Task<List<DeliverySummaryDto>> GetPendingDeliveriesAsync(Guid societyId)
    {
        var deliveries = await _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.Building)
            .Where(d => d.SocietyId == societyId &&
                       (d.Status == "AtGate" || d.Status == "Pending" || d.Status == "InTransit"))
            .OrderByDescending(d => d.EntryTime)
            .ToListAsync();

        return deliveries.Select(MapToDeliverySummaryDto).ToList();
    }

    public async Task<List<DeliverySummaryDto>> GetStoredDeliveriesAsync(Guid societyId)
    {
        var deliveries = await _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.Building)
            .Where(d => d.SocietyId == societyId && d.StoredAtSecurity)
            .OrderByDescending(d => d.StoredAt)
            .ToListAsync();

        return deliveries.Select(MapToDeliverySummaryDto).ToList();
    }

    public async Task<List<DeliveryStatusHistoryDto>> GetStatusHistoryAsync(Guid deliveryId)
    {
        var history = await _context.Set<DeliveryStatusHistory>()
            .Include(h => h.ChangedByUser)
            .Where(h => h.DeliveryId == deliveryId)
            .OrderByDescending(h => h.ChangedAt)
            .ToListAsync();

        return history.Select(h => new DeliveryStatusHistoryDto
        {
            HistoryId = h.HistoryId,
            FromStatus = h.FromStatus,
            ToStatus = h.ToStatus,
            Reason = h.Reason,
            ChangedByName = h.ChangedByUser?.FullName,
            ChangedAt = h.ChangedAt
        }).ToList();
    }

    #endregion

    #region Private Helper Methods

    private async Task<string> GenerateTrackingNumberAsync(Guid societyId)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var sequence = await _context.Set<DeliveryPassSequence>()
            .FirstOrDefaultAsync(s => s.SocietyId == societyId && s.SequenceDate == today);

        if (sequence == null)
        {
            sequence = new DeliveryPassSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                SequenceDate = today,
                LastSequence = 0,
                Prefix = "D"
            };
            _context.Set<DeliveryPassSequence>().Add(sequence);
        }

        sequence.LastSequence++;
        await _context.SaveChangesAsync();

        return $"{sequence.Prefix ?? "D"}{today:yyyyMMdd}-{sequence.LastSequence:D4}";
    }

    private async Task<string?> UploadPhotoAsync(string base64Photo, string identifier)
    {
        try
        {
            var imageData = Convert.FromBase64String(base64Photo);
            var fileName = $"{identifier}-{DateTime.UtcNow:yyyyMMddHHmmss}.jpg";
            using var stream = new MemoryStream(imageData);
            var result = await _blobStorageService.UploadFileAsync(
                DeliveryPhotosContainer, fileName, stream, "image/jpeg");
            return result.Success ? result.FileUrl : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to upload delivery photo");
            return null;
        }
    }

    private static TimeSpan? ParseTimeSpan(string? time)
    {
        if (string.IsNullOrEmpty(time))
            return null;

        return TimeSpan.TryParse(time, out var result) ? result : null;
    }

    private static string FormatDuration(int totalMinutes)
    {
        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;
        return hours > 0 ? $"{hours}h {minutes}m" : $"{minutes}m";
    }

    private void AddStatusHistory(Guid deliveryId, string? fromStatus, string toStatus, string? reason, Guid changedBy)
    {
        var history = new DeliveryStatusHistory
        {
            HistoryId = Guid.NewGuid(),
            DeliveryId = deliveryId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Reason = reason,
            ChangedBy = changedBy,
            ChangedAt = DateTime.UtcNow
        };

        _context.Set<DeliveryStatusHistory>().Add(history);
    }

    private async Task SendNotificationInternalAsync(Delivery delivery, Unit unit, SendDeliveryNotificationDto? dto = null)
    {
        var resident = unit.PrimaryOwner;
        if (resident == null)
            return;

        var notificationLog = new NotificationLog
        {
            NotificationId = Guid.NewGuid(),
            SocietyId = delivery.SocietyId,
            UserId = resident.UserId,
            UnitId = unit.UnitId,
            NotificationType = "DeliveryArrived",
            EntityType = "Delivery",
            EntityId = delivery.DeliveryId,
            Title = $"📦 {delivery.CourierCompany} Delivery",
            Body = BuildDeliveryNotificationMessage(delivery, unit),
            DeepLink = $"/deliveries/{delivery.DeliveryId}",
            DataJson = JsonSerializer.Serialize(new
            {
                deliveryId = delivery.DeliveryId,
                trackingNumber = delivery.TrackingNumber,
                courierCompany = delivery.CourierCompany,
                deliveryType = delivery.DeliveryType,
                unitNumber = unit.UnitNumber
            }),
            Priority = delivery.IsCod ? "High" : "Normal",
            CreatedAt = DateTime.UtcNow
        };

        var channels = new List<string>();

        // Send SMS
        if ((dto?.SendSms ?? true) && !string.IsNullOrEmpty(resident.Mobile))
        {
            try
            {
                var smsMessage = $"Delivery Alert: {delivery.CourierCompany} delivery ({delivery.DeliveryType}) " +
                               $"has arrived for {unit.UnitNumber}. Tracking: {delivery.TrackingNumber}";

                if (delivery.IsCod && delivery.CodAmount.HasValue)
                {
                    smsMessage += $" COD: ₹{delivery.CodAmount:N0}";
                }

                await _smsService.SendSmsAsync(resident.Mobile, smsMessage);
                notificationLog.SmsSent = true;
                notificationLog.SmsSentAt = DateTime.UtcNow;
                channels.Add("SMS");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send delivery SMS to {Mobile}", resident.Mobile);
                notificationLog.ErrorMessage = $"SMS failed: {ex.Message}";
            }
        }

        // Send Push Notification
        if (dto?.SendPush ?? true)
        {
            try
            {
                var pushPayload = new PushNotificationPayload
                {
                    Title = notificationLog.Title,
                    Body = notificationLog.Body,
                    ImageUrl = delivery.PackagePhotoUrl,
                    DeepLink = notificationLog.DeepLink,
                    ClickAction = "OPEN_DELIVERY_DETAILS",
                    NotificationType = "DeliveryArrived",
                    ChannelId = "delivery_notifications",
                    Priority = delivery.IsCod ? PushNotificationPriority.High : PushNotificationPriority.Normal,
                    Data = new Dictionary<string, string>
                    {
                        ["deliveryId"] = delivery.DeliveryId.ToString(),
                        ["trackingNumber"] = delivery.TrackingNumber,
                        ["courierCompany"] = delivery.CourierCompany,
                        ["deliveryType"] = delivery.DeliveryType,
                        ["unitNumber"] = unit.UnitNumber,
                        ["isCod"] = delivery.IsCod.ToString(),
                        ["status"] = delivery.Status
                    }
                };

                // Send to all unit members
                var results = await _pushNotificationService.SendToUnitAsync(unit.UnitId, pushPayload);
                var successCount = results.Count(r => r.Success);

                if (successCount > 0)
                {
                    notificationLog.PushSent = true;
                    notificationLog.PushSentAt = DateTime.UtcNow;
                    channels.Add("Push");
                }

                _logger.LogInformation(
                    "Push notification sent for delivery {TrackingNumber} to unit {UnitNumber}: {SuccessCount}/{TotalCount} devices",
                    delivery.TrackingNumber, unit.UnitNumber, successCount, results.Count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send delivery push notification for {TrackingNumber}", 
                    delivery.TrackingNumber);
                notificationLog.ErrorMessage = string.IsNullOrEmpty(notificationLog.ErrorMessage)
                    ? $"Push failed: {ex.Message}"
                    : $"{notificationLog.ErrorMessage}; Push failed: {ex.Message}";
            }
        }

        // TODO: Send WhatsApp notification
        if (dto?.SendWhatsApp ?? false)
        {
            // WhatsApp integration placeholder
            channels.Add("WhatsApp");
        }

        notificationLog.Channels = string.Join(",", channels);

        // Save notification log
        _context.Set<NotificationLog>().Add(notificationLog);
        await _context.SaveChangesAsync();
    }

    private static string BuildDeliveryNotificationMessage(Delivery delivery, Unit unit)
    {
        var message = $"{delivery.CourierCompany} delivery has arrived at the gate for {unit.UnitNumber}.";

        if (!string.IsNullOrEmpty(delivery.PackageDescription))
        {
            message += $" Package: {delivery.PackageDescription}.";
        }

        if (delivery.PackageCount > 1)
        {
            message += $" ({delivery.PackageCount} items)";
        }

        if (delivery.IsCod && delivery.CodAmount.HasValue)
        {
            message += $" COD Amount: ₹{delivery.CodAmount:N0}";
        }

        message += $" Tracking: {delivery.TrackingNumber}";

        return message;
    }

    private static DeliveryDto MapToDeliveryDto(Delivery delivery)
    {
        return new DeliveryDto
        {
            DeliveryId = delivery.DeliveryId,
            TrackingNumber = delivery.TrackingNumber,
            UnitId = delivery.UnitId,
            UnitNumber = delivery.Unit?.UnitNumber ?? string.Empty,
            BuildingName = delivery.Unit?.Building?.Name,
            ResidentName = delivery.Unit?.PrimaryOwner?.FullName,
            CourierCompany = delivery.CourierCompany,
            CourierPersonName = delivery.CourierPersonName,
            CourierMobile = delivery.CourierMobile,
            AwbNumber = delivery.AwbNumber,
            DeliveryType = delivery.DeliveryType,
            PackageDescription = delivery.PackageDescription,
            PackageCount = delivery.PackageCount,
            PackageSize = delivery.PackageSize,
            IsCod = delivery.IsCod,
            CodAmount = delivery.CodAmount,
            PackagePhotoUrl = delivery.PackagePhotoUrl,
            CourierPhotoUrl = delivery.CourierPhotoUrl,
            VehicleType = delivery.VehicleType,
            VehicleNumber = delivery.VehicleNumber,
            EntryTime = delivery.EntryTime,
            ExitTime = delivery.ExitTime,
            Status = delivery.Status,
            EntryGate = delivery.EntryGate,
            ExitGate = delivery.ExitGate,
            LoggedByName = delivery.LoggedByUser?.FullName,
            ResidentNotified = delivery.ResidentNotified,
            ResidentResponse = delivery.ResidentResponse,
            CollectedBy = delivery.CollectedBy,
            CollectorName = delivery.CollectorName,
            CollectedAt = delivery.CollectedAt,
            StoredAtSecurity = delivery.StoredAtSecurity,
            StorageLocation = delivery.StorageLocation,
            SecurityRemarks = delivery.SecurityRemarks,
            Notes = delivery.Notes,
            SenderName = delivery.SenderName,
            IsPreApproved = delivery.PreApprovalId.HasValue,
            IsReturn = delivery.IsReturn,
            CreatedAt = delivery.CreatedAt
        };
    }

    private static DeliverySummaryDto MapToDeliverySummaryDto(Delivery delivery)
    {
        return new DeliverySummaryDto
        {
            DeliveryId = delivery.DeliveryId,
            TrackingNumber = delivery.TrackingNumber,
            UnitNumber = delivery.Unit?.UnitNumber ?? string.Empty,
            BuildingName = delivery.Unit?.Building?.Name,
            CourierCompany = delivery.CourierCompany,
            DeliveryType = delivery.DeliveryType,
            PackageCount = delivery.PackageCount,
            EntryTime = delivery.EntryTime,
            ExitTime = delivery.ExitTime,
            Status = delivery.Status,
            StoredAtSecurity = delivery.StoredAtSecurity,
            StorageLocation = delivery.StorageLocation,
            IsCod = delivery.IsCod,
            CodAmount = delivery.CodAmount
        };
    }

    private static DeliveryPreApprovalDto MapToPreApprovalDto(DeliveryPreApproval preApproval, Unit? unit)
    {
        return new DeliveryPreApprovalDto
        {
            PreApprovalId = preApproval.PreApprovalId,
            UnitId = preApproval.UnitId,
            UnitNumber = unit?.UnitNumber ?? string.Empty,
            BuildingName = unit?.Building?.Name,
            CourierCompany = preApproval.CourierCompany,
            AwbNumber = preApproval.AwbNumber,
            DeliveryType = preApproval.DeliveryType,
            Description = preApproval.Description,
            ExpectedDate = preApproval.ExpectedDate,
            ExpectedTimeFrom = preApproval.ExpectedTimeFrom?.ToString(@"hh\:mm"),
            ExpectedTimeTo = preApproval.ExpectedTimeTo?.ToString(@"hh\:mm"),
            SenderName = preApproval.SenderName,
            Instructions = preApproval.Instructions,
            AutoAccept = preApproval.AutoAccept,
            AllowSecurityCollection = preApproval.AllowSecurityCollection,
            Status = preApproval.Status,
            CreatedByName = preApproval.CreatedByUser?.FullName,
            CreatedAt = preApproval.CreatedAt
        };
    }

    #endregion

    #region History & Export

    public async Task<DeliveryHistoryResponseDto> GetHistoryAsync(Guid societyId, DeliveryHistoryQueryDto query)
    {
        var baseQuery = _context.Set<Delivery>()
            .Include(d => d.Unit).ThenInclude(u => u!.Building)
            .Include(d => d.Unit).ThenInclude(u => u!.Wing)
            .Include(d => d.Unit).ThenInclude(u => u!.PrimaryOwner)
            .Include(d => d.LoggedByUser)
            .Where(d => d.SocietyId == societyId)
            .AsQueryable();

        // Apply filters
        if (query.UnitId.HasValue)
            baseQuery = baseQuery.Where(d => d.UnitId == query.UnitId.Value);

        if (query.BuildingId.HasValue)
            baseQuery = baseQuery.Where(d => d.Unit != null && d.Unit.BuildingId == query.BuildingId.Value);

        if (query.FromDate.HasValue)
            baseQuery = baseQuery.Where(d => d.EntryTime >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            baseQuery = baseQuery.Where(d => d.EntryTime < query.ToDate.Value.AddDays(1));

        if (!string.IsNullOrEmpty(query.Status))
            baseQuery = baseQuery.Where(d => d.Status == query.Status);

        if (!string.IsNullOrEmpty(query.DeliveryType))
            baseQuery = baseQuery.Where(d => d.DeliveryType == query.DeliveryType);

        if (!string.IsNullOrEmpty(query.CourierCompany))
            baseQuery = baseQuery.Where(d => d.CourierCompany.Contains(query.CourierCompany));

        if (!string.IsNullOrEmpty(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.ToLower();
            baseQuery = baseQuery.Where(d =>
                d.TrackingNumber.ToLower().Contains(searchTerm) ||
                (d.AwbNumber != null && d.AwbNumber.ToLower().Contains(searchTerm)) ||
                (d.PackageDescription != null && d.PackageDescription.ToLower().Contains(searchTerm)));
        }

        if (query.IsCod.HasValue)
            baseQuery = baseQuery.Where(d => d.IsCod == query.IsCod.Value);

        if (query.StoredAtSecurity.HasValue)
            baseQuery = baseQuery.Where(d => d.StoredAtSecurity == query.StoredAtSecurity.Value);

        // Get total count for pagination
        var totalCount = await baseQuery.CountAsync();

        // Get summary before pagination
        var allDeliveries = await baseQuery.ToListAsync();
        var summary = BuildHistorySummary(allDeliveries);

        // Apply sorting
        baseQuery = query.SortBy?.ToLower() switch
        {
            "exittime" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(d => d.ExitTime)
                : baseQuery.OrderByDescending(d => d.ExitTime),
            "couriercompany" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(d => d.CourierCompany)
                : baseQuery.OrderByDescending(d => d.CourierCompany),
            "status" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(d => d.Status)
                : baseQuery.OrderByDescending(d => d.Status),
            "unitnumber" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(d => d.Unit!.UnitNumber)
                : baseQuery.OrderByDescending(d => d.Unit!.UnitNumber),
            _ => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(d => d.EntryTime)
                : baseQuery.OrderByDescending(d => d.EntryTime)
        };

        // Apply pagination
        var deliveries = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        var totalPages = (int)Math.Ceiling((double)totalCount / query.PageSize);

        return new DeliveryHistoryResponseDto
        {
            Deliveries = deliveries.Select(d => MapToHistoryItemDto(d)).ToList(),
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = totalPages,
            HasNextPage = query.Page < totalPages,
            HasPreviousPage = query.Page > 1,
            Summary = summary
        };
    }

    public async Task<UnitDeliveryHistoryDto?> GetUnitHistoryAsync(Guid unitId, int recentCount = 10)
    {
        var unit = await _context.Units
            .Include(u => u.Building)
                        .Include(u => u.Wing)
            .Include(u => u.PrimaryOwner)
            .FirstOrDefaultAsync(u => u.UnitId == unitId);

        if (unit == null)
            return null;

        var deliveries = await _context.Set<Delivery>()
            .Include(d => d.LoggedByUser)
            .Where(d => d.UnitId == unitId)
            .OrderByDescending(d => d.EntryTime)
            .ToListAsync();

        var recentDeliveries = deliveries.Take(recentCount).ToList();

        // Calculate courier frequency
        var courierFrequency = deliveries
            .GroupBy(d => d.CourierCompany)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();

        var typeFrequency = deliveries
            .GroupBy(d => d.DeliveryType)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();

        var completedDeliveries = deliveries
            .Where(d => d.ExitTime.HasValue)
            .Select(d => (d.ExitTime!.Value - d.EntryTime).TotalMinutes)
            .ToList();

        return new UnitDeliveryHistoryDto
        {
            UnitId = unit.UnitId,
            UnitNumber = unit.UnitNumber,
            BuildingName = unit.Building?.Name,
            WingName = unit.Wing?.Name,
            ResidentName = unit.PrimaryOwner?.FullName,
            TotalDeliveries = deliveries.Count,
            DeliveredCount = deliveries.Count(d => d.Status == "Delivered"),
            ReturnedCount = deliveries.Count(d => d.Status == "Returned"),
            RejectedCount = deliveries.Count(d => d.Status == "Rejected"),
            CodCount = deliveries.Count(d => d.IsCod),
            TotalCodAmount = deliveries.Where(d => d.IsCod && d.CodAmount.HasValue).Sum(d => d.CodAmount!.Value),
            AverageDeliveryTimeMinutes = completedDeliveries.Count > 0 ? completedDeliveries.Average() : 0,
            LastDeliveryDate = deliveries.FirstOrDefault()?.EntryTime,
            MostFrequentCourier = courierFrequency?.Key,
            MostFrequentDeliveryType = typeFrequency?.Key,
            RecentDeliveries = recentDeliveries.Select(d => MapToHistoryItemDto(d, unit)).ToList()
        };
    }

    public async Task<DeliveryTrendsDto> GetTrendsAsync(Guid societyId, DateTime? fromDate, DateTime? toDate)
    {
        var from = fromDate ?? DateTime.Today.AddDays(-30);
        var to = toDate ?? DateTime.Today;

        var deliveries = await _context.Set<Delivery>()
            .Include(d => d.Unit)
            .Where(d => d.SocietyId == societyId &&
                       d.EntryTime >= from &&
                       d.EntryTime < to.AddDays(1))
            .ToListAsync();

        var trends = new DeliveryTrendsDto
        {
            SocietyId = societyId,
            FromDate = from,
            ToDate = to
        };

        // Daily trends
        var dateRange = Enumerable.Range(0, (to - from).Days + 1)
            .Select(offset => from.AddDays(offset).Date)
            .ToList();

        foreach (var date in dateRange)
        {
            var dayDeliveries = deliveries.Where(d => d.EntryTime.Date == date).ToList();
            trends.DailyTrends.Add(new DailyDeliveryTrendDto
            {
                Date = date,
                DayOfWeek = date.DayOfWeek.ToString(),
                TotalDeliveries = dayDeliveries.Count,
                Delivered = dayDeliveries.Count(d => d.Status == "Delivered"),
                Returned = dayDeliveries.Count(d => d.Status == "Returned"),
                Rejected = dayDeliveries.Count(d => d.Status == "Rejected"),
                CodDeliveries = dayDeliveries.Count(d => d.IsCod),
                CodAmount = dayDeliveries.Where(d => d.IsCod && d.CodAmount.HasValue).Sum(d => d.CodAmount!.Value)
            });
        }

        // Hourly trends
        var totalDeliveries = deliveries.Count;
        for (int hour = 0; hour < 24; hour++)
        {
            var hourDeliveries = deliveries.Count(d => d.EntryTime.Hour == hour);
            trends.HourlyTrends.Add(new HourlyDeliveryTrendDto
            {
                Hour = hour,
                TimeRange = $"{hour:D2}:00 - {(hour + 1) % 24:D2}:00",
                TotalDeliveries = hourDeliveries,
                Percentage = totalDeliveries > 0 ? Math.Round((double)hourDeliveries / totalDeliveries * 100, 1) : 0
            });
        }

        // Courier trends
        var courierGroups = deliveries.GroupBy(d => d.CourierCompany);
        foreach (var group in courierGroups.OrderByDescending(g => g.Count()))
        {
            var completed = group.Where(d => d.ExitTime.HasValue).ToList();
            var avgTime = completed.Count > 0
                ? completed.Average(d => (d.ExitTime!.Value - d.EntryTime).TotalMinutes)
                : 0;

            trends.CourierTrends.Add(new CourierTrendDto
            {
                CourierCompany = group.Key,
                TotalDeliveries = group.Count(),
                Delivered = group.Count(d => d.Status == "Delivered"),
                Returned = group.Count(d => d.Status == "Returned"),
                SuccessRate = group.Count() > 0
                    ? Math.Round((double)group.Count(d => d.Status == "Delivered") / group.Count() * 100, 1)
                    : 0,
                AverageDeliveryTimeMinutes = Math.Round(avgTime, 1)
            });
        }

        // Type trends
        var typeGroups = deliveries.GroupBy(d => d.DeliveryType);
        foreach (var group in typeGroups.OrderByDescending(g => g.Count()))
        {
            var completed = group.Where(d => d.ExitTime.HasValue).ToList();
            var avgTime = completed.Count > 0
                ? completed.Average(d => (d.ExitTime!.Value - d.EntryTime).TotalMinutes)
                : 0;

            trends.TypeTrends.Add(new DeliveryTypeTrendDto
            {
                DeliveryType = group.Key,
                TotalDeliveries = group.Count(),
                Percentage = totalDeliveries > 0 ? Math.Round((double)group.Count() / totalDeliveries * 100, 1) : 0,
                AverageDeliveryTimeMinutes = Math.Round(avgTime, 1)
            });
        }

        // Summary metrics
        var totalDays = (to - from).Days + 1;
        trends.AverageDeliveriesPerDay = totalDays > 0 ? Math.Round((double)totalDeliveries / totalDays, 1) : 0;
        trends.PeakHour = trends.HourlyTrends.OrderByDescending(h => h.TotalDeliveries).FirstOrDefault()?.Hour ?? 0;
        trends.PeakDay = trends.DailyTrends.OrderByDescending(d => d.TotalDeliveries).FirstOrDefault()?.DayOfWeek ?? "";
        trends.SuccessRate = totalDeliveries > 0
            ? Math.Round((double)deliveries.Count(d => d.Status == "Delivered") / totalDeliveries * 100, 1)
            : 0;
        trends.CodPercentage = totalDeliveries > 0
            ? Math.Round((double)deliveries.Count(d => d.IsCod) / totalDeliveries * 100, 1)
            : 0;

        return trends;
    }

    public async Task<DeliveryHistoryExportResponseDto> ExportHistoryAsync(
        Guid societyId, DeliveryHistoryExportDto exportDto)
    {
        var response = new DeliveryHistoryExportResponseDto();

        try
        {
            // Get history data
            var query = exportDto.Filter ?? new DeliveryHistoryQueryDto { PageSize = 10000 };
            query.PageSize = 10000; // Override for export

            var historyData = await GetHistoryAsync(societyId, query);

            if (historyData.TotalCount == 0)
            {
                response.Success = false;
                response.Message = "No delivery records found for the specified criteria";
                return response;
            }

            // Determine columns to export
            var columns = exportDto.Columns.Count > 0 ? exportDto.Columns : GetDefaultExportColumns();

            // Generate export based on format
            var format = exportDto.Format.ToLower();
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var fileName = $"delivery_history_{timestamp}.{format}";

            byte[] fileContent;
            string contentType;

            switch (format)
            {
                case "csv":
                    fileContent = GenerateCsvExport(historyData.Deliveries, columns, exportDto.IncludeSummary ? historyData.Summary : null);
                    contentType = "text/csv";
                    break;
                case "xlsx":
                    fileContent = GenerateXlsxExport(historyData.Deliveries, columns, exportDto.IncludeSummary ? historyData.Summary : null);
                    contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    break;
                default:
                    response.Success = false;
                    response.Message = $"Unsupported export format: {format}. Supported formats: csv, xlsx";
                    return response;
            }

            // Upload to blob storage
            using var stream = new MemoryStream(fileContent);
            var uploadResult = await _blobStorageService.UploadFileAsync(
                "delivery-exports", fileName, stream, contentType);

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
            response.RecordCount = historyData.Deliveries.Count;
            response.GeneratedAt = DateTime.UtcNow;
            response.ExpiresAt = DateTime.UtcNow.AddHours(24);

            _logger.LogInformation(
                "Delivery history export generated: {FileName}, {RecordCount} records, {FileSize} bytes",
                fileName, response.RecordCount, response.FileSizeBytes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to export delivery history for society {SocietyId}", societyId);
            response.Success = false;
            response.Message = "Export failed: " + ex.Message;
        }

        return response;
    }

    private static DeliveryHistorySummaryDto BuildHistorySummary(List<Delivery> deliveries)
    {
        var completedDeliveries = deliveries
            .Where(d => d.ExitTime.HasValue)
            .Select(d => (d.ExitTime!.Value - d.EntryTime).TotalMinutes)
            .ToList();

        return new DeliveryHistorySummaryDto
        {
            TotalDeliveries = deliveries.Count,
            Delivered = deliveries.Count(d => d.Status == "Delivered"),
            Returned = deliveries.Count(d => d.Status == "Returned"),
            Rejected = deliveries.Count(d => d.Status == "Rejected"),
            StoredAtSecurity = deliveries.Count(d => d.StoredAtSecurity),
            CodDeliveries = deliveries.Count(d => d.IsCod),
            TotalCodAmount = deliveries.Where(d => d.IsCod && d.CodAmount.HasValue).Sum(d => d.CodAmount!.Value),
            AverageDeliveryTimeMinutes = completedDeliveries.Count > 0 ? Math.Round(completedDeliveries.Average(), 1) : 0,
            ByStatus = deliveries.GroupBy(d => d.Status).ToDictionary(g => g.Key, g => g.Count()),
            ByCourier = deliveries.GroupBy(d => d.CourierCompany).OrderByDescending(g => g.Count()).Take(10).ToDictionary(g => g.Key, g => g.Count()),
            ByDeliveryType = deliveries.GroupBy(d => d.DeliveryType).ToDictionary(g => g.Key, g => g.Count())
        };
    }

    private DeliveryHistoryItemDto MapToHistoryItemDto(Delivery delivery, Unit? unit = null)
    {
        unit ??= delivery.Unit;
        var durationMinutes = delivery.ExitTime.HasValue
            ? (int)(delivery.ExitTime.Value - delivery.EntryTime).TotalMinutes
            : (int?)null;

        var storageDurationMinutes = delivery.StoredAt.HasValue && delivery.CollectedAt.HasValue
            ? (int)(delivery.CollectedAt.Value - delivery.StoredAt.Value).TotalMinutes
            : (int?)null;

        return new DeliveryHistoryItemDto
        {
            DeliveryId = delivery.DeliveryId,
            TrackingNumber = delivery.TrackingNumber,
            CourierCompany = delivery.CourierCompany,
            CourierPersonName = delivery.CourierPersonName,
            AwbNumber = delivery.AwbNumber,
            DeliveryType = delivery.DeliveryType,
            PackageDescription = delivery.PackageDescription,
            PackageCount = delivery.PackageCount,
            PackageSize = delivery.PackageSize,
            IsCod = delivery.IsCod,
            CodAmount = delivery.CodAmount,
            Status = delivery.Status,
            StatusDescription = GetStatusDescription(delivery.Status),
            UnitId = delivery.UnitId,
            UnitNumber = unit?.UnitNumber ?? string.Empty,
            BuildingName = unit?.Building?.Name,
            WingName = unit?.Wing?.Name,
            FloorNumber = unit?.Floor.ToString(),
            ResidentName = unit?.PrimaryOwner?.FullName,
            ResidentMobile = unit?.PrimaryOwner?.Mobile,
            EntryTime = delivery.EntryTime,
            ExitTime = delivery.ExitTime,
            EntryGate = delivery.EntryGate,
            ExitGate = delivery.ExitGate,
            DeliveryDurationMinutes = durationMinutes,
            DurationFormatted = durationMinutes.HasValue ? FormatDuration(durationMinutes.Value) : null,
            CollectedAt = delivery.CollectedAt,
            CollectedBy = delivery.CollectedBy,
            CollectorName = delivery.CollectorName,
            CollectorRelation = delivery.CollectorRelation,
            StoredAtSecurity = delivery.StoredAtSecurity,
            StoredAt = delivery.StoredAt,
            StorageLocation = delivery.StorageLocation,
            StorageDurationMinutes = storageDurationMinutes,
            ResidentResponse = delivery.ResidentResponse,
            RespondedAt = delivery.RespondedAt,
            PackagePhotoUrl = delivery.PackagePhotoUrl,
            ProofPhotoUrl = delivery.CollectionProofUrl,
            WasPreApproved = delivery.PreApprovalId.HasValue,
            PreApprovalId = delivery.PreApprovalId,
            SecurityGuardName = delivery.LoggedByUser?.FullName,
            SecurityRemarks = delivery.SecurityRemarks
        };
    }

    private static List<string> GetDefaultExportColumns()
    {
        return
        [
            "TrackingNumber", "CourierCompany", "AwbNumber", "DeliveryType",
            "PackageDescription", "PackageCount", "Status", "UnitNumber",
            "BuildingName", "ResidentName", "EntryTime", "ExitTime",
            "DurationFormatted", "IsCod", "CodAmount", "StoredAtSecurity",
            "CollectedBy", "CollectedAt", "SecurityRemarks"
        ];
    }

    private static byte[] GenerateCsvExport(
        List<DeliveryHistoryItemDto> deliveries,
        List<string> columns,
        DeliveryHistorySummaryDto? summary)
    {
        using var writer = new StringWriter();

        // Write headers
        writer.WriteLine(string.Join(",", columns.Select(c => $"\"{c}\"")));

        // Write data rows
        foreach (var delivery in deliveries)
        {
            var values = columns.Select(col => GetColumnValue(delivery, col));
            writer.WriteLine(string.Join(",", values.Select(v => $"\"{EscapeCsvValue(v)}\"")));
        }

        // Write summary if included
        if (summary != null)
        {
            writer.WriteLine();
            writer.WriteLine("\"Summary\"");
            writer.WriteLine($"\"Total Deliveries\",\"{summary.TotalDeliveries}\"");
            writer.WriteLine($"\"Delivered\",\"{summary.Delivered}\"");
            writer.WriteLine($"\"Returned\",\"{summary.Returned}\"");
            writer.WriteLine($"\"Rejected\",\"{summary.Rejected}\"");
            writer.WriteLine($"\"COD Deliveries\",\"{summary.CodDeliveries}\"");
            writer.WriteLine($"\"Total COD Amount\",\"{summary.TotalCodAmount:N2}\"");
            writer.WriteLine($"\"Average Delivery Time (min)\",\"{summary.AverageDeliveryTimeMinutes:N1}\"");
        }

        return System.Text.Encoding.UTF8.GetBytes(writer.ToString());
    }

    private static byte[] GenerateXlsxExport(
        List<DeliveryHistoryItemDto> deliveries,
        List<string> columns,
        DeliveryHistorySummaryDto? summary)
    {
        // Simple XLSX implementation using CSV format for now
        // In production, use a library like ClosedXML or EPPlus
        return GenerateCsvExport(deliveries, columns, summary);
    }

    private static string GetColumnValue(DeliveryHistoryItemDto delivery, string column)
    {
        return column switch
        {
            "TrackingNumber" => delivery.TrackingNumber,
            "CourierCompany" => delivery.CourierCompany,
            "CourierPersonName" => delivery.CourierPersonName ?? "",
            "AwbNumber" => delivery.AwbNumber ?? "",
            "DeliveryType" => delivery.DeliveryType,
            "PackageDescription" => delivery.PackageDescription ?? "",
            "PackageCount" => delivery.PackageCount.ToString(),
            "PackageSize" => delivery.PackageSize ?? "",
            "Status" => delivery.Status,
            "StatusDescription" => delivery.StatusDescription,
            "UnitNumber" => delivery.UnitNumber,
            "BuildingName" => delivery.BuildingName ?? "",
            "WingName" => delivery.WingName ?? "",
            "FloorNumber" => delivery.FloorNumber ?? "",
            "ResidentName" => delivery.ResidentName ?? "",
            "ResidentMobile" => delivery.ResidentMobile ?? "",
            "EntryTime" => delivery.EntryTime.ToString("yyyy-MM-dd HH:mm:ss"),
            "ExitTime" => delivery.ExitTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
            "EntryGate" => delivery.EntryGate ?? "",
            "ExitGate" => delivery.ExitGate ?? "",
            "DurationFormatted" => delivery.DurationFormatted ?? "",
            "DeliveryDurationMinutes" => delivery.DeliveryDurationMinutes?.ToString() ?? "",
            "IsCod" => delivery.IsCod ? "Yes" : "No",
            "CodAmount" => delivery.CodAmount?.ToString("N2") ?? "",
            "StoredAtSecurity" => delivery.StoredAtSecurity ? "Yes" : "No",
            "StorageLocation" => delivery.StorageLocation ?? "",
            "CollectedBy" => delivery.CollectedBy ?? "",
            "CollectorName" => delivery.CollectorName ?? "",
            "CollectedAt" => delivery.CollectedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
            "SecurityGuardName" => delivery.SecurityGuardName ?? "",
            "SecurityRemarks" => delivery.SecurityRemarks ?? "",
            "WasPreApproved" => delivery.WasPreApproved ? "Yes" : "No",
            _ => ""
        };
    }

    private static string EscapeCsvValue(string value)
    {
        return value.Replace("\"", "\"\"");
    }

    #endregion
}
