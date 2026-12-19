using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;

namespace TarCoinRewards.Server;

public class ProgressData
{
    [JsonPropertyName("lastRaid")]
    public string LastRaid { get; set; } = "";

    [JsonPropertyName("lastSurvivedDay")]
    public string LastSurvivedDay { get; set; } = "";

    [JsonPropertyName("streak")]
    public int Streak { get; set; }

    [JsonPropertyName("level")]
    public int? Level { get; set; }

    [JsonPropertyName("traders")]
    public Dictionary<string, bool> Traders { get; set; } = new Dictionary<string, bool>();
}

[Injectable(InjectionType.Singleton)]
public class RewardProgress(RewardSettings settings, ISptLogger<RewardProgress> logger)
{
    private static readonly JsonSerializerOptions Indented = new JsonSerializerOptions { WriteIndented = true };

    public object Lock { get; } = new object();

    public ProgressData? Load(string profileId)
    {
        string path = PathFor(profileId);
        if (!File.Exists(path))
        {
            return new ProgressData();
        }

        try
        {
            return JsonSerializer.Deserialize<ProgressData>(File.ReadAllText(path)) ?? new ProgressData();
        }
        catch (Exception error)
        {
            logger.Error("[TarCoinRewards] " + path + " unreadable, raid and milestone rewards are paused: " + error.Message);
            return null;
        }
    }

    public void Save(string profileId, ProgressData data)
    {
        string path = PathFor(profileId);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(data, Indented));
        File.Move(temporary, path, true);
    }

    private string PathFor(string profileId)
    {
        return System.IO.Path.Combine(settings.ModFolder, "data", profileId + ".json");
    }
}
