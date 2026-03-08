using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SyncAgentX.Interfaces;

namespace SyncAgentX.Core;

public class PluginLoadContext : AssemblyLoadContext
{
    private readonly Dictionary<string, Assembly> _loadedAssemblies = new();

    public PluginLoadContext() : base("PluginContext", isCollectible: true) { }

    public void LoadPlugin(string pluginPath)
    {
        var pluginDir = Path.GetDirectoryName(pluginPath)!;
        var files = Directory.GetFiles(pluginDir, "*.dll");
        
        foreach (var file in files)
        {
            try
            {
                var assembly = LoadFromAssemblyPath(file);
                _loadedAssemblies[assembly.GetName().Name ?? file] = assembly;
            }
            catch { }
        }
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        return _loadedAssemblies.GetValueOrDefault(assemblyName.Name) ?? base.Load(assemblyName);
    }
}

public class LoadedPlugin : IDisposable
{
    public string Name { get; }
    public IPlugin Instance { get; }
    public PluginLoadContext Context { get; }

    public LoadedPlugin(string name, IPlugin instance, PluginLoadContext context)
    {
        Name = name;
        Instance = instance;
        Context = context;
    }

    public void Dispose()
    {
        Context.Unload();
    }
}

public class PluginManager
{
    private readonly Dictionary<string, LoadedPlugin> _plugins = new();
    private readonly ILogger<PluginManager>? _logger;

    public PluginManager(ILogger<PluginManager>? logger = null)
    {
        _logger = logger;
    }

    public async Task LoadPluginsAsync(string pluginsPath)
    {
        if (!Directory.Exists(pluginsPath))
        {
            Directory.CreateDirectory(pluginsPath);
            return;
        }

        var zipFiles = Directory.GetFiles(pluginsPath, "*.zip");
        
        foreach (var zipPath in zipFiles)
        {
            try
            {
                await LoadPluginFromZipAsync(zipPath, pluginsPath);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to load plugin from {Path}", zipPath);
            }
        }
    }

    private async Task LoadPluginFromZipAsync(string zipPath, string pluginsPath)
    {
        var pluginName = Path.GetFileNameWithoutExtension(zipPath);
        var extractPath = Path.Combine(pluginsPath, pluginName);

        if (Directory.Exists(extractPath))
            Directory.Delete(extractPath, recursive: true);

        ZipFile.ExtractToDirectory(zipPath, extractPath);

        var dllFiles = Directory.GetFiles(extractPath, "*.dll");
        var context = new PluginLoadContext();

        foreach (var dll in dllFiles)
        {
            try
            {
                var assembly = context.LoadFromAssemblyPath(dll);
                var pluginType = assembly.GetTypes()
                    .FirstOrDefault(t => typeof(IPlugin).IsAssignableFrom(t) && !t.IsInterface);

                if (pluginType != null)
                {
                    var plugin = (IPlugin)Activator.CreateInstance(pluginType)!;
                    var actualName = plugin.Name ?? pluginName;
                    
                    _plugins[actualName] = new LoadedPlugin(actualName, plugin, context);
                    _logger?.LogInformation("Loaded plugin: {Name}", actualName);
                    return;
                }
            }
            catch { }
        }

        context.Unload();
    }

    public IPlugin? GetPlugin(string name)
    {
        return _plugins.GetValueOrDefault(name)?.Instance;
    }

    public IReadOnlyDictionary<string, IPlugin> GetAllPlugins()
    {
        return _plugins.ToDictionary(p => p.Key, p => p.Value.Instance);
    }

    public void Dispose()
    {
        foreach (var plugin in _plugins.Values)
        {
            plugin.Dispose();
        }
        _plugins.Clear();
    }
}
