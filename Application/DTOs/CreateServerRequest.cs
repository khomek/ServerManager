namespace ServerManager.Application.DTOs;

public class CreateServerRequest
{
    public string Name { get; set; } = string.Empty;
    public string OS { get; set; } = string.Empty;
    public int MemoryGb { get; set; }
    public int DiskGb { get; set; }
    public int CpuCores { get; set; }
}
