using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.Quests;
using EFT.UI;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace TarCoinRewards.Patches
{
    public static class TaskRewardRow
    {
        private const string ROW_NAME = "TarCoinRewardsTaskReward";

        private const string TARCOIN_ITEM = "6acb5d8913d8869ef9b7b8a4";

        private static Item FindTarCoin(string templateId)
        {
            try
            {
                return Singleton<ItemFactory>.Instance.GetPresetItem(templateId);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void Remove(GameObject rewardsContainer)
        {
            foreach (QuestRewardList list in rewardsContainer.GetComponentsInChildren<QuestRewardList>(true))
            {
                Transform row = list._container == null ? null : list._container.Find(ROW_NAME);
                if (row != null)
                {
                    UnityEngine.Object.Destroy(row.gameObject);
                }
            }
        }

        public static void Add(GameObject rewardsContainer, string questId)
        {
            if (rewardsContainer == null || !rewardsContainer.activeSelf)
            {
                return;
            }

            int tarCoins = Rewards.ForTask(questId);
            if (tarCoins <= 0)
            {
                Remove(rewardsContainer);
                return;
            }

            string rewardsTitle = "QuestRewardsTitle".Localized();
            QuestRewardList list = null;
            QuestRewardList[] lists = rewardsContainer.GetComponentsInChildren<QuestRewardList>(true);
            foreach (QuestRewardList candidate in lists)
            {
                if (candidate._title != null && candidate._title.text == rewardsTitle)
                {
                    list = candidate;
                }
            }

            if (list == null || list._itemPrefab == null || list._container == null)
            {
                return;
            }

            if (list._container.Find(ROW_NAME) != null)
            {
                return;
            }

            ItemWideView row = UnityEngine.Object.Instantiate(list._itemPrefab, list._container);
            row.name = ROW_NAME;
            row.gameObject.SetActive(true);

            string amount = tarCoins.ToString();
            if (row._name != null)
            {
                row._name.text = "TarCoins (" + amount + ")";
            }

            if (row._count != null)
            {
                row._count.text = amount;
            }

            if (row._itemTypeName != null)
            {
                row._itemTypeName.text = "";
            }

            if (row._unlockRewardIcon != null)
            {
                row._unlockRewardIcon.gameObject.SetActive(false);
            }

            row.SetGeneratedInRaid(false);

            Item tarCoinItem = null;
            try
            {
                if (Singleton<ItemFactory>.Instantiated)
                {
                    tarCoinItem = FindTarCoin(TARCOIN_ITEM);
                }
            }
            catch (Exception)
            {
                tarCoinItem = null;
            }

            if (tarCoinItem != null)
            {
                row.Show(tarCoinItem, delegate { });
            }
            else
            {
                if (row.IconLoader != null)
                {
                    row.IconLoader.SetActive(false);
                }

                Sprite coin = CoinIcon.Get();
                if (row.MainImage != null && coin != null)
                {
                    row.MainImage.sprite = coin;
                    row.MainImage.preserveAspect = true;
                    row.MainImage.gameObject.SetActive(true);
                }
            }

            if (ItemUiContext.Instance != null)
            {
                AccessTools.Field(typeof(ItemWideView), "_tooltip").SetValue(row, ItemUiContext.Instance.Tooltip);
                AccessTools
                    .Field(typeof(ItemWideView), "_tooltipDescription")
                    .SetValue(row, "TarCoins for the Expansion Store, added to your balance when the task is completed");
            }

            int index = list._container.childCount - 1;
            for (int i = 0; i < list._container.childCount; i++)
            {
                Transform child = list._container.GetChild(i);
                if (child != row.transform && child.GetComponent<ItemWideView>() != null)
                {
                    index = i;
                    break;
                }
            }

            row.transform.SetSiblingIndex(index);
        }
    }

    public class TaskCompletedNotificationPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(QuestControllerClientBackend),
                "SetConditionalStatus",
                new Type[] { typeof(Quest), typeof(EQuestStatus) }
            );
        }

        [PatchPostfix]
        public static void Postfix(Quest quest, EQuestStatus status)
        {
            try
            {
                if (status != EQuestStatus.Success || quest == null)
                {
                    return;
                }

                int tarCoins = Rewards.ForTask(quest.Id);
                if (tarCoins <= 0)
                {
                    return;
                }

                string name = quest.Template != null ? quest.Template.Name : "";
                Rewards.Announce(tarCoins, name, ENotificationIconType.Quest);
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("couldn't show the task TarCoin notification: " + error);
            }
        }
    }

    public class QuestViewRewardsPatch : ModulePatch
    {
        private static FieldInfo _questField;

        protected override MethodBase GetTargetMethod()
        {
            _questField = AccessTools.Field(typeof(QuestView), "_quest");
            return AccessTools.Method(typeof(QuestView), "ShowRewardsBlock", new Type[] { typeof(bool) });
        }

        [PatchPostfix]
        public static void Postfix(QuestView __instance, bool show)
        {
            try
            {
                if (!show)
                {
                    return;
                }

                Quest quest = _questField.GetValue(__instance) as Quest;
                if (quest != null)
                {
                    TaskRewardRow.Add(__instance._rewardsContainer, quest.Id);
                }
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("couldn't add the TarCoin reward row: " + error);
            }
        }
    }

    public class NotesTaskRewardsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            MethodInfo open = AccessTools.Method(typeof(NotesTaskDescriptionShort), "ShowRewardsBlock");
            return open.MakeGenericMethod(typeof(Quest));
        }

        [PatchPostfix]
        public static void Postfix(NotesTaskDescriptionShort __instance, object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 2 || !(__args[1] is bool show) || !show)
                {
                    return;
                }

                IConditional conditional = __args[0] as IConditional;
                if (conditional != null)
                {
                    TaskRewardRow.Add(__instance._rewardsContainer, conditional.Id);
                }
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("couldn't add the TarCoin reward row: " + error);
            }
        }
    }
}
