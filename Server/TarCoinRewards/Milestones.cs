using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Servers;

namespace TarCoinRewards.Server;

[Injectable(InjectionType.Singleton)]
public class Milestones(StoreApi store, RewardSettings settings, RewardProgress progress, TradersTable tradersTable, SaveServer saveServer)
{
    private const int LevelStep = 10;

    public void Check(MongoId sessionId)
    {
        if (sessionId.IsEmpty || !saveServer.ProfileExists(sessionId))
        {
            return;
        }

        PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
        if (pmc == null || pmc.Info == null || pmc.Info.Level == null || pmc.TradersInfo == null)
        {
            return;
        }

        lock (progress.Lock)
        {
            string profileId = sessionId.ToString();
            ProgressData? data = progress.Load(profileId);
            if (data == null)
            {
                return;
            }

            bool changed = CheckLevel(sessionId, pmc.Info.Level.Value, data);
            foreach (KeyValuePair<MongoId, TraderInfo> trader in pmc.TradersInfo)
            {
                if (CheckTrader(sessionId, trader.Key, trader.Value, data))
                {
                    changed = true;
                }
            }

            if (changed)
            {
                progress.Save(profileId, data);
            }
        }
    }

    public void OnTaskCompleted(MongoId sessionId, PmcData pmc, MongoId taskId)
    {
        if (pmc.RepeatableQuests == null)
        {
            return;
        }

        foreach (PmcDataRepeatableQuest group in pmc.RepeatableQuests)
        {
            if (group.ActiveQuests == null)
            {
                continue;
            }

            foreach (RepeatableQuest task in group.ActiveQuests)
            {
                if (task.Id == taskId)
                {
                    bool weekly = group.Name == "Weekly";
                    int tarCoins = weekly ? settings.Config.WeeklyTask : settings.Config.DailyTask;
                    Give(sessionId, tarCoins, weekly ? "weekly task" : "daily task", "repeatable-" + taskId);
                    return;
                }
            }
        }
    }

    private bool CheckLevel(MongoId sessionId, int level, ProgressData data)
    {
        int reached = level / LevelStep * LevelStep;
        if (data.Level == null)
        {
            data.Level = reached;
            return true;
        }

        bool changed = false;
        while (data.Level < reached)
        {
            int next = data.Level.Value + LevelStep;
            if (!Give(sessionId, settings.Config.EveryTenLevels, "level " + next, "level-" + next))
            {
                return changed;
            }

            data.Level = next;
            changed = true;
        }

        return changed;
    }

    private bool CheckTrader(MongoId sessionId, MongoId traderId, TraderInfo info, ProgressData data)
    {
        if (!tradersTable.TryGetValue(traderId, out Trader? trader) || trader.Base == null || trader.Base.LoyaltyLevels == null)
        {
            return false;
        }

        int highest = trader.Base.LoyaltyLevels.Count;
        if (highest < 2)
        {
            return false;
        }

        string id = traderId.ToString();
        bool atHighest = (info.LoyaltyLevel ?? 1) >= highest;
        if (!data.Traders.TryGetValue(id, out bool counted))
        {
            data.Traders[id] = atHighest;
            return true;
        }

        if (counted || !atHighest)
        {
            return false;
        }

        if (!Give(sessionId, settings.Config.MaxTraderLoyalty, trader.Base.Nickname + " at max loyalty", "trader-" + id))
        {
            return false;
        }

        data.Traders[id] = true;
        return true;
    }

    private bool Give(MongoId sessionId, int tarCoins, string reason, string requestId)
    {
        return tarCoins <= 0 || store.GiveTarCoins(sessionId, EarningsSetup.ModId, tarCoins, reason, requestId).Ok;
    }
}
