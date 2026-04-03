using Society_Management.Services;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Background service for audit log maintenance tasks
/// </summary>
public class AuditLogCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AuditLogCleanupService> _logger;
    private readonly IConfiguration _configuration;
    private readonly TimeSpan _cleanupInterval;
    private readonly int _retentionDays;

    public AuditLogCleanupService(
        IServiceProvider serviceProvider,
        ILogger<AuditLogCleanupService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;

        // Run cleanup daily at 3 AM by default
        _cleanupInterval = TimeSpan.FromHours(
            configuration.GetValue<int>("AuditLog:CleanupIntervalHours", 24));
        _retentionDays = configuration.GetValue<int>("AuditLog:RetentionDays", 365);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Audit Log Cleanup Service starting. Retention: {Days} days, Interval: {Hours} hours",
            _retentionDays, _cleanupInterval.TotalHours);

        // Wait a bit before first run to let the application fully start
        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunCleanupAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during audit log cleanup");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }
    }

    private async Task RunCleanupAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting audit log cleanup...");

        using var scope = _serviceProvider.CreateScope();
        var auditLogService = scope.ServiceProvider.GetRequiredService<IAuditLogService>();

        try
        {
            var deletedCount = await auditLogService.CleanupOldLogsAsync(_retentionDays);

            if (deletedCount > 0)
            {
                _logger.LogInformation(
                    "Audit log cleanup completed. Deleted {Count} records older than {Days} days",
                    deletedCount, _retentionDays);
            }
            else
            {
                _logger.LogDebug("Audit log cleanup completed. No records to delete.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup audit logs");
        }
    }
}
