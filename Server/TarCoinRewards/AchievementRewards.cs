using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace TarCoinRewards.Server;

[Injectable(InjectionType.Singleton)]
public class AchievementRewards(RewardSettings settings, TemplateTable templateTable)
{
    private const string DefaultRarity = "Common";

    public Dictionary<string, int> GetAll()
    {
        Dictionary<string, int> rewards = new Dictionary<string, int>();
        foreach (Achievement achievement in templateTable.Achievements)
        {
            rewards[achievement.Id.ToString()] = ValueOf(achievement);
        }

        return rewards;
    }

    public long Earned(PmcData pmc)
    {
        if (pmc.Achievements == null)
        {
            return 0;
        }

        long total = 0;
        Dictionary<string, int> rewards = GetAll();
        foreach (KeyValuePair<MongoId, long> unlocked in pmc.Achievements)
        {
            if (rewards.TryGetValue(unlocked.Key.ToString(), out int tarCoins))
            {
                total += tarCoins;
            }
        }

        return total;
    }

    private int ValueOf(Achievement achievement)
    {
        RewardConfig config = settings.Config;
        if (config.AchievementOverrides.TryGetValue(achievement.Id.ToString(), out int custom))
        {
            return Math.Max(0, custom);
        }

        if (achievement.Rarity != null && config.Achievements.TryGetValue(achievement.Rarity, out int byRarity))
        {
            return Math.Max(0, byRarity);
        }

        config.Achievements.TryGetValue(DefaultRarity, out int normal);
        return Math.Max(0, normal);
    }
}
