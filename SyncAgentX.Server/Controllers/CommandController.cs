using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SyncAgentX.Interfaces;
using SyncAgentX.Server.Hubs;

namespace SyncAgentX.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CommandController : ControllerBase
{
    private readonly IHubContext<AgentHub> _hubContext;
    private readonly ILogger<CommandController> _logger;

    public CommandController(IHubContext<AgentHub> hubContext, ILogger<CommandController> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> ExecuteCommand([FromBody] Command command)
    {
        _logger.LogInformation("Received command for plugin: {Plugin}, client: {Client}", 
            command.Plugin, command.Client);

        if (!AgentHub.TryGetClientConnectionId(command.Client, out var connectionId))
        {
            _logger.LogWarning("Client not found: {Client}", command.Client);
            return NotFound(new CommandResult 
            { 
                Success = false, 
                Error = $"Client '{command.Client}' not found" 
            });
        }

        var result = await _hubContext.Clients.Client(connectionId)
            .InvokeAsync<CommandResult>("ExecuteCommandWithResult", command, CancellationToken.None);

        return Ok(result);
    }

    [HttpPost("notify")]
    public async Task<IActionResult> NotifyCommand([FromBody] Command command)
    {
        if (!AgentHub.TryGetClientConnectionId(command.Client, out var connectionId))
        {
            return NotFound(new CommandResult 
            { 
                Success = false, 
                Error = $"Client '{command.Client}' not found" 
            });
        }

        await _hubContext.Clients.Client(connectionId).SendAsync("ExecuteCommand", command);
        
        return Ok(new CommandResult { Success = true });
    }
}
