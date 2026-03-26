using ServerManager.Domain.Enums;

namespace ServerManager.Domain.Entities;

public class Server
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OS { get; set; } = string.Empty;
    public int MemoryGb { get; set; }
    public int DiskGb { get; set; }
    public int CpuCores { get; set; }
    public ServerStatus Status { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? RentedUntil { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Для optimistic concurrency
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}