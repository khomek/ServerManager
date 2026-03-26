using Microsoft.Extensions.Logging;
using ServerManager.Application.DTOs;
using ServerManager.Application.Services;
using ServerManager.Domain.Entities;
using ServerManager.Domain.Enums;
using ServerManager.Infrastructure.Repositories;

namespace ServerManager.Application.Services;

public class ServerService : IServerService
{
    private readonly IServerRepository _repository;
    private readonly ILogger<ServerService> _logger;

    public ServerService(IServerRepository repository, ILogger<ServerService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<ServerResponse> AddServerAsync(CreateServerRequest request, CancellationToken cancellationToken = default)
    {
        var server = new Server
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            OS = request.OS,
            MemoryGb = request.MemoryGb,
            DiskGb = request.DiskGb,
            CpuCores = request.CpuCores,
            Status = ServerStatus.Available,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(server, cancellationToken);

        _logger.LogInformation("Server added: {ServerId} - {ServerName} ({OS})",
            server.Id, server.Name, server.OS);

        return MapToResponse(server);
    }

    public async Task<List<ServerResponse>> SearchAvailableServersAsync(SearchServersRequest request, CancellationToken cancellationToken = default)
    {
        var servers = await _repository.FindAvailableAsync(
            request.OS,
            request.MinMemoryGb,
            request.MinDiskGb,
            request.MinCpuCores,
            cancellationToken);

        _logger.LogDebug("Found {Count} available servers matching criteria", servers.Count);

        return servers.Select(MapToResponse).ToList();
    }

    public async Task<ServerResponse?> RentServerAsync(Guid serverId, CancellationToken cancellationToken = default)
    {
        // Используем блокировку на уровне строки для конкурентного доступа
        var server = await _repository.GetByIdWithLockAsync(serverId, cancellationToken);

        if (server == null)
        {
            _logger.LogWarning("Attempted to rent non-existent server: {ServerId}", serverId);
            return null;
        }

        // Проверяем статус
        if (server.Status == ServerStatus.Rented)
        {
            _logger.LogWarning("Server {ServerId} is already rented until {RentedUntil}",
                serverId, server.RentedUntil);
            throw new InvalidOperationException($"Server {serverId} is already rented");
        }

        if (server.Status == ServerStatus.Starting)
        {
            var remainingMinutes = 5 - (DateTime.UtcNow - server.StartedAt!.Value).TotalMinutes;
            _logger.LogInformation("Server {ServerId} is starting, ready in {RemainingMinutes:F1} minutes",
                serverId, remainingMinutes);
            throw new InvalidOperationException($"Server is starting, ready in approximately {remainingMinutes:F0} minutes");
        }

        // Арендуем сервер
        server.Status = ServerStatus.Rented;
        server.RentedUntil = DateTime.UtcNow.AddMinutes(20);
        server.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(server, cancellationToken);

        _logger.LogInformation("Server {ServerId} rented until {RentedUntil}",
            server.Id, server.RentedUntil);

        return MapToResponse(server);
    }

    public async Task ReleaseServerAsync(Guid serverId, CancellationToken cancellationToken = default)
    {
        var server = await _repository.GetByIdAsync(serverId, cancellationToken);

        if (server == null)
        {
            _logger.LogWarning("Attempted to release non-existent server: {ServerId}", serverId);
            throw new InvalidOperationException($"Server {serverId} not found");
        }

        if (server.Status != ServerStatus.Rented)
        {
            _logger.LogWarning("Attempted to release server {ServerId} with status {Status}",
                serverId, server.Status);
            throw new InvalidOperationException($"Server {serverId} is not rented (current status: {server.Status})");
        }

        server.Status = ServerStatus.Available;
        server.RentedUntil = null;
        server.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(server, cancellationToken);

        _logger.LogInformation("Server {ServerId} released", server.Id);
    }

    public async Task<ServerStatusResponse?> GetServerStatusAsync(Guid serverId, CancellationToken cancellationToken = default)
    {
        var server = await _repository.GetByIdAsync(serverId, cancellationToken);

        if (server == null)
        {
            return null;
        }

        var response = new ServerStatusResponse
        {
            Id = server.Id,
            Status = server.Status,
            IsReady = server.Status == ServerStatus.Available || server.Status == ServerStatus.Rented
        };

        switch (server.Status)
        {
            case ServerStatus.Starting:
                var remainingSeconds = Math.Max(0, 300 - (DateTime.UtcNow - server.StartedAt!.Value).TotalSeconds);
                response.ReadyAt = DateTime.UtcNow.AddSeconds(remainingSeconds);
                response.Message = $"Server is starting, ready in {remainingSeconds:F0} seconds";
                break;

            case ServerStatus.Rented:
                response.Message = $"Server is rented until {server.RentedUntil:HH:mm:ss}";
                break;

            case ServerStatus.Available:
                response.Message = "Server is available for rent";
                break;
        }

        return response;
    }

    private static ServerResponse MapToResponse(Server server)
    {
        return new ServerResponse
        {
            Id = server.Id,
            Name = server.Name,
            OS = server.OS,
            MemoryGb = server.MemoryGb,
            DiskGb = server.DiskGb,
            CpuCores = server.CpuCores,
            Status = server.Status,
            RentedUntil = server.RentedUntil
        };
    }
}