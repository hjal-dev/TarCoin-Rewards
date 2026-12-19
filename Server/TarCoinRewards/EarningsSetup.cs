using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace TarCoinRewards.Server;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class EarningsSetup(StoreApi store, AchievementRewards achievements, TaskRewards tasks, ISptLogger<EarningsSetup> logger) : IOnLoad
{
    public const string ModId = "tarcoin-rewards";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        store.AddEarnings(ModId, "TarCoin Rewards", pmc => achievements.Earned(pmc) + tasks.Earned(pmc));
        logger.Info(
            "[TarCoinRewards] " + achievements.GetAll().Count + " achievements and " + tasks.GetAll().Count + " tasks pay TarCoins"
        );
        return Task.CompletedTask;
    }
}
