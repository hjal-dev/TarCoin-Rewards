using EFT.Achievements;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TarCoinRewards.Ui
{
    public static class AchievementCoins
    {
        private const string CHIP_NAME = "TarCoinRewards_Reward";

        private static readonly Color Orange = new Color32(0xFF, 0xA8, 0x00, 0xFF);

        public static void Show(AchievementView row)
        {
            if (row == null || row.Achievement == null || row.Achievement.Template == null || row._unlockDateText == null)
            {
                return;
            }

            int tarCoins = Rewards.ForAchievement(row.Achievement.Template.Id);
            Transform existing = row.transform.Find(CHIP_NAME);
            if (existing != null)
            {
                existing.gameObject.SetActive(tarCoins > 0);
            }
            if (tarCoins <= 0)
            {
                return;
            }

            TextMeshProUGUI amount =
                existing == null ? CreateChip(row, row._unlockDateText) : existing.GetComponentInChildren<TextMeshProUGUI>(true);
            if (amount != null)
            {
                amount.text = Rewards.Format(tarCoins);
            }
        }

        private static TextMeshProUGUI CreateChip(AchievementView row, TMP_Text date)
        {
            RectTransform rowRect = (RectTransform)row.transform;
            float size = date.fontSize;

            GameObject chip = new GameObject(CHIP_NAME, typeof(RectTransform));
            chip.layer = row.gameObject.layer;
            RectTransform chipRect = (RectTransform)chip.transform;
            chipRect.SetParent(rowRect, false);
            chipRect.anchorMin = new Vector2(0.5f, 0.5f);
            chipRect.anchorMax = new Vector2(0.5f, 0.5f);
            chipRect.pivot = new Vector2(0.5f, 1f);

            if (row._achievementIconView != null)
            {
                RewardChipFollower follower = chip.AddComponent<RewardChipFollower>();
                follower.Icon = (RectTransform)row._achievementIconView.transform;
            }

            HorizontalLayoutGroup layout = chip.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = size * 0.3f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fit = chip.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject coinObject = new GameObject("Coin", typeof(RectTransform));
            coinObject.layer = chip.layer;
            coinObject.transform.SetParent(chipRect, false);
            Image coin = coinObject.AddComponent<Image>();
            coin.sprite = CoinIcon.Get();
            coin.color = coin.sprite != null ? Orange : new Color(1f, 1f, 1f, 0f);
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            LayoutElement coinSize = coinObject.AddComponent<LayoutElement>();
            coinSize.minWidth = size;
            coinSize.minHeight = size;
            coinSize.preferredWidth = size;
            coinSize.preferredHeight = size;

            GameObject textObject = new GameObject("Amount", typeof(RectTransform));
            textObject.layer = chip.layer;
            textObject.transform.SetParent(chipRect, false);
            TextMeshProUGUI amount = textObject.AddComponent<TextMeshProUGUI>();
            amount.font = date.font;
            amount.fontSharedMaterial = date.fontSharedMaterial;
            amount.fontSize = size;
            amount.color = Orange;
            amount.alignment = TextAlignmentOptions.Midline;
            amount.enableWordWrapping = false;
            amount.overflowMode = TextOverflowModes.Overflow;
            amount.raycastTarget = false;

            return amount;
        }
    }
}
