using System.Reflection;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers.Server;

namespace TarCoinRewards.Server;

public record RewardConfig
{
    [JsonPropertyName("achievements")]
    public Dictionary<string, int> Achievements { get; set; } =
        new Dictionary<string, int>
        {
            { "Common", 200 },
            { "Rare", 500 },
            { "Legendary", 1000 },
        };

    [JsonPropertyName("achievementOverrides")]
    public Dictionary<string, int> AchievementOverrides { get; set; } = new Dictionary<string, int>();

    [JsonPropertyName("tasks")]
    public Dictionary<string, int> Tasks { get; set; } =
        new Dictionary<string, int>
        {
            { "common", 200 },
            { "rare", 500 },
            { "legendary", 1000 },
            { "epic", 2000 },
            { "ultimate", 5000 },
        };

    [JsonPropertyName("bossesCarryTarCoin")]
    public bool BossesCarryTarCoin { get; set; } = true;

    [JsonPropertyName("guardChancePercent")]
    public int GuardChancePercent { get; set; } = 10;

    [JsonPropertyName("safeChancePercent")]
    public int SafeChancePercent { get; set; } = 15;

    [JsonPropertyName("foundTarCoinValue")]
    public int FoundTarCoinValue { get; set; } = 50;

    [JsonPropertyName("surviveRaid")]
    public int SurviveRaid { get; set; } = 10;

    [JsonPropertyName("firstRaidOfDay")]
    public int FirstRaidOfDay { get; set; } = 50;

    [JsonPropertyName("survivalStreaks")]
    public Dictionary<int, int> SurvivalStreaks { get; set; } =
        new Dictionary<int, int>
        {
            { 3, 25 },
            { 5, 50 },
            { 10, 150 },
        };

    [JsonPropertyName("pmcKill")]
    public int PmcKill { get; set; } = 3;

    [JsonPropertyName("pmcKillLimit")]
    public int PmcKillLimit { get; set; } = 30;

    [JsonPropertyName("bossKill")]
    public int BossKill { get; set; } = 50;

    [JsonPropertyName("longShot")]
    public int LongShot { get; set; } = 15;

    [JsonPropertyName("longShotLimit")]
    public int LongShotLimit { get; set; } = 45;

    [JsonPropertyName("longShotMeters")]
    public int LongShotMeters { get; set; } = 200;

    [JsonPropertyName("carOrCoopExtract")]
    public int CarOrCoopExtract { get; set; } = 15;

    [JsonPropertyName("dailyTask")]
    public int DailyTask { get; set; } = 25;

    [JsonPropertyName("weeklyTask")]
    public int WeeklyTask { get; set; } = 100;

    [JsonPropertyName("everyTenLevels")]
    public int EveryTenLevels { get; set; } = 100;

    [JsonPropertyName("maxTraderLoyalty")]
    public int MaxTraderLoyalty { get; set; } = 200;
}

[Injectable(InjectionType.Singleton)]
public class RewardSettings(ModHelper modHelper, ISptLogger<RewardSettings> logger)
{
    private readonly object _loadLock = new object();
    private RewardConfig? _config;

    public string ModFolder { get; } = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());

    public RewardConfig Config
    {
        get
        {
            lock (_loadLock)
            {
                if (_config == null)
                {
                    _config = Load();
                }
                return _config;
            }
        }
    }

    private RewardConfig Load()
    {
        RewardConfig? loaded = null;
        try
        {
            loaded = modHelper.GetJsonDataFromFile<RewardConfig>(ModFolder, "config.json");
        }
        catch (Exception error)
        {
            logger.Error("[TarCoinRewards] config.json unreadable, using defaults: " + error.Message);
        }

        RewardConfig config = loaded ?? new RewardConfig();
        config.Achievements ??= new Dictionary<string, int>();
        config.AchievementOverrides ??= new Dictionary<string, int>();
        config.Tasks ??= new Dictionary<string, int>();
        config.SurvivalStreaks ??= new Dictionary<int, int>();
        config.FoundTarCoinValue = Math.Max(1, config.FoundTarCoinValue);
        return config;
    }
}
