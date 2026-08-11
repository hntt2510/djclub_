using System;

namespace TikTokV1.Core
{
    public enum LiveEventType
    {
        Comment,
        Gift
    }

    [Serializable]
    public class LiveEvent
    {
        public LiveEventType Type;

        public string UserId;
        public string UserName;

        public string Message;

        public string GiftId;
        public string GiftName;
        public int GiftCount;
        public long GiftCoins;

        public long TimestampMs;
    }
}