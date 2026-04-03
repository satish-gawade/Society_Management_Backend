using Society_Management.Services;

namespace Society_Management.BackgroundServices;

public class LateFeeCalculationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<LateFeeCalculationBackgroundService> _logger;
    private readonly TimeSpan _processingInterval;

    public LateFeeCalculationBackgroundService(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<LateFeeCalculationBackgroundService> logger,
        IConfiguration configuration)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        
        // Default to run daily at 2 AM, configurable via appsettings
        var intervalHours = configuration.GetValue<int>("LateFeeCalculation:IntervalHours", 24);
        _processingInterval = TimeSpan.FromHours(intervalHours);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Late Fee Calculation Background Service started");

        // Wait until the configured start time on first run
        await WaitUntilNextScheduledRun(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessLateFeeCalculation();
                
                // Wait for the next processing interval
                await Task.Delay(_processingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Late Fee Calculation Background Service is stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Late Fee Calculation Background Service");
                
                // Wait a shorter time before retrying on error
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }
    }

    private async Task ProcessLateFeeCalculation()
    {
        _logger.LogInformation("Starting scheduled late fee calculation");

        using var scope = _serviceScopeFactory.CreateScope();
        var lateFeeService = scope.ServiceProvider.GetRequiredService<ILateFeeCalculationService>();

        try
        {
            var result = await lateFeeService.ProcessDailyLateFeeCalculationAsync();

            if (result.IsSuccess)
            {
                _logger.LogInformation(
                    "Late fee calculation completed successfully. Processed: {Processed}, Updated: {Updated}, Total Fees: {TotalFees}",
                    result.TotalProcessed, result.BillsUpdated, result.TotalLateFees);
            }
            else
            {
                _logger.LogError("Late fee calculation failed: {Error}", result.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during scheduled late fee calculation");
        }
    }

    private async Task WaitUntilNextScheduledRun(CancellationToken stoppingToken)
    {
        var now = DateTime.Now;
        var scheduledTime = new TimeSpan(2, 0, 0); // 2:00 AM
        
        var nextRun = now.Date.Add(scheduledTime);
        
        // If it's already past 2 AM today, schedule for tomorrow
        if (now.TimeOfDay > scheduledTime)
        {
            nextRun = nextRun.AddDays(1);
        }

        var delay = nextRun - now;
        
        if (delay > TimeSpan.Zero)
        {
            _logger.LogInformation("Next late fee calculation scheduled for {NextRun}", nextRun);
            await Task.Delay(delay, stoppingToken);
        }
    }

    public override Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Late Fee Calculation Background Service is stopping");
        return base.StopAsync(stoppingToken);
    }
}