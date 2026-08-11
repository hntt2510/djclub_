using System;
using TikTokV1.Core;
using UnityEngine;

namespace TikTokV1.Database
{
    public sealed class LiveEventPersistence : MonoBehaviour
    {
        [SerializeField]
        private DatabaseManager databaseManager;

        private bool subscribed;

        public DatabaseManager DatabaseManager => databaseManager;

        private void Start()
        {
            if (databaseManager == null && transform.parent != null)
            {
                var candidates = transform.parent.GetComponentsInChildren<DatabaseManager>(true);
                if (candidates.Length == 1)
                    databaseManager = candidates[0];
            }

            if (databaseManager == null)
            {
                Debug.LogError("[DB][FAIL] LiveEventPersistence has no DatabaseManager reference.");
                return;
            }

            if (LiveEventManager.Instance == null)
            {
                Debug.LogError("[DB][FAIL] LiveEventPersistence could not find LiveEventManager.");
                return;
            }

            LiveEventManager.Instance.OnLiveEvent += HandleLiveEvent;
            subscribed = true;
        }

        private void OnDestroy()
        {
            if (subscribed && LiveEventManager.Instance != null)
                LiveEventManager.Instance.OnLiveEvent -= HandleLiveEvent;
            subscribed = false;
        }

        private void HandleLiveEvent(LiveEvent liveEvent)
        {
            if (liveEvent == null || liveEvent.Type != LiveEventType.Comment)
                return;

            if (!string.Equals(
                    liveEvent.Message == null ? string.Empty : liveEvent.Message.Trim(),
                    "hey",
                    StringComparison.OrdinalIgnoreCase))
                return;

            var viewerId = liveEvent.UserId == null ? string.Empty : liveEvent.UserId.Trim();
            if (string.IsNullOrEmpty(viewerId))
            {
                Debug.LogWarning("[DB] Ignored HEY with missing viewer ID.");
                return;
            }

            var displayName = string.IsNullOrWhiteSpace(liveEvent.UserName)
                ? "(unknown)"
                : liveEvent.UserName.Trim();
            var timestampMs = liveEvent.TimestampMs > 0
                ? liveEvent.TimestampMs
                : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            databaseManager.TryPersistHey(viewerId, displayName, timestampMs);
        }
    }
}
