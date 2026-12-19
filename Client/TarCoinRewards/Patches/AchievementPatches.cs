using System;
using System.Reflection;
using EFT.Achievements;
using EFT.Communications;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace TarCoinRewards.Patches
{
    public class AchievementUnlockedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            foreach (MethodInfo method in AccessTools.GetDeclaredMethods(typeof(AchievementsControllerClient)))
            {
                ParameterInfo[] parameters = method.GetParameters();
                bool takesTemplate = parameters.Length == 1 && parameters[0].ParameterType == typeof(AchievementTemplate);
                if (takesTemplate && method.ReturnType == typeof(void))
                {
                    return method;
                }
            }

            return null;
        }

        [PatchPostfix]
        public static void Postfix(AchievementTemplate template)
        {
            try
            {
                if (template == null)
                {
                    return;
                }

                int tarCoins = Rewards.ForAchievement(template.Id);
                if (tarCoins > 0)
                {
                    Rewards.Announce(tarCoins, template.Title, ENotificationIconType.Default);
                }
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("couldn't show the achievement TarCoin message: " + error);
            }
        }
    }

    public class AchievementRowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(AchievementView), "SetupText");
        }

        [PatchPostfix]
        public static void Postfix(AchievementView __instance)
        {
            try
            {
                Ui.AchievementCoins.Show(__instance);
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("couldn't show an achievement's TarCoins: " + error);
            }
        }
    }
}
