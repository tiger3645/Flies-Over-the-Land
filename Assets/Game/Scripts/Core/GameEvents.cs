using System;
using UnityEngine;

namespace Game.Core
{
    public static class GameEvents
    {
        public static event Action<int> GoldChanged;
        public static event Action<float, float> PlayerHpChanged;
        public static event Action<string> EnemyKilled;
        public static event Action<string, int> ItemAcquired;
        public static event Action<string> ChestOpened;
        public static event Action<string> SceneEntered;
        public static event Action<string> QuestCompleted;

        public static void RaiseGoldChanged(int newTotal) => GoldChanged?.Invoke(newTotal);
        public static void RaisePlayerHpChanged(float current, float max) => PlayerHpChanged?.Invoke(current, max);
        public static void RaiseEnemyKilled(string enemyConfigId) => EnemyKilled?.Invoke(enemyConfigId);
        public static void RaiseItemAcquired(string itemId, int count) => ItemAcquired?.Invoke(itemId, count);
        public static void RaiseChestOpened(string chestId) => ChestOpened?.Invoke(chestId);
        public static void RaiseSceneEntered(string sceneName) => SceneEntered?.Invoke(sceneName);
        public static void RaiseQuestCompleted(string questId) => QuestCompleted?.Invoke(questId);

        public static void ClearAllSubscribers()
        {
            GoldChanged = null;
            PlayerHpChanged = null;
            EnemyKilled = null;
            ItemAcquired = null;
            ChestOpened = null;
            SceneEntered = null;
            QuestCompleted = null;
        }
    }
}
