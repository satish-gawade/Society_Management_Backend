using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Society_Management.Data;
using Society_Management.Models.DTOs.DataRetention;
using Society_Management.Models.Entities;
using Society_Management.Services;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Background service for automated data retention policy enforcement
/// </summary>
public class DataRetentionBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DataRetentionBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(1);
    private readonly TimeSpan _executionTime = TimeSpan.FromHours(2); // 2 AM

    public DataRetentionBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<DataRetentionBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Data Retention Background Service started");

        // Initial delay to allow application startup
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.UtcNow;
                var targetTime = now.Date.Add(_executionTime);

                // If we've passed today's execution time, schedule for tomorrow
                if (now > targetTime)
                {
                    targetTime = targetTime.AddDays(1);
                }

                var delay = targetTime - now;

                _logger.LogDebug("Next retention enforcement scheduled for {TargetTime} (in {Delay})", 
                    targetTime, delay);

                // Wait until execution time or check interval (whichever is shorter)
                var waitTime = delay < _checkInterval ? delay : _checkInterval;
                await Task.Delay(waitTime, stoppingToken);

                // Execute if we're within the execution window
                if (DateTime.UtcNow >= targetTime && DateTime.UtcNow < targetTime.AddMinutes(5))
                {
                    await ExecuteRetentionPoliciesAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Data Retention Background Service");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }

        _logger.LogInformation("Data Retention Background Service stopped");
    }

    private async Task ExecuteRetentionPoliciesAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting scheduled retention policy enforcement");

        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SocietyManagementDbContext>();

        try
        {
            // Get all active policies that need execution
            var policies = await context.DataRetentionPolicies
                .Where(p => p.IsActive)
                .Where(p => p.NextScheduledExecution == null || p.NextScheduledExecution <= DateTime.UtcNow)
                .OrderBy(p => p.Priority)
                .ToListAsync(stoppingToken);

            _logger.LogInformation("Found {Count} policies to execute", policies.Count);

            foreach (var policy in policies)
            {
                if (stoppingToken.IsCancellationRequested) break;

                try
                {
                    await ExecuteSinglePolicyAsync(context, policy, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error executing retention policy {PolicyId}: {PolicyName}", 
                        policy.PolicyId, policy.PolicyName);
                }
            }

            // Check and send notifications for upcoming retention actions
            await SendUpcomingRetentionNotificationsAsync(context, stoppingToken);

            _logger.LogInformation("Completed scheduled retention policy enforcement");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during retention policy enforcement");
        }
    }

    private async Task ExecuteSinglePolicyAsync(
        SocietyManagementDbContext context, 
        DataRetentionPolicy policy,
        CancellationToken stoppingToken)
    {
        _logger.LogInformation("Executing retention policy {PolicyName} for entity {EntityType}", 
            policy.PolicyName, policy.EntityType);

        // Check for legal holds
        var hasHold = await context.DataRetentionHolds
            .AnyAsync(h => h.IsActive && h.EntityType == policy.EntityType, stoppingToken);

        if (hasHold)
        {
            _logger.LogWarning("Skipping policy {PolicyName} - entity type {EntityType} is on legal hold",
                policy.PolicyName, policy.EntityType);
            
            policy.NextScheduledExecution = DateTime.UtcNow.AddDays(1);
            await context.SaveChangesAsync(stoppingToken);
            return;
        }

        var executionLog = new DataRetentionExecutionLog
        {
            ExecutionId = Guid.NewGuid(),
            PolicyId = policy.PolicyId,
            SocietyId = policy.SocietyId,
            StartedAt = DateTime.UtcNow,
            Status = "Running",
            IsManualExecution = false
        };

        context.DataRetentionExecutionLogs.Add(executionLog);
        await context.SaveChangesAsync(stoppingToken);

        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-policy.RetentionDays);
            int recordsProcessed = 0;

            switch (policy.EntityType)
            {
                case "AuditLog":
                    recordsProcessed = await ProcessAuditLogsAsync(context, policy, cutoffDate, stoppingToken);
                    break;
                case "LoginHistory":
                    recordsProcessed = await ProcessLoginHistoryAsync(context, policy, cutoffDate, stoppingToken);
                    break;
                case "Visitor":
                    recordsProcessed = await ProcessVisitorsAsync(context, policy, cutoffDate, stoppingToken);
                    break;
                case "Delivery":
                    recordsProcessed = await ProcessDeliveriesAsync(context, policy, cutoffDate, stoppingToken);
                    break;
                case "RefreshToken":
                    recordsProcessed = await ProcessRefreshTokensAsync(context, policy, cutoffDate, stoppingToken);
                    break;
                case "FailedLoginAttempt":
                    recordsProcessed = await ProcessFailedLoginAttemptsAsync(context, policy, cutoffDate, stoppingToken);
                    break;
                default:
                    _logger.LogWarning("Retention not implemented for entity type: {EntityType}", policy.EntityType);
                    break;
            }

            executionLog.CompletedAt = DateTime.UtcNow;
            executionLog.Status = "Completed";
            executionLog.TotalRecordsProcessed = recordsProcessed;

            if (policy.ActionAfterRetention == "Delete")
                executionLog.RecordsDeleted = recordsProcessed;
            else if (policy.ActionAfterRetention == "Archive")
                executionLog.RecordsArchived = recordsProcessed;
            else if (policy.ActionAfterRetention == "Anonymize")
                executionLog.RecordsAnonymized = recordsProcessed;

            policy.LastExecutedAt = DateTime.UtcNow;
            policy.LastExecutionRecordCount = recordsProcessed;
            policy.NextScheduledExecution = DateTime.UtcNow.AddDays(1);

            await context.SaveChangesAsync(stoppingToken);

            _logger.LogInformation("Completed retention for {PolicyName}: {Action} {Count} {EntityType} records",
                policy.PolicyName, policy.ActionAfterRetention, recordsProcessed, policy.EntityType);
        }
        catch (Exception ex)
        {
            executionLog.CompletedAt = DateTime.UtcNow;
            executionLog.Status = "Failed";
            executionLog.ErrorMessage = ex.Message;
            executionLog.ExecutionDetails = ex.StackTrace;

            policy.NextScheduledExecution = DateTime.UtcNow.AddHours(6); // Retry in 6 hours

            await context.SaveChangesAsync(stoppingToken);

            _logger.LogError(ex, "Failed to execute retention policy {PolicyName}", policy.PolicyName);
            throw;
        }
    }

    private async Task<int> ProcessAuditLogsAsync(
        SocietyManagementDbContext context,
        DataRetentionPolicy policy,
        DateTime cutoffDate,
        CancellationToken stoppingToken)
    {
        const int batchSize = 1000;
        int totalProcessed = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var records = await context.AuditLogs
                .Where(a => a.Timestamp < cutoffDate)
                .Where(a => policy.SocietyId == null || a.SocietyId == policy.SocietyId)
                .Take(batchSize)
                .ToListAsync(stoppingToken);

            if (records.Count == 0) break;

            if (policy.ActionAfterRetention == "Delete")
            {
                context.AuditLogs.RemoveRange(records);
            }

            await context.SaveChangesAsync(stoppingToken);
            totalProcessed += records.Count;

            _logger.LogDebug("Processed {Count} audit logs (total: {Total})", records.Count, totalProcessed);
        }

        return totalProcessed;
    }

    private async Task<int> ProcessLoginHistoryAsync(
        SocietyManagementDbContext context,
        DataRetentionPolicy policy,
        DateTime cutoffDate,
        CancellationToken stoppingToken)
    {
        const int batchSize = 1000;
        int totalProcessed = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var records = await context.LoginHistories
                .Where(l => l.CreatedAt < cutoffDate)
                .Take(batchSize)
                .ToListAsync(stoppingToken);

            if (records.Count == 0) break;

            if (policy.ActionAfterRetention == "Delete")
            {
                context.LoginHistories.RemoveRange(records);
            }

            await context.SaveChangesAsync(stoppingToken);
            totalProcessed += records.Count;
        }

        return totalProcessed;
    }

    private async Task<int> ProcessVisitorsAsync(
        SocietyManagementDbContext context,
        DataRetentionPolicy policy,
        DateTime cutoffDate,
        CancellationToken stoppingToken)
    {
        const int batchSize = 1000;
        int totalProcessed = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var records = await context.Visitors
                .Where(v => v.CreatedAt < cutoffDate)
                .Where(v => policy.SocietyId == null || v.SocietyId == policy.SocietyId)
                .Take(batchSize)
                .ToListAsync(stoppingToken);

            if (records.Count == 0) break;

            if (policy.ActionAfterRetention == "Delete")
            {
                context.Visitors.RemoveRange(records);
            }
            else if (policy.ActionAfterRetention == "Anonymize")
            {
                foreach (var visitor in records)
                {
                    visitor.Name = "Anonymized";
                        visitor.Mobile = "0000000000";
                    visitor.VehicleNumber = null;
                }
            }

            await context.SaveChangesAsync(stoppingToken);
            totalProcessed += records.Count;
        }

        return totalProcessed;
    }

    private async Task<int> ProcessDeliveriesAsync(
        SocietyManagementDbContext context,
        DataRetentionPolicy policy,
        DateTime cutoffDate,
        CancellationToken stoppingToken)
    {
        const int batchSize = 1000;
        int totalProcessed = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var records = await context.Deliveries
                .Where(d => d.EntryTime < cutoffDate)
                .Where(d => policy.SocietyId == null || d.SocietyId == policy.SocietyId)
                .Take(batchSize)
                .ToListAsync(stoppingToken);

            if (records.Count == 0) break;

            if (policy.ActionAfterRetention == "Delete")
            {
                context.Deliveries.RemoveRange(records);
            }

            await context.SaveChangesAsync(stoppingToken);
            totalProcessed += records.Count;
        }

        return totalProcessed;
    }

    private async Task<int> ProcessRefreshTokensAsync(
        SocietyManagementDbContext context,
        DataRetentionPolicy policy,
        DateTime cutoffDate,
        CancellationToken stoppingToken)
    {
        const int batchSize = 1000;
        int totalProcessed = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var records = await context.RefreshTokens
                .Where(t => t.CreatedAt < cutoffDate)
                .Take(batchSize)
                .ToListAsync(stoppingToken);

            if (records.Count == 0) break;

            context.RefreshTokens.RemoveRange(records);
            await context.SaveChangesAsync(stoppingToken);
            totalProcessed += records.Count;
        }

        return totalProcessed;
    }

    private async Task<int> ProcessFailedLoginAttemptsAsync(
        SocietyManagementDbContext context,
        DataRetentionPolicy policy,
        DateTime cutoffDate,
        CancellationToken stoppingToken)
    {
        const int batchSize = 1000;
        int totalProcessed = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var records = await context.FailedLoginAttempts
                .Where(f => f.CreatedAt < cutoffDate)
                .Take(batchSize)
                .ToListAsync(stoppingToken);

            if (records.Count == 0) break;

            context.FailedLoginAttempts.RemoveRange(records);
            await context.SaveChangesAsync(stoppingToken);
            totalProcessed += records.Count;
        }

        return totalProcessed;
    }

    private async Task SendUpcomingRetentionNotificationsAsync(
        SocietyManagementDbContext context,
        CancellationToken stoppingToken)
    {
        // Find policies with upcoming actions that need notification
        var policiesToNotify = await context.DataRetentionPolicies
            .Where(p => p.IsActive)
            .Where(p => p.NotificationDaysBeforeAction > 0)
            .Where(p => !string.IsNullOrEmpty(p.NotificationRecipients))
            .ToListAsync(stoppingToken);

        foreach (var policy in policiesToNotify)
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-policy.RetentionDays + policy.NotificationDaysBeforeAction);

            int eligibleRecords = policy.EntityType switch
            {
                "AuditLog" => await context.AuditLogs.CountAsync(a => a.Timestamp < cutoffDate, stoppingToken),
                "LoginHistory" => await context.LoginHistories.CountAsync(l => l.CreatedAt < cutoffDate, stoppingToken),
                "Visitor" => await context.Visitors.CountAsync(v => v.CreatedAt < cutoffDate, stoppingToken),
                _ => 0
            };

            if (eligibleRecords > 0)
            {
                _logger.LogInformation(
                    "Retention notification: {Count} {EntityType} records will be {Action} in {Days} days (Policy: {PolicyName})",
                    eligibleRecords, policy.EntityType, policy.ActionAfterRetention.ToLower(), 
                    policy.NotificationDaysBeforeAction, policy.PolicyName);

                // TODO: Send actual notification email to policy.NotificationRecipients
            }
        }
    }
}

/// <summary>
/// Background service to seed default retention policies on startup
/// </summary>
public class DataRetentionPolicySeedingService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DataRetentionPolicySeedingService> _logger;

    public DataRetentionPolicySeedingService(
        IServiceProvider serviceProvider,
        ILogger<DataRetentionPolicySeedingService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Wait for application startup
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

            using var scope = _serviceProvider.CreateScope();
            var retentionService = scope.ServiceProvider.GetRequiredService<IDataRetentionService>();

            _logger.LogInformation("Seeding default data retention policies");
            await retentionService.SeedDefaultPoliciesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error seeding default retention policies");
        }
    }
}
