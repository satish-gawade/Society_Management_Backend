using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Society_Management.Data;
using Society_Management.Models.DTOs.DataRetention;
using Society_Management.Models.Entities;
using System.Text.Json;

namespace Society_Management.Services;

public interface IDataRetentionService
{
    // Policy Management
    Task<DataRetentionPolicyResponse> CreatePolicyAsync(CreateDataRetentionPolicyRequest request, Guid userId);
    Task<DataRetentionPolicyResponse> UpdatePolicyAsync(Guid policyId, UpdateDataRetentionPolicyRequest request, Guid userId);
    Task<DataRetentionPolicyResponse?> GetPolicyByIdAsync(Guid policyId);
    Task<DataRetentionPolicyListResponse> GetPoliciesAsync(DataRetentionPolicyQuery query);
    Task<bool> DeletePolicyAsync(Guid policyId);
    Task<bool> TogglePolicyStatusAsync(Guid policyId, bool isActive, Guid userId);

    // Blob Lifecycle Rules
    Task<BlobLifecycleRuleResponse> CreateBlobLifecycleRuleAsync(CreateBlobLifecycleRuleRequest request);
    Task<BlobLifecycleRuleResponse> UpdateBlobLifecycleRuleAsync(Guid ruleId, UpdateBlobLifecycleRuleRequest request);
    Task<List<BlobLifecycleRuleResponse>> GetBlobLifecycleRulesAsync(Guid? societyId = null);
    Task<bool> DeleteBlobLifecycleRuleAsync(Guid ruleId);

    // Legal Holds
    Task<DataRetentionHoldResponse> CreateHoldAsync(CreateDataRetentionHoldRequest request, Guid userId);
    Task<DataRetentionHoldResponse> ReleaseHoldAsync(Guid holdId, ReleaseDataRetentionHoldRequest request, Guid userId);
    Task<DataRetentionHoldResponse?> GetHoldByIdAsync(Guid holdId);
    Task<DataRetentionHoldListResponse> GetHoldsAsync(DataRetentionHoldQuery query);
    Task<bool> IsEntityOnHoldAsync(string entityType, Guid entityId);

    // Execution
    Task<ManualExecutionResponse> ExecutePolicyAsync(ManualExecutionRequest request, Guid userId);
    Task<ExecutionLogListResponse> GetExecutionLogsAsync(ExecutionLogQuery query);
    Task<DataRetentionExecutionLogResponse?> GetExecutionLogByIdAsync(Guid executionId);

    // Dashboard & Analytics
    Task<RetentionDashboardResponse> GetDashboardAsync(Guid? societyId = null);
    Task<SupportedEntityTypesResponse> GetSupportedEntityTypesAsync(Guid? societyId = null);
    Task<RetentionComplianceReport> GenerateComplianceReportAsync(RetentionComplianceReportRequest request);

    // Seed Default Policies
    Task SeedDefaultPoliciesAsync();
}

public class DataRetentionService : IDataRetentionService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<DataRetentionService> _logger;
    private readonly IBlobStorageService _blobStorageService;

    // Supported entity types for retention
    private static readonly Dictionary<string, (string DisplayName, string Category, int DefaultDays, string? Regulation)> SupportedEntities = new()
    {
        ["Bill"] = ("Bills", "Financial", RetentionPeriods.FinancialRecordsDays, "Financial Records Act"),
        ["Payment"] = ("Payments", "Financial", RetentionPeriods.FinancialRecordsDays, "Financial Records Act"),
        ["Receipt"] = ("Receipts", "Financial", RetentionPeriods.FinancialRecordsDays, "Financial Records Act"),
        ["Expense"] = ("Expenses", "Financial", RetentionPeriods.FinancialRecordsDays, "Financial Records Act"),
        ["UnitLedger"] = ("Unit Ledgers", "Financial", RetentionPeriods.FinancialRecordsDays, "Financial Records Act"),
        ["OfflinePayment"] = ("Offline Payments", "Financial", RetentionPeriods.FinancialRecordsDays, "Financial Records Act"),
        ["AuditLog"] = ("Audit Logs", "Audit", RetentionPeriods.AuditLogsDays, "Compliance Audit Requirements"),
        ["LoginHistory"] = ("Login History", "Audit", RetentionPeriods.AuditLogsDays, "Security Audit Requirements"),
        ["Complaint"] = ("Complaints", "Compliance", RetentionPeriods.ComplianceRecordsDays, "Consumer Protection Act"),
        ["Visitor"] = ("Visitor Records", "Operational", RetentionPeriods.VisitorRecordsDays, null),
        ["Delivery"] = ("Delivery Records", "Operational", RetentionPeriods.VisitorRecordsDays, null),
        ["Announcement"] = ("Announcements", "Operational", RetentionPeriods.OperationalRecordsDays, null),
        ["EmergencyAlert"] = ("Emergency Alerts", "Compliance", RetentionPeriods.ComplianceRecordsDays, "Safety Compliance"),
        ["TargetedMessage"] = ("Targeted Messages", "Operational", RetentionPeriods.OperationalRecordsDays, null),
        ["RefreshToken"] = ("Refresh Tokens", "Session", RetentionPeriods.SessionDataDays, null),
        ["FailedLoginAttempt"] = ("Failed Login Attempts", "Session", RetentionPeriods.SessionDataDays, null),
        ["OtpEntry"] = ("OTP Entries", "Session", RetentionPeriods.TemporaryFilesDays, null),
        ["ImportHistory"] = ("Import History", "Operational", RetentionPeriods.OperationalRecordsDays, null),
        ["BillGenerationEvent"] = ("Bill Generation Events", "Operational", RetentionPeriods.OperationalRecordsDays, null),
        ["WebhookEvent"] = ("Webhook Events", "Operational", RetentionPeriods.OperationalRecordsDays, null)
    };

    public DataRetentionService(
        SocietyManagementDbContext context,
        ILogger<DataRetentionService> logger,
        IBlobStorageService blobStorageService)
    {
        _context = context;
        _logger = logger;
        _blobStorageService = blobStorageService;
    }

    #region Policy Management

    public async Task<DataRetentionPolicyResponse> CreatePolicyAsync(CreateDataRetentionPolicyRequest request, Guid userId)
    {
        var policy = new DataRetentionPolicy
        {
            PolicyId = Guid.NewGuid(),
            SocietyId = request.SocietyId,
            PolicyName = request.PolicyName,
            Description = request.Description,
            EntityType = request.EntityType,
            Category = request.Category,
            RetentionDays = request.RetentionDays,
            RegulatoryReference = request.RegulatoryReference,
            ActionAfterRetention = request.ActionAfterRetention,
            ArchiveLocation = request.ArchiveLocation,
            CreateBackupBeforeAction = request.CreateBackupBeforeAction,
            NotificationDaysBeforeAction = request.NotificationDaysBeforeAction,
            NotificationRecipients = request.NotificationRecipients,
            FilterCriteria = request.FilterCriteria,
            DateFieldName = request.DateFieldName,
            Priority = request.Priority,
            IsActive = true,
            IsSystemDefault = false,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.DataRetentionPolicies.Add(policy);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created data retention policy {PolicyName} for entity {EntityType}", 
            policy.PolicyName, policy.EntityType);

        return await MapToPolicyResponseAsync(policy);
    }

    public async Task<DataRetentionPolicyResponse> UpdatePolicyAsync(Guid policyId, UpdateDataRetentionPolicyRequest request, Guid userId)
    {
        var policy = await _context.DataRetentionPolicies.FindAsync(policyId);
        if (policy == null)
            throw new KeyNotFoundException($"Policy {policyId} not found");

        if (request.PolicyName != null) policy.PolicyName = request.PolicyName;
        if (request.Description != null) policy.Description = request.Description;
        if (request.RetentionDays.HasValue) policy.RetentionDays = request.RetentionDays.Value;
        if (request.RegulatoryReference != null) policy.RegulatoryReference = request.RegulatoryReference;
        if (request.ActionAfterRetention != null) policy.ActionAfterRetention = request.ActionAfterRetention;
        if (request.ArchiveLocation != null) policy.ArchiveLocation = request.ArchiveLocation;
        if (request.CreateBackupBeforeAction.HasValue) policy.CreateBackupBeforeAction = request.CreateBackupBeforeAction.Value;
        if (request.NotificationDaysBeforeAction.HasValue) policy.NotificationDaysBeforeAction = request.NotificationDaysBeforeAction.Value;
        if (request.NotificationRecipients != null) policy.NotificationRecipients = request.NotificationRecipients;
        if (request.FilterCriteria != null) policy.FilterCriteria = request.FilterCriteria;
        if (request.DateFieldName != null) policy.DateFieldName = request.DateFieldName;
        if (request.Priority.HasValue) policy.Priority = request.Priority.Value;
        if (request.IsActive.HasValue) policy.IsActive = request.IsActive.Value;

        policy.UpdatedAt = DateTime.UtcNow;
        policy.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated data retention policy {PolicyId}", policyId);

        return await MapToPolicyResponseAsync(policy);
    }

    public async Task<DataRetentionPolicyResponse?> GetPolicyByIdAsync(Guid policyId)
    {
        var policy = await _context.DataRetentionPolicies
            .Include(p => p.Society)
            .FirstOrDefaultAsync(p => p.PolicyId == policyId);

        return policy == null ? null : await MapToPolicyResponseAsync(policy);
    }

    public async Task<DataRetentionPolicyListResponse> GetPoliciesAsync(DataRetentionPolicyQuery query)
    {
        var queryable = _context.DataRetentionPolicies
            .Include(p => p.Society)
            .AsQueryable();

        if (query.SocietyId.HasValue)
            queryable = queryable.Where(p => p.SocietyId == query.SocietyId || p.SocietyId == null);

        if (!string.IsNullOrEmpty(query.EntityType))
            queryable = queryable.Where(p => p.EntityType == query.EntityType);

        if (!string.IsNullOrEmpty(query.Category))
            queryable = queryable.Where(p => p.Category == query.Category);

        if (query.IsActive.HasValue)
            queryable = queryable.Where(p => p.IsActive == query.IsActive.Value);

        if (query.IsSystemDefault.HasValue)
            queryable = queryable.Where(p => p.IsSystemDefault == query.IsSystemDefault.Value);

        var totalCount = await queryable.CountAsync();

        queryable = query.SortBy.ToLower() switch
        {
            "policyname" => query.SortDescending ? queryable.OrderByDescending(p => p.PolicyName) : queryable.OrderBy(p => p.PolicyName),
            "entitytype" => query.SortDescending ? queryable.OrderByDescending(p => p.EntityType) : queryable.OrderBy(p => p.EntityType),
            "category" => query.SortDescending ? queryable.OrderByDescending(p => p.Category) : queryable.OrderBy(p => p.Category),
            "retentiondays" => query.SortDescending ? queryable.OrderByDescending(p => p.RetentionDays) : queryable.OrderBy(p => p.RetentionDays),
            "createdat" => query.SortDescending ? queryable.OrderByDescending(p => p.CreatedAt) : queryable.OrderBy(p => p.CreatedAt),
            _ => query.SortDescending ? queryable.OrderByDescending(p => p.Priority) : queryable.OrderBy(p => p.Priority)
        };

        var policies = await queryable
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        var responses = new List<DataRetentionPolicyResponse>();
        foreach (var policy in policies)
        {
            responses.Add(await MapToPolicyResponseAsync(policy));
        }

        return new DataRetentionPolicyListResponse
        {
            Policies = responses,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
        };
    }

    public async Task<bool> DeletePolicyAsync(Guid policyId)
    {
        var policy = await _context.DataRetentionPolicies.FindAsync(policyId);
        if (policy == null) return false;

        if (policy.IsSystemDefault)
            throw new InvalidOperationException("Cannot delete system default policies");

        _context.DataRetentionPolicies.Remove(policy);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted data retention policy {PolicyId}", policyId);
        return true;
    }

    public async Task<bool> TogglePolicyStatusAsync(Guid policyId, bool isActive, Guid userId)
    {
        var policy = await _context.DataRetentionPolicies.FindAsync(policyId);
        if (policy == null) return false;

        policy.IsActive = isActive;
        policy.UpdatedAt = DateTime.UtcNow;
        policy.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Toggled policy {PolicyId} to {Status}", policyId, isActive ? "active" : "inactive");
        return true;
    }

    #endregion

    #region Blob Lifecycle Rules

    public async Task<BlobLifecycleRuleResponse> CreateBlobLifecycleRuleAsync(CreateBlobLifecycleRuleRequest request)
    {
        var rule = new BlobLifecycleRule
        {
            RuleId = Guid.NewGuid(),
            SocietyId = request.SocietyId,
            RuleName = request.RuleName,
            ContainerName = request.ContainerName,
            BlobPrefix = request.BlobPrefix,
            MoveToCoolAfterDays = request.MoveToCoolAfterDays,
            MoveToArchiveAfterDays = request.MoveToArchiveAfterDays,
            DeleteAfterDays = request.DeleteAfterDays,
            EnableVersioning = request.EnableVersioning,
            DeleteVersionsAfterDays = request.DeleteVersionsAfterDays,
            EnableSoftDelete = request.EnableSoftDelete,
            SoftDeleteRetentionDays = request.SoftDeleteRetentionDays,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.BlobLifecycleRules.Add(rule);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created blob lifecycle rule {RuleName} for container {Container}", 
            rule.RuleName, rule.ContainerName);

        return MapToBlobLifecycleRuleResponse(rule);
    }

    public async Task<BlobLifecycleRuleResponse> UpdateBlobLifecycleRuleAsync(Guid ruleId, UpdateBlobLifecycleRuleRequest request)
    {
        var rule = await _context.BlobLifecycleRules.FindAsync(ruleId);
        if (rule == null)
            throw new KeyNotFoundException($"Rule {ruleId} not found");

        if (request.RuleName != null) rule.RuleName = request.RuleName;
        if (request.BlobPrefix != null) rule.BlobPrefix = request.BlobPrefix;
        if (request.MoveToCoolAfterDays.HasValue) rule.MoveToCoolAfterDays = request.MoveToCoolAfterDays;
        if (request.MoveToArchiveAfterDays.HasValue) rule.MoveToArchiveAfterDays = request.MoveToArchiveAfterDays;
        if (request.DeleteAfterDays.HasValue) rule.DeleteAfterDays = request.DeleteAfterDays;
        if (request.EnableVersioning.HasValue) rule.EnableVersioning = request.EnableVersioning.Value;
        if (request.DeleteVersionsAfterDays.HasValue) rule.DeleteVersionsAfterDays = request.DeleteVersionsAfterDays;
        if (request.EnableSoftDelete.HasValue) rule.EnableSoftDelete = request.EnableSoftDelete.Value;
        if (request.SoftDeleteRetentionDays.HasValue) rule.SoftDeleteRetentionDays = request.SoftDeleteRetentionDays.Value;
        if (request.IsActive.HasValue) rule.IsActive = request.IsActive.Value;

        rule.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return MapToBlobLifecycleRuleResponse(rule);
    }

    public async Task<List<BlobLifecycleRuleResponse>> GetBlobLifecycleRulesAsync(Guid? societyId = null)
    {
        var query = _context.BlobLifecycleRules.AsQueryable();

        if (societyId.HasValue)
            query = query.Where(r => r.SocietyId == societyId || r.SocietyId == null);

        var rules = await query.OrderBy(r => r.ContainerName).ThenBy(r => r.RuleName).ToListAsync();

        return rules.Select(MapToBlobLifecycleRuleResponse).ToList();
    }

    public async Task<bool> DeleteBlobLifecycleRuleAsync(Guid ruleId)
    {
        var rule = await _context.BlobLifecycleRules.FindAsync(ruleId);
        if (rule == null) return false;

        _context.BlobLifecycleRules.Remove(rule);
        await _context.SaveChangesAsync();

        return true;
    }

    #endregion

    #region Legal Holds

    public async Task<DataRetentionHoldResponse> CreateHoldAsync(CreateDataRetentionHoldRequest request, Guid userId)
    {
        var hold = new DataRetentionHold
        {
            HoldId = Guid.NewGuid(),
            SocietyId = request.SocietyId,
            HoldName = request.HoldName,
            HoldType = request.HoldType,
            EntityType = request.EntityType,
            EntityIds = request.EntityIds,
            FilterCriteria = request.FilterCriteria,
            Reason = request.Reason,
            CaseReference = request.CaseReference,
            StartDate = DateTime.UtcNow,
            EndDate = request.EndDate,
            IsActive = true,
            PlacedBy = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.DataRetentionHolds.Add(hold);
        await _context.SaveChangesAsync();

        _logger.LogWarning("Legal hold {HoldName} placed on {EntityType} by user {UserId}. Case: {CaseReference}", 
            hold.HoldName, hold.EntityType, userId, hold.CaseReference);

        return await MapToHoldResponseAsync(hold);
    }

    public async Task<DataRetentionHoldResponse> ReleaseHoldAsync(Guid holdId, ReleaseDataRetentionHoldRequest request, Guid userId)
    {
        var hold = await _context.DataRetentionHolds.FindAsync(holdId);
        if (hold == null)
            throw new KeyNotFoundException($"Hold {holdId} not found");

        if (!hold.IsActive)
            throw new InvalidOperationException("Hold is already released");

        hold.IsActive = false;
        hold.ReleasedBy = userId;
        hold.ReleasedAt = DateTime.UtcNow;
        hold.ReleaseReason = request.ReleaseReason;

        await _context.SaveChangesAsync();

        _logger.LogWarning("Legal hold {HoldId} released by user {UserId}. Reason: {Reason}", 
            holdId, userId, request.ReleaseReason);

        return await MapToHoldResponseAsync(hold);
    }

    public async Task<DataRetentionHoldResponse?> GetHoldByIdAsync(Guid holdId)
    {
        var hold = await _context.DataRetentionHolds.FindAsync(holdId);
        return hold == null ? null : await MapToHoldResponseAsync(hold);
    }

    public async Task<DataRetentionHoldListResponse> GetHoldsAsync(DataRetentionHoldQuery query)
    {
        var queryable = _context.DataRetentionHolds.AsQueryable();

        if (query.SocietyId.HasValue)
            queryable = queryable.Where(h => h.SocietyId == query.SocietyId || h.SocietyId == null);

        if (!string.IsNullOrEmpty(query.HoldType))
            queryable = queryable.Where(h => h.HoldType == query.HoldType);

        if (!string.IsNullOrEmpty(query.EntityType))
            queryable = queryable.Where(h => h.EntityType == query.EntityType);

        if (query.IsActive.HasValue)
            queryable = queryable.Where(h => h.IsActive == query.IsActive.Value);

        if (!string.IsNullOrEmpty(query.CaseReference))
            queryable = queryable.Where(h => h.CaseReference != null && h.CaseReference.Contains(query.CaseReference));

        var totalCount = await queryable.CountAsync();
        var activeCount = await queryable.Where(h => h.IsActive).CountAsync();

        var holds = await queryable
            .OrderByDescending(h => h.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        var responses = new List<DataRetentionHoldResponse>();
        foreach (var hold in holds)
        {
            responses.Add(await MapToHoldResponseAsync(hold));
        }

        return new DataRetentionHoldListResponse
        {
            Holds = responses,
            TotalCount = totalCount,
            ActiveCount = activeCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
        };
    }

    public async Task<bool> IsEntityOnHoldAsync(string entityType, Guid entityId)
    {
        var entityIdString = entityId.ToString();

        return await _context.DataRetentionHolds
            .Where(h => h.IsActive && h.EntityType == entityType)
            .AnyAsync(h => h.EntityIds == null || h.EntityIds.Contains(entityIdString));
    }

    #endregion

    #region Execution

    public async Task<ManualExecutionResponse> ExecutePolicyAsync(ManualExecutionRequest request, Guid userId)
    {
        var policy = await _context.DataRetentionPolicies.FindAsync(request.PolicyId);
        if (policy == null)
            throw new KeyNotFoundException($"Policy {request.PolicyId} not found");

        if (!policy.IsActive)
            throw new InvalidOperationException("Policy is not active");

        var executionLog = new DataRetentionExecutionLog
        {
            ExecutionId = Guid.NewGuid(),
            PolicyId = policy.PolicyId,
            SocietyId = policy.SocietyId,
            StartedAt = DateTime.UtcNow,
            Status = "Running",
            InitiatedBy = userId,
            IsManualExecution = true
        };

        _context.DataRetentionExecutionLogs.Add(executionLog);
        await _context.SaveChangesAsync();

        try
        {
            var cutoffDate = request.CustomCutoffDate ?? DateTime.UtcNow.AddDays(-policy.RetentionDays);
            var previewRecords = new List<RetentionPreviewRecord>();
            int recordsFound = 0;
            int recordsProcessed = 0;
            long bytesProcessed = 0;

            // Execute retention based on entity type
            var result = await ExecuteRetentionForEntityAsync(
                policy.EntityType,
                cutoffDate,
                policy.ActionAfterRetention,
                policy.SocietyId,
                request.PreviewOnly,
                request.MaxRecords);

            recordsFound = result.RecordsFound;
            recordsProcessed = result.RecordsProcessed;
            bytesProcessed = result.BytesProcessed;
            previewRecords = result.PreviewRecords;

            executionLog.CompletedAt = DateTime.UtcNow;
            executionLog.Status = request.PreviewOnly ? "PreviewCompleted" : "Completed";
            executionLog.TotalRecordsProcessed = recordsProcessed;
            executionLog.RecordsDeleted = policy.ActionAfterRetention == "Delete" ? recordsProcessed : 0;
            executionLog.RecordsArchived = policy.ActionAfterRetention == "Archive" ? recordsProcessed : 0;
            executionLog.RecordsAnonymized = policy.ActionAfterRetention == "Anonymize" ? recordsProcessed : 0;
            executionLog.BytesProcessed = bytesProcessed;

            // Update policy execution info
            if (!request.PreviewOnly)
            {
                policy.LastExecutedAt = DateTime.UtcNow;
                policy.LastExecutionRecordCount = recordsProcessed;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Executed retention policy {PolicyName}: {Action} {RecordsProcessed} records (Preview: {IsPreview})",
                policy.PolicyName, policy.ActionAfterRetention, recordsProcessed, request.PreviewOnly);

            return new ManualExecutionResponse
            {
                ExecutionId = executionLog.ExecutionId,
                PolicyId = policy.PolicyId,
                PolicyName = policy.PolicyName,
                IsPreview = request.PreviewOnly,
                StartedAt = executionLog.StartedAt,
                Status = executionLog.Status,
                RecordsFound = recordsFound,
                RecordsProcessed = recordsProcessed,
                BytesProcessed = bytesProcessed,
                Message = request.PreviewOnly
                    ? $"Preview completed. Found {recordsFound} records eligible for {policy.ActionAfterRetention.ToLower()}."
                    : $"Successfully processed {recordsProcessed} records.",
                PreviewRecords = previewRecords.Take(100).ToList()
            };
        }
        catch (Exception ex)
        {
            executionLog.CompletedAt = DateTime.UtcNow;
            executionLog.Status = "Failed";
            executionLog.ErrorMessage = ex.Message;
            await _context.SaveChangesAsync();

            _logger.LogError(ex, "Failed to execute retention policy {PolicyId}", request.PolicyId);
            throw;
        }
    }

    private async Task<(int RecordsFound, int RecordsProcessed, long BytesProcessed, List<RetentionPreviewRecord> PreviewRecords)> ExecuteRetentionForEntityAsync(
        string entityType,
        DateTime cutoffDate,
        string action,
        Guid? societyId,
        bool previewOnly,
        int maxRecords)
    {
        var previewRecords = new List<RetentionPreviewRecord>();
        int recordsFound = 0;
        int recordsProcessed = 0;

        switch (entityType)
        {
            case "AuditLog":
                var auditLogs = await _context.AuditLogs
                    .Where(a => a.Timestamp < cutoffDate)
                    .Where(a => societyId == null || a.SocietyId == societyId)
                    .Take(maxRecords > 0 ? maxRecords : int.MaxValue)
                    .ToListAsync();

                recordsFound = auditLogs.Count;

                foreach (var log in auditLogs)
                {
                    previewRecords.Add(new RetentionPreviewRecord
                    {
                        EntityId = log.AuditLogId.ToString(),
                        EntityType = "AuditLog",
                        RecordDate = log.Timestamp,
                        AgeInDays = (int)(DateTime.UtcNow - log.Timestamp).TotalDays,
                        Action = action,
                        Description = $"{log.ActionType} - {log.EntityType}"
                    });
                }

                if (!previewOnly && action == "Delete")
                {
                    _context.AuditLogs.RemoveRange(auditLogs);
                    await _context.SaveChangesAsync();
                    recordsProcessed = auditLogs.Count;
                }
                break;

            case "LoginHistory":
                var loginHistory = await _context.LoginHistories
                    .Where(l => l.CreatedAt < cutoffDate)
                    .Take(maxRecords > 0 ? maxRecords : int.MaxValue)
                    .ToListAsync();

                recordsFound = loginHistory.Count;

                foreach (var log in loginHistory)
                {
                    previewRecords.Add(new RetentionPreviewRecord
                    {
                        EntityId = log.LoginHistoryId.ToString(),
                        EntityType = "LoginHistory",
                        RecordDate = log.CreatedAt,
                        AgeInDays = (int)(DateTime.UtcNow - log.CreatedAt).TotalDays,
                        Action = action,
                        Description = $"Login from {log.IpAddress}"
                    });
                }

                if (!previewOnly && action == "Delete")
                {
                    _context.LoginHistories.RemoveRange(loginHistory);
                    await _context.SaveChangesAsync();
                    recordsProcessed = loginHistory.Count;
                }
                break;

            case "Visitor":
                var visitors = await _context.Visitors
                    .Where(v => v.CreatedAt < cutoffDate)
                    .Where(v => societyId == null || v.SocietyId == societyId)
                    .Take(maxRecords > 0 ? maxRecords : int.MaxValue)
                    .ToListAsync();

                recordsFound = visitors.Count;

                foreach (var visitor in visitors)
                {
                    previewRecords.Add(new RetentionPreviewRecord
                    {
                        EntityId = visitor.VisitorId.ToString(),
                        EntityType = "Visitor",
                        RecordDate = visitor.CreatedAt,
                        AgeInDays = (int)(DateTime.UtcNow - visitor.CreatedAt).TotalDays,
                        Action = action,
                        Description = $"Visitor: {visitor.Name}"
                    });
                }

                if (!previewOnly)
                {
                    if (action == "Delete")
                    {
                        _context.Visitors.RemoveRange(visitors);
                        await _context.SaveChangesAsync();
                        recordsProcessed = visitors.Count;
                    }
                    else if (action == "Anonymize")
                    {
                        foreach (var visitor in visitors)
                        {
                            visitor.Name = "Anonymized";
                                visitor.Mobile = "0000000000";
                            visitor.VehicleNumber = null;
                        }
                        await _context.SaveChangesAsync();
                        recordsProcessed = visitors.Count;
                    }
                }
                break;

            case "Delivery":
                var deliveries = await _context.Deliveries
                    .Where(d => d.EntryTime < cutoffDate)
                    .Where(d => societyId == null || d.SocietyId == societyId)
                    .Take(maxRecords > 0 ? maxRecords : int.MaxValue)
                    .ToListAsync();

                recordsFound = deliveries.Count;

                foreach (var delivery in deliveries)
                {
                    previewRecords.Add(new RetentionPreviewRecord
                    {
                        EntityId = delivery.DeliveryId.ToString(),
                        EntityType = "Delivery",
                        RecordDate = delivery.EntryTime,
                        AgeInDays = (int)(DateTime.UtcNow - delivery.EntryTime).TotalDays,
                        Action = action,
                        Description = $"Delivery: {delivery.CourierCompany}"
                    });
                }

                if (!previewOnly && action == "Delete")
                {
                    _context.Deliveries.RemoveRange(deliveries);
                    await _context.SaveChangesAsync();
                    recordsProcessed = deliveries.Count;
                }
                break;

            case "RefreshToken":
                var tokens = await _context.RefreshTokens
                    .Where(t => t.CreatedAt < cutoffDate)
                    .Take(maxRecords > 0 ? maxRecords : int.MaxValue)
                    .ToListAsync();

                recordsFound = tokens.Count;

                foreach (var token in tokens)
                {
                    previewRecords.Add(new RetentionPreviewRecord
                    {
                        EntityId = token.RefreshTokenId.ToString(),
                        EntityType = "RefreshToken",
                        RecordDate = token.CreatedAt,
                        AgeInDays = (int)(DateTime.UtcNow - token.CreatedAt).TotalDays,
                        Action = action
                    });
                }

                if (!previewOnly && action == "Delete")
                {
                    _context.RefreshTokens.RemoveRange(tokens);
                    await _context.SaveChangesAsync();
                    recordsProcessed = tokens.Count;
                }
                break;

            case "FailedLoginAttempt":
                var attempts = await _context.FailedLoginAttempts
                    .Where(f => f.CreatedAt < cutoffDate)
                    .Take(maxRecords > 0 ? maxRecords : int.MaxValue)
                    .ToListAsync();

                recordsFound = attempts.Count;

                foreach (var attempt in attempts)
                {
                    previewRecords.Add(new RetentionPreviewRecord
                    {
                        EntityId = attempt.FailedAttemptId.ToString(),
                        EntityType = "FailedLoginAttempt",
                        RecordDate = attempt.CreatedAt,
                        AgeInDays = (int)(DateTime.UtcNow - attempt.CreatedAt).TotalDays,
                        Action = action
                    });
                }

                if (!previewOnly && action == "Delete")
                {
                    _context.FailedLoginAttempts.RemoveRange(attempts);
                    await _context.SaveChangesAsync();
                    recordsProcessed = attempts.Count;
                }
                break;

            default:
                _logger.LogWarning("Retention execution not implemented for entity type: {EntityType}", entityType);
                break;
        }

        return (recordsFound, recordsProcessed, 0, previewRecords);
    }

    public async Task<ExecutionLogListResponse> GetExecutionLogsAsync(ExecutionLogQuery query)
    {
        var queryable = _context.DataRetentionExecutionLogs
            .Include(e => e.Policy)
            .AsQueryable();

        if (query.PolicyId.HasValue)
            queryable = queryable.Where(e => e.PolicyId == query.PolicyId);

        if (query.SocietyId.HasValue)
            queryable = queryable.Where(e => e.SocietyId == query.SocietyId);

        if (!string.IsNullOrEmpty(query.Status))
            queryable = queryable.Where(e => e.Status == query.Status);

        if (query.StartDate.HasValue)
            queryable = queryable.Where(e => e.StartedAt >= query.StartDate);

        if (query.EndDate.HasValue)
            queryable = queryable.Where(e => e.StartedAt <= query.EndDate);

        if (query.IsManualExecution.HasValue)
            queryable = queryable.Where(e => e.IsManualExecution == query.IsManualExecution);

        var totalCount = await queryable.CountAsync();

        var logs = await queryable
            .OrderByDescending(e => e.StartedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        var summary = new ExecutionSummary
        {
            TotalExecutions = await queryable.CountAsync(),
            SuccessfulExecutions = await queryable.CountAsync(e => e.Status == "Completed" || e.Status == "PreviewCompleted"),
            FailedExecutions = await queryable.CountAsync(e => e.Status == "Failed"),
            TotalRecordsProcessed = await queryable.SumAsync(e => e.TotalRecordsProcessed),
            TotalRecordsDeleted = await queryable.SumAsync(e => e.RecordsDeleted),
            TotalRecordsArchived = await queryable.SumAsync(e => e.RecordsArchived),
            TotalBytesProcessed = await queryable.SumAsync(e => e.BytesProcessed)
        };

        return new ExecutionLogListResponse
        {
            Logs = logs.Select(MapToExecutionLogResponse).ToList(),
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize),
            Summary = summary
        };
    }

    public async Task<DataRetentionExecutionLogResponse?> GetExecutionLogByIdAsync(Guid executionId)
    {
        var log = await _context.DataRetentionExecutionLogs
            .Include(e => e.Policy)
            .FirstOrDefaultAsync(e => e.ExecutionId == executionId);

        return log == null ? null : MapToExecutionLogResponse(log);
    }

    #endregion

    #region Dashboard & Analytics

    public async Task<RetentionDashboardResponse> GetDashboardAsync(Guid? societyId = null)
    {
        var policyQuery = _context.DataRetentionPolicies.AsQueryable();
        var holdQuery = _context.DataRetentionHolds.AsQueryable();
        var ruleQuery = _context.BlobLifecycleRules.AsQueryable();

        if (societyId.HasValue)
        {
            policyQuery = policyQuery.Where(p => p.SocietyId == societyId || p.SocietyId == null);
            holdQuery = holdQuery.Where(h => h.SocietyId == societyId || h.SocietyId == null);
            ruleQuery = ruleQuery.Where(r => r.SocietyId == societyId || r.SocietyId == null);
        }

        var totalPolicies = await policyQuery.CountAsync();
        var activePolicies = await policyQuery.CountAsync(p => p.IsActive);
        var activeHolds = await holdQuery.CountAsync(h => h.IsActive);
        var blobRules = await ruleQuery.CountAsync();

        var categorySummary = new RetentionCategorySummary
        {
            FinancialPolicies = await policyQuery.CountAsync(p => p.Category == "Financial"),
            CompliancePolicies = await policyQuery.CountAsync(p => p.Category == "Compliance"),
            OperationalPolicies = await policyQuery.CountAsync(p => p.Category == "Operational"),
            AuditPolicies = await policyQuery.CountAsync(p => p.Category == "Audit"),
            PersonalDataPolicies = await policyQuery.CountAsync(p => p.Category == "Personal"),
            DocumentPolicies = await policyQuery.CountAsync(p => p.Category == "Document")
        };

        var upcomingActions = await policyQuery
            .Where(p => p.IsActive && p.NextScheduledExecution != null)
            .OrderBy(p => p.NextScheduledExecution)
            .Take(5)
            .Select(p => new UpcomingRetentionAction
            {
                PolicyId = p.PolicyId,
                PolicyName = p.PolicyName,
                EntityType = p.EntityType,
                Action = p.ActionAfterRetention,
                ScheduledDate = p.NextScheduledExecution!.Value,
                DaysUntilAction = (int)(p.NextScheduledExecution!.Value - DateTime.UtcNow).TotalDays
            })
            .ToListAsync();

        var recentExecutions = await _context.DataRetentionExecutionLogs
            .Include(e => e.Policy)
            .OrderByDescending(e => e.StartedAt)
            .Take(10)
            .Select(e => new RecentExecutionSummary
            {
                ExecutionId = e.ExecutionId,
                PolicyName = e.Policy != null ? e.Policy.PolicyName : "Unknown",
                ExecutedAt = e.StartedAt,
                Status = e.Status,
                RecordsProcessed = e.TotalRecordsProcessed
            })
            .ToListAsync();

        var complianceIssues = new List<ComplianceIssue>();

        // Check for missing policies
        foreach (var entity in SupportedEntities.Where(e => e.Value.Category == "Financial" || e.Value.Category == "Compliance"))
        {
            var hasPolicy = await policyQuery.AnyAsync(p => p.EntityType == entity.Key && p.IsActive);
            if (!hasPolicy)
            {
                complianceIssues.Add(new ComplianceIssue
                {
                    Severity = "High",
                    Category = entity.Value.Category,
                    Description = $"No active retention policy for {entity.Value.DisplayName}",
                    Recommendation = $"Create a retention policy for {entity.Key} with {entity.Value.DefaultDays / 365} year retention."
                });
            }
        }

        return new RetentionDashboardResponse
        {
            TotalPolicies = totalPolicies,
            ActivePolicies = activePolicies,
            ActiveHolds = activeHolds,
            BlobLifecycleRules = blobRules,
            CategorySummary = categorySummary,
            UpcomingActions = upcomingActions,
            RecentExecutions = recentExecutions,
            StorageAnalytics = new StorageAnalytics(),
            ComplianceStatus = new ComplianceStatus
            {
                IsCompliant = complianceIssues.Count == 0,
                TotalRequirements = SupportedEntities.Count(e => e.Value.Category == "Financial" || e.Value.Category == "Compliance"),
                MetRequirements = SupportedEntities.Count(e => e.Value.Category == "Financial" || e.Value.Category == "Compliance") - complianceIssues.Count,
                Issues = complianceIssues
            }
        };
    }

    public async Task<SupportedEntityTypesResponse> GetSupportedEntityTypesAsync(Guid? societyId = null)
    {
        var policies = await _context.DataRetentionPolicies
            .Where(p => societyId == null || p.SocietyId == societyId || p.SocietyId == null)
            .Where(p => p.IsActive)
            .ToListAsync();

        var holds = await _context.DataRetentionHolds
            .Where(h => h.IsActive)
            .Where(h => societyId == null || h.SocietyId == societyId || h.SocietyId == null)
            .ToListAsync();

        var entityInfos = new List<EntityRetentionInfo>();

        foreach (var entity in SupportedEntities)
        {
            var activePolicy = policies.FirstOrDefault(p => p.EntityType == entity.Key);
            var isOnHold = holds.Any(h => h.EntityType == entity.Key);

            entityInfos.Add(new EntityRetentionInfo
            {
                EntityType = entity.Key,
                DisplayName = entity.Value.DisplayName,
                Category = entity.Value.Category,
                DefaultRetentionDays = entity.Value.DefaultDays,
                RegulatoryRequirement = entity.Value.Regulation,
                HasActivePolicy = activePolicy != null,
                ActivePolicy = activePolicy != null ? await MapToPolicyResponseAsync(activePolicy) : null,
                IsOnHold = isOnHold
            });
        }

        return new SupportedEntityTypesResponse
        {
            EntityTypes = entityInfos.OrderBy(e => e.Category).ThenBy(e => e.DisplayName).ToList()
        };
    }

    public async Task<RetentionComplianceReport> GenerateComplianceReportAsync(RetentionComplianceReportRequest request)
    {
        var startDate = request.StartDate ?? DateTime.UtcNow.AddMonths(-1);
        var endDate = request.EndDate ?? DateTime.UtcNow;

        var policyQuery = _context.DataRetentionPolicies.AsQueryable();
        var executionQuery = _context.DataRetentionExecutionLogs.AsQueryable();
        var holdQuery = _context.DataRetentionHolds.AsQueryable();

        if (request.SocietyId.HasValue)
        {
            policyQuery = policyQuery.Where(p => p.SocietyId == request.SocietyId || p.SocietyId == null);
            executionQuery = executionQuery.Where(e => e.SocietyId == request.SocietyId);
            holdQuery = holdQuery.Where(h => h.SocietyId == request.SocietyId || h.SocietyId == null);
        }

        if (!string.IsNullOrEmpty(request.Category))
        {
            policyQuery = policyQuery.Where(p => p.Category == request.Category);
        }

        var policies = await policyQuery.ToListAsync();
        var executions = await executionQuery
            .Where(e => e.StartedAt >= startDate && e.StartedAt <= endDate)
            .ToListAsync();
        var activeHolds = await holdQuery.Where(h => h.IsActive).ToListAsync();

        var policyDetails = new List<PolicyComplianceDetail>();
        foreach (var policy in policies)
        {
            var policyExecutions = executions.Where(e => e.PolicyId == policy.PolicyId).ToList();
            var lastExecution = policyExecutions.OrderByDescending(e => e.StartedAt).FirstOrDefault();

            var issues = new List<string>();
            var isCompliant = true;

            if (!policy.IsActive)
            {
                issues.Add("Policy is inactive");
                isCompliant = false;
            }

            if (lastExecution == null)
            {
                issues.Add("Policy has never been executed");
                isCompliant = false;
            }
            else if (lastExecution.Status == "Failed")
            {
                issues.Add($"Last execution failed: {lastExecution.ErrorMessage}");
                isCompliant = false;
            }

            policyDetails.Add(new PolicyComplianceDetail
            {
                PolicyId = policy.PolicyId,
                PolicyName = policy.PolicyName,
                EntityType = policy.EntityType,
                Category = policy.Category,
                RetentionDays = policy.RetentionDays,
                IsCompliant = isCompliant,
                ComplianceStatus = isCompliant ? "Compliant" : "Non-Compliant",
                LastExecution = lastExecution?.StartedAt,
                NextScheduledExecution = policy.NextScheduledExecution,
                Issues = issues
            });
        }

        var holdSummaries = activeHolds.Select(h => new HoldSummary
        {
            HoldId = h.HoldId,
            HoldName = h.HoldName,
            HoldType = h.HoldType,
            EntityType = h.EntityType,
            StartDate = h.StartDate,
            DaysActive = (int)(DateTime.UtcNow - h.StartDate).TotalDays
        }).ToList();

        var executionHistory = executions
            .OrderByDescending(e => e.StartedAt)
            .Take(50)
            .Select(e => new ExecutionHistory
            {
                ExecutedAt = e.StartedAt,
                PolicyName = policies.FirstOrDefault(p => p.PolicyId == e.PolicyId)?.PolicyName ?? "Unknown",
                Status = e.Status,
                RecordsProcessed = e.TotalRecordsProcessed,
                BytesProcessed = e.BytesProcessed
            }).ToList();

        var recommendations = new List<string>();
        if (policyDetails.Any(p => !p.IsCompliant))
        {
            recommendations.Add("Review and address non-compliant policies immediately.");
        }
        if (!policies.Any(p => p.Category == "Financial" && p.IsActive))
        {
            recommendations.Add("Create financial records retention policy with 15-year retention period.");
        }
        if (activeHolds.Count > 5)
        {
            recommendations.Add("Review active legal holds - consider releasing holds that are no longer needed.");
        }

        string? societyName = null;
        if (request.SocietyId.HasValue)
        {
            societyName = await _context.Societies
                .Where(s => s.SocietyId == request.SocietyId)
                .Select(s => s.Name)
                .FirstOrDefaultAsync();
        }

        return new RetentionComplianceReport
        {
            GeneratedAt = DateTime.UtcNow,
            ReportPeriodStart = startDate,
            ReportPeriodEnd = endDate,
            SocietyId = request.SocietyId,
            SocietyName = societyName,
            Overview = new ComplianceOverview
            {
                TotalPolicies = policies.Count,
                CompliantPolicies = policyDetails.Count(p => p.IsCompliant),
                NonCompliantPolicies = policyDetails.Count(p => !p.IsCompliant),
                CompliancePercentage = policies.Count > 0 
                    ? Math.Round(policyDetails.Count(p => p.IsCompliant) * 100m / policies.Count, 1) 
                    : 0,
                TotalExecutions = executions.Count,
                SuccessfulExecutions = executions.Count(e => e.Status == "Completed" || e.Status == "PreviewCompleted"),
                FailedExecutions = executions.Count(e => e.Status == "Failed"),
                TotalRecordsProcessed = executions.Sum(e => e.TotalRecordsProcessed),
                TotalBytesReclaimed = executions.Sum(e => e.BytesProcessed)
            },
            PolicyDetails = request.IncludeDetails ? policyDetails : [],
            ActiveHolds = holdSummaries,
            ExecutionHistory = request.IncludeDetails ? executionHistory : [],
            Recommendations = recommendations
        };
    }

    #endregion

    #region Seed Default Policies

    public async Task SeedDefaultPoliciesAsync()
    {
        var existingPolicies = await _context.DataRetentionPolicies
            .Where(p => p.IsSystemDefault)
            .Select(p => p.EntityType)
            .ToListAsync();

        var policiesToCreate = new List<DataRetentionPolicy>();

        foreach (var entity in SupportedEntities)
        {
            if (existingPolicies.Contains(entity.Key)) continue;

            policiesToCreate.Add(new DataRetentionPolicy
            {
                PolicyId = Guid.NewGuid(),
                PolicyName = $"Default {entity.Value.DisplayName} Retention",
                Description = $"System default retention policy for {entity.Value.DisplayName}",
                EntityType = entity.Key,
                Category = entity.Value.Category,
                RetentionDays = entity.Value.DefaultDays,
                RegulatoryReference = entity.Value.Regulation,
                ActionAfterRetention = entity.Value.Category == "Financial" || entity.Value.Category == "Compliance" 
                    ? "Archive" 
                    : "Delete",
                CreateBackupBeforeAction = true,
                NotificationDaysBeforeAction = 30,
                DateFieldName = "CreatedAt",
                Priority = 100,
                IsActive = true,
                IsSystemDefault = true,
                CreatedAt = DateTime.UtcNow
            });
        }

        if (policiesToCreate.Count > 0)
        {
            _context.DataRetentionPolicies.AddRange(policiesToCreate);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Seeded {Count} default data retention policies", policiesToCreate.Count);
        }
    }

    #endregion

    #region Mapping Helpers

    private async Task<DataRetentionPolicyResponse> MapToPolicyResponseAsync(DataRetentionPolicy policy)
    {
        string? createdByName = null;
        if (policy.CreatedBy.HasValue)
        {
            createdByName = await _context.Users
                .Where(u => u.UserId == policy.CreatedBy)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync();
        }

        return new DataRetentionPolicyResponse
        {
            PolicyId = policy.PolicyId,
            SocietyId = policy.SocietyId,
            SocietyName = policy.Society?.Name,
            PolicyName = policy.PolicyName,
            Description = policy.Description,
            EntityType = policy.EntityType,
            Category = policy.Category,
            RetentionDays = policy.RetentionDays,
            RetentionYears = policy.RetentionYears,
            RegulatoryReference = policy.RegulatoryReference,
            ActionAfterRetention = policy.ActionAfterRetention,
            ArchiveLocation = policy.ArchiveLocation,
            CreateBackupBeforeAction = policy.CreateBackupBeforeAction,
            NotificationDaysBeforeAction = policy.NotificationDaysBeforeAction,
            NotificationRecipients = policy.NotificationRecipients,
            FilterCriteria = policy.FilterCriteria,
            DateFieldName = policy.DateFieldName,
            Priority = policy.Priority,
            IsActive = policy.IsActive,
            IsSystemDefault = policy.IsSystemDefault,
            LastExecutedAt = policy.LastExecutedAt,
            LastExecutionRecordCount = policy.LastExecutionRecordCount,
            NextScheduledExecution = policy.NextScheduledExecution,
            CreatedAt = policy.CreatedAt,
            CreatedByName = createdByName,
            UpdatedAt = policy.UpdatedAt
        };
    }

    private BlobLifecycleRuleResponse MapToBlobLifecycleRuleResponse(BlobLifecycleRule rule)
    {
        return new BlobLifecycleRuleResponse
        {
            RuleId = rule.RuleId,
            SocietyId = rule.SocietyId,
            RuleName = rule.RuleName,
            ContainerName = rule.ContainerName,
            BlobPrefix = rule.BlobPrefix,
            MoveToCoolAfterDays = rule.MoveToCoolAfterDays,
            MoveToArchiveAfterDays = rule.MoveToArchiveAfterDays,
            DeleteAfterDays = rule.DeleteAfterDays,
            EnableVersioning = rule.EnableVersioning,
            DeleteVersionsAfterDays = rule.DeleteVersionsAfterDays,
            EnableSoftDelete = rule.EnableSoftDelete,
            SoftDeleteRetentionDays = rule.SoftDeleteRetentionDays,
            IsActive = rule.IsActive,
            CreatedAt = rule.CreatedAt,
            UpdatedAt = rule.UpdatedAt
        };
    }

    private async Task<DataRetentionHoldResponse> MapToHoldResponseAsync(DataRetentionHold hold)
    {
        var placedByName = await _context.Users
            .Where(u => u.UserId == hold.PlacedBy)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync() ?? "Unknown";

        string? releasedByName = null;
        if (hold.ReleasedBy.HasValue)
        {
            releasedByName = await _context.Users
                .Where(u => u.UserId == hold.ReleasedBy)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync();
        }

        int? entityCount = null;
        if (!string.IsNullOrEmpty(hold.EntityIds))
        {
            try
            {
                var ids = JsonSerializer.Deserialize<List<string>>(hold.EntityIds);
                entityCount = ids?.Count;
            }
            catch { }
        }

        return new DataRetentionHoldResponse
        {
            HoldId = hold.HoldId,
            SocietyId = hold.SocietyId,
            HoldName = hold.HoldName,
            HoldType = hold.HoldType,
            EntityType = hold.EntityType,
            EntityIds = hold.EntityIds,
            EntityCount = entityCount,
            FilterCriteria = hold.FilterCriteria,
            Reason = hold.Reason,
            CaseReference = hold.CaseReference,
            StartDate = hold.StartDate,
            EndDate = hold.EndDate,
            IsActive = hold.IsActive,
            PlacedByName = placedByName,
            ReleasedByName = releasedByName,
            ReleaseReason = hold.ReleaseReason,
            CreatedAt = hold.CreatedAt,
            ReleasedAt = hold.ReleasedAt,
            DaysActive = (int)(DateTime.UtcNow - hold.StartDate).TotalDays
        };
    }

    private DataRetentionExecutionLogResponse MapToExecutionLogResponse(DataRetentionExecutionLog log)
    {
        return new DataRetentionExecutionLogResponse
        {
            ExecutionId = log.ExecutionId,
            PolicyId = log.PolicyId,
            PolicyName = log.Policy?.PolicyName ?? "Unknown",
            SocietyId = log.SocietyId,
            StartedAt = log.StartedAt,
            CompletedAt = log.CompletedAt,
            Duration = log.CompletedAt.HasValue ? log.CompletedAt.Value - log.StartedAt : null,
            Status = log.Status,
            TotalRecordsProcessed = log.TotalRecordsProcessed,
            RecordsDeleted = log.RecordsDeleted,
            RecordsArchived = log.RecordsArchived,
            RecordsAnonymized = log.RecordsAnonymized,
            RecordsFailed = log.RecordsFailed,
            BytesProcessed = log.BytesProcessed,
            BytesProcessedFormatted = FormatBytes(log.BytesProcessed),
            BackupLocation = log.BackupLocation,
            ErrorMessage = log.ErrorMessage,
            ExecutionDetails = log.ExecutionDetails,
            IsManualExecution = log.IsManualExecution
        };
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB", "TB"];
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }

    #endregion
}
