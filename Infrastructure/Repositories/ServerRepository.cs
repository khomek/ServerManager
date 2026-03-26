using Microsoft.EntityFrameworkCore;
using ServerManager.Infrastructure.DbContext;
using ServerManager.Infrastructure.Repositories;
using ServerManager.Domain.Entities;
using ServerManager.Domain.Enums;
using ServerManager.Infrastructure.DbContext;

namespace ServerManager.Infrastructure.Repositories;

public class ServerRepository : IServerRepository
{
    private readonly ApplicationDbContext _context;

    public ServerRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Server?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Servers
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<Server?> GetByIdWithLockAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Servers
            .FromSqlRaw("SELECT * FROM \"Servers\" WHERE \"Id\" = {0} FOR UPDATE", id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<Server>> FindAvailableAsync(string? os, int? minMemory, int? minDisk, int? minCpu, CancellationToken cancellationToken = default)
    {
        var query = _context.Servers
            .Where(s => s.Status == ServerStatus.Available);

        if (!string.IsNullOrWhiteSpace(os))
            query = query.Where(s => s.OS == os);

        if (minMemory.HasValue)
            query = query.Where(s => s.MemoryGb >= minMemory.Value);

        if (minDisk.HasValue)
            query = query.Where(s => s.DiskGb >= minDisk.Value);

        if (minCpu.HasValue)
            query = query.Where(s => s.CpuCores >= minCpu.Value);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Server server, CancellationToken cancellationToken = default)
    {
        await _context.Servers.AddAsync(server, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Server server, CancellationToken cancellationToken = default)
    {
        _context.Servers.Update(server);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Server>> GetExpiredRentedServersAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Servers
            .Where(s => s.Status == ServerStatus.Rented && s.RentedUntil <= DateTime.UtcNow)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Server>> GetServersReadyToStartAsync(CancellationToken cancellationToken = default)
    {
        var fiveMinutesAgo = DateTime.UtcNow.AddMinutes(-5);
        return await _context.Servers
            .Where(s => s.Status == ServerStatus.Starting && s.StartedAt <= fiveMinutesAgo)
            .ToListAsync(cancellationToken);
    }
}