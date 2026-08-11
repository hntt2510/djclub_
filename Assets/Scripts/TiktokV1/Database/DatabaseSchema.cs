using System;
using System.Linq;
using SQLite;

namespace TikTokV1.Database
{
    public static class DatabaseSchema
    {
        public const int CurrentSchemaVersion = 1;

        private static readonly string[] RequiredTableNames =
        {
            "schema_info",
            "live_sessions",
            "viewers",
            "viewer_session_stats",
            "gift_events"
        };

        private const string EnableForeignKeysSql = "PRAGMA foreign_keys = ON";
        private const string CreateSchemaInfoSql =
            "CREATE TABLE IF NOT EXISTS schema_info (schema_version INTEGER NOT NULL)";
        private const string InsertSchemaInfoSql =
            "INSERT INTO schema_info (schema_version) VALUES (?)";
        private const string CreateLiveSessionsSql =
            "CREATE TABLE IF NOT EXISTS live_sessions (" +
            "session_id TEXT PRIMARY KEY NOT NULL, " +
            "started_at_ms INTEGER NOT NULL, " +
            "ended_at_ms INTEGER, " +
            "status TEXT NOT NULL)";
        private const string CreateViewersSql =
            "CREATE TABLE IF NOT EXISTS viewers (" +
            "viewer_id TEXT PRIMARY KEY NOT NULL, " +
            "display_name TEXT NOT NULL, " +
            "created_at_ms INTEGER NOT NULL, " +
            "updated_at_ms INTEGER NOT NULL)";
        private const string CreateViewerSessionStatsSql =
            "CREATE TABLE IF NOT EXISTS viewer_session_stats (" +
            "session_id TEXT NOT NULL, " +
            "viewer_id TEXT NOT NULL, " +
            "hey_count INTEGER NOT NULL DEFAULT 0, " +
            "last_hey_at_ms INTEGER, " +
            "PRIMARY KEY (session_id, viewer_id), " +
            "FOREIGN KEY (session_id) REFERENCES live_sessions(session_id), " +
            "FOREIGN KEY (viewer_id) REFERENCES viewers(viewer_id))";
        private const string CreateGiftEventsSql =
            "CREATE TABLE IF NOT EXISTS gift_events (" +
            "event_id TEXT PRIMARY KEY NOT NULL, " +
            "session_id TEXT NOT NULL, " +
            "viewer_id TEXT, " +
            "gift_id TEXT, " +
            "gift_name TEXT, " +
            "gift_count INTEGER NOT NULL, " +
            "gift_coins INTEGER NOT NULL, " +
            "timestamp_ms INTEGER NOT NULL, " +
            "FOREIGN KEY (session_id) REFERENCES live_sessions(session_id), " +
            "FOREIGN KEY (viewer_id) REFERENCES viewers(viewer_id))";
        private const string CreateViewerSessionIndexSql =
            "CREATE INDEX IF NOT EXISTS idx_viewer_session_stats_viewer_id " +
            "ON viewer_session_stats(viewer_id)";
        private const string CreateGiftSessionIndexSql =
            "CREATE INDEX IF NOT EXISTS idx_gift_events_session_id " +
            "ON gift_events(session_id)";
        private const string CreateGiftViewerIndexSql =
            "CREATE INDEX IF NOT EXISTS idx_gift_events_viewer_id " +
            "ON gift_events(viewer_id)";

        public static void Initialize(SQLiteConnection connection)
        {
            if (connection == null)
                throw new ArgumentNullException(nameof(connection));

            connection.Execute(EnableForeignKeysSql);
            connection.BeginTransaction();
            try
            {
                connection.Execute(CreateSchemaInfoSql);
                var versions = connection.Query<SchemaInfoRecord>(
                    "SELECT schema_version FROM schema_info");
                if (versions.Count > 1)
                    throw new InvalidOperationException("schema_info contains multiple schema versions.");

                if (versions.Count == 1 && versions[0].SchemaVersion > CurrentSchemaVersion)
                    throw new InvalidOperationException(
                        "Database schema version " + versions[0].SchemaVersion +
                        " is newer than supported version " + CurrentSchemaVersion + ".");

                if (versions.Count == 1 && versions[0].SchemaVersion < CurrentSchemaVersion)
                    throw new InvalidOperationException(
                        "Database schema version " + versions[0].SchemaVersion +
                        " is older than supported version " + CurrentSchemaVersion + ".");

                if (versions.Count == 0)
                    connection.Execute(InsertSchemaInfoSql, CurrentSchemaVersion);

                connection.Execute(CreateLiveSessionsSql);
                connection.Execute(CreateViewersSql);
                connection.Execute(CreateViewerSessionStatsSql);
                connection.Execute(CreateGiftEventsSql);
                connection.Execute(CreateViewerSessionIndexSql);
                connection.Execute(CreateGiftSessionIndexSql);
                connection.Execute(CreateGiftViewerIndexSql);
                connection.Commit();
            }
            catch
            {
                if (connection.IsInTransaction)
                    connection.Rollback();
                throw;
            }
        }

        public static int GetSchemaVersion(SQLiteConnection connection)
        {
            var versions = connection.Query<SchemaInfoRecord>(
                "SELECT schema_version FROM schema_info");
            if (versions.Count != 1)
                throw new InvalidOperationException("Expected exactly one schema version.");

            return versions[0].SchemaVersion;
        }

        public static string[] GetRequiredTableNames()
        {
            return RequiredTableNames.ToArray();
        }

        public static bool HasTable(SQLiteConnection connection, string tableName)
        {
            var rows = connection.Query<DatabaseObjectNameRecord>(
                "SELECT name FROM sqlite_master WHERE type = 'table' AND name = ?",
                tableName);
            return rows.Count == 1;
        }

        private sealed class DatabaseObjectNameRecord
        {
            public string name { get; set; }
        }
    }
}
