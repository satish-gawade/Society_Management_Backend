using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.EmergencyAlert;
using Society_Management.Models.Entities;
using System.Text.Json;

namespace Society_Management.Services;

/// <summary>
/// Interface for emergency alert service
/// </summary>
public interface IEmergencyAlertService
{
    // Issue & Manage Alerts
    Task<IssueEmergencyAlertResponseDto> IssueAlertAsync(Guid societyId, IssueEmergencyAlertDto dto, Guid userId);
    Task<EmergencyAlertDto?> GetAlertAsync(Guid alertId);
    Task<EmergencyAlertSearchResultDto> SearchAlertsAsync(Guid societyId, EmergencyAlertQueryDto query);
    Task<PostAlertUpdateResponseDto> PostUpdateAsync(Guid alertId, PostAlertUpdateDto dto, Guid userId);
    Task<ResolveAlertResponseDto> ResolveAlertAsync(Guid alertId, ResolveAlertDto dto, Guid userId);

    // Responses
    Task<SubmitEmergencyResponseResultDto> SubmitResponseAsync(Guid userId, SubmitEmergencyResponseDto dto);
    Task<EmergencyResponseSearchResultDto> GetResponsesAsync(Guid alertId, EmergencyResponseQueryDto query);
    Task<bool> CompleteFollowupAsync(CompleteFollowupDto dto, Guid userId);

    // Emergency Contacts
    Task<EmergencyContactDto?> CreateContactAsync(Guid societyId, CreateEmergencyContactDto dto);
    Task<EmergencyContactDto?> UpdateContactAsync(Guid contactId, UpdateEmergencyContactDto dto);
    Task<List<EmergencyContactDto>> GetContactsAsync(Guid societyId);
    Task<bool> DeleteContactAsync(Guid contactId);

    // User Endpoints
    Task<UserActiveAlertsDto> GetUserActiveAlertsAsync(Guid userId, Guid societyId);
    Task<UserEmergencyAlertDto?> GetUserAlertAsync(Guid alertId, Guid userId);

    // Dashboard & Statistics
    Task<EmergencyDashboardDto> GetDashboardAsync(Guid societyId);
    Task<EmergencyAlertStatisticsDto> GetStatisticsAsync(Guid societyId, DateTime? fromDate, DateTime? toDate);

    // Background Processing
    Task ProcessExpiredAlertsAsync();
    Task ProcessAlertRepeatsAsync();
}

/// <summary>
/// Service for emergency alerts with high-priority broadcast
/// </summary>
public class EmergencyAlertService : IEmergencyAlertService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IPushNotificationService _pushNotificationService;
    private readonly ISmsService _smsService;
    private readonly IEmailService _emailService;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<EmergencyAlertService> _logger;

    private const string AlertImagesContainer = "emergency-alerts";

    public EmergencyAlertService(
        SocietyManagementDbContext context,
        IPushNotificationService pushNotificationService,
        ISmsService smsService,
        IEmailService emailService,
        IBlobStorageService blobStorageService,
        ILogger<EmergencyAlertService> logger)
    {
        _context = context;
        _pushNotificationService = pushNotificationService;
        _smsService = smsService;
        _emailService = emailService;
        _blobStorageService = blobStorageService;
        _logger = logger;
    }

    #region Issue & Manage Alerts

    public async Task<IssueEmergencyAlertResponseDto> IssueAlertAsync(
        Guid societyId, IssueEmergencyAlertDto dto, Guid userId)
    {
        var response = new IssueEmergencyAlertResponseDto();

        try
        {
            // Get target users
            var targetUsers = await GetTargetUsersAsync(societyId, dto);

            if (targetUsers.Count == 0)
            {
                response.Success = false;
                response.Message = "No users found in target area";
                return response;
            }

            // Upload image if provided
            string? imageUrl = dto.ImageUrl;
            if (!string.IsNullOrEmpty(dto.ImageBase64))
            {
                imageUrl = await UploadImageAsync(dto.ImageBase64);
            }

            // Generate alert number
            var alertNumber = await GenerateAlertNumberAsync(societyId);

            // Create alert
            var alert = new EmergencyAlert
            {
                AlertId = Guid.NewGuid(),
                SocietyId = societyId,
                AlertNumber = alertNumber,
                EmergencyType = dto.EmergencyType,
                Severity = dto.Severity,
                Title = dto.Title,
                Message = dto.Message,
                Instructions = dto.Instructions,
                TargetScope = dto.TargetScope,
                TargetBuildingIdsJson = dto.TargetBuildingIds.Count > 0 ? JsonSerializer.Serialize(dto.TargetBuildingIds) : null,
                TargetWingIdsJson = dto.TargetWingIds.Count > 0 ? JsonSerializer.Serialize(dto.TargetWingIds) : null,
                TargetFloorsJson = dto.TargetFloors.Count > 0 ? JsonSerializer.Serialize(dto.TargetFloors) : null,
                AffectedArea = dto.AffectedArea,
                Channels = dto.Channels,
                BypassQuietHours = dto.BypassQuietHours,
                RequireAcknowledgment = dto.RequireAcknowledgment,
                EnableResponse = dto.EnableResponse,
                ImageUrl = imageUrl,
                EmergencyContact = dto.EmergencyContact,
                EmergencyPhone = dto.EmergencyPhone,
                AutoExpireHours = dto.AutoExpireHours,
                RepeatIntervalMinutes = dto.RepeatIntervalMinutes,
                TargetCount = targetUsers.Count,
                Status = "Active",
                IssuedAt = DateTime.UtcNow,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Set<EmergencyAlert>().Add(alert);
            await _context.SaveChangesAsync();

            // Send notifications with HIGH priority
            var deliveredCount = await SendAlertNotificationsAsync(alert, targetUsers);

            // Update delivered count
            alert.DeliveredCount = deliveredCount;
            alert.NoResponseCount = targetUsers.Count;
            await _context.SaveChangesAsync();

            // Log notification
            await LogAlertNotificationAsync(alert, targetUsers.Count, deliveredCount);

            response.Success = true;
            response.Message = "Emergency alert issued successfully";
            response.AlertId = alert.AlertId;
            response.AlertNumber = alert.AlertNumber;
            response.Status = alert.Status;
            response.Severity = alert.Severity;
            response.TargetCount = targetUsers.Count;
            response.DeliveredCount = deliveredCount;
            response.IssuedAt = alert.IssuedAt;
            response.AffectedArea = alert.AffectedArea;
            response.ChannelsUsed = dto.Channels.Split(',').Select(c => c.Trim()).ToList();

            if (deliveredCount < targetUsers.Count)
            {
                response.Warnings.Add($"Only {deliveredCount}/{targetUsers.Count} notifications delivered");
            }

            _logger.LogWarning(
                "🚨 EMERGENCY ALERT ISSUED: {AlertNumber} - {EmergencyType} ({Severity}) - {TargetCount} targets",
                alert.AlertNumber, alert.EmergencyType, alert.Severity, targetUsers.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to issue emergency alert");
            response.Success = false;
            response.Message = "Failed to issue emergency alert";
        }

        return response;
    }

    public async Task<EmergencyAlertDto?> GetAlertAsync(Guid alertId)
    {
        var alert = await _context.Set<EmergencyAlert>()
            .Include(a => a.CreatedByUser)
            .Include(a => a.Updates.OrderBy(u => u.Sequence))
                .ThenInclude(u => u.CreatedByUser)
            .FirstOrDefaultAsync(a => a.AlertId == alertId);

        if (alert == null)
            return null;

        return MapToAlertDto(alert);
    }

    public async Task<EmergencyAlertSearchResultDto> SearchAlertsAsync(
        Guid societyId, EmergencyAlertQueryDto query)
    {
        var baseQuery = _context.Set<EmergencyAlert>()
            .Where(a => a.SocietyId == societyId)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(query.Status))
            baseQuery = baseQuery.Where(a => a.Status == query.Status);

        if (!string.IsNullOrEmpty(query.EmergencyType))
            baseQuery = baseQuery.Where(a => a.EmergencyType == query.EmergencyType);

        if (!string.IsNullOrEmpty(query.Severity))
            baseQuery = baseQuery.Where(a => a.Severity == query.Severity);

        if (query.FromDate.HasValue)
            baseQuery = baseQuery.Where(a => a.IssuedAt >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            baseQuery = baseQuery.Where(a => a.IssuedAt < query.ToDate.Value.AddDays(1));

        if (query.ActiveOnly == true)
            baseQuery = baseQuery.Where(a => a.Status == "Active");

        var totalCount = await baseQuery.CountAsync();
        var activeCount = await baseQuery.CountAsync(a => a.Status == "Active");
        var criticalCount = await baseQuery.CountAsync(a => a.Severity == "Critical" || a.Severity == "Evacuation");

        // Apply sorting
        baseQuery = query.SortBy?.ToLower() switch
        {
            "severity" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(a => a.Severity)
                : baseQuery.OrderByDescending(a => a.Severity),
            "emergencytype" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(a => a.EmergencyType)
                : baseQuery.OrderByDescending(a => a.EmergencyType),
            "status" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(a => a.Status)
                : baseQuery.OrderByDescending(a => a.Status),
            _ => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(a => a.IssuedAt)
                : baseQuery.OrderByDescending(a => a.IssuedAt)
        };

        var alerts = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new EmergencyAlertSearchResultDto
        {
            Alerts = alerts.Select(MapToAlertSummaryDto).ToList(),
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize),
            ActiveAlerts = activeCount,
            CriticalAlerts = criticalCount
        };
    }

    public async Task<PostAlertUpdateResponseDto> PostUpdateAsync(
        Guid alertId, PostAlertUpdateDto dto, Guid userId)
    {
        var response = new PostAlertUpdateResponseDto();

        var alert = await _context.Set<EmergencyAlert>()
            .FirstOrDefaultAsync(a => a.AlertId == alertId);

        if (alert == null)
        {
            response.Success = false;
            response.Message = "Alert not found";
            return response;
        }

        if (alert.Status != "Active")
        {
            response.Success = false;
            response.Message = "Cannot update a resolved or cancelled alert";
            return response;
        }

        // Get next sequence
        var lastSequence = await _context.Set<EmergencyAlertUpdate>()
            .Where(u => u.AlertId == alertId)
            .MaxAsync(u => (int?)u.Sequence) ?? 0;

        // Create update
        var update = new EmergencyAlertUpdate
        {
            UpdateId = Guid.NewGuid(),
            AlertId = alertId,
            Sequence = lastSequence + 1,
            UpdateType = dto.UpdateType,
            NewSeverity = dto.NewSeverity,
            Title = dto.Title,
            Message = dto.Message,
            NotifyAll = dto.NotifyAll,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<EmergencyAlertUpdate>().Add(update);

        // Update severity if escalating/deescalating
        if (!string.IsNullOrEmpty(dto.NewSeverity))
        {
            alert.Severity = dto.NewSeverity;
        }

        alert.UpdatedBy = userId;
        alert.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Send notifications if requested
        var notifiedCount = 0;
        if (dto.NotifyAll)
        {
            var targetUsers = await GetTargetUsersForAlertAsync(alert);
            notifiedCount = await SendUpdateNotificationsAsync(alert, update, targetUsers);
            update.NotifiedCount = notifiedCount;
            await _context.SaveChangesAsync();
        }

        response.Success = true;
        response.Message = "Update posted successfully";
        response.UpdateId = update.UpdateId;
        response.Sequence = update.Sequence;
        response.NotifiedCount = notifiedCount;

        _logger.LogInformation(
            "Emergency alert update: {AlertNumber} - Update #{Sequence} ({UpdateType})",
            alert.AlertNumber, update.Sequence, dto.UpdateType);

        return response;
    }

    public async Task<ResolveAlertResponseDto> ResolveAlertAsync(
        Guid alertId, ResolveAlertDto dto, Guid userId)
    {
        var response = new ResolveAlertResponseDto();

        var alert = await _context.Set<EmergencyAlert>()
            .FirstOrDefaultAsync(a => a.AlertId == alertId);

        if (alert == null)
        {
            response.Success = false;
            response.Message = "Alert not found";
            return response;
        }

        if (alert.Status != "Active")
        {
            response.Success = false;
            response.Message = "Alert is not active";
            return response;
        }

        alert.Status = dto.ResolutionType == "Cancelled" ? "Cancelled" : "Resolved";
        alert.ResolvedAt = DateTime.UtcNow;
        alert.ResolutionNotes = dto.Notes;
        alert.UpdatedBy = userId;
        alert.UpdatedAt = DateTime.UtcNow;

        // Send all-clear notification
        var allClearCount = 0;
        if (dto.SendAllClear && dto.ResolutionType != "Cancelled")
        {
            var targetUsers = await GetTargetUsersForAlertAsync(alert);
            allClearCount = await SendAllClearNotificationsAsync(
                alert, dto.AllClearMessage ?? "The emergency has been resolved. All clear.", targetUsers);
            alert.AllClearSent = true;
            alert.AllClearAt = DateTime.UtcNow;
        }

        // Add resolution update
        var lastSequence = await _context.Set<EmergencyAlertUpdate>()
            .Where(u => u.AlertId == alertId)
            .MaxAsync(u => (int?)u.Sequence) ?? 0;

        var update = new EmergencyAlertUpdate
        {
            UpdateId = Guid.NewGuid(),
            AlertId = alertId,
            Sequence = lastSequence + 1,
            UpdateType = dto.ResolutionType == "Cancelled" ? "Cancelled" : "Resolution",
            Title = dto.ResolutionType == "Cancelled" ? "Alert Cancelled" : "All Clear",
            Message = dto.Notes ?? (dto.ResolutionType == "Cancelled" ? "Alert has been cancelled" : "Emergency resolved"),
            NotifyAll = dto.SendAllClear,
            NotifiedCount = allClearCount,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<EmergencyAlertUpdate>().Add(update);
        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = dto.ResolutionType == "Cancelled" ? "Alert cancelled" : "Alert resolved";
        response.Status = alert.Status;
        response.ResolvedAt = alert.ResolvedAt;
        response.AllClearSent = alert.AllClearSent;
        response.AllClearNotifiedCount = allClearCount;

        _logger.LogInformation(
            "Emergency alert {ResolutionType}: {AlertNumber}",
            dto.ResolutionType.ToLower(), alert.AlertNumber);

        return response;
    }

    #endregion

    #region Responses

    public async Task<SubmitEmergencyResponseResultDto> SubmitResponseAsync(
        Guid userId, SubmitEmergencyResponseDto dto)
    {
        var response = new SubmitEmergencyResponseResultDto();

        var alert = await _context.Set<EmergencyAlert>()
            .FirstOrDefaultAsync(a => a.AlertId == dto.AlertId);

        if (alert == null)
        {
            response.Success = false;
            response.Message = "Alert not found";
            return response;
        }

        if (alert.Status != "Active")
        {
            response.Success = false;
            response.Message = "Alert is no longer active";
            return response;
        }

        // Check for existing response
        var existingResponse = await _context.Set<EmergencyAlertResponse>()
            .FirstOrDefaultAsync(r => r.AlertId == dto.AlertId && r.UserId == userId);

        // Get user's unit
        var userUnit = await _context.UnitMembers
            .Where(um => um.UserId == userId && um.IsActive)
            .Select(um => um.Unit)
            .FirstOrDefaultAsync();

        if (existingResponse != null)
        {
            // Update existing response
            var oldResponseType = existingResponse.ResponseType;
            existingResponse.ResponseType = dto.ResponseType;
            existingResponse.Message = dto.Message;
            existingResponse.Location = dto.Location;
            existingResponse.PeopleCount = dto.PeopleCount;
            existingResponse.NeedsAssistance = dto.NeedsAssistance;
            existingResponse.AssistanceNeeded = dto.AssistanceNeeded;
            existingResponse.Platform = dto.Platform;
            existingResponse.RespondedAt = DateTime.UtcNow;

            // Update followup flags
            if (dto.NeedsAssistance || dto.ResponseType == "NeedHelp")
            {
                existingResponse.FollowupRequired = true;
                existingResponse.FollowupCompleted = false;
            }

            // Update alert counts
            UpdateAlertResponseCounts(alert, oldResponseType, dto.ResponseType, dto.NeedsAssistance);

            response.ResponseId = existingResponse.ResponseId;
        }
        else
        {
            // Create new response
            var alertResponse = new EmergencyAlertResponse
            {
                ResponseId = Guid.NewGuid(),
                AlertId = dto.AlertId,
                UserId = userId,
                UnitId = userUnit?.UnitId,
                ResponseType = dto.ResponseType,
                Message = dto.Message,
                Location = dto.Location,
                PeopleCount = dto.PeopleCount,
                NeedsAssistance = dto.NeedsAssistance,
                AssistanceNeeded = dto.AssistanceNeeded,
                Platform = dto.Platform,
                RespondedAt = DateTime.UtcNow,
                FollowupRequired = dto.NeedsAssistance || dto.ResponseType == "NeedHelp"
            };

            _context.Set<EmergencyAlertResponse>().Add(alertResponse);

            // Update alert counts
            UpdateAlertResponseCounts(alert, null, dto.ResponseType, dto.NeedsAssistance);
            alert.NoResponseCount = Math.Max(0, alert.NoResponseCount - 1);

            response.ResponseId = alertResponse.ResponseId;
        }

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Response submitted successfully";
        response.ResponseType = dto.ResponseType;
        response.RespondedAt = DateTime.UtcNow;
        response.FollowupRequired = dto.NeedsAssistance || dto.ResponseType == "NeedHelp";

        // Log critical responses
        if (dto.ResponseType == "NeedHelp" || dto.NeedsAssistance)
        {
            _logger.LogWarning(
                "🆘 EMERGENCY HELP NEEDED: Alert {AlertNumber}, User {UserId}, Assistance: {AssistanceNeeded}",
                alert.AlertNumber, userId, dto.AssistanceNeeded ?? "General");
        }

        return response;
    }

    public async Task<EmergencyResponseSearchResultDto> GetResponsesAsync(
        Guid alertId, EmergencyResponseQueryDto query)
    {
        var baseQuery = _context.Set<EmergencyAlertResponse>()
            .Include(r => r.User)
            .Include(r => r.Unit).ThenInclude(u => u!.Building)
            .Where(r => r.AlertId == alertId)
            .AsQueryable();

        if (!string.IsNullOrEmpty(query.ResponseType))
            baseQuery = baseQuery.Where(r => r.ResponseType == query.ResponseType);

        if (query.NeedsAssistance.HasValue)
            baseQuery = baseQuery.Where(r => r.NeedsAssistance == query.NeedsAssistance.Value);

        if (query.FollowupRequired.HasValue)
            baseQuery = baseQuery.Where(r => r.FollowupRequired == query.FollowupRequired.Value);

        if (query.FollowupCompleted.HasValue)
            baseQuery = baseQuery.Where(r => r.FollowupCompleted == query.FollowupCompleted.Value);

        var totalCount = await baseQuery.CountAsync();

        var responses = await baseQuery
            .OrderByDescending(r => r.RespondedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        // Build summary
        var allResponses = await _context.Set<EmergencyAlertResponse>()
            .Where(r => r.AlertId == alertId)
            .ToListAsync();

        var summary = new ResponseSummaryDto
        {
            TotalResponses = allResponses.Count,
            Safe = allResponses.Count(r => r.ResponseType == "Safe"),
            NeedHelp = allResponses.Count(r => r.ResponseType == "NeedHelp"),
            Evacuated = allResponses.Count(r => r.ResponseType == "Evacuated"),
            NotAffected = allResponses.Count(r => r.ResponseType == "NotAffected"),
            Acknowledged = allResponses.Count(r => r.ResponseType == "Acknowledged"),
            NeedsAssistance = allResponses.Count(r => r.NeedsAssistance),
            PendingFollowup = allResponses.Count(r => r.FollowupRequired && !r.FollowupCompleted)
        };

        return new EmergencyResponseSearchResultDto
        {
            Responses = responses.Select(r => new EmergencyResponseDto
            {
                ResponseId = r.ResponseId,
                AlertId = r.AlertId,
                UserId = r.UserId,
                UserName = r.User?.FullName ?? "Unknown",
                UnitNumber = r.Unit?.UnitNumber,
                BuildingName = r.Unit?.Building?.Name,
                ResponseType = r.ResponseType,
                Message = r.Message,
                Location = r.Location,
                PeopleCount = r.PeopleCount,
                NeedsAssistance = r.NeedsAssistance,
                AssistanceNeeded = r.AssistanceNeeded,
                Platform = r.Platform,
                RespondedAt = r.RespondedAt,
                FollowupRequired = r.FollowupRequired,
                FollowupCompleted = r.FollowupCompleted,
                FollowupNotes = r.FollowupNotes
            }).ToList(),
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            Summary = summary
        };
    }

    public async Task<bool> CompleteFollowupAsync(CompleteFollowupDto dto, Guid userId)
    {
        var response = await _context.Set<EmergencyAlertResponse>()
            .FirstOrDefaultAsync(r => r.ResponseId == dto.ResponseId);

        if (response == null)
            return false;

        response.FollowupCompleted = true;
        response.FollowupNotes = dto.Notes;
        response.FollowupBy = userId;
        response.FollowupAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    private void UpdateAlertResponseCounts(
        EmergencyAlert alert, string? oldType, string newType, bool needsAssistance)
    {
        // Decrement old type count
        if (!string.IsNullOrEmpty(oldType))
        {
            switch (oldType)
            {
                case "Safe": alert.SafeCount = Math.Max(0, alert.SafeCount - 1); break;
                case "NeedHelp": alert.NeedHelpCount = Math.Max(0, alert.NeedHelpCount - 1); break;
                case "Evacuated": alert.EvacuatedCount = Math.Max(0, alert.EvacuatedCount - 1); break;
                case "Acknowledged": alert.AcknowledgedCount = Math.Max(0, alert.AcknowledgedCount - 1); break;
            }
        }

        // Increment new type count
        switch (newType)
        {
            case "Safe": alert.SafeCount++; break;
            case "NeedHelp": alert.NeedHelpCount++; break;
            case "Evacuated": alert.EvacuatedCount++; break;
            case "Acknowledged": 
            case "NotAffected":
                alert.AcknowledgedCount++; 
                break;
        }
    }

    #endregion

    #region Emergency Contacts

    public async Task<EmergencyContactDto?> CreateContactAsync(
        Guid societyId, CreateEmergencyContactDto dto)
    {
        var contact = new EmergencyContact
        {
            ContactId = Guid.NewGuid(),
            SocietyId = societyId,
            ContactType = dto.ContactType,
            Name = dto.Name,
            Phone = dto.Phone,
            AlternatePhone = dto.AlternatePhone,
            Address = dto.Address,
            Notes = dto.Notes,
            DisplayOrder = dto.DisplayOrder,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<EmergencyContact>().Add(contact);
        await _context.SaveChangesAsync();

        return MapToContactDto(contact);
    }

    public async Task<EmergencyContactDto?> UpdateContactAsync(
        Guid contactId, UpdateEmergencyContactDto dto)
    {
        var contact = await _context.Set<EmergencyContact>()
            .FirstOrDefaultAsync(c => c.ContactId == contactId);

        if (contact == null)
            return null;

        if (!string.IsNullOrEmpty(dto.ContactType))
            contact.ContactType = dto.ContactType;
        if (!string.IsNullOrEmpty(dto.Name))
            contact.Name = dto.Name;
        if (!string.IsNullOrEmpty(dto.Phone))
            contact.Phone = dto.Phone;
        if (dto.AlternatePhone != null)
            contact.AlternatePhone = dto.AlternatePhone;
        if (dto.Address != null)
            contact.Address = dto.Address;
        if (dto.Notes != null)
            contact.Notes = dto.Notes;
        if (dto.DisplayOrder.HasValue)
            contact.DisplayOrder = dto.DisplayOrder.Value;
        if (dto.IsActive.HasValue)
            contact.IsActive = dto.IsActive.Value;

        contact.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return MapToContactDto(contact);
    }

    public async Task<List<EmergencyContactDto>> GetContactsAsync(Guid societyId)
    {
        var contacts = await _context.Set<EmergencyContact>()
            .Where(c => c.SocietyId == societyId && c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.ContactType)
            .ToListAsync();

        return contacts.Select(MapToContactDto).ToList();
    }

    public async Task<bool> DeleteContactAsync(Guid contactId)
    {
        var contact = await _context.Set<EmergencyContact>()
            .FirstOrDefaultAsync(c => c.ContactId == contactId);

        if (contact == null)
            return false;

        _context.Set<EmergencyContact>().Remove(contact);
        await _context.SaveChangesAsync();

        return true;
    }

    #endregion

    #region User Endpoints

    public async Task<UserActiveAlertsDto> GetUserActiveAlertsAsync(Guid userId, Guid societyId)
    {
        // Get user's units
        var userUnitIds = await _context.UnitMembers
            .Where(um => um.UserId == userId && um.IsActive)
            .Select(um => um.UnitId)
            .ToListAsync();

        // Get active alerts for society (need to filter by target)
        var activeAlerts = await _context.Set<EmergencyAlert>()
            .Include(a => a.Updates.OrderBy(u => u.Sequence))
            .Where(a => a.SocietyId == societyId && a.Status == "Active")
            .OrderByDescending(a => a.Severity == "Evacuation")
            .ThenByDescending(a => a.Severity == "Critical")
            .ThenByDescending(a => a.IssuedAt)
            .ToListAsync();

        // Get user's responses
        var userResponses = await _context.Set<EmergencyAlertResponse>()
            .Where(r => r.UserId == userId)
            .ToDictionaryAsync(r => r.AlertId, r => r);

        var result = new UserActiveAlertsDto
        {
            TotalActive = activeAlerts.Count
        };

        foreach (var alert in activeAlerts)
        {
            // Check if user is in target area
            if (!IsUserInTargetArea(alert, userUnitIds))
                continue;

            userResponses.TryGetValue(alert.AlertId, out var userResponse);

            result.Alerts.Add(new UserEmergencyAlertDto
            {
                AlertId = alert.AlertId,
                AlertNumber = alert.AlertNumber,
                EmergencyType = alert.EmergencyType,
                EmergencyTypeDisplay = GetEmergencyTypeDisplay(alert.EmergencyType),
                Severity = alert.Severity,
                SeverityColor = GetSeverityColor(alert.Severity),
                Title = alert.Title,
                Message = alert.Message,
                Instructions = alert.Instructions,
                AffectedArea = alert.AffectedArea,
                ImageUrl = alert.ImageUrl,
                EmergencyContact = alert.EmergencyContact,
                EmergencyPhone = alert.EmergencyPhone,
                Status = alert.Status,
                RequireAcknowledgment = alert.RequireAcknowledgment,
                EnableResponse = alert.EnableResponse,
                HasResponded = userResponse != null,
                MyResponse = userResponse?.ResponseType,
                MyResponseAt = userResponse?.RespondedAt,
                IssuedAt = alert.IssuedAt,
                ResolvedAt = alert.ResolvedAt,
                AllClearSent = alert.AllClearSent,
                Updates = alert.Updates.Select(u => new EmergencyAlertUpdateDto
                {
                    UpdateId = u.UpdateId,
                    Sequence = u.Sequence,
                    UpdateType = u.UpdateType,
                    NewSeverity = u.NewSeverity,
                    Title = u.Title,
                    Message = u.Message,
                    CreatedAt = u.CreatedAt
                }).ToList()
            });

            if ((alert.RequireAcknowledgment || alert.EnableResponse) && userResponse == null)
            {
                result.RequiringResponse++;
            }
        }

        return result;
    }

    public async Task<UserEmergencyAlertDto?> GetUserAlertAsync(Guid alertId, Guid userId)
    {
        var alert = await _context.Set<EmergencyAlert>()
            .Include(a => a.Updates.OrderBy(u => u.Sequence))
            .FirstOrDefaultAsync(a => a.AlertId == alertId);

        if (alert == null)
            return null;

        var userResponse = await _context.Set<EmergencyAlertResponse>()
            .FirstOrDefaultAsync(r => r.AlertId == alertId && r.UserId == userId);

        return new UserEmergencyAlertDto
        {
            AlertId = alert.AlertId,
            AlertNumber = alert.AlertNumber,
            EmergencyType = alert.EmergencyType,
            EmergencyTypeDisplay = GetEmergencyTypeDisplay(alert.EmergencyType),
            Severity = alert.Severity,
            SeverityColor = GetSeverityColor(alert.Severity),
            Title = alert.Title,
            Message = alert.Message,
            Instructions = alert.Instructions,
            AffectedArea = alert.AffectedArea,
            ImageUrl = alert.ImageUrl,
            EmergencyContact = alert.EmergencyContact,
            EmergencyPhone = alert.EmergencyPhone,
            Status = alert.Status,
            RequireAcknowledgment = alert.RequireAcknowledgment,
            EnableResponse = alert.EnableResponse,
            HasResponded = userResponse != null,
            MyResponse = userResponse?.ResponseType,
            MyResponseAt = userResponse?.RespondedAt,
            IssuedAt = alert.IssuedAt,
            ResolvedAt = alert.ResolvedAt,
            AllClearSent = alert.AllClearSent,
            Updates = alert.Updates.Select(u => new EmergencyAlertUpdateDto
            {
                UpdateId = u.UpdateId,
                Sequence = u.Sequence,
                UpdateType = u.UpdateType,
                NewSeverity = u.NewSeverity,
                Title = u.Title,
                Message = u.Message,
                CreatedAt = u.CreatedAt
            }).ToList()
        };
    }

    private bool IsUserInTargetArea(EmergencyAlert alert, List<Guid> userUnitIds)
    {
        if (alert.TargetScope == "Society")
            return true;

        // For more specific scopes, would need to check unit buildings/wings/floors
        // Simplified: assume all users in society are targets
        return true;
    }

    #endregion

    #region Dashboard & Statistics

    public async Task<EmergencyDashboardDto> GetDashboardAsync(Guid societyId)
    {
        var dashboard = new EmergencyDashboardDto
        {
            SocietyId = societyId
        };

        // Active alerts
        var activeAlerts = await _context.Set<EmergencyAlert>()
            .Where(a => a.SocietyId == societyId && a.Status == "Active")
            .OrderByDescending(a => a.Severity == "Evacuation")
            .ThenByDescending(a => a.Severity == "Critical")
            .ThenByDescending(a => a.IssuedAt)
            .ToListAsync();

        dashboard.ActiveAlerts = activeAlerts.Select(MapToAlertSummaryDto).ToList();
        dashboard.TotalActiveAlerts = activeAlerts.Count;
        dashboard.CriticalAlerts = activeAlerts.Count(a => a.Severity == "Critical" || a.Severity == "Evacuation");
        dashboard.NeedHelpCount = activeAlerts.Sum(a => a.NeedHelpCount);
        dashboard.PendingResponses = activeAlerts.Sum(a => a.NoResponseCount);

        // Pending followups
        var alertIds = activeAlerts.Select(a => a.AlertId).ToList();
        dashboard.PendingFollowups = await _context.Set<EmergencyAlertResponse>()
            .CountAsync(r => alertIds.Contains(r.AlertId) && r.FollowupRequired && !r.FollowupCompleted);

        // Emergency contacts
        dashboard.EmergencyContacts = await GetContactsAsync(societyId);

        // Recent activity
        var recentResponses = await _context.Set<EmergencyAlertResponse>()
            .Include(r => r.Alert)
            .Include(r => r.User)
            .Where(r => r.Alert != null && r.Alert.SocietyId == societyId)
            .OrderByDescending(r => r.RespondedAt)
            .Take(10)
            .Select(r => new RecentAlertActivityDto
            {
                AlertId = r.AlertId,
                AlertNumber = r.Alert!.AlertNumber,
                ActivityType = "Response",
                Description = $"{r.User!.FullName} responded: {r.ResponseType}",
                UserName = r.User.FullName,
                Timestamp = r.RespondedAt
            })
            .ToListAsync();

        dashboard.RecentActivity = recentResponses;

        return dashboard;
    }

    public async Task<EmergencyAlertStatisticsDto> GetStatisticsAsync(
        Guid societyId, DateTime? fromDate, DateTime? toDate)
    {
        var from = fromDate ?? DateTime.Today.AddMonths(-12);
        var to = toDate ?? DateTime.Today;

        var alerts = await _context.Set<EmergencyAlert>()
            .Where(a => a.SocietyId == societyId &&
                       a.IssuedAt >= from &&
                       a.IssuedAt < to.AddDays(1))
            .ToListAsync();

        var stats = new EmergencyAlertStatisticsDto
        {
            SocietyId = societyId,
            FromDate = from,
            ToDate = to,
            TotalAlerts = alerts.Count,
            ActiveAlerts = alerts.Count(a => a.Status == "Active"),
            ResolvedAlerts = alerts.Count(a => a.Status == "Resolved"),
            CancelledAlerts = alerts.Count(a => a.Status == "Cancelled")
        };

        // Average resolution time
        var resolvedAlerts = alerts.Where(a => a.ResolvedAt.HasValue).ToList();
        if (resolvedAlerts.Count > 0)
        {
            stats.AverageResolutionTimeMinutes = resolvedAlerts
                .Average(a => (a.ResolvedAt!.Value - a.IssuedAt).TotalMinutes);
        }

        // Average response/acknowledgment rates
        var alertsWithResponses = alerts.Where(a => a.TargetCount > 0).ToList();
        if (alertsWithResponses.Count > 0)
        {
            stats.AverageResponseRate = alertsWithResponses
                .Average(a => (double)(a.SafeCount + a.NeedHelpCount + a.EvacuatedCount + a.AcknowledgedCount) / a.TargetCount * 100);
            stats.AverageAcknowledgmentRate = alertsWithResponses
                .Average(a => (double)a.AcknowledgedCount / a.TargetCount * 100);
        }

        // By type
        stats.ByEmergencyType = alerts.GroupBy(a => a.EmergencyType)
            .ToDictionary(g => g.Key, g => g.Count());

        // By severity
        stats.BySeverity = alerts.GroupBy(a => a.Severity)
            .ToDictionary(g => g.Key, g => g.Count());

        // By status
        stats.ByStatus = alerts.GroupBy(a => a.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        // Monthly stats
        var monthlyGroups = alerts.GroupBy(a => new { a.IssuedAt.Year, a.IssuedAt.Month });
        foreach (var group in monthlyGroups.OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month))
        {
            var resolved = group.Where(a => a.ResolvedAt.HasValue).ToList();
            stats.MonthlyStats.Add(new MonthlyAlertStatsDto
            {
                Year = group.Key.Year,
                Month = group.Key.Month,
                MonthName = new DateTime(group.Key.Year, group.Key.Month, 1).ToString("MMM yyyy"),
                TotalAlerts = group.Count(),
                CriticalAlerts = group.Count(a => a.Severity == "Critical" || a.Severity == "Evacuation"),
                AverageResponseTimeMinutes = resolved.Count > 0
                    ? (int)resolved.Average(a => (a.ResolvedAt!.Value - a.IssuedAt).TotalMinutes)
                    : 0
            });
        }

        // Recent alerts
        stats.RecentAlerts = alerts
            .OrderByDescending(a => a.IssuedAt)
            .Take(5)
            .Select(MapToAlertSummaryDto)
            .ToList();

        return stats;
    }

    #endregion

    #region Background Processing

    public async Task ProcessExpiredAlertsAsync()
    {
        var expiredAlerts = await _context.Set<EmergencyAlert>()
            .Where(a => a.Status == "Active" &&
                       a.AutoExpireHours.HasValue &&
                       a.IssuedAt.AddHours(a.AutoExpireHours.Value) < DateTime.UtcNow)
            .ToListAsync();

        foreach (var alert in expiredAlerts)
        {
            alert.Status = "Expired";
            alert.ResolvedAt = DateTime.UtcNow;
            alert.ResolutionNotes = "Auto-expired";
            alert.UpdatedAt = DateTime.UtcNow;

            _logger.LogInformation(
                "Emergency alert auto-expired: {AlertNumber}",
                alert.AlertNumber);
        }

        if (expiredAlerts.Count > 0)
        {
            await _context.SaveChangesAsync();
        }
    }

    public async Task ProcessAlertRepeatsAsync()
    {
        var alertsToRepeat = await _context.Set<EmergencyAlert>()
            .Where(a => a.Status == "Active" &&
                       a.RepeatIntervalMinutes.HasValue &&
                       (a.LastRepeatAt == null ||
                        a.LastRepeatAt.Value.AddMinutes(a.RepeatIntervalMinutes.Value) < DateTime.UtcNow))
            .ToListAsync();

        foreach (var alert in alertsToRepeat)
        {
            try
            {
                // Get non-responded users
                var respondedUserIds = await _context.Set<EmergencyAlertResponse>()
                    .Where(r => r.AlertId == alert.AlertId)
                    .Select(r => r.UserId)
                    .ToListAsync();

                var targetUsers = await GetTargetUsersForAlertAsync(alert);
                var nonRespondedUsers = targetUsers.Where(u => !respondedUserIds.Contains(u.UserId)).ToList();

                if (nonRespondedUsers.Count > 0)
                {
                    await SendAlertNotificationsAsync(alert, nonRespondedUsers);
                    alert.LastRepeatAt = DateTime.UtcNow;
                    alert.RepeatCount++;

                    _logger.LogInformation(
                        "Emergency alert repeated: {AlertNumber} - {Count} non-responders",
                        alert.AlertNumber, nonRespondedUsers.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to repeat alert {AlertNumber}", alert.AlertNumber);
            }
        }

        if (alertsToRepeat.Count > 0)
        {
            await _context.SaveChangesAsync();
        }
    }

    #endregion

    #region Private Helpers

    private async Task<List<User>> GetTargetUsersAsync(Guid societyId, IssueEmergencyAlertDto dto)
    {
        var query = _context.Users
            .Include(u => u.UnitMemberships)
                .ThenInclude(um => um.Unit)
            .Where(u => u.Status == 1);

        var societyUnitIds = await _context.Units
            .Where(u => u.SocietyId == societyId)
            .Select(u => u.UnitId)
            .ToListAsync();

        switch (dto.TargetScope.ToLower())
        {
            case "building":
                if (dto.TargetBuildingIds.Count > 0)
                {
                    var buildingUnitIds = await _context.Units
                        .Where(u => u.BuildingId.HasValue && dto.TargetBuildingIds.Contains(u.BuildingId.Value))
                        .Select(u => u.UnitId)
                        .ToListAsync();
                    query = query.Where(u => u.UnitMemberships.Any(um => buildingUnitIds.Contains(um.UnitId)));
                }
                break;

            case "wing":
                if (dto.TargetWingIds.Count > 0)
                {
                    var wingUnitIds = await _context.Units
                        .Where(u => u.WingId.HasValue && dto.TargetWingIds.Contains(u.WingId.Value))
                        .Select(u => u.UnitId)
                        .ToListAsync();
                    query = query.Where(u => u.UnitMemberships.Any(um => wingUnitIds.Contains(um.UnitId)));
                }
                break;

            case "floor":
                if (dto.TargetBuildingIds.Count > 0 && dto.TargetFloors.Count > 0)
                {
                    var floorUnitIds = await _context.Units
                        .Where(u => u.BuildingId.HasValue && 
                                   dto.TargetBuildingIds.Contains(u.BuildingId.Value) &&
                                   dto.TargetFloors.Contains(u.Floor))
                        .Select(u => u.UnitId)
                        .ToListAsync();
                    query = query.Where(u => u.UnitMemberships.Any(um => floorUnitIds.Contains(um.UnitId)));
                }
                break;

            default: // Society
                query = query.Where(u => u.UnitMemberships.Any(um => societyUnitIds.Contains(um.UnitId)));
                break;
        }

        return await query.DistinctBy(u => u.UserId).ToListAsync();
    }

    private async Task<List<User>> GetTargetUsersForAlertAsync(EmergencyAlert alert)
    {
        var dto = new IssueEmergencyAlertDto
        {
            TargetScope = alert.TargetScope,
            TargetBuildingIds = !string.IsNullOrEmpty(alert.TargetBuildingIdsJson)
                ? JsonSerializer.Deserialize<List<Guid>>(alert.TargetBuildingIdsJson) ?? []
                : [],
            TargetWingIds = !string.IsNullOrEmpty(alert.TargetWingIdsJson)
                ? JsonSerializer.Deserialize<List<Guid>>(alert.TargetWingIdsJson) ?? []
                : [],
            TargetFloors = !string.IsNullOrEmpty(alert.TargetFloorsJson)
                ? JsonSerializer.Deserialize<List<int>>(alert.TargetFloorsJson) ?? []
                : []
        };

        return await GetTargetUsersAsync(alert.SocietyId, dto);
    }

    private async Task<int> SendAlertNotificationsAsync(EmergencyAlert alert, List<User> targetUsers)
    {
        var channels = alert.Channels.Split(',').Select(c => c.Trim().ToLower()).ToList();
        var deliveredCount = 0;

        // Get users with device tokens
        var userIds = targetUsers.Select(u => u.UserId).ToList();
        var usersWithTokens = await _context.UserDeviceTokens
            .Where(dt => userIds.Contains(dt.UserId) && dt.IsActive)
            .Select(dt => dt.UserId)
            .Distinct()
            .ToListAsync();

        foreach (var user in targetUsers)
        {
            var userDelivered = false;

            // Send push notification (highest priority for emergencies)
            if (channels.Contains("push") && usersWithTokens.Contains(user.UserId))
            {
                try
                {
                    var pushResult = await SendEmergencyPushAsync(alert, user);
                    if (pushResult)
                    {
                        userDelivered = true;
                        await LogDelivery(alert.AlertId, user.UserId, "Push", "Sent");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed push for emergency {AlertNumber} to {UserId}", 
                        alert.AlertNumber, user.UserId);
                    await LogDelivery(alert.AlertId, user.UserId, "Push", "Failed", ex.Message);
                }
            }

            // Send SMS (critical for emergencies)
            if (channels.Contains("sms") && !string.IsNullOrEmpty(user.Mobile))
            {
                try
                {
                    var smsMessage = BuildEmergencySmsMessage(alert);
                    await _smsService.SendSmsAsync(user.Mobile, smsMessage);
                    userDelivered = true;
                    await LogDelivery(alert.AlertId, user.UserId, "SMS", "Sent");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed SMS for emergency {AlertNumber} to {Mobile}", 
                        alert.AlertNumber, user.Mobile);
                    await LogDelivery(alert.AlertId, user.UserId, "SMS", "Failed", ex.Message);
                }
            }

            // Send email
            if (channels.Contains("email") && !string.IsNullOrEmpty(user.Email))
            {
                try
                {
                    await _emailService.SendEmailAsync(
                        user.Email,
                        $"🚨 EMERGENCY: {alert.Title}",
                        BuildEmergencyEmailBody(alert));
                    userDelivered = true;
                    await LogDelivery(alert.AlertId, user.UserId, "Email", "Sent");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed email for emergency {AlertNumber}", alert.AlertNumber);
                    await LogDelivery(alert.AlertId, user.UserId, "Email", "Failed", ex.Message);
                }
            }

            if (userDelivered)
                deliveredCount++;
        }

        return deliveredCount;
    }

    private async Task<bool> SendEmergencyPushAsync(EmergencyAlert alert, User user)
    {
        var payload = new PushNotificationPayload
        {
            Title = $"🚨 {GetSeverityEmoji(alert.Severity)} {alert.Title}",
            Body = alert.Message,
            ImageUrl = alert.ImageUrl,
            DeepLink = $"/emergency/{alert.AlertId}",
            ClickAction = "OPEN_EMERGENCY_ALERT",
            NotificationType = "EmergencyAlert",
            ChannelId = "emergency_alerts",
            Priority = PushNotificationPriority.High,
            Sound = "emergency_alarm",
            Data = new Dictionary<string, string>
            {
                ["alertId"] = alert.AlertId.ToString(),
                ["alertNumber"] = alert.AlertNumber,
                ["emergencyType"] = alert.EmergencyType,
                ["severity"] = alert.Severity,
                ["requiresResponse"] = (alert.RequireAcknowledgment || alert.EnableResponse).ToString(),
                ["bypassQuietHours"] = alert.BypassQuietHours.ToString()
            }
        };

        var result = await _pushNotificationService.SendToUserAsync(user.UserId, payload);
        return result.Success;
    }

    private async Task<int> SendUpdateNotificationsAsync(
        EmergencyAlert alert, EmergencyAlertUpdate update, List<User> targetUsers)
    {
        var deliveredCount = 0;
        var userIds = targetUsers.Select(u => u.UserId).ToList();
        var usersWithTokens = await _context.UserDeviceTokens
            .Where(dt => userIds.Contains(dt.UserId) && dt.IsActive)
            .Select(dt => dt.UserId)
            .Distinct()
            .ToListAsync();

        foreach (var user in targetUsers)
        {
            if (usersWithTokens.Contains(user.UserId))
            {
                try
                {
                    var payload = new PushNotificationPayload
                    {
                        Title = $"📢 Update: {update.Title}",
                        Body = update.Message,
                        DeepLink = $"/emergency/{alert.AlertId}",
                        NotificationType = "EmergencyUpdate",
                        ChannelId = "emergency_alerts",
                        Priority = PushNotificationPriority.High,
                        Data = new Dictionary<string, string>
                        {
                            ["alertId"] = alert.AlertId.ToString(),
                            ["updateId"] = update.UpdateId.ToString(),
                            ["updateType"] = update.UpdateType,
                            ["sequence"] = update.Sequence.ToString()
                        }
                    };

                    var result = await _pushNotificationService.SendToUserAsync(user.UserId, payload);
                    if (result.Success) deliveredCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send update notification");
                }
            }
        }

        return deliveredCount;
    }

    private async Task<int> SendAllClearNotificationsAsync(
        EmergencyAlert alert, string message, List<User> targetUsers)
    {
        var deliveredCount = 0;
        var userIds = targetUsers.Select(u => u.UserId).ToList();
        var usersWithTokens = await _context.UserDeviceTokens
            .Where(dt => userIds.Contains(dt.UserId) && dt.IsActive)
            .Select(dt => dt.UserId)
            .Distinct()
            .ToListAsync();

        foreach (var user in targetUsers)
        {
            if (usersWithTokens.Contains(user.UserId))
            {
                try
                {
                    var payload = new PushNotificationPayload
                    {
                        Title = "✅ ALL CLEAR",
                        Body = message,
                        DeepLink = $"/emergency/{alert.AlertId}",
                        NotificationType = "EmergencyAllClear",
                        ChannelId = "emergency_alerts",
                        Priority = PushNotificationPriority.High,
                        Data = new Dictionary<string, string>
                        {
                            ["alertId"] = alert.AlertId.ToString(),
                            ["alertNumber"] = alert.AlertNumber,
                            ["allClear"] = "true"
                        }
                    };

                    var result = await _pushNotificationService.SendToUserAsync(user.UserId, payload);
                    if (result.Success) deliveredCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send all-clear notification");
                }
            }

            // Also send SMS for all-clear
            if (!string.IsNullOrEmpty(user.Mobile))
            {
                try
                {
                    await _smsService.SendSmsAsync(user.Mobile, 
                        $"✅ ALL CLEAR - {alert.AlertNumber}: {message}");
                }
                catch { /* SMS failure shouldn't block */ }
            }
        }

        return deliveredCount;
    }

    private static string BuildEmergencySmsMessage(EmergencyAlert alert)
    {
        var emoji = GetSeverityEmoji(alert.Severity);
        var msg = $"{emoji} EMERGENCY ({alert.Severity}): {alert.Title}. {alert.Message}";
        
        if (!string.IsNullOrEmpty(alert.Instructions))
        {
            msg += $" Instructions: {alert.Instructions}";
        }

        if (!string.IsNullOrEmpty(alert.EmergencyPhone))
        {
            msg += $" Emergency: {alert.EmergencyPhone}";
        }

        // Truncate for SMS
        return msg.Length > 300 ? msg[..297] + "..." : msg;
    }

    private static string BuildEmergencyEmailBody(EmergencyAlert alert)
    {
        var severityColor = GetSeverityColor(alert.Severity);
        return $@"
            <html>
            <body style='font-family: Arial, sans-serif;'>
                <div style='background: {severityColor}; color: white; padding: 20px; text-align: center;'>
                    <h1>🚨 EMERGENCY ALERT 🚨</h1>
                    <h2>{alert.Title}</h2>
                    <p>Severity: <strong>{alert.Severity.ToUpper()}</strong></p>
                </div>
                <div style='padding: 20px;'>
                    <p style='font-size: 18px;'>{alert.Message}</p>
                    {(!string.IsNullOrEmpty(alert.Instructions) ? $"<h3>Instructions:</h3><p>{alert.Instructions}</p>" : "")}
                    {(!string.IsNullOrEmpty(alert.AffectedArea) ? $"<p><strong>Affected Area:</strong> {alert.AffectedArea}</p>" : "")}
                    {(!string.IsNullOrEmpty(alert.EmergencyPhone) ? $"<p><strong>Emergency Contact:</strong> {alert.EmergencyContact} - {alert.EmergencyPhone}</p>" : "")}
                </div>
                <div style='background: #f5f5f5; padding: 15px; text-align: center;'>
                    <p>Alert #{alert.AlertNumber} | Issued: {alert.IssuedAt:g}</p>
                    <p>Please respond via the app to confirm your safety.</p>
                </div>
            </body>
            </html>";
    }

    private async Task LogDelivery(Guid alertId, Guid userId, string channel, string status, string? error = null)
    {
        var delivery = new EmergencyAlertDelivery
        {
            DeliveryId = Guid.NewGuid(),
            AlertId = alertId,
            UserId = userId,
            Channel = channel,
            Status = status,
            SentAt = DateTime.UtcNow,
            DeliveredAt = status == "Sent" ? DateTime.UtcNow : null,
            ErrorMessage = error
        };

        _context.Set<EmergencyAlertDelivery>().Add(delivery);
    }

    private async Task LogAlertNotificationAsync(EmergencyAlert alert, int targetCount, int deliveredCount)
    {
        var notificationLog = new NotificationLog
        {
            NotificationId = Guid.NewGuid(),
            SocietyId = alert.SocietyId,
            NotificationType = "EmergencyAlert",
            EntityType = "EmergencyAlert",
            EntityId = alert.AlertId,
            Title = alert.Title,
            Body = alert.Message,
            DeepLink = $"/emergency/{alert.AlertId}",
            Priority = "Critical",
            Channels = alert.Channels,
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<NotificationLog>().Add(notificationLog);
        await _context.SaveChangesAsync();
    }

    private async Task<string> GenerateAlertNumberAsync(Guid societyId)
    {
        var year = DateTime.UtcNow.Year;

        var sequence = await _context.Set<EmergencyAlertSequence>()
            .FirstOrDefaultAsync(s => s.SocietyId == societyId && s.Year == year);

        if (sequence == null)
        {
            sequence = new EmergencyAlertSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                Year = year,
                LastSequence = 0,
                Prefix = "EA"
            };
            _context.Set<EmergencyAlertSequence>().Add(sequence);
        }

        sequence.LastSequence++;
        await _context.SaveChangesAsync();

        return $"{sequence.Prefix}-{sequence.Year}-{sequence.LastSequence:D4}";
    }

    private async Task<string?> UploadImageAsync(string base64Image)
    {
        try
        {
            var imageData = Convert.FromBase64String(base64Image);
            var fileName = $"alert-{Guid.NewGuid():N}.jpg";
            using var stream = new MemoryStream(imageData);
            var result = await _blobStorageService.UploadFileAsync(
                AlertImagesContainer, fileName, stream, "image/jpeg");
            return result.Success ? result.FileUrl : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to upload alert image");
            return null;
        }
    }

    private static string GetSeverityEmoji(string severity) => severity.ToLower() switch
    {
        "advisory" => "ℹ️",
        "warning" => "⚠️",
        "critical" => "🚨",
        "evacuation" => "🏃",
        _ => "⚠️"
    };

    private static string GetSeverityColor(string severity) => severity.ToLower() switch
    {
        "advisory" => "#17a2b8",
        "warning" => "#ffc107",
        "critical" => "#dc3545",
        "evacuation" => "#6f42c1",
        _ => "#ffc107"
    };

    private static string GetEmergencyTypeDisplay(string type) => type.ToLower() switch
    {
        "fire" => "🔥 Fire",
        "medical" => "🏥 Medical Emergency",
        "security" => "🔒 Security Alert",
        "naturaldisaster" => "🌊 Natural Disaster",
        "infrastructure" => "🏗️ Infrastructure",
        "gasleak" => "💨 Gas Leak",
        "watersupply" => "💧 Water Supply",
        "poweroutage" => "⚡ Power Outage",
        "elevator" => "🛗 Elevator Emergency",
        "intruderalert" => "👤 Intruder Alert",
        _ => type
    };

    private static EmergencyAlertDto MapToAlertDto(EmergencyAlert alert)
    {
        var responseTotal = alert.SafeCount + alert.NeedHelpCount + alert.EvacuatedCount + alert.AcknowledgedCount;
        
        return new EmergencyAlertDto
        {
            AlertId = alert.AlertId,
            AlertNumber = alert.AlertNumber,
            EmergencyType = alert.EmergencyType,
            EmergencyTypeDisplay = GetEmergencyTypeDisplay(alert.EmergencyType),
            Severity = alert.Severity,
            SeverityDisplay = alert.Severity,
            Title = alert.Title,
            Message = alert.Message,
            Instructions = alert.Instructions,
            TargetScope = alert.TargetScope,
            AffectedArea = alert.AffectedArea,
            Channels = alert.Channels,
            Status = alert.Status,
            ImageUrl = alert.ImageUrl,
            EmergencyContact = alert.EmergencyContact,
            EmergencyPhone = alert.EmergencyPhone,
            TargetCount = alert.TargetCount,
            DeliveredCount = alert.DeliveredCount,
            AcknowledgedCount = alert.AcknowledgedCount,
            SafeCount = alert.SafeCount,
            NeedHelpCount = alert.NeedHelpCount,
            EvacuatedCount = alert.EvacuatedCount,
            NoResponseCount = alert.NoResponseCount,
            AcknowledgmentRate = alert.TargetCount > 0 
                ? Math.Round((double)responseTotal / alert.TargetCount * 100, 1) 
                : 0,
            ResponseRate = alert.TargetCount > 0 
                ? Math.Round((double)responseTotal / alert.TargetCount * 100, 1) 
                : 0,
            IssuedAt = alert.IssuedAt,
            ResolvedAt = alert.ResolvedAt,
            ResolutionNotes = alert.ResolutionNotes,
            AllClearSent = alert.AllClearSent,
            AllClearAt = alert.AllClearAt,
            AutoExpireHours = alert.AutoExpireHours,
            RepeatIntervalMinutes = alert.RepeatIntervalMinutes,
            RepeatCount = alert.RepeatCount,
            IssuedByName = alert.CreatedByUser?.FullName,
            CreatedAt = alert.CreatedAt,
            Updates = alert.Updates.Select(u => new EmergencyAlertUpdateDto
            {
                UpdateId = u.UpdateId,
                Sequence = u.Sequence,
                UpdateType = u.UpdateType,
                NewSeverity = u.NewSeverity,
                Title = u.Title,
                Message = u.Message,
                NotifiedCount = u.NotifiedCount,
                CreatedByName = u.CreatedByUser?.FullName,
                CreatedAt = u.CreatedAt
            }).ToList()
        };
    }

    private static EmergencyAlertSummaryDto MapToAlertSummaryDto(EmergencyAlert alert)
    {
        return new EmergencyAlertSummaryDto
        {
            AlertId = alert.AlertId,
            AlertNumber = alert.AlertNumber,
            EmergencyType = alert.EmergencyType,
            Severity = alert.Severity,
            Title = alert.Title,
            TargetScope = alert.TargetScope,
            AffectedArea = alert.AffectedArea,
            Status = alert.Status,
            TargetCount = alert.TargetCount,
            AcknowledgedCount = alert.AcknowledgedCount + alert.SafeCount + alert.NeedHelpCount + alert.EvacuatedCount,
            NeedHelpCount = alert.NeedHelpCount,
            IssuedAt = alert.IssuedAt,
            ResolvedAt = alert.ResolvedAt
        };
    }

    private static EmergencyContactDto MapToContactDto(EmergencyContact contact)
    {
        return new EmergencyContactDto
        {
            ContactId = contact.ContactId,
            ContactType = contact.ContactType,
            ContactTypeDisplay = contact.ContactType switch
            {
                "Fire" => "🔥 Fire Department",
                "Police" => "👮 Police",
                "Ambulance" => "🚑 Ambulance",
                "Hospital" => "🏥 Hospital",
                "Gas" => "💨 Gas Emergency",
                "Electricity" => "⚡ Electricity",
                "Water" => "💧 Water Supply",
                "Security" => "🔒 Security",
                _ => contact.ContactType
            },
            Name = contact.Name,
            Phone = contact.Phone,
            AlternatePhone = contact.AlternatePhone,
            Address = contact.Address,
            Notes = contact.Notes,
            DisplayOrder = contact.DisplayOrder,
            IsActive = contact.IsActive
        };
    }

    #endregion
}
