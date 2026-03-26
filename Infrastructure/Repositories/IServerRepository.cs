using ServerManager.Domain.Entities;

namespace ServerManager.Infrastructure.Repositories;

public interface IServerRepository
{
    Task<Server?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Server?> GetByIdWithLockAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Server>> FindAvailableAsync(string? os, int? minMemory, int? minDisk, int? minCpu, CancellationToken cancellationToken = default);
    Task AddAsync(Server server, CancellationToken cancellationToken = default);
    Task UpdateAsync(Server server, CancellationToken cancellationToken = default);
    Task<List<Server>> GetExpiredRentedServersAsync(CancellationToken cancellationToken = default);
    Task<List<Server>> GetServersReadyToStartAsync(CancellationToken cancellationToken = default);
}