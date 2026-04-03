using Society_Management.Services;

namespace Society_Management.BackgroundServices;

public class RoleSeedingService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RoleSeedingService> _logger;

    public RoleSeedingService(IServiceProvider serviceProvider, ILogger<RoleSeedingService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting role seeding service");

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var roleService = scope.ServiceProvider.GetRequiredService<IRoleService>();
            
            await roleService.SeedDefaultRolesAsync();
            
            _logger.LogInformation("Role seeding completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during role seeding");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Role seeding service stopped");
        return Task.CompletedTask;
    }
}