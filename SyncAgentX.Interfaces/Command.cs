using System.Text.Json;

namespace SyncAgentX.Interfaces;

public class Command
{
    public string Plugin { get; set; } = string.Empty;
    public string Client { get; set; } = string.Empty;
    public JsonElement Body { get; set; }
}
