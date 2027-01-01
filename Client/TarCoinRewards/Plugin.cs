using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using SPT.Reflection.Patching;

namespace TarCoinRewards
{
    [BepInPlugin("com.hj.tarcoinrewards", "TarCoin Rewards", "1.0.1")]
    [BepInDependency("com.hj.expansionstore")]
    [BepInDependency(FIKA_HEADLESS, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        private const string FIKA_HEADLESS = "com.fika.headless";

        public static ManualLogSource Log;

        public static ConfigEntry<bool> ShowMessages;

        private void Awake()
        {
            Log = Logger;
            ShowMessages = Config.Bind(
                "TarCoin Rewards",
                "Show messages",
                true,
                "Shows how many TarCoins you got when you complete a task or unlock an achievement."
            );

            if (BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(FIKA_HEADLESS))
            {
                Log.LogInfo("this is a Fika headless client, nothing added");
                return;
            }

            Enable(new Patches.QuestViewRewardsPatch());
            Enable(new Patches.NotesTaskRewardsPatch());
            Enable(new Patches.TaskCompletedNotificationPatch());
            Enable(new Patches.AchievementUnlockedPatch());
            Enable(new Patches.AchievementRowPatch());
        }

        private static readonly HashSet<string> _warned = new HashSet<string>();

        public static void WarnOnce(string problem, Exception error)
        {
            if (_warned.Add(problem))
            {
                Log.LogWarning(problem + ": " + error);
            }
        }

        private static void Enable(ModulePatch patch)
        {
            try
            {
                patch.Enable();
            }
            catch (Exception error)
            {
                Log.LogError("couldn't switch on " + patch.GetType().Name + ": " + error);
            }
        }
    }
}
