using Microsoft.AspNetCore.Mvc;
using ServerManager.Application.DTOs;
using ServerManager.Application.Services;

namespace ServerManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ServersController : ControllerBase
{
    private readonly IServerService _serverService;
    private readonly ILogger<ServersController> _logger;

    public ServersController(IServerService serverService, ILogger<ServersController> logger)
    {
        _serverService = serverService;
        _logger = logger;
    }

    /// <summary>
    /// Добавить новый сервер в пул
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ServerResponse>> AddServer([FromBody] CreateServerRequest request)
    {
        try
        {
            var server = await _serverService.AddServerAsync(request);
            return CreatedAtAction(nameof(GetServerStatus), new { id = server.Id }, server);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding server");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Поиск свободных серверов по параметрам
    /// </summary>
    [HttpGet("free")]
    public async Task<ActionResult<List<ServerResponse>>> SearchFreeServers([FromQuery] SearchServersRequest request)
    {
        try
        {
            var servers = await _serverService.SearchAvailableServersAsync(request);
            return Ok(servers);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching free servers");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Взять сервер в аренду
    /// </summary>
    [HttpPost("{id}/rent")]
    public async Task<ActionResult<ServerResponse>> RentServer(Guid id)
    {
        try
        {
            var server = await _serverService.RentServerAsync(id);
            if (server == null)
                return NotFound($"Server with id {id} not found");

            return Ok(server);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation during rent: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error renting server {ServerId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Освободить сервер
    /// </summary>
    [HttpPost("{id}/release")]
    public async Task<IActionResult> ReleaseServer(Guid id)
    {
        try
        {
            await _serverService.ReleaseServerAsync(id);
            return Ok(new { message = "Server released successfully" });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation during release: {Message}", ex.Message);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error releasing server {ServerId}", id);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Узнать статус сервера (готов ли к выдаче)
    /// </summary>
    [HttpGet("{id}/status")]
    public async Task<ActionResult<ServerStatusResponse>> GetServerStatus(Guid id)
    {
        try
        {
            var status = await _serverService.GetServerStatusAsync(id);
            if (status == null)
                return NotFound($"Server with id {id} not found");

            return Ok(status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting server status {ServerId}", id);
            return StatusCode(500, "Internal server error");
        }
    }
}