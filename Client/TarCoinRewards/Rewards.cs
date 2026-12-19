using System;
using System.Collections.Generic;
using System.Globalization;
using EFT.Communications;
using ExpansionStore;
using Newtonsoft.Json;
using SPT.Common.Http;
using UnityEngine;

namespace TarCoinRewards
{
    public class RewardsSnapshot
    {
        [JsonProperty("achievements")]
        public Dictionary<string, int> Achievements = new Dictionary<string, int>();

        [JsonProperty("tasks")]
        public Dictionary<string, int> Tasks = new Dictionary<string, int>();
    }

    public static class Rewards
    {
        private const string ROUTE = "/tarcoinrewards/rewards";
        private const float SECONDS_BETWEEN_TRIES = 30f;

        private static RewardsSnapshot _snapshot;
        private static float _nextTry;

        public static int ForTask(string taskId)
        {
            if (ExpansionStoreClient.IsTaskSkipped(taskId))
            {
                return 0;
            }

            RewardsSnapshot snapshot = Load();
            return snapshot == null ? 0 : Find(snapshot.Tasks, taskId);
        }

        public static int ForAchievement(string achievementId)
        {
            RewardsSnapshot snapshot = Load();
            return snapshot == null ? 0 : Find(snapshot.Achievements, achievementId);
        }

        public static string Format(int amount)
        {
            NumberFormatInfo format = new NumberFormatInfo();
            format.NumberGroupSeparator = " ";
            return amount.ToString("#,0", format);
        }

        public static void Announce(int amount, string reason, ENotificationIconType icon)
        {
            if (!Plugin.ShowMessages.Value)
            {
                return;
            }

            string text = "+" + Format(amount) + " TarCoins";
            if (!string.IsNullOrEmpty(reason))
            {
                text += " (" + reason + ")";
            }
            NotificationManager.DisplayMessageNotification(text, ENotificationDurationType.Default, icon);
        }

        private static int Find(Dictionary<string, int> rewards, string id)
        {
            if (rewards == null || string.IsNullOrEmpty(id))
            {
                return 0;
            }

            rewards.TryGetValue(id, out int amount);
            return amount;
        }

        private static RewardsSnapshot Load()
        {
            if (_snapshot != null || Time.realtimeSinceStartup < _nextTry)
            {
                return _snapshot;
            }

            try
            {
                _snapshot = JsonConvert.DeserializeObject<RewardsSnapshot>(RequestHandler.GetJson(ROUTE));
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("couldn't reach " + ROUTE + ": " + error.Message);
            }

            if (_snapshot == null)
            {
                _nextTry = Time.realtimeSinceStartup + SECONDS_BETWEEN_TRIES;
            }
            return _snapshot;
        }
    }
}
