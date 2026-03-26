using Microsoft.EntityFrameworkCore;
using ServerManager.Domain.Enums;
using ServerManager.Infrastructure.DbContext;
using ServerManager.Infrastructure.Repositories;

namespace ServerManager.API.BackgroundServices;

public class ServerMaintenanceService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ServerMaintenanceService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(30);

    public ServerMaintenanceService(IServiceProvider serviceProvider, ILogger<ServerMaintenanceService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Server Maintenance Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredRentalsAsync(stoppingToken);
                await ProcessStartingServersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in maintenance service");
            }

            await Task.Delay(_interval, stoppingToken);
        }

        _logger.LogInformation("Server Maintenance Service stopped");
    }

    private async Task ProcessExpiredRentalsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IServerRepository>();

        var expiredServers = await repository.GetExpiredRentedServersAsync(cancellationToken);

        foreach (var server in expiredServers)
        {
            server.Status = ServerStatus.Available;
            server.RentedUntil = null;
            server.UpdatedAt = DateTime.UtcNow;

            await repository.UpdateAsync(server, cancellationToken);
            _logger.LogInformation("Auto-released expired server: {ServerId}", server.Id);
        }

        if (expiredServers.Any())
        {
            _logger.LogDebug("Released {Count} expired servers", expiredServers.Count);
        }
    }

    private async Task ProcessStartingServersAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IServerRepository>();

        var readyServers = await repository.GetServersReadyToStartAsync(cancellationToken);

        foreach (var server in readyServers)
        {
            server.Status = ServerStatus.Available;
            server.UpdatedAt = DateTime.UtcNow;

            await repository.UpdateAsync(server, cancellationToken);
            _logger.LogInformation("Server {ServerId} finished starting and is now available", server.Id);
        }
    }
}