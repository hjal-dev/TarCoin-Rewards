using System.Text.Json.Serialization;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Utils;

namespace TarCoinRewards.Server;

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class RewardsRouter(JsonUtil jsonUtil, RewardsCallbacks callbacks)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<EmptyRequestData>("/tarcoinrewards/rewards", async (url, info, sessionId, output, cancellationToken) =>
                await callbacks.GetRewards()
            ),
        ]
    ) { }

public class RewardsResponse
{
    [JsonPropertyName("achievements")]
    public Dictionary<string, int> Achievements { get; set; } = new Dictionary<string, int>();

    [JsonPropertyName("tasks")]
    public Dictionary<string, int> Tasks { get; set; } = new Dictionary<string, int>();
}

[Injectable]
public class RewardsCallbacks(AchievementRewards achievements, TaskRewards tasks, HttpResponseUtil httpResponseUtil)
{
    public ValueTask<string> GetRewards()
    {
        RewardsResponse response = new RewardsResponse();
        response.Achievements = achievements.GetAll();
        response.Tasks = tasks.GetAll();
        return new ValueTask<string>(httpResponseUtil.NoBody(response));
    }
}
