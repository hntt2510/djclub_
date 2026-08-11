using System.Collections.Generic;
using SQLite;

namespace TikTokV1.Database
{
    public sealed class ViewerSessionStatsRepository
    {
        private readonly SQLiteConnection connection;

        private const string EnsureRowSql =
            "INSERT OR IGNORE INTO viewer_session_stats " +
            "(session_id, viewer_id, hey_count, last_hey_at_ms) VALUES (?, ?, 0, NULL)";
        private const string IncrementHeySql =
            "UPDATE viewer_session_stats SET hey_count = hey_count + 1, " +
            "last_hey_at_ms = ? WHERE session_id = ? AND viewer_id = ?";
        private const string TotalSql =
            "SELECT COALESCE(SUM(hey_count), 0) FROM viewer_session_stats WHERE session_id = ?";
        private const string RowsSql =
            "SELECT session_id, viewer_id, hey_count, last_hey_at_ms FROM viewer_session_stats " +
            "WHERE session_id = ? ORDER BY viewer_id";

        public ViewerSessionStatsRepository(SQLiteConnection connection)
        {
            this.connection = connection;
        }

        public void EnsureRow(string sessionId, string viewerId)
        {
            connection.Execute(EnsureRowSql, sessionId, viewerId);
        }

        public int IncrementHey(string sessionId, string viewerId, long timestampMs)
        {
            return connection.Execute(IncrementHeySql, timestampMs, sessionId, viewerId);
        }

        public int GetHeyTotal(string sessionId)
        {
            return connection.ExecuteScalar<int>(TotalSql, sessionId);
        }

        public List<ViewerSessionStatsRecord> GetForSession(string sessionId)
        {
            return connection.Query<ViewerSessionStatsRecord>(RowsSql, sessionId);
        }
    }
}
