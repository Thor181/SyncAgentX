using Microsoft.AspNetCore.SignalR;
using SyncAgentX.Interfaces;

namespace SyncAgentX.Server.Hubs;

public class AgentHub : Hub
{
    private static readonly Dictionary<string, string> ConnectedClients = new();

    public async Task RegisterClient(string clientId)
    {
        ConnectedClients[clientId] = Context.ConnectionId;
        await Groups.AddToGroupAsync(Context.ConnectionId, clientId);
        Console.WriteLine($"Client registered: {clientId}");
    }

    public async Task SendResult(string clientId, CommandResult result)
    {
        if (ConnectedClients.TryGetValue(clientId, out var connectionId))
        {
            await Clients.Client(connectionId).SendAsync("CommandResult", result);
        }
    }

    public async Task SendStatus(string clientId, string status)
    {
        if (ConnectedClients.TryGetValue(clientId, out var connectionId))
        {
            await Clients.Client(connectionId).SendAsync("StatusUpdate", status);
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var clientToRemove = ConnectedClients.FirstOrDefault(x => x.Value == Context.ConnectionId).Key;
        if (clientToRemove != null)
        {
            ConnectedClients.Remove(clientToRemove);
            Console.WriteLine($"Client disconnected: {clientToRemove}");
        }
        await base.OnDisconnectedAsync(exception);
    }

    public static bool TryGetClientConnectionId(string clientId, out string? connectionId)
    {
        return ConnectedClients.TryGetValue(clientId, out connectionId);
    }
}
