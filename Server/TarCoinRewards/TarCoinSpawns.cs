using System.Collections.Concurrent;
using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Generators.Loot;
using SPTarkov.Server.Core.Helpers.Bot;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Bots;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.InRaid;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Json;

namespace TarCoinRewards.Server;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class TarCoinSpawns(
    RewardSettings settings,
    ItemHelper itemHelper,
    LocaleTable locales,
    BotGeneratorHelper botGeneratorHelper,
    RandomUtil randomUtil,
    StoreApi store,
    ISptLogger<TarCoinSpawns> logger
) : IOnLoad
{
    private const int MostTarCoins = 1000000;
    public const string SAFE_TPL = "578f8782245977354405a1e3";

    private static readonly HashSet<string> ExtraBossRoles = new HashSet<string>
    {
        "followerbigpipe",
        "followerbirdeye",
        "sectantpriest",
        "infectedtagilla",
        "ravangezryachiyevent",
    };

    private static readonly HashSet<EquipmentSlots> CoinSlots = new HashSet<EquipmentSlots>
    {
        EquipmentSlots.Pockets,
        EquipmentSlots.TacticalVest,
        EquipmentSlots.Backpack,
        EquipmentSlots.SecuredContainer,
    };

    public static TarCoinSpawns? Instance { get; private set; }

    private const string ContentBackportCoin = "69dd0de23dfe95d9e70b5ebb";

    private readonly ConcurrentDictionary<string, bool> _warned = new ConcurrentDictionary<string, bool>();
    private readonly MongoId _coinTpl = new MongoId(StoreItems.TarCoin);

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        if (!itemHelper.IsItemInDb(_coinTpl))
        {
            logger.Warning("[TarCoinRewards] TarCoin spawns are off: the TarCoin item (" + StoreItems.TarCoin + ") isn't in the game");
            return Task.CompletedTask;
        }

        Instance = this;
        new BossTarCoinPatch().Enable();
        new SafeTarCoinPatch().Enable();
        new ExtractTarCoinPatch().Enable();
        ShowWorth();

        return Task.CompletedTask;
    }

    public void WarnOnce(string problem, Exception error)
    {
        if (_warned.TryAdd(problem, true))
        {
            logger.Warning("[TarCoinRewards] " + problem + ": " + error);
        }
    }

    private void ShowWorth()
    {
        string line = "Worth " + settings.Config.FoundTarCoinValue + " TarCoins when you extract with it.";
        foreach (LazyLoad<GlobalLocaleDictionary> language in locales.Global.Values)
        {
            language.AddTransformer(
                delegate(GlobalLocaleDictionary? texts)
                {
                    if (texts != null)
                    {
                        AddLine(texts, StoreItems.TarCoin, line);
                        AddLine(texts, ContentBackportCoin, line);
                    }
                    return texts;
                }
            );
        }
    }

    private static void AddLine(GlobalLocaleDictionary texts, string itemId, string line)
    {
        string key = itemId + " Description";
        if (texts.TryGetValue(key, out string? text))
        {
            texts[key] = text + "\n\n" + line;
        }
    }

    private static bool IsTarCoin(MongoId template)
    {
        string id = template.ToString();
        return id == StoreItems.TarCoin || id == ContentBackportCoin;
    }

    public static bool IsBoss(string role)
    {
        return role.StartsWith("boss") || ExtraBossRoles.Contains(role);
    }

    public static bool IsGuard(string role)
    {
        return !IsBoss(role) && role.StartsWith("follower");
    }

    public void OnBotGenerated(MongoId botId, BotGenerationDetails details, BotBaseInventory inventory)
    {
        if (details == null || inventory == null || details.IsPmc || details.IsPlayerScav)
        {
            return;
        }

        string role = (details.RoleLowercase ?? details.Role ?? "").ToLowerInvariant();
        RewardConfig config = settings.Config;
        bool give = false;
        if (IsBoss(role))
        {
            give = config.BossesCarryTarCoin;
        }
        else if (IsGuard(role))
        {
            give = config.GuardChancePercent > 0 && randomUtil.GetChance100(config.GuardChancePercent);
        }

        if (!give)
        {
            return;
        }

        MongoId coinId = new MongoId();
        Item coin = new Item
        {
            Id = coinId,
            Template = _coinTpl,
            Upd = new Upd(),
        };
        coin.Upd.StackObjectsCount = 1;

        List<Item> items = new List<Item>();
        items.Add(coin);

        ItemAddedResult result = botGeneratorHelper.AddItemWithChildrenToEquipmentSlot(
            botId,
            CoinSlots,
            coinId,
            _coinTpl,
            items,
            inventory
        );
        if (result != ItemAddedResult.SUCCESS)
        {
            logger.Warning("[TarCoinRewards] couldn't fit a TarCoin on " + role + " (" + result + ")");
        }
    }

    public IEnumerable<StaticForced>? AddSafeCoin(StaticContainerData container, IEnumerable<StaticForced>? forced)
    {
        if (container == null || container.Template == null || container.Template.Items == null)
        {
            return forced;
        }

        Item? root = null;
        foreach (Item item in container.Template.Items)
        {
            root = item;
            break;
        }

        if (root == null || root.Template.ToString() != SAFE_TPL)
        {
            return forced;
        }

        int chance = settings.Config.SafeChancePercent;
        if (chance <= 0 || !randomUtil.GetChance100(chance))
        {
            return forced;
        }

        List<StaticForced> list = new List<StaticForced>();
        if (forced != null)
        {
            foreach (StaticForced entry in forced)
            {
                list.Add(entry);
            }
        }

        StaticForced coin = new StaticForced();
        coin.ContainerId = container.Template.Id ?? "";
        coin.ItemTpl = _coinTpl;
        list.Add(coin);
        return list;
    }

    public void OnRaidEnded(MongoId sessionId, SptProfile fullServerProfile, EndLocalRaidRequestData raid)
    {
        PmcData? pmc = fullServerProfile?.CharacterData?.PmcData;
        if (pmc == null || pmc.Inventory == null || pmc.Inventory.Items == null)
        {
            return;
        }

        long found = 0;
        List<Item> coins = new List<Item>();
        foreach (Item item in pmc.Inventory.Items)
        {
            if (IsTarCoin(item.Template))
            {
                coins.Add(item);
                double count = 1;
                if (item.Upd != null && item.Upd.StackObjectsCount != null)
                {
                    count = Math.Max(1, item.Upd.StackObjectsCount.Value);
                }
                found += (long)count;
            }
        }

        if (found <= 0)
        {
            return;
        }

        long value = Math.Min(found * settings.Config.FoundTarCoinValue, MostTarCoins);
        TarCoinResult given = store.GiveTarCoins(
            sessionId,
            EarningsSetup.ModId,
            (int)value,
            "Found in raid (" + found + " TarCoin" + (found == 1 ? "" : "s") + ")",
            "found-" + (string.IsNullOrEmpty(raid.ServerId) ? new MongoId().ToString() : raid.ServerId)
        );
        if (!given.Ok)
        {
            logger.Error("[TarCoinRewards] couldn't add " + value + " found TarCoins, the coins stay with the player: " + given.Message);
            return;
        }

        foreach (Item coin in coins)
        {
            pmc.Inventory.Items.Remove(coin);
        }
    }
}

[IgnoreAutoPatch]
public class BossTarCoinPatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(BotLootGenerator).GetMethod("GenerateLoot", BindingFlags.Public | BindingFlags.Instance);
    }

    [PatchPostfix]
    public static void Postfix(MongoId botId, BotGenerationDetails botGenerationDetails, BotBaseInventory botInventory)
    {
        try
        {
            TarCoinSpawns.Instance?.OnBotGenerated(botId, botGenerationDetails, botInventory);
        }
        catch (Exception error)
        {
            TarCoinSpawns.Instance?.WarnOnce("couldn't put a TarCoin on a boss or guard", error);
        }
    }
}

[IgnoreAutoPatch]
public class SafeTarCoinPatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(LocationLootGenerator).GetMethod("AddLootToContainer", BindingFlags.NonPublic | BindingFlags.Instance);
    }

    [PatchPrefix]
    public static void Prefix(StaticContainerData staticContainer, ref IEnumerable<StaticForced>? staticForced)
    {
        try
        {
            if (TarCoinSpawns.Instance != null)
            {
                staticForced = TarCoinSpawns.Instance.AddSafeCoin(staticContainer, staticForced);
            }
        }
        catch (Exception error)
        {
            TarCoinSpawns.Instance?.WarnOnce("couldn't put a TarCoin in a safe", error);
        }
    }
}

[IgnoreAutoPatch]
public class ExtractTarCoinPatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(LocationLifecycleService).GetMethod("HandlePostRaidPmc", BindingFlags.NonPublic | BindingFlags.Instance);
    }

    [PatchPostfix]
    public static void Postfix(MongoId sessionId, SptProfile fullServerProfile, EndLocalRaidRequestData request)
    {
        try
        {
            TarCoinSpawns.Instance?.OnRaidEnded(sessionId, fullServerProfile, request);
        }
        catch (Exception error)
        {
            TarCoinSpawns.Instance?.WarnOnce("couldn't turn found coins into TarCoins, they stay with the player", error);
        }
    }
}
