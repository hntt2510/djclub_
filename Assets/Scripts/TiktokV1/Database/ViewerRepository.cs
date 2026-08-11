using SQLite;

namespace TikTokV1.Database
{
    public sealed class ViewerRepository
    {
        private readonly SQLiteConnection connection;

        private const string InsertIfMissingSql =
            "INSERT OR IGNORE INTO viewers " +
            "(viewer_id, display_name, created_at_ms, updated_at_ms) VALUES (?, ?, ?, ?)";
        private const string UpdateSql =
            "UPDATE viewers SET display_name = ?, updated_at_ms = ? WHERE viewer_id = ?";
        private const string CountSql = "SELECT COUNT(*) FROM viewers";
        private const string FindSql =
            "SELECT viewer_id, display_name, created_at_ms, updated_at_ms FROM viewers " +
            "WHERE viewer_id = ? LIMIT 1";

        public ViewerRepository(SQLiteConnection connection)
        {
            this.connection = connection;
        }

        public void Upsert(string viewerId, string displayName, long timestampMs)
        {
            connection.Execute(InsertIfMissingSql, viewerId, displayName, timestampMs, timestampMs);
            connection.Execute(UpdateSql, displayName, timestampMs, viewerId);
        }

        public ViewerRecord Find(string viewerId)
        {
            return connection.Query<ViewerRecord>(FindSql, viewerId).Count == 0
                ? null
                : connection.Query<ViewerRecord>(FindSql, viewerId)[0];
        }

        public int Count()
        {
            return connection.ExecuteScalar<int>(CountSql);
        }
    }
}
