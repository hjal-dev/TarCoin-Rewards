using System.Text.Json;
using System.Text.Json.Serialization;
using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace TarCoinRewards.Server;

public class TaskEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("tier")]
    public string Tier { get; set; } = "";
}

public class TaskFile
{
    [JsonPropertyName("tasks")]
    public List<TaskEntry> Tasks { get; set; } = new List<TaskEntry>();
}

[Injectable(InjectionType.Singleton)]
public class TaskRewards(StoreApi store, RewardSettings settings, ISptLogger<TaskRewards> logger)
{
    private readonly object _loadLock = new object();
    private Dictionary<string, int>? _rewards;

    public Dictionary<string, int> GetAll()
    {
        lock (_loadLock)
        {
            if (_rewards == null)
            {
                _rewards = Load();
            }
            return _rewards;
        }
    }

    public long Earned(PmcData pmc)
    {
        if (pmc.Quests == null)
        {
            return 0;
        }

        long total = 0;
        Dictionary<string, int> rewards = GetAll();
        HashSet<string> skipped = store.GetSkippedTasks(pmc);
        foreach (QuestStatus quest in pmc.Quests)
        {
            string id = quest.QId.ToString();
            if (quest.Status == QuestStatusEnum.Success && !skipped.Contains(id) && rewards.TryGetValue(id, out int tarCoins))
            {
                total += tarCoins;
            }
        }

        return total;
    }

    private Dictionary<string, int> Load()
    {
        Dictionary<string, int> rewards = new Dictionary<string, int>();
        foreach (TaskEntry entry in ReadFile().Tasks)
        {
            string id = (entry.Id ?? "").Trim();
            if (id.Length == 0)
            {
                continue;
            }

            if (rewards.ContainsKey(id))
            {
                logger.Warning("[TarCoinRewards] tasks.json lists " + id + " twice, the first line counts");
                continue;
            }

            string tier = (entry.Tier ?? "").Trim().ToLowerInvariant();
            if (!settings.Config.Tasks.TryGetValue(tier, out int tarCoins))
            {
                logger.Warning("[TarCoinRewards] task " + id + " (" + entry.Name + ") has an unknown tier '" + entry.Tier + "', skipped");
                continue;
            }

            if (tarCoins > 0)
            {
                rewards[id] = tarCoins;
            }
        }

        return rewards;
    }

    private TaskFile ReadFile()
    {
        string path = System.IO.Path.Combine(settings.ModFolder, "tasks.json");
        try
        {
            if (File.Exists(path))
            {
                return JsonSerializer.Deserialize<TaskFile>(File.ReadAllText(path)) ?? new TaskFile();
            }
            logger.Error("[TarCoinRewards] tasks.json is missing, no task pays TarCoins");
        }
        catch (Exception error)
        {
            logger.Error("[TarCoinRewards] tasks.json unreadable, no task pays TarCoins: " + error.Message);
        }

        return new TaskFile();
    }
}
