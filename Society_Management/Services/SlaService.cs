using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Society_Management.Data;
using Society_Management.Models.DTOs.Complaint;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

/// <summary>
/// Interface for SLA configuration and monitoring service
/// </summary>
public interface ISlaService
{
    // SLA Configuration CRUD
    Task<SlaConfigurationDto?> CreateSlaConfigurationAsync(Guid societyId, CreateSlaConfigurationDto dto, Guid userId);
    Task<SlaConfigurationDto?> UpdateSlaConfigurationAsync(Guid slaConfigurationId, UpdateSlaConfigurationDto dto, Guid userId);
    Task<SlaConfigurationDto?> GetSlaConfigurationAsync(Guid slaConfigurationId);
    Task<List<SlaConfigurationDto>> GetSlaConfigurationsAsync(Guid societyId, bool includeInactive = false);
    Task<bool> DeleteSlaConfigurationAsync(Guid slaConfigurationId, Guid userId);

    // SLA Status
    Task<ComplaintSlaStatusDto?> GetComplaintSlaStatusAsync(Guid complaintId);
    Task<SlaConfigurationDto?> GetApplicableSlaAsync(Guid societyId, Guid? categoryId, string urgency);

    // SLA Breach Events
    Task<List<SlaBreachEventDto>> GetBreachEventsAsync(Guid complaintId);
    Task<bool> AcknowledgeBreachAsync(Guid breachEventId, AcknowledgeSlaBreachDto dto, Guid userId);

    // SLA Dashboard
    Task<SlaDashboardDto> GetSlaDashboardAsync(Guid societyId, DateTime? fromDate, DateTime? toDate);

    // Escalation
    Task<EscalationResponseDto> ManualEscalateAsync(Guid complaintId, ManualEscalationDto dto, Guid userId);

    // SLA Processing (used by background service)
    Task<int> ProcessSlaMonitoringAsync(Guid? societyId = null);
    Task<int> ProcessSlaEscalationsAsync(Guid? societyId = null);
}

/// <summary>
/// Service for SLA configuration and monitoring
/// </summary>
public class SlaService : ISlaService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<SlaService> _logger;

    public SlaService(
        SocietyManagementDbContext context,
        ILogger<SlaService> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region SLA Configuration CRUD

    public async Task<SlaConfigurationDto?> CreateSlaConfigurationAsync(
        Guid societyId, CreateSlaConfigurationDto dto, Guid userId)
    {
        // Check for duplicate name
        var exists = await _context.SlaConfigurations
            .AnyAsync(s => s.SocietyId == societyId && s.Name == dto.Name);

        if (exists)
        {
            _logger.LogWarning("SLA configuration with name {Name} already exists for society: {SocietyId}",
                dto.Name, societyId);
            return null;
        }

        var slaConfig = new SlaConfiguration
        {
            SlaConfigurationId = Guid.NewGuid(),
            SocietyId = societyId,
            CategoryId = dto.CategoryId,
            Name = dto.Name,
            Description = dto.Description,
            Urgency = dto.Urgency,
            FirstResponseHours = dto.FirstResponseHours,
            ResolutionHours = dto.ResolutionHours,
            WarningThresholdPercent = dto.WarningThresholdPercent,
            AutoEscalate = dto.AutoEscalate,
            EscalationBeforeBreachHours = dto.EscalationBeforeBreachHours,
            MaxEscalationLevels = dto.MaxEscalationLevels,
            EscalationLevel1UserId = dto.EscalationLevel1UserId,
            EscalationLevel2UserId = dto.EscalationLevel2UserId,
            EscalationLevel3UserId = dto.EscalationLevel3UserId,
            EmailNotifications = dto.EmailNotifications,
            SmsNotifications = dto.SmsNotifications,
            NotifyAssigneeOnWarning = dto.NotifyAssigneeOnWarning,
            NotifyRaiserOnBreach = dto.NotifyRaiserOnBreach,
            Priority = dto.Priority,
            UseBusinessHours = dto.UseBusinessHours,
            BusinessHoursStart = dto.BusinessHoursStart,
            BusinessHoursEnd = dto.BusinessHoursEnd,
            ExcludeWeekends = dto.ExcludeWeekends,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.SlaConfigurations.Add(slaConfig);
        await _context.SaveChangesAsync();

        _logger.LogInformation("SLA configuration created: {Name} for society: {SocietyId}",
            dto.Name, societyId);

        return await GetSlaConfigurationAsync(slaConfig.SlaConfigurationId);
    }

    public async Task<SlaConfigurationDto?> UpdateSlaConfigurationAsync(
        Guid slaConfigurationId, UpdateSlaConfigurationDto dto, Guid userId)
    {
        var slaConfig = await _context.SlaConfigurations.FindAsync(slaConfigurationId);
        if (slaConfig == null)
            return null;

        if (!string.IsNullOrEmpty(dto.Name))
            slaConfig.Name = dto.Name;
        if (dto.Description != null)
            slaConfig.Description = dto.Description;
        if (!string.IsNullOrEmpty(dto.Urgency))
            slaConfig.Urgency = dto.Urgency;
        if (dto.FirstResponseHours.HasValue)
            slaConfig.FirstResponseHours = dto.FirstResponseHours.Value;
        if (dto.ResolutionHours.HasValue)
            slaConfig.ResolutionHours = dto.ResolutionHours.Value;
        if (dto.WarningThresholdPercent.HasValue)
            slaConfig.WarningThresholdPercent = dto.WarningThresholdPercent.Value;
        if (dto.AutoEscalate.HasValue)
            slaConfig.AutoEscalate = dto.AutoEscalate.Value;
        if (dto.EscalationBeforeBreachHours.HasValue)
            slaConfig.EscalationBeforeBreachHours = dto.EscalationBeforeBreachHours.Value;
        if (dto.MaxEscalationLevels.HasValue)
            slaConfig.MaxEscalationLevels = dto.MaxEscalationLevels.Value;
        if (dto.EscalationLevel1UserId.HasValue)
            slaConfig.EscalationLevel1UserId = dto.EscalationLevel1UserId;
        if (dto.EscalationLevel2UserId.HasValue)
            slaConfig.EscalationLevel2UserId = dto.EscalationLevel2UserId;
        if (dto.EscalationLevel3UserId.HasValue)
            slaConfig.EscalationLevel3UserId = dto.EscalationLevel3UserId;
        if (dto.EmailNotifications.HasValue)
            slaConfig.EmailNotifications = dto.EmailNotifications.Value;
        if (dto.SmsNotifications.HasValue)
            slaConfig.SmsNotifications = dto.SmsNotifications.Value;
        if (dto.NotifyAssigneeOnWarning.HasValue)
            slaConfig.NotifyAssigneeOnWarning = dto.NotifyAssigneeOnWarning.Value;
        if (dto.NotifyRaiserOnBreach.HasValue)
            slaConfig.NotifyRaiserOnBreach = dto.NotifyRaiserOnBreach.Value;
        if (dto.Priority.HasValue)
            slaConfig.Priority = dto.Priority.Value;
        if (dto.IsActive.HasValue)
            slaConfig.IsActive = dto.IsActive.Value;
        if (dto.UseBusinessHours.HasValue)
            slaConfig.UseBusinessHours = dto.UseBusinessHours.Value;
        if (dto.BusinessHoursStart != null)
            slaConfig.BusinessHoursStart = dto.BusinessHoursStart;
        if (dto.BusinessHoursEnd != null)
            slaConfig.BusinessHoursEnd = dto.BusinessHoursEnd;
        if (dto.ExcludeWeekends.HasValue)
            slaConfig.ExcludeWeekends = dto.ExcludeWeekends.Value;

        slaConfig.UpdatedAt = DateTime.UtcNow;
        slaConfig.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        _logger.LogInformation("SLA configuration updated: {SlaConfigurationId}", slaConfigurationId);

        return await GetSlaConfigurationAsync(slaConfigurationId);
    }

    public async Task<SlaConfigurationDto?> GetSlaConfigurationAsync(Guid slaConfigurationId)
    {
        var slaConfig = await _context.SlaConfigurations
            .Include(s => s.Category)
            .Include(s => s.EscalationLevel1User)
            .Include(s => s.EscalationLevel2User)
            .Include(s => s.EscalationLevel3User)
            .FirstOrDefaultAsync(s => s.SlaConfigurationId == slaConfigurationId);

        if (slaConfig == null)
            return null;

        return MapToSlaConfigurationDto(slaConfig);
    }

    public async Task<List<SlaConfigurationDto>> GetSlaConfigurationsAsync(Guid societyId, bool includeInactive = false)
    {
        var query = _context.SlaConfigurations
            .Include(s => s.Category)
            .Include(s => s.EscalationLevel1User)
            .Include(s => s.EscalationLevel2User)
            .Include(s => s.EscalationLevel3User)
            .Where(s => s.SocietyId == societyId);

        if (!includeInactive)
            query = query.Where(s => s.IsActive);

        var slaConfigs = await query
            .OrderByDescending(s => s.Priority)
            .ThenBy(s => s.Name)
            .ToListAsync();

        return slaConfigs.Select(MapToSlaConfigurationDto).ToList();
    }

    public async Task<bool> DeleteSlaConfigurationAsync(Guid slaConfigurationId, Guid userId)
    {
        var slaConfig = await _context.SlaConfigurations.FindAsync(slaConfigurationId);
        if (slaConfig == null)
            return false;

        // Soft delete - just deactivate
        slaConfig.IsActive = false;
        slaConfig.UpdatedAt = DateTime.UtcNow;
        slaConfig.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        _logger.LogInformation("SLA configuration deleted: {SlaConfigurationId}", slaConfigurationId);

        return true;
    }

    #endregion

    #region SLA Status

    public async Task<ComplaintSlaStatusDto?> GetComplaintSlaStatusAsync(Guid complaintId)
    {
        var complaint = await _context.Complaints
            .Include(c => c.Category)
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
            return null;

        var sla = await GetApplicableSlaAsync(complaint.SocietyId, complaint.CategoryId, complaint.Urgency);

        var status = new ComplaintSlaStatusDto
        {
            ComplaintId = complaint.ComplaintId,
            ComplaintNumber = complaint.ComplaintNumber,
            ApplicableSlaId = sla?.SlaConfigurationId,
            ApplicableSlaName = sla?.Name,
            EscalationLevel = complaint.EscalationLevel,
            IsBreached = complaint.SlaBreach
        };

        if (sla != null)
        {
            // First Response SLA
            var firstResponseTarget = complaint.RaisedAt.AddHours(sla.FirstResponseHours);
            status.FirstResponseTarget = firstResponseTarget;
            status.HasFirstResponse = complaint.AssignedAt.HasValue;

            if (complaint.AssignedAt.HasValue)
            {
                status.FirstResponseActual = complaint.AssignedAt;
                status.FirstResponseStatus = complaint.AssignedAt <= firstResponseTarget ? "Met" : "Breached";
            }
            else
            {
                var hoursRemaining = (firstResponseTarget - DateTime.UtcNow).TotalHours;
                status.FirstResponseRemainingHours = hoursRemaining;

                if (DateTime.UtcNow > firstResponseTarget)
                    status.FirstResponseStatus = "Breached";
                else if (hoursRemaining <= sla.FirstResponseHours * (100 - sla.WarningThresholdPercent) / 100.0)
                    status.FirstResponseStatus = "Warning";
                else
                    status.FirstResponseStatus = "OnTrack";
            }

            // Resolution SLA
            var resolutionTarget = complaint.RaisedAt.AddHours(sla.ResolutionHours);
            status.ResolutionTarget = resolutionTarget;
            status.ResolutionActual = complaint.ResolvedAt;

            if (complaint.ResolvedAt.HasValue)
            {
                status.ResolutionStatus = complaint.ResolvedAt <= resolutionTarget ? "Met" : "Breached";
            }
            else if (complaint.Status is not ("Closed" or "Resolved"))
            {
                var hoursRemaining = (resolutionTarget - DateTime.UtcNow).TotalHours;
                status.ResolutionRemainingHours = hoursRemaining;

                if (DateTime.UtcNow > resolutionTarget)
                    status.ResolutionStatus = "Breached";
                else if (hoursRemaining <= sla.ResolutionHours * (100 - sla.WarningThresholdPercent) / 100.0)
                    status.ResolutionStatus = "Warning";
                else
                    status.ResolutionStatus = "OnTrack";
            }
            else
            {
                status.ResolutionStatus = "Met";
            }

            status.IsAtRisk = status.FirstResponseStatus == "Warning" || status.ResolutionStatus == "Warning";
            status.IsBreached = status.FirstResponseStatus == "Breached" || status.ResolutionStatus == "Breached";
        }

        // Get breach history
        status.BreachHistory = await GetBreachEventsAsync(complaintId);

        return status;
    }

    public async Task<SlaConfigurationDto?> GetApplicableSlaAsync(Guid societyId, Guid? categoryId, string urgency)
    {
        // Find the most specific SLA that applies
        // Priority order: Category + Urgency > Category + All > All + Urgency > All + All

        var slaConfigs = await _context.SlaConfigurations
            .Include(s => s.Category)
            .Include(s => s.EscalationLevel1User)
            .Include(s => s.EscalationLevel2User)
            .Include(s => s.EscalationLevel3User)
            .Where(s => s.SocietyId == societyId && s.IsActive)
            .OrderByDescending(s => s.Priority)
            .ToListAsync();

        // Find best match
        SlaConfiguration? bestMatch = null;

        // 1. Category + Urgency specific
        if (categoryId.HasValue)
        {
            bestMatch = slaConfigs.FirstOrDefault(s =>
                s.CategoryId == categoryId && s.Urgency == urgency);

            // 2. Category + All urgency
            bestMatch ??= slaConfigs.FirstOrDefault(s =>
                s.CategoryId == categoryId && s.Urgency == "All");
        }

        // 3. No category + specific urgency
        bestMatch ??= slaConfigs.FirstOrDefault(s =>
            s.CategoryId == null && s.Urgency == urgency);

        // 4. Default (no category + all urgency)
        bestMatch ??= slaConfigs.FirstOrDefault(s =>
            s.CategoryId == null && s.Urgency == "All");

        return bestMatch != null ? MapToSlaConfigurationDto(bestMatch) : null;
    }

    #endregion

    #region SLA Breach Events

    public async Task<List<SlaBreachEventDto>> GetBreachEventsAsync(Guid complaintId)
    {
        var events = await _context.SlaBreachEvents
            .Include(e => e.SlaConfiguration)
            .Include(e => e.EscalatedToUser)
            .Include(e => e.AcknowledgedByUser)
            .Include(e => e.Complaint)
            .Where(e => e.ComplaintId == complaintId)
            .OrderByDescending(e => e.OccurredAt)
            .ToListAsync();

        return events.Select(e => new SlaBreachEventDto
        {
            BreachEventId = e.BreachEventId,
            ComplaintId = e.ComplaintId,
            ComplaintNumber = e.Complaint?.ComplaintNumber ?? string.Empty,
            ComplaintSubject = e.Complaint?.Subject ?? string.Empty,
            SlaConfigurationId = e.SlaConfigurationId,
            SlaName = e.SlaConfiguration?.Name ?? string.Empty,
            BreachType = e.BreachType,
            OccurredAt = e.OccurredAt,
            TargetTime = e.TargetTime,
            HoursOverdue = e.HoursOverdue,
            ActionTaken = e.ActionTaken,
            EscalationLevelTriggered = e.EscalationLevelTriggered,
            EscalatedToUserId = e.EscalatedToUserId,
            EscalatedToUserName = e.EscalatedToUser?.FullName,
            NotificationsSent = e.NotificationsSent,
            NotificationDetails = e.NotificationDetails,
            IsAcknowledged = e.IsAcknowledged,
            AcknowledgedBy = e.AcknowledgedBy,
            AcknowledgedByName = e.AcknowledgedByUser?.FullName,
            AcknowledgedAt = e.AcknowledgedAt
        }).ToList();
    }

    public async Task<bool> AcknowledgeBreachAsync(Guid breachEventId, AcknowledgeSlaBreachDto dto, Guid userId)
    {
        var breachEvent = await _context.SlaBreachEvents.FindAsync(breachEventId);
        if (breachEvent == null)
            return false;

        breachEvent.IsAcknowledged = true;
        breachEvent.AcknowledgedBy = userId;
        breachEvent.AcknowledgedAt = DateTime.UtcNow;

        if (!string.IsNullOrEmpty(dto.Notes))
        {
            breachEvent.NotificationDetails = $"{breachEvent.NotificationDetails}\nAcknowledgment: {dto.Notes}";
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("SLA breach acknowledged: {BreachEventId} by user: {UserId}",
            breachEventId, userId);

        return true;
    }

    #endregion

    #region SLA Dashboard

    public async Task<SlaDashboardDto> GetSlaDashboardAsync(Guid societyId, DateTime? fromDate, DateTime? toDate)
    {
        var startDate = fromDate ?? DateTime.UtcNow.AddMonths(-1);
        var endDate = toDate ?? DateTime.UtcNow;

        var society = await _context.Societies.FindAsync(societyId);

        var complaints = await _context.Complaints
            .Include(c => c.Category)
            .Where(c => c.SocietyId == societyId
                && c.RaisedAt >= startDate
                && c.RaisedAt <= endDate)
            .ToListAsync();

        var slaConfigs = await _context.SlaConfigurations
            .Where(s => s.SocietyId == societyId && s.IsActive)
            .ToListAsync();

        var dashboard = new SlaDashboardDto
        {
            SocietyId = societyId,
            SocietyName = society?.Name,
            PeriodStart = startDate,
            PeriodEnd = endDate,
            TotalComplaints = complaints.Count
        };

        // Calculate SLA compliance for each complaint
        var complaintStatuses = new List<(Complaint Complaint, bool IsBreached, bool IsAtRisk)>();

        foreach (var complaint in complaints)
        {
            var slaConfig = slaConfigs
                .Where(s => (s.CategoryId == null || s.CategoryId == complaint.CategoryId)
                    && (s.Urgency == "All" || s.Urgency == complaint.Urgency))
                .OrderByDescending(s => s.Priority)
                .FirstOrDefault();

            if (slaConfig != null)
            {
                var resolutionTarget = complaint.RaisedAt.AddHours(slaConfig.ResolutionHours);
                var isBreached = complaint.SlaBreach ||
                    (complaint.Status is not ("Closed" or "Resolved") && DateTime.UtcNow > resolutionTarget) ||
                    (complaint.ResolvedAt.HasValue && complaint.ResolvedAt > resolutionTarget);

                var warningThreshold = slaConfig.ResolutionHours * slaConfig.WarningThresholdPercent / 100.0;
                var isAtRisk = !isBreached &&
                    complaint.Status is not ("Closed" or "Resolved") &&
                    DateTime.UtcNow > complaint.RaisedAt.AddHours(warningThreshold);

                complaintStatuses.Add((complaint, isBreached, isAtRisk));
            }
            else
            {
                complaintStatuses.Add((complaint, complaint.SlaBreach, false));
            }
        }

        dashboard.WithinSla = complaintStatuses.Count(x => !x.IsBreached && !x.IsAtRisk);
        dashboard.SlaBreached = complaintStatuses.Count(x => x.IsBreached);
        dashboard.AtRisk = complaintStatuses.Count(x => x.IsAtRisk);
        dashboard.SlaComplianceRate = complaints.Count > 0
            ? dashboard.WithinSla * 100.0 / complaints.Count
            : 100.0;

        // First response metrics
        var withFirstResponse = complaints.Where(c => c.AssignedAt.HasValue).ToList();
        if (withFirstResponse.Count > 0)
        {
            dashboard.AverageFirstResponseHours = withFirstResponse
                .Average(c => (c.AssignedAt!.Value - c.RaisedAt).TotalHours);
        }

        // Resolution metrics
        var resolved = complaints.Where(c => c.ResolvedAt.HasValue).ToList();
        if (resolved.Count > 0)
        {
            dashboard.AverageResolutionHours = resolved
                .Average(c => (c.ResolvedAt!.Value - c.RaisedAt).TotalHours);
        }

        // Escalation metrics
        dashboard.EscalatedCount = complaints.Count(c => c.IsEscalated);
        dashboard.Level1Escalations = complaints.Count(c => c.EscalationLevel >= 1);
        dashboard.Level2Escalations = complaints.Count(c => c.EscalationLevel >= 2);
        dashboard.Level3Escalations = complaints.Count(c => c.EscalationLevel >= 3);

        // By urgency
        foreach (var urgency in new[] { "Low", "Medium", "High", "Critical" })
        {
            var urgencyComplaints = complaintStatuses
                .Where(x => x.Complaint.Urgency == urgency)
                .ToList();

            if (urgencyComplaints.Count > 0)
            {
                var withinSla = urgencyComplaints.Count(x => !x.IsBreached);
                var avgResolution = urgencyComplaints
                    .Where(x => x.Complaint.ResolvedAt.HasValue)
                    .Select(x => (x.Complaint.ResolvedAt!.Value - x.Complaint.RaisedAt).TotalHours)
                    .DefaultIfEmpty(0)
                    .Average();

                dashboard.ByUrgency[urgency] = new SlaUrgencyMetricsDto
                {
                    Urgency = urgency,
                    TotalCount = urgencyComplaints.Count,
                    WithinSla = withinSla,
                    Breached = urgencyComplaints.Count(x => x.IsBreached),
                    ComplianceRate = withinSla * 100.0 / urgencyComplaints.Count,
                    AverageResolutionHours = avgResolution
                };
            }
        }

        // By category
        dashboard.ByCategory = complaintStatuses
            .Where(x => x.Complaint.CategoryId != Guid.Empty)
            .GroupBy(x => new { x.Complaint.CategoryId, CategoryName = x.Complaint.Category?.Name ?? "Unknown" })
            .Select(g =>
            {
                var catResolved = g.Where(x => x.Complaint.ResolvedAt.HasValue).ToList();
                var withinSla = g.Count(x => !x.IsBreached);
                var sla = slaConfigs.FirstOrDefault(s => s.CategoryId == g.Key.CategoryId)
                    ?? slaConfigs.FirstOrDefault(s => s.CategoryId == null);

                return new SlaCategoryMetricsDto
                {
                    CategoryId = g.Key.CategoryId,
                    CategoryName = g.Key.CategoryName,
                    TotalCount = g.Count(),
                    WithinSla = withinSla,
                    Breached = g.Count(x => x.IsBreached),
                    ComplianceRate = g.Count() > 0 ? withinSla * 100.0 / g.Count() : 100.0,
                    AverageResolutionHours = catResolved.Count > 0
                        ? catResolved.Average(x => (x.Complaint.ResolvedAt!.Value - x.Complaint.RaisedAt).TotalHours)
                        : 0,
                    SlaTargetHours = sla?.ResolutionHours ?? 48
                };
            })
            .OrderByDescending(c => c.TotalCount)
            .ToList();

        // Current breaches and at risk
        dashboard.CurrentBreaches = await GetCurrentBreachesAsync(societyId, 10);
        dashboard.CurrentAtRisk = await GetCurrentAtRiskAsync(societyId, 10);

        return dashboard;
    }

    private async Task<List<ComplaintSlaStatusDto>> GetCurrentBreachesAsync(Guid societyId, int limit)
    {
        var breachedComplaints = await _context.Complaints
            .Where(c => c.SocietyId == societyId
                && c.SlaBreach
                && c.Status != "Closed" && c.Status != "Resolved")
            .OrderBy(c => c.ExpectedResolutionDate)
            .Take(limit)
            .Select(c => c.ComplaintId)
            .ToListAsync();

        var result = new List<ComplaintSlaStatusDto>();
        foreach (var complaintId in breachedComplaints)
        {
            var status = await GetComplaintSlaStatusAsync(complaintId);
            if (status != null)
                result.Add(status);
        }

        return result;
    }

    private async Task<List<ComplaintSlaStatusDto>> GetCurrentAtRiskAsync(Guid societyId, int limit)
    {
        // Get complaints that are nearing SLA but not breached yet
        var activeComplaints = await _context.Complaints
            .Where(c => c.SocietyId == societyId
                && !c.SlaBreach
                && c.Status != "Closed" && c.Status != "Resolved"
                && c.ExpectedResolutionDate.HasValue)
            .OrderBy(c => c.ExpectedResolutionDate)
            .Take(limit * 2) // Get more to filter
            .Select(c => c.ComplaintId)
            .ToListAsync();

        var result = new List<ComplaintSlaStatusDto>();
        foreach (var complaintId in activeComplaints)
        {
            var status = await GetComplaintSlaStatusAsync(complaintId);
            if (status?.IsAtRisk == true)
            {
                result.Add(status);
                if (result.Count >= limit)
                    break;
            }
        }

        return result;
    }

    #endregion

    #region Escalation

    public async Task<EscalationResponseDto> ManualEscalateAsync(
        Guid complaintId, ManualEscalationDto dto, Guid userId)
    {
        var response = new EscalationResponseDto { ComplaintId = complaintId };

        var complaint = await _context.Complaints.FindAsync(complaintId);
        if (complaint == null)
        {
            response.Message = "Complaint not found";
            return response;
        }

        if (complaint.Status is "Closed" or "Resolved")
        {
            response.Message = "Cannot escalate closed or resolved complaint";
            return response;
        }

        var previousLevel = complaint.EscalationLevel;

        // Get applicable SLA for escalation target
        var sla = await _context.SlaConfigurations
            .Include(s => s.EscalationLevel1User)
            .Include(s => s.EscalationLevel2User)
            .Include(s => s.EscalationLevel3User)
            .Where(s => s.SocietyId == complaint.SocietyId && s.IsActive)
            .OrderByDescending(s => s.Priority)
            .FirstOrDefaultAsync();

        // Determine escalation target
        Guid? escalateToUserId = dto.EscalateToUserId;
        if (!escalateToUserId.HasValue && sla != null)
        {
            escalateToUserId = dto.EscalationLevel switch
            {
                1 => sla.EscalationLevel1UserId,
                2 => sla.EscalationLevel2UserId,
                3 => sla.EscalationLevel3UserId,
                _ => null
            };
        }

        // Update complaint
        complaint.IsEscalated = true;
        complaint.EscalationLevel = dto.EscalationLevel;
        complaint.EscalatedAt = DateTime.UtcNow;
        complaint.EscalatedBy = userId;
        complaint.EscalationReason = dto.Reason;
        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.UpdatedBy = userId;

        // Reassign if escalation target specified
        if (escalateToUserId.HasValue)
        {
            var oldAssigneeId = complaint.AssignedTo;
            complaint.AssignedTo = escalateToUserId;
            complaint.AssignedAt = DateTime.UtcNow;

            // Add assignment history
            var assignmentHistory = new ComplaintAssignmentHistory
            {
                HistoryId = Guid.NewGuid(),
                ComplaintId = complaintId,
                AssignmentType = "Staff",
                OldAssigneeId = oldAssigneeId,
                NewAssigneeId = escalateToUserId,
                Reason = $"Manual escalation to level {dto.EscalationLevel}: {dto.Reason}",
                AssignedAt = DateTime.UtcNow,
                AssignedBy = userId,
                NotificationSent = dto.SendNotification
            };
            _context.Set<ComplaintAssignmentHistory>().Add(assignmentHistory);
        }

        await _context.SaveChangesAsync();

        // Add system comment
        var escalateToUser = escalateToUserId.HasValue
            ? await _context.Users.FindAsync(escalateToUserId.Value)
            : null;

        var comment = new ComplaintComment
        {
            CommentId = Guid.NewGuid(),
            ComplaintId = complaintId,
            Content = $"⚠️ Complaint manually escalated to level {dto.EscalationLevel}\n\n" +
                      $"Reason: {dto.Reason}\n" +
                      (escalateToUser != null ? $"Escalated to: {escalateToUser.FullName}" : ""),
            CommentType = "StatusUpdate",
            IsSystemGenerated = true,
            IsVisibleToRaiser = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };
        _context.Set<ComplaintComment>().Add(comment);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Complaint manually escalated: {ComplaintId} to level {Level} by user: {UserId}",
            complaintId, dto.EscalationLevel, userId);

        response.Success = true;
        response.Message = "Complaint escalated successfully";
        response.ComplaintNumber = complaint.ComplaintNumber;
        response.PreviousLevel = previousLevel;
        response.NewLevel = dto.EscalationLevel;
        response.EscalatedToUserId = escalateToUserId;
        response.EscalatedToUserName = escalateToUser?.FullName;
        response.EscalatedAt = DateTime.UtcNow;
        response.NotificationSent = dto.SendNotification;

        return response;
    }

    #endregion

    #region SLA Processing

    public async Task<int> ProcessSlaMonitoringAsync(Guid? societyId = null)
    {
        var processedCount = 0;

        // Get all active complaints that need SLA monitoring
        var query = _context.Complaints
            .Include(c => c.Category)
            .Where(c => c.Status != "Closed" && c.Status != "Resolved");

        if (societyId.HasValue)
            query = query.Where(c => c.SocietyId == societyId.Value);

        var complaints = await query.ToListAsync();

        foreach (var complaint in complaints)
        {
            try
            {
                var slaConfig = await _context.SlaConfigurations
                    .Where(s => s.SocietyId == complaint.SocietyId && s.IsActive)
                    .Where(s => (s.CategoryId == null || s.CategoryId == complaint.CategoryId)
                        && (s.Urgency == "All" || s.Urgency == complaint.Urgency))
                    .OrderByDescending(s => s.Priority)
                    .FirstOrDefaultAsync();

                if (slaConfig == null)
                    continue;

                var resolutionTarget = complaint.RaisedAt.AddHours(slaConfig.ResolutionHours);
                var warningThreshold = complaint.RaisedAt.AddHours(
                    slaConfig.ResolutionHours * slaConfig.WarningThresholdPercent / 100.0);

                // Check for warning (not already warned)
                if (!complaint.SlaBreach && DateTime.UtcNow >= warningThreshold && DateTime.UtcNow < resolutionTarget)
                {
                    var existingWarning = await _context.SlaBreachEvents
                        .AnyAsync(e => e.ComplaintId == complaint.ComplaintId && e.BreachType == "Warning");

                    if (!existingWarning)
                    {
                        await CreateBreachEventAsync(complaint, slaConfig, "Warning", resolutionTarget);
                        processedCount++;
                    }
                }

                // Check for breach
                if (DateTime.UtcNow > resolutionTarget)
                {
                    var existingBreach = await _context.SlaBreachEvents
                        .AnyAsync(e => e.ComplaintId == complaint.ComplaintId && e.BreachType == "Resolution");

                    if (!existingBreach)
                    {
                        complaint.SlaBreach = true;
                        await CreateBreachEventAsync(complaint, slaConfig, "Resolution", resolutionTarget);
                        processedCount++;
                    }
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing SLA for complaint: {ComplaintId}", complaint.ComplaintId);
            }
        }

        _logger.LogInformation("SLA monitoring processed {Count} complaints", processedCount);
        return processedCount;
    }

    public async Task<int> ProcessSlaEscalationsAsync(Guid? societyId = null)
    {
        var escalatedCount = 0;

        // Get complaints that need auto-escalation
        var query = _context.Complaints
            .Include(c => c.Category)
            .Where(c => c.Status != "Closed" && c.Status != "Resolved"
                && c.SlaBreach);

        if (societyId.HasValue)
            query = query.Where(c => c.SocietyId == societyId.Value);

        var complaints = await query.ToListAsync();

        foreach (var complaint in complaints)
        {
            try
            {
                var slaConfig = await _context.SlaConfigurations
                    .Include(s => s.EscalationLevel1User)
                    .Include(s => s.EscalationLevel2User)
                    .Include(s => s.EscalationLevel3User)
                    .Where(s => s.SocietyId == complaint.SocietyId && s.IsActive && s.AutoEscalate)
                    .Where(s => (s.CategoryId == null || s.CategoryId == complaint.CategoryId)
                        && (s.Urgency == "All" || s.Urgency == complaint.Urgency))
                    .OrderByDescending(s => s.Priority)
                    .FirstOrDefaultAsync();

                if (slaConfig == null || complaint.EscalationLevel >= slaConfig.MaxEscalationLevels)
                    continue;

                var resolutionTarget = complaint.RaisedAt.AddHours(slaConfig.ResolutionHours);
                var escalationTrigger = resolutionTarget.AddHours(-slaConfig.EscalationBeforeBreachHours);

                // Check if escalation should trigger
                var hoursOverdue = (DateTime.UtcNow - resolutionTarget).TotalHours;
                var nextLevel = complaint.EscalationLevel + 1;

                // Escalate at breach time or after additional hours for each level
                var shouldEscalate = (complaint.EscalationLevel == 0 && DateTime.UtcNow >= escalationTrigger)
                    || (complaint.EscalationLevel >= 1 && hoursOverdue >= complaint.EscalationLevel * 4);

                if (shouldEscalate && nextLevel <= slaConfig.MaxEscalationLevels)
                {
                    // Check if already escalated to this level
                    var alreadyEscalated = await _context.SlaBreachEvents
                        .AnyAsync(e => e.ComplaintId == complaint.ComplaintId
                            && e.EscalationLevelTriggered == nextLevel);

                    if (!alreadyEscalated)
                    {
                        await PerformAutoEscalationAsync(complaint, slaConfig, nextLevel);
                        escalatedCount++;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing escalation for complaint: {ComplaintId}", complaint.ComplaintId);
            }
        }

        _logger.LogInformation("SLA escalation processed {Count} complaints", escalatedCount);
        return escalatedCount;
    }

    private async Task CreateBreachEventAsync(
        Complaint complaint, SlaConfiguration slaConfig, string breachType, DateTime targetTime)
    {
        var hoursOverdue = (DateTime.UtcNow - targetTime).TotalHours;

        var breachEvent = new SlaBreachEvent
        {
            BreachEventId = Guid.NewGuid(),
            ComplaintId = complaint.ComplaintId,
            SlaConfigurationId = slaConfig.SlaConfigurationId,
            BreachType = breachType,
            OccurredAt = DateTime.UtcNow,
            TargetTime = targetTime,
            HoursOverdue = hoursOverdue,
            ActionTaken = "Notified"
        };

        _context.SlaBreachEvents.Add(breachEvent);
        await _context.SaveChangesAsync();

        _logger.LogInformation("SLA {BreachType} event created for complaint: {ComplaintId}",
            breachType, complaint.ComplaintId);
    }

    private async Task PerformAutoEscalationAsync(
        Complaint complaint, SlaConfiguration slaConfig, int level)
    {
        var escalateToUserId = level switch
        {
            1 => slaConfig.EscalationLevel1UserId,
            2 => slaConfig.EscalationLevel2UserId,
            3 => slaConfig.EscalationLevel3UserId,
            _ => null
        };

        var oldAssigneeId = complaint.AssignedTo;
        complaint.IsEscalated = true;
        complaint.EscalationLevel = level;
        complaint.EscalatedAt = DateTime.UtcNow;
        complaint.EscalationReason = $"Auto-escalation due to SLA breach (Level {level})";

        if (escalateToUserId.HasValue)
        {
            complaint.AssignedTo = escalateToUserId;
            complaint.AssignedAt = DateTime.UtcNow;

            var assignmentHistory = new ComplaintAssignmentHistory
            {
                HistoryId = Guid.NewGuid(),
                ComplaintId = complaint.ComplaintId,
                AssignmentType = "Staff",
                OldAssigneeId = oldAssigneeId,
                NewAssigneeId = escalateToUserId,
                Reason = $"Auto-escalation to level {level} due to SLA breach",
                AssignedAt = DateTime.UtcNow,
                AssignedBy = Guid.Empty,
                NotificationSent = slaConfig.EmailNotifications || slaConfig.SmsNotifications
            };
            _context.Set<ComplaintAssignmentHistory>().Add(assignmentHistory);
        }

        // Create breach event for escalation
        var breachEvent = new SlaBreachEvent
        {
            BreachEventId = Guid.NewGuid(),
            ComplaintId = complaint.ComplaintId,
            SlaConfigurationId = slaConfig.SlaConfigurationId,
            BreachType = "Escalation",
            OccurredAt = DateTime.UtcNow,
            TargetTime = complaint.ExpectedResolutionDate ?? DateTime.UtcNow,
            HoursOverdue = (DateTime.UtcNow - (complaint.ExpectedResolutionDate ?? DateTime.UtcNow)).TotalHours,
            ActionTaken = "Escalated",
            EscalationLevelTriggered = level,
            EscalatedToUserId = escalateToUserId,
            NotificationsSent = true
        };
        _context.SlaBreachEvents.Add(breachEvent);

        // Add system comment
        var escalateToUser = escalateToUserId.HasValue
            ? await _context.Users.FindAsync(escalateToUserId.Value)
            : null;

        var comment = new ComplaintComment
        {
            CommentId = Guid.NewGuid(),
            ComplaintId = complaint.ComplaintId,
            Content = $"🚨 Auto-escalation triggered (Level {level})\n\n" +
                      $"Reason: SLA breach\n" +
                      (escalateToUser != null ? $"Escalated to: {escalateToUser.FullName}" : ""),
            CommentType = "StatusUpdate",
            IsSystemGenerated = true,
            IsVisibleToRaiser = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = Guid.Empty
        };
        _context.Set<ComplaintComment>().Add(comment);

        await _context.SaveChangesAsync();

        _logger.LogInformation("Auto-escalated complaint: {ComplaintId} to level {Level}",
            complaint.ComplaintId, level);
    }

    #endregion

    #region Helper Methods

    private static SlaConfigurationDto MapToSlaConfigurationDto(SlaConfiguration sla)
    {
        return new SlaConfigurationDto
        {
            SlaConfigurationId = sla.SlaConfigurationId,
            SocietyId = sla.SocietyId,
            CategoryId = sla.CategoryId,
            CategoryName = sla.Category?.Name,
            Name = sla.Name,
            Description = sla.Description,
            Urgency = sla.Urgency,
            FirstResponseHours = sla.FirstResponseHours,
            ResolutionHours = sla.ResolutionHours,
            WarningThresholdPercent = sla.WarningThresholdPercent,
            AutoEscalate = sla.AutoEscalate,
            EscalationBeforeBreachHours = sla.EscalationBeforeBreachHours,
            MaxEscalationLevels = sla.MaxEscalationLevels,
            EscalationLevel1UserId = sla.EscalationLevel1UserId,
            EscalationLevel1UserName = sla.EscalationLevel1User?.FullName,
            EscalationLevel2UserId = sla.EscalationLevel2UserId,
            EscalationLevel2UserName = sla.EscalationLevel2User?.FullName,
            EscalationLevel3UserId = sla.EscalationLevel3UserId,
            EscalationLevel3UserName = sla.EscalationLevel3User?.FullName,
            EmailNotifications = sla.EmailNotifications,
            SmsNotifications = sla.SmsNotifications,
            NotifyAssigneeOnWarning = sla.NotifyAssigneeOnWarning,
            NotifyRaiserOnBreach = sla.NotifyRaiserOnBreach,
            Priority = sla.Priority,
            IsActive = sla.IsActive,
            UseBusinessHours = sla.UseBusinessHours,
            BusinessHoursStart = sla.BusinessHoursStart,
            BusinessHoursEnd = sla.BusinessHoursEnd,
            ExcludeWeekends = sla.ExcludeWeekends,
            CreatedAt = sla.CreatedAt,
            UpdatedAt = sla.UpdatedAt
        };
    }

    #endregion
}
