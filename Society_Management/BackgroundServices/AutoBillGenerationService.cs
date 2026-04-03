using Microsoft.Extensions.Options;
using Society_Management.Services;
using Society_Management.Models.Configuration;

namespace Society_Management.BackgroundServices;

public class AutoBillGenerationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AutoBillGenerationService> _logger;
    private readonly IConfiguration _configuration;
    private readonly TimeSpan _checkInterval;

    public AutoBillGenerationService(
        IServiceProvider serviceProvider,
        ILogger<AutoBillGenerationService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;
        
        // Default to check every hour, configurable via settings
        var intervalMinutes = _configuration.GetValue<int>("BillGeneration:CheckIntervalMinutes", 60);
        _checkInterval = TimeSpan.FromMinutes(intervalMinutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Auto Bill Generation Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PerformBillGenerationCheckAsync();
                await ProcessBillNotificationEventsAsync();
                await SendScheduledNotificationsAsync();
                
                _logger.LogDebug("Auto bill generation check completed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during auto bill generation service execution");
            }

            try
            {
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Auto Bill Generation Service stopped");
    }

    private async Task PerformBillGenerationCheckAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var billGenerationService = scope.ServiceProvider.GetRequiredService<IBillGenerationService>();

        try
        {
            var currentHour = DateTime.UtcNow.Hour;
            var scheduledHour = _configuration.GetValue<int>("BillGeneration:ScheduledHour", 9); // Default to 9 AM UTC

            // Only run bill generation at the scheduled hour to avoid multiple executions per day
            if (currentHour == scheduledHour)
            {
                _logger.LogInformation("Starting scheduled bill generation at {Time}", DateTime.UtcNow);
                
                var result = await billGenerationService.GenerateScheduledBillsAsync();
                
                if (result.Success && result.GeneratedCount > 0)
                {
                    _logger.LogInformation("Scheduled bill generation completed. Generated: {Generated}, Skipped: {Skipped}, Total Amount: ₹{Amount}",
                        result.GeneratedCount, result.SkippedCount, result.TotalAmount);
                }
                else if (!result.Success)
                {
                    _logger.LogWarning("Scheduled bill generation failed: {Message}", result.Message);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during scheduled bill generation");
        }
    }

    private async Task ProcessBillNotificationEventsAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var billGenerationService = scope.ServiceProvider.GetRequiredService<IBillGenerationService>();

        try
        {
            await billGenerationService.ProcessBillGenerationEventsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing bill generation events");
        }
    }

    private async Task SendScheduledNotificationsAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var notificationService = scope.ServiceProvider.GetRequiredService<IBillNotificationService>();

        try
        {
            var currentTime = DateTime.UtcNow;
            
            // Send due reminders at 10 AM daily
            if (currentTime.Hour == 10 && currentTime.Minute < 5)
            {
                await notificationService.SendDueReminderNotificationsAsync();
            }
            
            // Send overdue notifications at 2 PM daily
            if (currentTime.Hour == 14 && currentTime.Minute < 5)
            {
                await notificationService.SendOverdueNotificationsAsync();
            }

            // Process pending notifications every hour
            await notificationService.ProcessPendingNotificationsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending scheduled notifications");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Auto Bill Generation Service is stopping");
        await base.StopAsync(cancellationToken);
    }
}

public class BillGenerationCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BillGenerationCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval;

    public BillGenerationCleanupService(
        IServiceProvider serviceProvider,
        ILogger<BillGenerationCleanupService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        
        // Default to cleanup daily at 2 AM
        _cleanupInterval = TimeSpan.FromHours(24);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Bill Generation Cleanup Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Only run cleanup at 2 AM UTC
                if (DateTime.UtcNow.Hour == 2)
                {
                    await PerformCleanupAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during bill generation cleanup");
            }

            try
            {
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Bill Generation Cleanup Service stopped");
    }

    private async Task PerformCleanupAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<Society_Management.Data.SocietyManagementDbContext>();

        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-30); // Keep events for 30 days
            
            var expiredEvents = context.BillGenerationEvents
                .Where(e => e.IsProcessed && e.ProcessedAt < cutoffDate);

            var deletedCount = expiredEvents.Count();
            context.BillGenerationEvents.RemoveRange(expiredEvents);
            
            await context.SaveChangesAsync();

            if (deletedCount > 0)
            {
                _logger.LogInformation("Cleaned up {Count} processed bill generation events older than {Days} days", 
                    deletedCount, 30);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during bill generation cleanup");
        }
    }
}