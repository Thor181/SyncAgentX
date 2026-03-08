using System.IO;
using System.Windows;
using SyncAgentX.Core;

namespace SyncAgentX.WindowsClient;

public partial class App : Application
{
    public static string ServerUrl { get; private set; } = "http://localhost:5000/hub";
    public static string ClientId { get; private set; } = Environment.MachineName;
    public static string PluginsPath { get; private set; } = "Plugins";
    public static PluginManager? PluginManager { get; private set; }
    public static AgentClient? AgentClient { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        LoadConfiguration();

        PluginManager = new PluginManager();
        _ = LoadPluginsAsync();

        AgentClient = new AgentClient(ServerUrl, ClientId, PluginManager);
        AgentClient.OnLog += message => 
        {
            Dispatcher.Invoke(() => 
            {
                if (MainWindow is MainWindow mw)
                {
                    mw.AppendLog(message);
                }
            });
        };
    }

    private void LoadConfiguration()
    {
        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
        if (File.Exists(configPath))
        {
            try
            {
                var config = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(
                    File.ReadAllText(configPath));
                
                if (config != null)
                {
                    if (config.TryGetValue("ServerUrl", out var url))
                        ServerUrl = url;
                    if (config.TryGetValue("ClientId", out var id))
                        ClientId = id;
                    if (config.TryGetValue("PluginsPath", out var path))
                        PluginsPath = path;
                }
            }
            catch { }
        }
    }

    private async Task LoadPluginsAsync()
    {
        var pluginsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, PluginsPath);
        if (PluginManager != null)
        {
            await PluginManager.LoadPluginsAsync(pluginsDir);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        PluginManager?.Dispose();
        base.OnExit(e);
    }
}
