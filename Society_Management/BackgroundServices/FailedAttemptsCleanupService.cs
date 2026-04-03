using Microsoft.EntityFrameworkCore;
using Society_Management.Data;

namespace Society_Management.BackgroundServices;

public class FailedAttemptsCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FailedAttemptsCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(6); // Run every 6 hours
    private readonly int _retentionDays = 7; // Keep failed attempts for 7 days

    public FailedAttemptsCleanupService(IServiceProvider serviceProvider, ILogger<FailedAttemptsCleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Failed Attempts Cleanup Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<SocietyManagementDbContext>();
                
                await CleanupOldFailedAttemptsAsync(context);
                
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Service is stopping
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during failed attempts cleanup");
                // Continue running even if one iteration fails
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
        }

        _logger.LogInformation("Failed Attempts Cleanup Service stopped");
    }

    private async Task CleanupOldFailedAttemptsAsync(SocietyManagementDbContext context)
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-_retentionDays);
            
            var oldFailedAttempts = await context.FailedLoginAttempts
                .Where(f => f.CreatedAt < cutoffDate)
                .ToListAsync();

            if (oldFailedAttempts.Any())
            {
                context.FailedLoginAttempts.RemoveRange(oldFailedAttempts);
                await context.SaveChangesAsync();
                
                _logger.LogInformation("Cleaned up {Count} old failed login attempts older than {Days} days", 
                    oldFailedAttempts.Count, _retentionDays);
            }

            // Also cleanup old resolved attempts that are older than retention period
            var oldResolvedAttempts = await context.FailedLoginAttempts
                .Where(f => f.IsResolved && f.CreatedAt < cutoffDate)
                .ToListAsync();

            if (oldResolvedAttempts.Any())
            {
                context.FailedLoginAttempts.RemoveRange(oldResolvedAttempts);
                await context.SaveChangesAsync();
                
                _logger.LogInformation("Cleaned up {Count} old resolved failed login attempts", 
                    oldResolvedAttempts.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up old failed attempts");
        }
    }
}