using SQLite;

namespace TikTokV1.Database
{
    public sealed class GiftEventRepository
    {
        private readonly SQLiteConnection connection;

        private const string InsertSql =
            "INSERT INTO gift_events " +
            "(event_id, session_id, viewer_id, gift_id, gift_name, gift_count, gift_coins, timestamp_ms) " +
            "VALUES (?, ?, ?, ?, ?, ?, ?, ?)";

        public GiftEventRepository(SQLiteConnection connection)
        {
            this.connection = connection;
        }

        public int Insert(GiftEventRecord giftEvent)
        {
            return connection.Execute(
                InsertSql,
                giftEvent.EventId,
                giftEvent.SessionId,
                giftEvent.ViewerId,
                giftEvent.GiftId,
                giftEvent.GiftName,
                giftEvent.GiftCount,
                giftEvent.GiftCoins,
                giftEvent.TimestampMs);
        }
    }
}
