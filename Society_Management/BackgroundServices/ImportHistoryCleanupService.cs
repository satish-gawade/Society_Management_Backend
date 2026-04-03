using Society_Management.Services;

namespace Society_Management.BackgroundServices;

public class ImportHistoryCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ImportHistoryCleanupService> _logger;
    private readonly TimeSpan _period = TimeSpan.FromHours(24); // Run daily

    public ImportHistoryCleanupService(
        IServiceProvider serviceProvider, 
        ILogger<ImportHistoryCleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Import History Cleanup Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOldImportHistoryAsync();
                await Task.Delay(_period, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Import History Cleanup Service was cancelled");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in Import History Cleanup Service");
                
                // Wait 5 minutes before retrying on error
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }

    private async Task CleanupOldImportHistoryAsync()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var importHistoryService = scope.ServiceProvider.GetRequiredService<IImportHistoryService>();
            
            _logger.LogDebug("Starting import history cleanup");
            
            // Clean up records older than 90 days
            await importHistoryService.CleanupOldImportHistoryAsync(90);
            
            _logger.LogDebug("Import history cleanup completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during import history cleanup");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Import History Cleanup Service is stopping");
        await base.StopAsync(cancellationToken);
    }
}