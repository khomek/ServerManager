using ServerManager.Domain.Enums;

namespace ServerManager.Application.DTOs;

public class ServerResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OS { get; set; } = string.Empty;
    public int MemoryGb { get; set; }
    public int DiskGb { get; set; }
    public int CpuCores { get; set; }
    public ServerStatus Status { get; set; }
    public DateTime? RentedUntil { get; set; }
}