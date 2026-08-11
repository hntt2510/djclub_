using SQLite;

namespace TikTokV1.Database
{
    [Table("schema_info")]
    public sealed class SchemaInfoRecord
    {
        [Column("schema_version")]
        public int SchemaVersion { get; set; }
    }

    [Table("live_sessions")]
    public sealed class LiveSessionRecord
    {
        [PrimaryKey]
        [Column("session_id")]
        public string SessionId { get; set; }

        [Column("started_at_ms")]
        public long StartedAtMs { get; set; }

        [Column("ended_at_ms")]
        public long? EndedAtMs { get; set; }

        [Column("status")]
        public string Status { get; set; }
    }

    [Table("viewers")]
    public sealed class ViewerRecord
    {
        [PrimaryKey]
        [Column("viewer_id")]
        public string ViewerId { get; set; }

        [Column("display_name")]
        public string DisplayName { get; set; }

        [Column("created_at_ms")]
        public long CreatedAtMs { get; set; }

        [Column("updated_at_ms")]
        public long UpdatedAtMs { get; set; }
    }

    [Table("viewer_session_stats")]
    public sealed class ViewerSessionStatsRecord
    {
        [Column("session_id")]
        public string SessionId { get; set; }

        [Column("viewer_id")]
        public string ViewerId { get; set; }

        [Column("hey_count")]
        public int HeyCount { get; set; }

        [Column("last_hey_at_ms")]
        public long? LastHeyAtMs { get; set; }
    }

    [Table("gift_events")]
    public sealed class GiftEventRecord
    {
        [PrimaryKey]
        [Column("event_id")]
        public string EventId { get; set; }

        [Column("session_id")]
        public string SessionId { get; set; }

        [Column("viewer_id")]
        public string ViewerId { get; set; }

        [Column("gift_id")]
        public string GiftId { get; set; }

        [Column("gift_name")]
        public string GiftName { get; set; }

        [Column("gift_count")]
        public int GiftCount { get; set; }

        [Column("gift_coins")]
        public long GiftCoins { get; set; }

        [Column("timestamp_ms")]
        public long TimestampMs { get; set; }
    }
}
