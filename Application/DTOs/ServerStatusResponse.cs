using ServerManager.Domain.Enums;

namespace ServerManager.Application.DTOs;

public class ServerStatusResponse
{
    public Guid Id { get; set; }
    public ServerStatus Status { get; set; }
    public bool IsReady { get; set; }
    public DateTime? ReadyAt { get; set; }
    public string? Message { get; set; }
}