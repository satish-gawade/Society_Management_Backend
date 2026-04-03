using Society_Management.Services;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Background service for processing webhook retry queue and cleanup operations
/// </summary>
public class WebhookProcessingBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<WebhookProcessingBackgroundService> _logger;
    private readonly IConfiguration _configuration;

    // Configuration settings
    private readonly TimeSpan _retryProcessingInterval;
    private readonly TimeSpan _cleanupInterval;
    private readonly int _webhookRetentionDays;

    public WebhookProcessingBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<WebhookProcessingBackgroundService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;

        // Load configuration with defaults
        _retryProcessingInterval = TimeSpan.FromMinutes(
            _configuration.GetValue<int>("WebhookProcessing:RetryIntervalMinutes", 5));
        
        _cleanupInterval = TimeSpan.FromHours(
            _configuration.GetValue<int>("WebhookProcessing:CleanupIntervalHours", 24));
        
        _webhookRetentionDays = _configuration.GetValue<int>("WebhookProcessing:RetentionDays", 90);

        _logger.LogInformation("WebhookProcessingBackgroundService configured - RetryInterval: {RetryInterval}, CleanupInterval: {CleanupInterval}, RetentionDays: {RetentionDays}",
            _retryProcessingInterval, _cleanupInterval, _webhookRetentionDays);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WebhookProcessingBackgroundService started");

        var lastCleanup = DateTime.UtcNow.AddHours(-_cleanupInterval.TotalHours); // Force initial cleanup

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Process webhook retries
                await ProcessWebhookRetriesAsync();

                // Perform cleanup if interval has passed
                if (DateTime.UtcNow - lastCleanup >= _cleanupInterval)
                {
                    await PerformCleanupAsync();
                    lastCleanup = DateTime.UtcNow;
                }

                // Wait for next processing cycle
                await Task.Delay(_retryProcessingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("WebhookProcessingBackgroundService cancellation requested");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in WebhookProcessingBackgroundService execution cycle");
                
                // Wait a bit before retrying to avoid rapid failure loops
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }

        _logger.LogInformation("WebhookProcessingBackgroundService stopped");
    }

    private async Task ProcessWebhookRetriesAsync()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var webhookService = scope.ServiceProvider.GetRequiredService<IPaymentWebhookService>();

            _logger.LogDebug("Processing webhook retry queue");
            await webhookService.ProcessRetryQueueAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing webhook retry queue");
        }
    }

    private async Task PerformCleanupAsync()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var webhookService = scope.ServiceProvider.GetRequiredService<IPaymentWebhookService>();

            _logger.LogInformation("Starting webhook cleanup for logs older than {Days} days", _webhookRetentionDays);
            await webhookService.CleanupOldWebhookLogsAsync(_webhookRetentionDays);
            _logger.LogInformation("Webhook cleanup completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during webhook cleanup");
        }
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WebhookProcessingBackgroundService stopping...");
        await base.StopAsync(stoppingToken);
        _logger.LogInformation("WebhookProcessingBackgroundService stopped gracefully");
    }
}