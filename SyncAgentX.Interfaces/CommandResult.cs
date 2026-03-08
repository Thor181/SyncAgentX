namespace SyncAgentX.Interfaces;

public class CommandResult
{
    public bool Success { get; set; }
    public object? Data { get; set; }
    public string? Error { get; set; }
}
