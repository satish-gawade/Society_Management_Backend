using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.AuditLog;
using Society_Management.Models.Entities;
using System.Text;
using System.Text.Json;

namespace Society_Management.Services;

/// <summary>
/// Audit log service interface
/// </summary>
public interface IAuditLogService
{
    Task<Guid> LogAsync(AuditLog auditLog);
    Task<AuditLogSearchResponseDto> SearchAsync(Guid? societyId, AuditLogQueryDto query);
    Task<AuditLogDetailDto?> GetByIdAsync(Guid auditLogId);
    Task<UserActivitySummaryDto?> GetUserActivityAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);
    Task<EntityAuditTrailDto?> GetEntityAuditTrailAsync(string entityType, Guid entityId);
    Task<SecurityEventSummaryDto> GetSecuritySummaryAsync(Guid? societyId, DateTime? startDate = null, DateTime? endDate = null);
    Task<AuditLogAnalyticsDto> GetAnalyticsAsync(Guid? societyId, DateTime? startDate = null, DateTime? endDate = null);
    Task<int> ReviewLogsAsync(Guid reviewerId, AuditLogReviewRequestDto request);
    Task<AuditLogExportResponseDto> ExportAsync(Guid? societyId, AuditLogExportRequestDto request);
    Task<AuditLogDownloadDto?> DownloadAsync(Guid? societyId, AuditLogExportRequestDto request);
    Task<int> CleanupOldLogsAsync(int retentionDays);
    Task CheckAndTriggerAlertsAsync(AuditLog auditLog);
}

/// <summary>
/// Audit log service implementation
/// </summary>
public class AuditLogService : IAuditLogService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<AuditLogService> _logger;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IEmailService _emailService;

    public AuditLogService(
        SocietyManagementDbContext context,
        ILogger<AuditLogService> logger,
        IBlobStorageService blobStorageService,
        IEmailService emailService)
    {
        _context = context;
        _logger = logger;
        _blobStorageService = blobStorageService;
        _emailService = emailService;
    }

    public async Task<Guid> LogAsync(AuditLog auditLog)
    {
        try
        {
            auditLog.AuditLogId = Guid.NewGuid();
            auditLog.Timestamp = DateTime.UtcNow;

            // Determine risk level based on action
            auditLog.RiskLevel = DetermineRiskLevel(auditLog);
            auditLog.RequiresReview = ShouldRequireReview(auditLog);
            auditLog.Category = DetermineCategory(auditLog);

            _context.Set<AuditLog>().Add(auditLog);
            await _context.SaveChangesAsync();

            // Log to Application Insights
            LogToAppInsights(auditLog);

            // Check for alerts
            await CheckAndTriggerAlertsAsync(auditLog);

            return auditLog.AuditLogId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist audit log");
            throw;
        }
    }

    public async Task<AuditLogSearchResponseDto> SearchAsync(Guid? societyId, AuditLogQueryDto query)
    {
        var logsQuery = _context.Set<AuditLog>().AsQueryable();

        if (societyId.HasValue)
            logsQuery = logsQuery.Where(a => a.SocietyId == societyId.Value);

        // Apply filters
        logsQuery = ApplyFilters(logsQuery, query);

        // Get total count
        var totalCount = await logsQuery.CountAsync();

        // Get summary
        var summary = await GetSummaryFromQueryAsync(logsQuery);

        // Apply sorting
        logsQuery = ApplySorting(logsQuery, query);

        // Apply pagination
        var logs = await logsQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => new AuditLogDto
            {
                AuditLogId = a.AuditLogId,
                SocietyId = a.SocietyId,
                SocietyName = a.Society != null ? a.Society.Name : null,
                UserId = a.UserId,
                UserName = a.UserName,
                UserEmail = a.UserEmail,
                UserRole = a.UserRole,
                ActionType = a.ActionType,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                HttpMethod = a.HttpMethod,
                RequestPath = a.RequestPath,
                QueryString = a.QueryString,
                ResponseStatusCode = a.ResponseStatusCode,
                DurationMs = a.DurationMs,
                IpAddress = a.IpAddress,
                UserAgent = a.UserAgent,
                DeviceType = a.DeviceType,
                ClientName = a.ClientName,
                OperatingSystem = a.OperatingSystem,
                CorrelationId = a.CorrelationId,
                GeoLocation = a.GeoLocation,
                IsSuccess = a.IsSuccess,
                ErrorMessage = a.ErrorMessage,
                RiskLevel = a.RiskLevel,
                RequiresReview = a.RequiresReview,
                ReviewStatus = a.ReviewStatus,
                ReviewedByName = a.Reviewer != null ? a.Reviewer.FullName : null,
                ReviewedAt = a.ReviewedAt,
                ReviewNotes = a.ReviewNotes,
                Category = a.Category,
                SubCategory = a.SubCategory,
                Tags = !string.IsNullOrEmpty(a.Tags) ? a.Tags.Split(',').ToList() : new List<string>(),
                Timestamp = a.Timestamp
            })
            .ToListAsync();

        return new AuditLogSearchResponseDto
        {
            Logs = logs,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize),
            Summary = summary,
            GeneratedAt = DateTime.UtcNow
        };
    }

    public async Task<AuditLogDetailDto?> GetByIdAsync(Guid auditLogId)
    {
        var log = await _context.Set<AuditLog>()
            .Include(a => a.Society)
            .Include(a => a.User)
            .Include(a => a.Reviewer)
            .FirstOrDefaultAsync(a => a.AuditLogId == auditLogId);

        if (log == null) return null;

        return new AuditLogDetailDto
        {
            AuditLogId = log.AuditLogId,
            SocietyId = log.SocietyId,
            SocietyName = log.Society?.Name,
            UserId = log.UserId,
            UserName = log.UserName,
            UserEmail = log.UserEmail,
            UserRole = log.UserRole,
            ActionType = log.ActionType,
            EntityType = log.EntityType,
            EntityId = log.EntityId,
            HttpMethod = log.HttpMethod,
            RequestPath = log.RequestPath,
            QueryString = log.QueryString,
            RequestBody = log.RequestBody,
            ResponseStatusCode = log.ResponseStatusCode,
            ResponseSummary = log.ResponseSummary,
            DurationMs = log.DurationMs,
            IpAddress = log.IpAddress,
            UserAgent = log.UserAgent,
            DeviceType = log.DeviceType,
            ClientName = log.ClientName,
            OperatingSystem = log.OperatingSystem,
            CorrelationId = log.CorrelationId,
            SessionId = log.SessionId,
            GeoLocation = log.GeoLocation,
            AdditionalData = log.AdditionalData,
            OldValues = log.OldValues,
            NewValues = log.NewValues,
            ChangedProperties = !string.IsNullOrEmpty(log.ChangedProperties)
                ? log.ChangedProperties.Split(',').ToList()
                : new List<string>(),
            IsSuccess = log.IsSuccess,
            ErrorMessage = log.ErrorMessage,
            ExceptionDetails = log.ExceptionDetails,
            RiskLevel = log.RiskLevel,
            RequiresReview = log.RequiresReview,
            ReviewStatus = log.ReviewStatus,
            ReviewedByName = log.Reviewer?.FullName,
            ReviewedAt = log.ReviewedAt,
            ReviewNotes = log.ReviewNotes,
            Category = log.Category,
            SubCategory = log.SubCategory,
            Tags = !string.IsNullOrEmpty(log.Tags) ? log.Tags.Split(',').ToList() : new List<string>(),
            Timestamp = log.Timestamp,
            ServerInstance = log.ServerInstance,
            AppVersion = log.AppVersion
        };
    }

    public async Task<UserActivitySummaryDto?> GetUserActivityAsync(
        Guid userId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddDays(-30);
        var end = endDate ?? DateTime.UtcNow;

        var logs = await _context.Set<AuditLog>()
            .Where(a => a.UserId == userId && a.Timestamp >= start && a.Timestamp <= end)
            .ToListAsync();

        if (!logs.Any()) return null;

        var firstLog = logs.OrderBy(l => l.Timestamp).First();

        return new UserActivitySummaryDto
        {
            UserId = userId,
            UserName = firstLog.UserName ?? "Unknown",
            UserEmail = firstLog.UserEmail ?? "Unknown",
            TotalActions = logs.Count,
            SuccessfulActions = logs.Count(l => l.IsSuccess),
            FailedActions = logs.Count(l => !l.IsSuccess),
            HighRiskActions = logs.Count(l => l.RiskLevel == "High" || l.RiskLevel == "Critical"),
            FirstActivity = logs.Min(l => l.Timestamp),
            LastActivity = logs.Max(l => l.Timestamp),
            UniqueIpAddresses = logs.Where(l => !string.IsNullOrEmpty(l.IpAddress))
                .Select(l => l.IpAddress!).Distinct().ToList(),
            DeviceTypes = logs.Where(l => !string.IsNullOrEmpty(l.DeviceType))
                .Select(l => l.DeviceType!).Distinct().ToList(),
            ActionBreakdown = logs.GroupBy(l => l.ActionType)
                .ToDictionary(g => g.Key, g => g.Count()),
            RecentActions = logs.OrderByDescending(l => l.Timestamp)
                .Take(10)
                .Select(l => MapToDto(l))
                .ToList()
        };
    }

    public async Task<EntityAuditTrailDto?> GetEntityAuditTrailAsync(string entityType, Guid entityId)
    {
        var logs = await _context.Set<AuditLog>()
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync();

        if (!logs.Any()) return null;

        var createLog = logs.FirstOrDefault(l => l.ActionType == "Create");
        var lastModifyLog = logs.FirstOrDefault(l => l.ActionType == "Update");

        return new EntityAuditTrailDto
        {
            EntityType = entityType,
            EntityId = entityId,
            TotalChanges = logs.Count,
            CreatedAt = createLog?.Timestamp,
            CreatedBy = createLog?.UserName,
            LastModifiedAt = lastModifyLog?.Timestamp,
            LastModifiedBy = lastModifyLog?.UserName,
            Changes = logs.Select(l => new EntityChangeDto
            {
                AuditLogId = l.AuditLogId,
                Timestamp = l.Timestamp,
                ActionType = l.ActionType,
                UserName = l.UserName,
                UserEmail = l.UserEmail,
                IpAddress = l.IpAddress,
                PropertyChanges = ParsePropertyChanges(l.OldValues, l.NewValues, l.ChangedProperties)
            }).ToList()
        };
    }

    public async Task<SecurityEventSummaryDto> GetSecuritySummaryAsync(
        Guid? societyId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddDays(-7);
        var end = endDate ?? DateTime.UtcNow;

        var logsQuery = _context.Set<AuditLog>()
            .Where(a => a.Timestamp >= start && a.Timestamp <= end);

        if (societyId.HasValue)
            logsQuery = logsQuery.Where(a => a.SocietyId == societyId.Value);

        var logs = await logsQuery.ToListAsync();

        // Failed login attempts
        var failedLogins = logs.Count(l =>
            l.ActionType == "Login" && !l.IsSuccess);

        // Unauthorized access attempts (403 responses)
        var unauthorizedAttempts = logs.Count(l =>
            l.ResponseStatusCode == 403);

        // Suspicious activities
        var suspicious = logs.Count(l =>
            l.RequiresReview || l.RiskLevel == "High" || l.RiskLevel == "Critical");

        // Bulk data exports
        var bulkExports = logs.Count(l =>
            l.ActionType == "Export" || l.RequestPath.Contains("export", StringComparison.OrdinalIgnoreCase));

        // Configuration changes
        var configChanges = logs.Count(l =>
            l.Category == "Configuration" || l.EntityType == "Setting");

        // Privilege escalations
        var privilegeEscalations = logs.Count(l =>
            l.ActionType == "RoleAssignment" || l.EntityType == "Role");

        // Suspicious IPs
        var suspiciousIps = logs
            .Where(l => !l.IsSuccess && !string.IsNullOrEmpty(l.IpAddress))
            .GroupBy(l => l.IpAddress)
            .Where(g => g.Count() >= 5)
            .Select(g => new SuspiciousIpDto
            {
                IpAddress = g.Key!,
                FailedAttempts = g.Count(l => !l.IsSuccess),
                TotalRequests = g.Count(),
                AssociatedUsers = g.Where(l => !string.IsNullOrEmpty(l.UserEmail))
                    .Select(l => l.UserEmail!).Distinct().Take(5).ToList(),
                GeoLocation = g.FirstOrDefault()?.GeoLocation,
                FirstSeen = g.Min(l => l.Timestamp),
                LastSeen = g.Max(l => l.Timestamp),
                RiskLevel = g.Count() > 10 ? "High" : "Medium"
            })
            .Take(10)
            .ToList();

        // Critical events
        var criticalEvents = logs
            .Where(l => l.RiskLevel == "Critical")
            .OrderByDescending(l => l.Timestamp)
            .Take(10)
            .Select(l => MapToDto(l))
            .ToList();

        // Generate alerts
        var alerts = GenerateSecurityAlerts(logs, failedLogins, unauthorizedAttempts, suspiciousIps);

        return new SecurityEventSummaryDto
        {
            FailedLoginAttempts = failedLogins,
            SuspiciousActivities = suspicious,
            UnauthorizedAccessAttempts = unauthorizedAttempts,
            HighRiskActions = logs.Count(l => l.RiskLevel == "High"),
            CriticalRiskActions = logs.Count(l => l.RiskLevel == "Critical"),
            BulkDataExports = bulkExports,
            ConfigurationChanges = configChanges,
            PrivilegeEscalations = privilegeEscalations,
            RecentAlerts = alerts,
            SuspiciousIps = suspiciousIps,
            CriticalEvents = criticalEvents
        };
    }

    public async Task<AuditLogAnalyticsDto> GetAnalyticsAsync(
        Guid? societyId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddDays(-30);
        var end = endDate ?? DateTime.UtcNow;

        var logsQuery = _context.Set<AuditLog>()
            .Where(a => a.Timestamp >= start && a.Timestamp <= end);

        if (societyId.HasValue)
            logsQuery = logsQuery.Where(a => a.SocietyId == societyId.Value);

        var logs = await logsQuery.ToListAsync();

        // Hourly activity
        var hourlyActivity = Enumerable.Range(0, 24)
            .Select(hour =>
            {
                var hourLogs = logs.Where(l => l.Timestamp.Hour == hour).ToList();
                return new HourlyActivityDto
                {
                    Hour = hour,
                    TimeSlot = $"{hour:00}:00 - {hour + 1:00}:00",
                    TotalRequests = hourLogs.Count,
                    SuccessfulRequests = hourLogs.Count(l => l.IsSuccess),
                    FailedRequests = hourLogs.Count(l => !l.IsSuccess),
                    AverageResponseTimeMs = hourLogs.Any()
                        ? Math.Round((decimal)hourLogs.Average(l => l.DurationMs), 1)
                        : 0
                };
            }).ToList();

        // Daily activity
        var dailyActivity = logs
            .GroupBy(l => l.Timestamp.Date)
            .OrderBy(g => g.Key)
            .Select(g => new DailyActivityDto
            {
                Date = g.Key,
                DayName = g.Key.DayOfWeek.ToString(),
                TotalRequests = g.Count(),
                UniqueUsers = g.Where(l => l.UserId.HasValue).Select(l => l.UserId).Distinct().Count(),
                SuccessRate = g.Count() > 0
                    ? (int)Math.Round((decimal)g.Count(l => l.IsSuccess) / g.Count() * 100)
                    : 0,
                AverageResponseTimeMs = Math.Round((decimal)g.Average(l => l.DurationMs), 1),
                HighRiskEvents = g.Count(l => l.RiskLevel == "High" || l.RiskLevel == "Critical")
            }).ToList();

        // Top endpoints
        var topEndpoints = logs
            .GroupBy(l => new { l.RequestPath, l.HttpMethod })
            .OrderByDescending(g => g.Count())
            .Take(20)
            .Select(g => new TopEndpointDto
            {
                Endpoint = g.Key.RequestPath,
                HttpMethod = g.Key.HttpMethod,
                RequestCount = g.Count(),
                AverageResponseTimeMs = Math.Round((decimal)g.Average(l => l.DurationMs), 1),
                ErrorCount = g.Count(l => !l.IsSuccess),
                ErrorRate = g.Count() > 0
                    ? Math.Round((decimal)g.Count(l => !l.IsSuccess) / g.Count() * 100, 1)
                    : 0
            }).ToList();

        // Top users
        var topUsers = logs
            .Where(l => l.UserId.HasValue)
            .GroupBy(l => l.UserId!.Value)
            .OrderByDescending(g => g.Count())
            .Take(20)
            .Select(g =>
            {
                var firstLog = g.First();
                var mostCommonAction = g.GroupBy(l => l.ActionType)
                    .OrderByDescending(ag => ag.Count())
                    .First().Key;

                return new TopUserDto
                {
                    UserId = g.Key,
                    UserName = firstLog.UserName ?? "Unknown",
                    UserEmail = firstLog.UserEmail ?? "Unknown",
                    ActionCount = g.Count(),
                    UniqueEndpoints = g.Select(l => l.RequestPath).Distinct().Count(),
                    MostCommonAction = mostCommonAction
                };
            }).ToList();

        // Error breakdown
        var errorBreakdown = logs
            .Where(l => l.ResponseStatusCode >= 400)
            .GroupBy(l => l.ResponseStatusCode ?? 0)
            .OrderByDescending(g => g.Count())
            .Select(g => new ErrorBreakdownDto
            {
                StatusCode = g.Key,
                StatusDescription = GetHttpStatusDescription(g.Key),
                Count = g.Count(),
                Percentage = logs.Any()
                    ? Math.Round((decimal)g.Count() / logs.Count * 100, 1)
                    : 0,
                MostCommonEndpoint = g.GroupBy(l => l.RequestPath)
                    .OrderByDescending(eg => eg.Count())
                    .FirstOrDefault()?.Key
            }).ToList();

        // Performance metrics
        var responseTimes = logs.Select(l => l.DurationMs).OrderBy(t => t).ToList();
        var performanceMetrics = new PerformanceMetricsDto
        {
            AverageResponseTimeMs = responseTimes.Any()
                ? Math.Round((decimal)responseTimes.Average(), 1)
                : 0,
            MedianResponseTimeMs = responseTimes.Any()
                ? responseTimes[responseTimes.Count / 2]
                : 0,
            P95ResponseTimeMs = responseTimes.Any()
                ? responseTimes[(int)(responseTimes.Count * 0.95)]
                : 0,
            P99ResponseTimeMs = responseTimes.Any()
                ? responseTimes[(int)(responseTimes.Count * 0.99)]
                : 0,
            RequestsUnder100Ms = responseTimes.Count(t => t < 100),
            RequestsUnder500Ms = responseTimes.Count(t => t < 500),
            RequestsOver1000Ms = responseTimes.Count(t => t >= 1000),
            SlowRequestsCount = responseTimes.Count(t => t >= 2000)
        };

        return new AuditLogAnalyticsDto
        {
            HourlyActivity = hourlyActivity,
            DailyActivity = dailyActivity,
            TopEndpoints = topEndpoints,
            TopUsers = topUsers,
            ErrorBreakdown = errorBreakdown,
            PerformanceMetrics = performanceMetrics
        };
    }

    public async Task<int> ReviewLogsAsync(Guid reviewerId, AuditLogReviewRequestDto request)
    {
        var logs = await _context.Set<AuditLog>()
            .Where(a => request.AuditLogIds.Contains(a.AuditLogId))
            .ToListAsync();

        foreach (var log in logs)
        {
            log.ReviewStatus = request.ReviewStatus;
            log.ReviewedBy = reviewerId;
            log.ReviewedAt = DateTime.UtcNow;
            log.ReviewNotes = request.ReviewNotes;
        }

        await _context.SaveChangesAsync();
        return logs.Count;
    }

    public async Task<AuditLogExportResponseDto> ExportAsync(Guid? societyId, AuditLogExportRequestDto request)
    {
        var downloadResult = await DownloadAsync(societyId, request);
        if (downloadResult == null)
        {
            throw new InvalidOperationException("Failed to generate export");
        }

        var fileName = $"AuditLogs_{DateTime.UtcNow:yyyyMMdd_HHmmss}.{request.Format.ToLower()}";
        using var stream = new MemoryStream(downloadResult.FileContent);
        var uploadResult = await _blobStorageService.UploadFileAsync(
            "audit-logs",
            fileName,
            stream,
            downloadResult.ContentType);

        var query = new AuditLogQueryDto
        {
            StartDate = request.StartDate,
            EndDate = request.EndDate
        };
        var searchResult = await SearchAsync(societyId, query);

        return new AuditLogExportResponseDto
        {
            ExportId = Guid.NewGuid(),
            FileName = fileName,
            Format = request.Format,
            FileUrl = uploadResult.FileUrl ?? "",
            FileSizeBytes = downloadResult.FileContent.Length,
            RecordCount = searchResult.TotalCount,
            GeneratedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            DateRange = $"{request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}"
        };
    }

    public async Task<AuditLogDownloadDto?> DownloadAsync(Guid? societyId, AuditLogExportRequestDto request)
    {
        var query = request.Filters ?? new AuditLogQueryDto
        {
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            PageSize = 100000
        };

        var searchResult = await SearchAsync(societyId, query);

        return request.Format.ToUpper() switch
        {
            "CSV" => GenerateCsvExport(searchResult.Logs, request),
            "JSON" => GenerateJsonExport(searchResult.Logs, request),
            _ => GenerateCsvExport(searchResult.Logs, request)
        };
    }

    public async Task<int> CleanupOldLogsAsync(int retentionDays)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);

        // Don't delete high-risk or unreviewed logs
        var logsToDelete = await _context.Set<AuditLog>()
            .Where(a => a.Timestamp < cutoffDate &&
                       a.RiskLevel != "High" &&
                       a.RiskLevel != "Critical" &&
                       !a.RequiresReview)
            .ToListAsync();

        _context.Set<AuditLog>().RemoveRange(logsToDelete);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Cleaned up {Count} audit logs older than {Days} days", logsToDelete.Count, retentionDays);

        return logsToDelete.Count;
    }

    public async Task CheckAndTriggerAlertsAsync(AuditLog auditLog)
    {
        try
        {
            var alerts = await _context.Set<AuditLogAlert>()
                .Where(a => a.IsActive &&
                           (a.SocietyId == null || a.SocietyId == auditLog.SocietyId))
                .ToListAsync();

            foreach (var alert in alerts)
            {
                var shouldTrigger = await EvaluateAlertConditionAsync(alert, auditLog);
                if (shouldTrigger)
                {
                    await TriggerAlertAsync(alert, auditLog);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking audit log alerts");
        }
    }

    #region Private Helper Methods

    private void LogToAppInsights(AuditLog auditLog)
    {
        // Log audit event using structured logging (can be picked up by App Insights via ILogger integration)
        try
        {
            _logger.LogInformation(
                "AuditLog: {ActionType} on {EntityType} by {UserEmail} from {IpAddress} - {HttpMethod} {RequestPath} [{StatusCode}] {DurationMs}ms",
                auditLog.ActionType,
                auditLog.EntityType ?? "N/A",
                auditLog.UserEmail ?? "Anonymous",
                auditLog.IpAddress ?? "N/A",
                auditLog.HttpMethod,
                auditLog.RequestPath,
                auditLog.ResponseStatusCode ?? 0,
                auditLog.DurationMs);

            // Log high-risk events as warnings
            if (auditLog.RiskLevel is "High" or "Critical")
            {
                _logger.LogWarning(
                    "High Risk Audit Event: {ActionType} on {EntityType} by {UserId} ({UserEmail}) - Risk: {RiskLevel}",
                    auditLog.ActionType,
                    auditLog.EntityType,
                    auditLog.UserId,
                    auditLog.UserEmail,
                    auditLog.RiskLevel);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to log audit event");
        }
    }

    private static string DetermineRiskLevel(AuditLog auditLog)
    {
        // Critical risk actions
        if (auditLog.ActionType is "Delete" or "BulkDelete" or "Export" && 
            auditLog.EntityType is "User" or "Payment" or "Bill" or "Society")
            return "Critical";

        if (auditLog.ActionType is "RoleAssignment" or "PermissionChange")
            return "High";

        if (!auditLog.IsSuccess && auditLog.ResponseStatusCode is 401 or 403)
            return "High";

        // High risk actions
        if (auditLog.ActionType is "Update" && 
            auditLog.EntityType is "User" or "Role" or "Permission" or "Setting")
            return "High";

        if (auditLog.ActionType is "Login" && !auditLog.IsSuccess)
            return "Medium";

        // Medium risk
        if (auditLog.ActionType is "Create" or "Update" or "Delete")
            return "Medium";

        return "Low";
    }

    private static bool ShouldRequireReview(AuditLog auditLog)
    {
        return auditLog.RiskLevel is "High" or "Critical" ||
               !auditLog.IsSuccess && auditLog.ResponseStatusCode is 401 or 403 ||
               auditLog.ActionType is "BulkDelete" or "Export" or "RoleAssignment";
    }

    private static string DetermineCategory(AuditLog auditLog)
    {
        if (auditLog.ActionType is "Login" or "Logout" or "PasswordReset" or "OtpVerify")
            return "Authentication";

        if (auditLog.EntityType is "Role" or "Permission" or "User")
            return "Security";

        if (auditLog.EntityType is "Bill" or "Payment" or "Expense" or "Receipt")
            return "Financial";

        if (auditLog.EntityType is "Setting" or "Configuration" or "MaintenanceSetting")
            return "Configuration";

        if (auditLog.ActionType is "Export" or "Import")
            return "DataTransfer";

        return "General";
    }

    private static IQueryable<AuditLog> ApplyFilters(IQueryable<AuditLog> query, AuditLogQueryDto filter)
    {
        if (filter.StartDate.HasValue)
            query = query.Where(a => a.Timestamp >= filter.StartDate.Value);

        if (filter.EndDate.HasValue)
            query = query.Where(a => a.Timestamp <= filter.EndDate.Value);

        if (filter.UserId.HasValue)
            query = query.Where(a => a.UserId == filter.UserId.Value);

        if (!string.IsNullOrEmpty(filter.UserEmail))
            query = query.Where(a => a.UserEmail != null && a.UserEmail.Contains(filter.UserEmail));

        if (!string.IsNullOrEmpty(filter.ActionType))
            query = query.Where(a => a.ActionType == filter.ActionType);

        if (!string.IsNullOrEmpty(filter.EntityType))
            query = query.Where(a => a.EntityType == filter.EntityType);

        if (filter.EntityId.HasValue)
            query = query.Where(a => a.EntityId == filter.EntityId.Value);

        if (!string.IsNullOrEmpty(filter.HttpMethod))
            query = query.Where(a => a.HttpMethod == filter.HttpMethod);

        if (!string.IsNullOrEmpty(filter.RequestPath))
            query = query.Where(a => a.RequestPath.Contains(filter.RequestPath));

        if (filter.ResponseStatusCode.HasValue)
            query = query.Where(a => a.ResponseStatusCode == filter.ResponseStatusCode.Value);

        if (filter.IsSuccess.HasValue)
            query = query.Where(a => a.IsSuccess == filter.IsSuccess.Value);

        if (!string.IsNullOrEmpty(filter.RiskLevel))
            query = query.Where(a => a.RiskLevel == filter.RiskLevel);

        if (!string.IsNullOrEmpty(filter.Category))
            query = query.Where(a => a.Category == filter.Category);

        if (!string.IsNullOrEmpty(filter.IpAddress))
            query = query.Where(a => a.IpAddress != null && a.IpAddress.Contains(filter.IpAddress));

        if (!string.IsNullOrEmpty(filter.CorrelationId))
            query = query.Where(a => a.CorrelationId == filter.CorrelationId);

        if (filter.RequiresReview.HasValue)
            query = query.Where(a => a.RequiresReview == filter.RequiresReview.Value);

        if (!string.IsNullOrEmpty(filter.ReviewStatus))
            query = query.Where(a => a.ReviewStatus == filter.ReviewStatus);

        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            var term = filter.SearchTerm.ToLower();
            query = query.Where(a =>
                (a.UserName != null && a.UserName.ToLower().Contains(term)) ||
                (a.UserEmail != null && a.UserEmail.ToLower().Contains(term)) ||
                a.RequestPath.ToLower().Contains(term) ||
                (a.EntityType != null && a.EntityType.ToLower().Contains(term)));
        }

        return query;
    }

    private static IQueryable<AuditLog> ApplySorting(IQueryable<AuditLog> query, AuditLogQueryDto filter)
    {
        var isDescending = filter.SortOrder?.ToLower() == "desc";

        return filter.SortBy?.ToLower() switch
        {
            "user" => isDescending
                ? query.OrderByDescending(a => a.UserName)
                : query.OrderBy(a => a.UserName),
            "action" => isDescending
                ? query.OrderByDescending(a => a.ActionType)
                : query.OrderBy(a => a.ActionType),
            "entity" => isDescending
                ? query.OrderByDescending(a => a.EntityType)
                : query.OrderBy(a => a.EntityType),
            "duration" => isDescending
                ? query.OrderByDescending(a => a.DurationMs)
                : query.OrderBy(a => a.DurationMs),
            "risk" => isDescending
                ? query.OrderByDescending(a => a.RiskLevel)
                : query.OrderBy(a => a.RiskLevel),
            _ => isDescending
                ? query.OrderByDescending(a => a.Timestamp)
                : query.OrderBy(a => a.Timestamp)
        };
    }

    private async Task<AuditLogSummaryDto> GetSummaryFromQueryAsync(IQueryable<AuditLog> query)
    {
        var logs = await query.ToListAsync();

        return new AuditLogSummaryDto
        {
            TotalLogs = logs.Count,
            SuccessCount = logs.Count(l => l.IsSuccess),
            FailureCount = logs.Count(l => !l.IsSuccess),
            HighRiskCount = logs.Count(l => l.RiskLevel == "High"),
            CriticalRiskCount = logs.Count(l => l.RiskLevel == "Critical"),
            PendingReviewCount = logs.Count(l => l.RequiresReview && l.ReviewStatus == null),
            UniqueUsers = logs.Where(l => l.UserId.HasValue).Select(l => l.UserId).Distinct().Count(),
            UniqueIpAddresses = logs.Where(l => !string.IsNullOrEmpty(l.IpAddress))
                .Select(l => l.IpAddress).Distinct().Count(),
            AverageResponseTimeMs = logs.Any()
                ? Math.Round((decimal)logs.Average(l => l.DurationMs), 1)
                : 0,
            ByActionType = logs.GroupBy(l => l.ActionType).ToDictionary(g => g.Key, g => g.Count()),
            ByCategory = logs.GroupBy(l => l.Category).ToDictionary(g => g.Key, g => g.Count()),
            ByHttpMethod = logs.GroupBy(l => l.HttpMethod).ToDictionary(g => g.Key, g => g.Count()),
            ByStatusCode = logs.Where(l => l.ResponseStatusCode.HasValue)
                .GroupBy(l => l.ResponseStatusCode!.Value.ToString())
                .ToDictionary(g => g.Key, g => g.Count()),
            FirstLogTimestamp = logs.Any() ? logs.Min(l => l.Timestamp) : null,
            LastLogTimestamp = logs.Any() ? logs.Max(l => l.Timestamp) : null
        };
    }

    private static AuditLogDto MapToDto(AuditLog log)
    {
        return new AuditLogDto
        {
            AuditLogId = log.AuditLogId,
            SocietyId = log.SocietyId,
            UserId = log.UserId,
            UserName = log.UserName,
            UserEmail = log.UserEmail,
            UserRole = log.UserRole,
            ActionType = log.ActionType,
            EntityType = log.EntityType,
            EntityId = log.EntityId,
            HttpMethod = log.HttpMethod,
            RequestPath = log.RequestPath,
            ResponseStatusCode = log.ResponseStatusCode,
            DurationMs = log.DurationMs,
            IpAddress = log.IpAddress,
            IsSuccess = log.IsSuccess,
            ErrorMessage = log.ErrorMessage,
            RiskLevel = log.RiskLevel,
            Category = log.Category,
            Timestamp = log.Timestamp
        };
    }

    private static List<PropertyChangeDto> ParsePropertyChanges(
        string? oldValues, string? newValues, string? changedProperties)
    {
        var changes = new List<PropertyChangeDto>();
        if (string.IsNullOrEmpty(changedProperties)) return changes;

        var properties = changedProperties.Split(',');
        var oldDict = !string.IsNullOrEmpty(oldValues)
            ? JsonSerializer.Deserialize<Dictionary<string, object>>(oldValues) ?? new()
            : new Dictionary<string, object>();
        var newDict = !string.IsNullOrEmpty(newValues)
            ? JsonSerializer.Deserialize<Dictionary<string, object>>(newValues) ?? new()
            : new Dictionary<string, object>();

        foreach (var prop in properties)
        {
            var trimmedProp = prop.Trim();
            changes.Add(new PropertyChangeDto
            {
                PropertyName = trimmedProp,
                OldValue = oldDict.TryGetValue(trimmedProp, out var oldVal) ? oldVal?.ToString() : null,
                NewValue = newDict.TryGetValue(trimmedProp, out var newVal) ? newVal?.ToString() : null
            });
        }

        return changes;
    }

    private static List<SecurityAlertDto> GenerateSecurityAlerts(
        List<AuditLog> logs, int failedLogins, int unauthorizedAttempts, List<SuspiciousIpDto> suspiciousIps)
    {
        var alerts = new List<SecurityAlertDto>();

        if (failedLogins > 10)
        {
            alerts.Add(new SecurityAlertDto
            {
                AlertId = Guid.NewGuid(),
                AlertType = "FailedLogins",
                Severity = failedLogins > 50 ? "Critical" : "Warning",
                Message = $"{failedLogins} failed login attempts detected",
                AffectedCount = failedLogins,
                DetectedAt = DateTime.UtcNow,
                RecommendedAction = "Review login attempts and consider IP blocking"
            });
        }

        if (unauthorizedAttempts > 5)
        {
            alerts.Add(new SecurityAlertDto
            {
                AlertId = Guid.NewGuid(),
                AlertType = "UnauthorizedAccess",
                Severity = "Warning",
                Message = $"{unauthorizedAttempts} unauthorized access attempts detected",
                AffectedCount = unauthorizedAttempts,
                DetectedAt = DateTime.UtcNow,
                RecommendedAction = "Review user permissions and access patterns"
            });
        }

        if (suspiciousIps.Any())
        {
            alerts.Add(new SecurityAlertDto
            {
                AlertId = Guid.NewGuid(),
                AlertType = "SuspiciousIPs",
                Severity = "Medium",
                Message = $"{suspiciousIps.Count} suspicious IP addresses identified",
                AffectedCount = suspiciousIps.Count,
                DetectedAt = DateTime.UtcNow,
                RecommendedAction = "Consider blocking suspicious IP addresses"
            });
        }

        return alerts;
    }

    private static string GetHttpStatusDescription(int statusCode)
    {
        return statusCode switch
        {
            400 => "Bad Request",
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not Found",
            405 => "Method Not Allowed",
            409 => "Conflict",
            422 => "Unprocessable Entity",
            429 => "Too Many Requests",
            500 => "Internal Server Error",
            502 => "Bad Gateway",
            503 => "Service Unavailable",
            _ => $"HTTP {statusCode}"
        };
    }

    private async Task<bool> EvaluateAlertConditionAsync(AuditLogAlert alert, AuditLog auditLog)
    {
        return alert.ConditionType switch
        {
            "ActionType" => auditLog.ActionType == alert.ConditionValue,
            "EntityType" => auditLog.EntityType == alert.ConditionValue,
            "RiskLevel" => auditLog.RiskLevel == alert.ConditionValue,
            "FailedLogin" => auditLog.ActionType == "Login" && !auditLog.IsSuccess,
            "HighRisk" => auditLog.RiskLevel is "High" or "Critical",
            "RateLimit" => await CheckRateLimitAsync(alert, auditLog),
            _ => false
        };
    }

    private async Task<bool> CheckRateLimitAsync(AuditLogAlert alert, AuditLog auditLog)
    {
        if (!alert.ThresholdCount.HasValue || !alert.TimeWindowMinutes.HasValue)
            return false;

        var windowStart = DateTime.UtcNow.AddMinutes(-alert.TimeWindowMinutes.Value);
        var count = await _context.Set<AuditLog>()
            .CountAsync(a => a.Timestamp >= windowStart &&
                            a.ActionType == auditLog.ActionType &&
                            (a.UserId == auditLog.UserId || a.IpAddress == auditLog.IpAddress));

        return count >= alert.ThresholdCount.Value;
    }

    private async Task TriggerAlertAsync(AuditLogAlert alert, AuditLog auditLog)
    {
        _logger.LogWarning(
            "Audit alert triggered: {AlertName} for action {ActionType} by user {UserId}",
            alert.AlertName, auditLog.ActionType, auditLog.UserId);

        alert.LastTriggeredAt = DateTime.UtcNow;
        alert.TriggerCount++;
        await _context.SaveChangesAsync();

        // Send notifications
        var channels = alert.NotificationChannels.Split(',');

        if (channels.Contains("Email") && !string.IsNullOrEmpty(alert.EmailRecipients))
        {
            var recipients = alert.EmailRecipients.Split(',');
            foreach (var email in recipients)
            {
                try
                {
                    await _emailService.SendEmailAsync(
                        email.Trim(),
                        $"[{alert.Severity}] Security Alert: {alert.AlertName}",
                        $"Alert triggered at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC\n\n" +
                        $"Action: {auditLog.ActionType}\n" +
                        $"User: {auditLog.UserEmail ?? "Anonymous"}\n" +
                        $"IP: {auditLog.IpAddress}\n" +
                        $"Path: {auditLog.RequestPath}\n" +
                        $"Risk Level: {auditLog.RiskLevel}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send alert email to {Email}", email);
                }
            }
        }

        // Log security alert using structured logging (picked up by App Insights via ILogger)
        _logger.LogWarning(
            "SecurityAlert: {AlertName} [{Severity}] - Action: {ActionType}, User: {UserId}, IP: {IpAddress}",
            alert.AlertName,
            alert.Severity,
            auditLog.ActionType,
            auditLog.UserId?.ToString() ?? "Anonymous",
            auditLog.IpAddress ?? "N/A");
    }

    private static AuditLogDownloadDto GenerateCsvExport(List<AuditLogDto> logs, AuditLogExportRequestDto request)
    {
        var sb = new StringBuilder();

        // Header
        sb.AppendLine("Timestamp,User,Email,Action,Entity Type,Entity ID,HTTP Method,Path,Status,Duration (ms),IP Address,Risk Level,Category,Success,Error");

        // Data rows
        foreach (var log in logs)
        {
            sb.AppendLine($"\"{log.Timestamp:yyyy-MM-dd HH:mm:ss}\",\"{log.UserName}\",\"{log.UserEmail}\"," +
                         $"\"{log.ActionType}\",\"{log.EntityType}\",\"{log.EntityId}\"," +
                         $"\"{log.HttpMethod}\",\"{log.RequestPath}\",{log.ResponseStatusCode},{log.DurationMs}," +
                         $"\"{log.IpAddress}\",\"{log.RiskLevel}\",\"{log.Category}\"," +
                         $"{log.IsSuccess},\"{log.ErrorMessage}\"");
        }

        return new AuditLogDownloadDto
        {
            FileContent = Encoding.UTF8.GetBytes(sb.ToString()),
            FileName = $"AuditLogs_{DateTime.UtcNow:yyyyMMdd}.csv",
            ContentType = "text/csv"
        };
    }

    private static AuditLogDownloadDto GenerateJsonExport(List<AuditLogDto> logs, AuditLogExportRequestDto request)
    {
        var json = JsonSerializer.Serialize(logs, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        return new AuditLogDownloadDto
        {
            FileContent = Encoding.UTF8.GetBytes(json),
            FileName = $"AuditLogs_{DateTime.UtcNow:yyyyMMdd}.json",
            ContentType = "application/json"
        };
    }

    #endregion
}
