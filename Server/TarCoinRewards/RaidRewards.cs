using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;

namespace TarCoinRewards.Server;

[Injectable(InjectionType.Singleton)]
public class RaidRewards(StoreApi store, RewardSettings settings, RewardProgress progress, InRaidConfig inRaidConfig)
{
    public void OnRaidEnded(MongoId sessionId, EndLocalRaidRequestData raid)
    {
        if (raid.Results == null || raid.Results.Result == null || string.IsNullOrEmpty(raid.ServerId))
        {
            return;
        }

        lock (progress.Lock)
        {
            string profileId = sessionId.ToString();
            ProgressData? data = progress.Load(profileId);
            if (data == null || data.LastRaid == raid.ServerId)
            {
                return;
            }

            data.LastRaid = raid.ServerId;
            if (raid.Results.IsPlayerDead())
            {
                data.Streak = 0;
            }
            else if (raid.Results.IsPlayerSurvived() && !Pay(sessionId, raid, data))
            {
                return;
            }

            progress.Save(profileId, data);
        }
    }

    private bool Pay(MongoId sessionId, EndLocalRaidRequestData raid, ProgressData data)
    {
        RewardConfig config = settings.Config;
        List<string> reasons = new List<string>();
        int total = 0;

        total += Add(reasons, config.SurviveRaid, "survived");

        string today = DateTime.Today.ToString("yyyy-MM-dd");
        if (data.LastSurvivedDay != today)
        {
            data.LastSurvivedDay = today;
            total += Add(reasons, config.FirstRaidOfDay, "first of the day");
        }

        total += AddStreak(reasons, config, data);
        total += AddKills(reasons, config, raid);

        if (raid.Results.TookCarExtract(inRaidConfig.CarExtracts))
        {
            total += Add(reasons, config.CarOrCoopExtract, "car extract");
        }
        else if (raid.Results.TookCoopExtract(inRaidConfig.CoopExtracts))
        {
            total += Add(reasons, config.CarOrCoopExtract, "co-op extract");
        }

        if (total <= 0)
        {
            return true;
        }

        return store.GiveTarCoins(sessionId, EarningsSetup.ModId, total, string.Join(", ", reasons), "raid-" + raid.ServerId).Ok;
    }

    private static int AddStreak(List<string> reasons, RewardConfig config, ProgressData data)
    {
        data.Streak++;
        int longest = 0;
        foreach (int raids in config.SurvivalStreaks.Keys)
        {
            longest = Math.Max(longest, raids);
        }

        int paid = 0;
        if (config.SurvivalStreaks.TryGetValue(data.Streak, out int tarCoins))
        {
            paid = Add(reasons, tarCoins, data.Streak + " in a row");
        }

        if (data.Streak >= longest)
        {
            data.Streak = 0;
        }

        return paid;
    }

    private static int AddKills(List<string> reasons, RewardConfig config, EndLocalRaidRequestData raid)
    {
        IEnumerable<Victim>? victims = raid.Results?.Profile?.Stats?.Eft?.Victims;
        if (victims == null)
        {
            return 0;
        }

        int pmcs = 0;
        int bosses = 0;
        int longShots = 0;
        foreach (Victim victim in victims)
        {
            string role = (victim.Role ?? "").ToLowerInvariant();
            if (role == "pmcusec" || role == "pmcbear")
            {
                pmcs++;
            }
            else if (TarCoinSpawns.IsBoss(role))
            {
                bosses++;
            }

            if (victim.Distance != null && victim.Distance.Value >= config.LongShotMeters)
            {
                longShots++;
            }
        }

        int total = 0;
        if (pmcs > 0)
        {
            total += Add(reasons, Math.Min(pmcs * config.PmcKill, config.PmcKillLimit), pmcs + (pmcs == 1 ? " PMC" : " PMCs"));
        }

        if (bosses > 0)
        {
            total += Add(reasons, bosses * config.BossKill, bosses + (bosses == 1 ? " boss" : " bosses"));
        }

        if (longShots > 0)
        {
            total += Add(
                reasons,
                Math.Min(longShots * config.LongShot, config.LongShotLimit),
                longShots + (longShots == 1 ? " long shot" : " long shots")
            );
        }

        return total;
    }

    private static int Add(List<string> reasons, int tarCoins, string reason)
    {
        if (tarCoins <= 0)
        {
            return 0;
        }

        reasons.Add(reason);
        return tarCoins;
    }
}
