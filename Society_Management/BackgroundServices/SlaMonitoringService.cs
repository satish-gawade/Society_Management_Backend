using Microsoft.Extensions.Options;
using Society_Management.Models.Configuration;
using Society_Management.Services;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Background service for SLA monitoring, breach detection, and auto-escalation
/// </summary>
public class SlaMonitoringService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SlaMonitoringService> _logger;
    private readonly SlaMonitoringSettings _settings;

    public SlaMonitoringService(
        IServiceProvider serviceProvider,
        ILogger<SlaMonitoringService> logger,
        IOptions<SlaMonitoringSettings>? settings = null)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _settings = settings?.Value ?? new SlaMonitoringSettings();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SLA Monitoring Service started. Interval: {Minutes} minutes",
            _settings.MonitoringIntervalMinutes);

        if (!_settings.IsEnabled)
        {
            _logger.LogInformation("SLA Monitoring is disabled in settings. Service will not process.");
            return;
        }

        // Initial delay to let application start
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessSlaMonitoringAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SLA Monitoring Service");
            }

            // Wait for next interval
            await Task.Delay(TimeSpan.FromMinutes(_settings.MonitoringIntervalMinutes), stoppingToken);
        }
    }

    private async Task ProcessSlaMonitoringAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var slaService = scope.ServiceProvider.GetRequiredService<ISlaService>();

        _logger.LogInformation("Starting SLA monitoring cycle");

        try
        {
            // Step 1: Monitor SLA status and create breach events
            var monitoredCount = await slaService.ProcessSlaMonitoringAsync();
            _logger.LogInformation("SLA monitoring: {Count} complaints processed", monitoredCount);

            // Step 2: Process auto-escalations
            if (_settings.AutoEscalationEnabled)
            {
                var escalatedCount = await slaService.ProcessSlaEscalationsAsync();
                _logger.LogInformation("SLA escalations: {Count} complaints escalated", escalatedCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during SLA monitoring cycle");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("SLA Monitoring Service is stopping");
        await base.StopAsync(cancellationToken);
    }
}

/// <summary>
/// Configuration settings for SLA monitoring service
/// </summary>
public class SlaMonitoringSettings
{
    /// <summary>
    /// Whether SLA monitoring is enabled
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Interval in minutes between monitoring runs
    /// </summary>
    public int MonitoringIntervalMinutes { get; set; } = 15;

    /// <summary>
    /// Whether auto-escalation is enabled
    /// </summary>
    public bool AutoEscalationEnabled { get; set; } = true;

    /// <summary>
    /// Batch size for processing
    /// </summary>
    public int BatchSize { get; set; } = 100;
}
