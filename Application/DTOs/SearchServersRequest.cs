namespace ServerManager.Application.DTOs;

public class SearchServersRequest
{
    public string? OS { get; set; }
    public int? MinMemoryGb { get; set; }
    public int? MinDiskGb { get; set; }
    public int? MinCpuCores { get; set; }
}