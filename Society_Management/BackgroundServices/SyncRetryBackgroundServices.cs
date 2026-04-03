using Microsoft.Extensions.Options;
using Society_Management.Models.DTOs.Sync;
using Society_Management.Services;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Background service for processing sync retry queue
/// </summary>
public class SyncRetryProcessingService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SyncRetryProcessingService> _logger;
    private readonly SyncRetrySettings _settings;

    public SyncRetryProcessingService(
        IServiceProvider serviceProvider,
        ILogger<SyncRetryProcessingService> logger,
        IOptions<SyncRetrySettings> settings)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _settings = settings.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Sync Retry Processing Service starting");

        // Wait before first run
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingRetriesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in sync retry processing cycle");
            }

            await Task.Delay(TimeSpan.FromSeconds(_settings.RetryProcessingIntervalSeconds), stoppingToken);
        }

        _logger.LogInformation("Sync Retry Processing Service stopping");
    }

    private async Task ProcessPendingRetriesAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var retryService = scope.ServiceProvider.GetRequiredService<ISyncRetryService>();

        var processedCount = await retryService.ProcessPendingRetriesAsync(_settings.ProcessingBatchSize);

        if (processedCount > 0)
        {
            _logger.LogInformation("Processed {Count} retry items", processedCount);
        }
    }
}

/// <summary>
/// Background service for cleaning up old retry/dead-letter records
/// </summary>
public class SyncRetryCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SyncRetryCleanupService> _logger;
    private readonly SyncRetrySettings _settings;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(6);

    public SyncRetryCleanupService(
        IServiceProvider serviceProvider,
        ILogger<SyncRetryCleanupService> logger,
        IOptions<SyncRetrySettings> settings)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _settings = settings.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Sync Retry Cleanup Service starting");

        // Wait before first run
        await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOldRecordsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in sync retry cleanup cycle");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }

        _logger.LogInformation("Sync Retry Cleanup Service stopping");
    }

    private async Task CleanupOldRecordsAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var retryService = scope.ServiceProvider.GetRequiredService<ISyncRetryService>();

        var cleanedCount = await retryService.CleanupOldRecordsAsync(_settings.CleanupRetainDays);

        if (cleanedCount > 0)
        {
            _logger.LogInformation("Cleaned up {Count} old sync retry records", cleanedCount);
        }
    }
}
