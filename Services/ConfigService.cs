using System.Reflection;
using CustomWeight.Models;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;

namespace CustomWeight.Services;

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.Preload + 1)]
public class ConfigService(ISptLogger<ConfigService> logger, ModHelper modHelper) : IOnLoad
{
    public ModConfig Config { get; private set; } = new();

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        ReloadFromDisk();
        return Task.CompletedTask;
    }

    /// <summary>Reloads the configuration from disk, keeping the current config if the file cannot be used.</summary>
    public void ReloadFromDisk()
    {
        try
        {
            var configPath = GetConfigPath();
            if (!File.Exists(configPath))
            {
                logger.Warning("[CustomWeight] No config.json found, using defaults.");
                Config = ModConfig.CreateDefault();
                return;
            }

            var config = ModConfig.FromJson(File.ReadAllText(configPath));
            var errors = config.Validate();
            if (errors.Count > 0)
            {
                logger.Error($"[CustomWeight] Invalid config: {string.Join("; ", errors)}.");
                return;
            }

            Config = config;
        }
        catch (Exception ex)
        {
            logger.Error($"[CustomWeight] Failed to load config: {ex.Message}");
        }
    }

    /// <summary>Saves the current in-memory config to disk.</summary>
    public async Task SaveAsync()
    {
        try
        {
            await File.WriteAllTextAsync(GetConfigPath(), Config.ToJson());
            logger.Success("[CustomWeight] Configuration saved via web UI.");
        }
        catch (Exception ex)
        {
            logger.Error($"[CustomWeight] Failed to save config: {ex.Message}");
            throw;
        }
    }

    private string GetConfigPath()
    {
        var modPath = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        return Path.Combine(modPath, "config.json");
    }
}
