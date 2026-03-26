using ServerManager.Application.DTOs;

namespace ServerManager.Application.Services;

public interface IServerService
{
    Task<ServerResponse> AddServerAsync(CreateServerRequest request, CancellationToken cancellationToken = default);
    Task<List<ServerResponse>> SearchAvailableServersAsync(SearchServersRequest request, CancellationToken cancellationToken = default);
    Task<ServerResponse?> RentServerAsync(Guid serverId, CancellationToken cancellationToken = default);
    Task ReleaseServerAsync(Guid serverId, CancellationToken cancellationToken = default);
    Task<ServerStatusResponse?> GetServerStatusAsync(Guid serverId, CancellationToken cancellationToken = default);
}