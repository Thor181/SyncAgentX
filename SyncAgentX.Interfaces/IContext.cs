namespace SyncAgentX.Interfaces;

public interface IContext
{
    string ClientId { get; }
    Task SendStatusAsync(string status);
    Task SendResultAsync(object result);
    Task<T?> RequestDataAsync<T>(string key);
}
