using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Quest;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Eft.Quests;
using SPTarkov.Server.Core.Services.InRaid;
using SPTarkov.Server.Core.Utils;

namespace TarCoinRewards.Server;

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public class PlayRewards(RaidRewards raids, Milestones milestones, ISptLogger<PlayRewards> logger) : IOnLoad
{
    public static PlayRewards? Instance { get; private set; }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        Instance = this;
        new RaidEndedPatch().Enable();
        new TaskCompletedPatch().Enable();
        new TradePatch().Enable();
        return Task.CompletedTask;
    }

    public void OnGameStart(MongoId sessionId)
    {
        Try(() => milestones.Check(sessionId));
    }

    public void OnRaidEnded(MongoId sessionId, EndLocalRaidRequestData raid)
    {
        Try(() => raids.OnRaidEnded(sessionId, raid));
        Try(() => milestones.Check(sessionId));
    }

    public void OnTaskCompleted(MongoId sessionId, PmcData pmc, MongoId taskId)
    {
        Try(() => milestones.OnTaskCompleted(sessionId, pmc, taskId));
        Try(() => milestones.Check(sessionId));
    }

    public void OnTrade(MongoId sessionId)
    {
        Try(() => milestones.Check(sessionId));
    }

    private void Try(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            logger.Error("[TarCoinRewards] couldn't pay a reward: " + error);
        }
    }
}

[Injectable(TypePriority = OnLoadOrder.Routers + 1)]
public class GameStartRouter(JsonUtil jsonUtil, PlayRewards rewards)
    : StaticRouter(jsonUtil, [new RouteAction<EmptyRequestData>("/client/game/start", (url, info, sessionId, output, cancellationToken) =>
            {
                rewards.OnGameStart(sessionId);
                return new ValueTask<string>(output ?? "");
            })]) { }

[IgnoreAutoPatch]
public class RaidEndedPatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(LocationLifecycleService).GetMethod("HandlePostRaidPmc", BindingFlags.NonPublic | BindingFlags.Instance);
    }

    [PatchPostfix]
    public static void Postfix(MongoId sessionId, EndLocalRaidRequestData request)
    {
        PlayRewards.Instance?.OnRaidEnded(sessionId, request);
    }
}

[IgnoreAutoPatch]
public class TaskCompletedPatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(QuestHelper).GetMethod("CompleteQuest", BindingFlags.Public | BindingFlags.Instance);
    }

    [PatchPostfix]
    public static void Postfix(PmcData pmcData, CompleteQuestRequestData request, MongoId sessionId)
    {
        PlayRewards.Instance?.OnTaskCompleted(sessionId, pmcData, request.QuestId);
    }
}

[IgnoreAutoPatch]
public class TradePatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(TradeController).GetMethod("ConfirmTrading", BindingFlags.Public | BindingFlags.Instance);
    }

    [PatchPostfix]
    public static void Postfix(MongoId sessionID)
    {
        PlayRewards.Instance?.OnTrade(sessionID);
    }
}
