using Microsoft.Extensions.Options;
using Society_Management.Models.Configuration;
using Society_Management.Services;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Background service for automatically closing resolved complaints after a configurable period.
/// Also sends reminders before auto-close.
/// </summary>
public class ComplaintAutoCloseService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ComplaintAutoCloseService> _logger;
    private readonly ComplaintSettings _settings;

    public ComplaintAutoCloseService(
        IServiceProvider serviceProvider,
        ILogger<ComplaintAutoCloseService> logger,
        IOptions<ComplaintSettings>? settings = null)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _settings = settings?.Value ?? new ComplaintSettings();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Complaint Auto-Close Service started. Interval: {Hours} hours, Auto-close after: {Days} days",
            _settings.AutoCloseJobIntervalHours, _settings.AutoCloseDaysAfterResolution);

        if (!_settings.AutoCloseEnabled)
        {
            _logger.LogInformation("Auto-close is disabled in settings. Service will not process complaints.");
            return;
        }

        // Initial delay to let application start
        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessAutoCloseAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Complaint Auto-Close Service");
            }

            // Wait for next interval
            await Task.Delay(TimeSpan.FromHours(_settings.AutoCloseJobIntervalHours), stoppingToken);
        }
    }

    private async Task ProcessAutoCloseAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var complaintService = scope.ServiceProvider.GetRequiredService<IComplaintService>();

        _logger.LogInformation("Starting auto-close processing cycle");

        try
        {
            // First, send reminders for complaints about to be auto-closed
            if (_settings.SendReminderBeforeAutoClose)
            {
                var reminderCount = await complaintService.SendAutoCloseRemindersAsync();
                _logger.LogInformation("Sent {Count} auto-close reminders", reminderCount);
            }

            // Then process auto-close for eligible complaints
            var closedCount = await complaintService.ProcessAutoCloseComplaintsAsync();
            _logger.LogInformation("Auto-closed {Count} complaints", closedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during auto-close processing");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Complaint Auto-Close Service is stopping");
        await base.StopAsync(cancellationToken);
    }
}
