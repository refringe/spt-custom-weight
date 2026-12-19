using System.Text.Json;

namespace CustomWeight.Models;

public class ModConfig
{
    public const double UnchangedPercent = 100;

    public GeneralSettings General { get; set; } = new();
    public AllItemsSettings AllItems { get; set; } = new();
    public List<CategoryWeight> Categories { get; set; } = [];
    public List<ItemWeight> Items { get; set; } = [];
    public List<string> Blacklist { get; set; } = [];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        IndentSize = 4,
    };

    public static ModConfig FromJson(string json)
    {
        return JsonSerializer.Deserialize<ModConfig>(json, JsonOptions) ?? CreateDefault();
    }

    public string ToJson()
    {
        return JsonSerializer.Serialize(this, JsonOptions);
    }

    public static ModConfig CreateDefault()
    {
        return new ModConfig();
    }

    /// <summary>Returns a description of every value that cannot be used.</summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (AllItems.Percent < 0)
        {
            errors.Add("allItems.percent must not be negative");
        }

        foreach (var (category, index) in Categories.Select((category, index) => (category, index)))
        {
            if (string.IsNullOrWhiteSpace(category.Id))
            {
                errors.Add($"categories[{index}].id must not be empty");
            }

            if (category.Percent < 0)
            {
                errors.Add($"categories[{index}].percent must not be negative");
            }
        }

        foreach (var (item, index) in Items.Select((item, index) => (item, index)))
        {
            if (string.IsNullOrWhiteSpace(item.Id))
            {
                errors.Add($"items[{index}].id must not be empty");
            }

            if (item.Weight < 0)
            {
                errors.Add($"items[{index}].weight must not be negative");
            }
        }

        if (Blacklist.Any(string.IsNullOrWhiteSpace))
        {
            errors.Add("blacklist must not contain empty IDs");
        }

        return errors;
    }
}

public class GeneralSettings
{
    public bool Enabled { get; set; } = true;
    public bool Debug { get; set; }
}

public class AllItemsSettings
{
    public bool Enabled { get; set; }
    public double Percent { get; set; } = ModConfig.UnchangedPercent;
}

public class CategoryWeight
{
    public string Id { get; set; } = string.Empty;
    public double Percent { get; set; } = ModConfig.UnchangedPercent;
}

public class ItemWeight
{
    public string Id { get; set; } = string.Empty;
    public double Weight { get; set; }
}
