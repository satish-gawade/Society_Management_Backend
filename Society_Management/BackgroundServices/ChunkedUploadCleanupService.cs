using Society_Management.Services;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Background service to cleanup expired chunked uploads
/// </summary>
public class ChunkedUploadCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ChunkedUploadCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(1);

    public ChunkedUploadCleanupService(
        IServiceProvider serviceProvider,
        ILogger<ChunkedUploadCleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Chunked Upload Cleanup Service starting");

        // Wait before first run
        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredUploadsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during chunked upload cleanup");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }

        _logger.LogInformation("Chunked Upload Cleanup Service stopping");
    }

    private async Task CleanupExpiredUploadsAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var uploadService = scope.ServiceProvider.GetRequiredService<IChunkedUploadService>();

        var cleanedCount = await uploadService.CleanupExpiredUploadsAsync();

        if (cleanedCount > 0)
        {
            _logger.LogInformation("Cleaned up {Count} expired chunked uploads", cleanedCount);
        }
    }
}
