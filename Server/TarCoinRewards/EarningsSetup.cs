using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace TarCoinRewards.Server;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class EarningsSetup(StoreApi store, AchievementRewards achievements, TaskRewards tasks) : IOnLoad
{
    public const string ModId = "tarcoin-rewards";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        store.AddEarnings(ModId, "TarCoin Rewards", pmc => achievements.Earned(pmc) + tasks.Earned(pmc));
        return Task.CompletedTask;
    }
}
