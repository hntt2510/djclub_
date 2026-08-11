using System.Collections.Generic;
using System.Linq;
using SQLite;

namespace TikTokV1.Database
{
    public sealed class LiveSessionRepository
    {
        private readonly SQLiteConnection connection;

        private const string InsertSql =
            "INSERT INTO live_sessions (session_id, started_at_ms, ended_at_ms, status) " +
            "VALUES (?, ?, NULL, ?)";
        private const string EndSql =
            "UPDATE live_sessions SET ended_at_ms = ?, status = ? WHERE session_id = ?";
        private const string ActiveSql =
            "SELECT session_id, started_at_ms, ended_at_ms, status FROM live_sessions " +
            "WHERE status = 'active' ORDER BY started_at_ms DESC LIMIT 1";
        private const string LatestSql =
            "SELECT session_id, started_at_ms, ended_at_ms, status FROM live_sessions " +
            "ORDER BY started_at_ms DESC LIMIT 1";
        private const string HistorySql =
            "SELECT session_id, started_at_ms, ended_at_ms, status FROM live_sessions " +
            "ORDER BY started_at_ms ASC";

        public LiveSessionRepository(SQLiteConnection connection)
        {
            this.connection = connection;
        }

        public LiveSessionRecord Create(string sessionId, long startedAtMs)
        {
            connection.Execute(InsertSql, sessionId, startedAtMs, "active");
            return new LiveSessionRecord
            {
                SessionId = sessionId,
                StartedAtMs = startedAtMs,
                Status = "active"
            };
        }

        public int End(string sessionId, long endedAtMs)
        {
            return connection.Execute(EndSql, endedAtMs, "ended", sessionId);
        }

        public LiveSessionRecord GetActiveOrLatest()
        {
            return connection.Query<LiveSessionRecord>(ActiveSql).FirstOrDefault() ??
                   connection.Query<LiveSessionRecord>(LatestSql).FirstOrDefault();
        }

        public List<LiveSessionRecord> GetHistory()
        {
            return connection.Query<LiveSessionRecord>(HistorySql);
        }
    }
}
