using Society_Management.Services;

namespace Society_Management.BackgroundServices;

public class BillStatusUpdateBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<BillStatusUpdateBackgroundService> _logger;
    private readonly TimeSpan _processingInterval;

    public BillStatusUpdateBackgroundService(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<BillStatusUpdateBackgroundService> logger,
        IConfiguration configuration)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        
        // Default to run every 6 hours, configurable via appsettings
        var intervalHours = configuration.GetValue<int>("BillStatusUpdate:IntervalHours", 6);
        _processingInterval = TimeSpan.FromHours(intervalHours);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Bill Status Update Background Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBillStatusUpdates();
                
                // Wait for the next processing interval
                await Task.Delay(_processingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Bill Status Update Background Service is stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Bill Status Update Background Service");
                
                // Wait a shorter time before retrying on error
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }
    }

    private async Task ProcessBillStatusUpdates()
    {
        _logger.LogInformation("Starting automatic bill status updates");

        using var scope = _serviceScopeFactory.CreateScope();
        var billStatusService = scope.ServiceProvider.GetRequiredService<IBillStatusUpdateService>();

        try
        {
            var result = await billStatusService.ProcessAutomaticStatusUpdatesAsync();

            if (result.IsSuccess)
            {
                _logger.LogInformation(
                    "Bill status updates completed successfully. Processed: {Processed}, Updated: {Updated}",
                    result.TotalProcessed, result.BillsUpdated);
            }
            else
            {
                _logger.LogError("Bill status updates failed: {Error}", result.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during automatic bill status updates");
        }
    }

    public override Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Bill Status Update Background Service is stopping");
        return base.StopAsync(stoppingToken);
    }
}