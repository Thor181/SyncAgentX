using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using SyncAgentX.Core;
using SyncAgentX.Interfaces;

namespace SyncAgentX.WindowsClient;

public class AgentClient : IAsyncDisposable
{
    private HubConnection? _hubConnection;
    private readonly string _serverUrl;
    private readonly string _clientId;
    private readonly PluginManager _pluginManager;
    private readonly List<string> _logs = new();

    public event Action<string>? OnLog;
    public event Action<string>? OnStatusChanged;
    public event Action<CommandResult>? OnCommandResult;

    public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;
    public IReadOnlyList<string> Logs => _logs;

    public AgentClient(string serverUrl, string clientId, PluginManager pluginManager)
    {
        _serverUrl = serverUrl;
        _clientId = clientId;
        _pluginManager = pluginManager;
    }

    public async Task ConnectAsync()
    {
        _hubConnection = new HubConnectionBuilder()
            .WithUrl(_serverUrl)
            .WithAutomaticReconnect()
            .Build();

        _hubConnection.On<string>("StatusUpdate", status =>
        {
            AddLog($"Status: {status}");
            OnStatusChanged?.Invoke(status);
        });

        _hubConnection.On<Command>("ExecuteCommand", async command =>
        {
            await ExecuteCommandAsync(command);
        });

        _hubConnection.On<Command>("ExecuteCommandWithResult", async command =>
        {
            var result = await ExecuteCommandAsync(command);
            await _hubConnection.InvokeAsync("SendResult", _clientId, result);
        });

        _hubConnection.Reconnecting += error =>
        {
            AddLog($"Reconnecting: {error?.Message}");
            return Task.CompletedTask;
        };

        _hubConnection.Reconnected += connectionId =>
        {
            AddLog($"Reconnected: {connectionId}");
            return Task.CompletedTask;
        };

        _hubConnection.Closed += error =>
        {
            AddLog($"Connection closed: {error?.Message}");
            return Task.CompletedTask;
        };

        try
        {
            await _hubConnection.StartAsync();
            await _hubConnection.InvokeAsync("RegisterClient", _clientId);
            AddLog($"Connected to server as {_clientId}");
        }
        catch (Exception ex)
        {
            AddLog($"Connection failed: {ex.Message}");
            throw;
        }
    }

    private async Task<CommandResult> ExecuteCommandAsync(Command command)
    {
        AddLog($"Executing command for plugin: {command.Plugin}");

        var plugin = _pluginManager.GetPlugin(command.Plugin);
        if (plugin == null)
        {
            return new CommandResult 
            { 
                Success = false, 
                Error = $"Plugin '{command.Plugin}' not found" 
            };
        }

        try
        {
            var context = new ClientContext(_clientId, _hubConnection!);
            var result = await plugin.ExecuteAsync(command.Body, context);
            return new CommandResult { Success = true, Data = result };
        }
        catch (Exception ex)
        {
            AddLog($"Plugin execution error: {ex.Message}");
            return new CommandResult { Success = false, Error = ex.Message };
        }
    }

    private void AddLog(string message)
    {
        var logEntry = $"[{DateTime.Now:HH:mm:ss}] {message}";
        _logs.Add(logEntry);
        OnLog?.Invoke(logEntry);
    }

    public async Task SendStatusAsync(string status)
    {
        if (_hubConnection?.State == HubConnectionState.Connected)
        {
            await _hubConnection.InvokeAsync("SendStatus", _clientId, status);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.DisposeAsync();
        }
    }
}

public class ClientContext : IContext
{
    private readonly string _clientId;
    private readonly HubConnection _hubConnection;

    public ClientContext(string clientId, HubConnection hubConnection)
    {
        _clientId = clientId;
        _hubConnection = hubConnection;
    }

    public string ClientId => _clientId;

    public Task SendStatusAsync(string status)
    {
        return _hubConnection.InvokeAsync("SendStatus", _clientId, status);
    }

    public Task SendResultAsync(object result)
    {
        return _hubConnection.InvokeAsync("SendResult", _clientId, new CommandResult { Success = true, Data = result });
    }

    public Task<T?> RequestDataAsync<T>(string key)
    {
        throw new NotImplementedException("RequestDataAsync is not supported in client context");
    }
}
