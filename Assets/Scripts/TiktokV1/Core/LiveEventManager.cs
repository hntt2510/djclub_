using System;
using UnityEngine;

namespace TikTokV1.Core
{
    public class LiveEventManager : MonoBehaviour
    {
        public static LiveEventManager Instance { get; private set; }

        public event Action<LiveEvent> OnLiveEvent;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public void Publish(LiveEvent liveEvent)
        {
            if (liveEvent == null)
                return;

            if (liveEvent.TimestampMs == 0)
            {
                liveEvent.TimestampMs =
                    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }

            Debug.Log(
                $"[LiveEvent] {liveEvent.Type} | " +
                $"{liveEvent.UserId} | " +
                $"{liveEvent.UserName} | " +
                $"{liveEvent.Message} | " +
                $"{liveEvent.GiftName}"
            );

            OnLiveEvent?.Invoke(liveEvent);
        }
    }
}