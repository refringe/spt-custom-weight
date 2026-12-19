using CustomWeight.Models;
using CustomWeight.Services;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Web;

namespace CustomWeight;

public record ModMetadata : IModMetadata, IModBlazorMetadata
{
    public string ModGuid { get; init; } = "com.refringe.customweight";
    public string Name { get; init; } = "CustomWeight";
    public string Author { get; init; } = "Refringe";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("2.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.0");
    public bool HasPrepatcher { get; init; }

    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; } = "https://github.com/refringe/spt-custom-weight";
    public string License { get; init; } = "MIT";

    public string? WWWRootUrl { get; init; }
    public string? HomePage { get; init; } = "/custom-weight";
    public string? HomePageDescription { get; init; } = "Configure item weights.";
}

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.SaveCallbacks - 1)]
public class CustomWeightPlugin(
    ISptLogger<CustomWeightPlugin> logger,
    TemplateTable templateTable,
    ItemHelper itemHelper,
    ConfigService configService,
    HttpServerHelper httpServerHelper
) : IOnLoad
{
    private const string ItemType = "Item";
    private const string NodeType = "Node";
    private const int PercentDivisor = 100;
    private const int WeightDecimals = 3;

    private readonly Dictionary<MongoId, double?> _originalWeights = [];

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        ApplyConfig();

        var backendUrl = httpServerHelper.GetBackendUrl().Replace("://0.0.0.0", "://127.0.0.1");
        logger.Info($"[CustomWeight] Web config: {backendUrl}/custom-weight");

        return Task.CompletedTask;
    }

    /// <summary>Restores the original item weights, then applies the current in-memory config.</summary>
    public void ApplyConfig()
    {
        RestoreOriginalWeights();

        var config = configService.Config;
        if (!config.General.Enabled)
        {
            logger.Warning("[CustomWeight] Mod is disabled in the configuration file.");
            return;
        }

        var blacklist = config.Blacklist.ToHashSet();
        var itemWeights = config
            .Items.ToLookup(item => item.Id)
            .ToDictionary(group => group.Key, group => group.Last());
        var categoryPercents = config
            .Categories.ToLookup(category => category.Id)
            .ToDictionary(group => group.Key, group => group.Last().Percent);

        foreach (var (id, item) in templateTable.Items)
        {
            if (item.Type != ItemType || item.Properties?.Weight is not { } originalWeight)
            {
                continue;
            }

            if (blacklist.Contains(id.ToString()))
            {
                continue;
            }

            var newWeight = ResolveWeight(item, originalWeight, config, itemWeights, categoryPercents);
            if (newWeight == originalWeight)
            {
                continue;
            }

            _originalWeights[id] = originalWeight;
            item.Properties.Weight = newWeight;

            if (config.General.Debug)
            {
                logger.Info($"[CustomWeight] {item.Name} weight changed from {originalWeight} to {newWeight} kg.");
            }
        }

        logger.Success($"[CustomWeight] Adjusted the weight of {_originalWeights.Count} items.");
    }

    /// <summary>Lists every item that has a weight, labelled with its localised name.</summary>
    public List<CatalogEntry> GetItemCatalog()
    {
        return templateTable
            .Items.Values.Where(item => item.Type == ItemType && item.Properties?.Weight is not null)
            .Select(item => new CatalogEntry(item.Id.ToString(), GetItemLabel(item)))
            .OrderBy(entry => entry.Label)
            .ToList();
    }

    /// <summary>Lists every parent category in the item tree.</summary>
    public List<CatalogEntry> GetCategoryCatalog()
    {
        return templateTable
            .Items.Values.Where(item => item.Type == NodeType)
            .Select(item => new CatalogEntry(item.Id.ToString(), item.Name ?? item.Id.ToString()))
            .OrderBy(entry => entry.Label)
            .ToList();
    }

    private string GetItemLabel(TemplateItem item)
    {
        var name = itemHelper.GetItemName(item.Id);
        return string.IsNullOrWhiteSpace(name) ? item.Name ?? item.Id.ToString() : name;
    }

    private void RestoreOriginalWeights()
    {
        foreach (var (id, weight) in _originalWeights)
        {
            if (templateTable.Items.TryGetValue(id, out var item) && item.Properties is not null)
            {
                item.Properties.Weight = weight;
            }
        }

        _originalWeights.Clear();
    }

    private double ResolveWeight(
        TemplateItem item,
        double originalWeight,
        ModConfig config,
        Dictionary<string, ItemWeight> itemWeights,
        Dictionary<string, double> categoryPercents
    )
    {
        if (itemWeights.TryGetValue(item.Id.ToString(), out var itemWeight))
        {
            return itemWeight.Weight;
        }

        if (FindCategoryPercent(item, categoryPercents) is { } categoryPercent)
        {
            return ScaleWeight(originalWeight, categoryPercent);
        }

        return config.AllItems.Enabled ? ScaleWeight(originalWeight, config.AllItems.Percent) : originalWeight;
    }

    /// <summary>Returns the percentage of the nearest configured ancestor category, if any.</summary>
    private double? FindCategoryPercent(TemplateItem item, Dictionary<string, double> categoryPercents)
    {
        if (categoryPercents.Count == 0)
        {
            return null;
        }

        var visited = new HashSet<MongoId>();
        var parentId = item.Parent;

        while (visited.Add(parentId) && templateTable.Items.TryGetValue(parentId, out var parent))
        {
            if (categoryPercents.TryGetValue(parentId.ToString(), out var percent))
            {
                return percent;
            }

            parentId = parent.Parent;
        }

        return null;
    }

    private static double ScaleWeight(double weight, double percent)
    {
        return Math.Round(weight * percent / PercentDivisor, WeightDecimals);
    }
}
