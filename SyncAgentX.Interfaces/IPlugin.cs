using System.Text.Json;

namespace SyncAgentX.Interfaces;

public interface IPlugin
{
    string Name { get; }
    Task<object?> ExecuteAsync(JsonElement body, IContext context);
}
