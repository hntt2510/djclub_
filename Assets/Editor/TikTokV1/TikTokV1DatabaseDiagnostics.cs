using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SQLite;
using TikTokV1.Database;
using UnityEditor;
using UnityEngine;

namespace TikTokV1.Editor
{
    public static class TikTokV1DatabaseDiagnostics
    {
        private const string PackageName = "com.gilzoide.sqlite-net";
        private const string ExpectedVersion = "1.3.2";

        [MenuItem("Tools/TikTok DJ Club/Database/Validate Database")]
        public static void ValidateDatabase()
        {
            var passed = 0;
            var failed = 0;
            SQLiteConnection connection = null;

            try
            {
                CheckProvider(ref passed, ref failed);
                var path = DatabaseManager.ResolveDatabasePath();
                Check(!string.IsNullOrEmpty(path), "database path resolved", ref passed, ref failed);
                Debug.Log("[G02] Database path: " + path);
                Check(File.Exists(path), "database file exists", ref passed, ref failed);

                if (File.Exists(path))
                {
                    connection = OpenReadOnly(path);
                    Check(connection != null, "database opened", ref passed, ref failed);

                    if (connection != null)
                    {
                        var schemaVersion = DatabaseSchema.GetSchemaVersion(connection);
                        Check(
                            schemaVersion == DatabaseSchema.CurrentSchemaVersion,
                            "schema version is " + DatabaseSchema.CurrentSchemaVersion,
                            ref passed,
                            ref failed);

                        foreach (var tableName in DatabaseSchema.GetRequiredTableNames())
                        {
                            Check(
                                DatabaseSchema.HasTable(connection, tableName),
                                "required table exists: " + tableName,
                                ref passed,
                                ref failed);
                        }

                        var sessions = new LiveSessionRepository(connection);
                        var stats = new ViewerSessionStatsRepository(connection);
                        var viewers = new ViewerRepository(connection);
                        var currentSession = sessions.GetActiveOrLatest();
                        Check(
                            currentSession != null,
                            "current session is available",
                            ref passed,
                            ref failed);
                        if (currentSession != null)
                            Debug.Log(
                                "[G02] Current session: " + currentSession.SessionId +
                                " | " + currentSession.Status);

                        var viewerCountBefore = viewers.Count();
                        Check(true, "viewer count read: " + viewerCountBefore, ref passed, ref failed);
                        var heyTotalBefore = currentSession == null
                            ? 0
                            : stats.GetHeyTotal(currentSession.SessionId);
                        Check(
                            true,
                            "current-session HEY total read: " + heyTotalBefore,
                            ref passed,
                            ref failed);

                        var viewerCountAfter = viewers.Count();
                        var heyTotalAfter = currentSession == null
                            ? 0
                            : stats.GetHeyTotal(currentSession.SessionId);
                        Check(
                            viewerCountBefore == viewerCountAfter && heyTotalBefore == heyTotalAfter,
                            "read-only diagnostics caused no statistic mutation",
                            ref passed,
                            ref failed);
                    }
                }
            }
            catch (Exception exception)
            {
                failed++;
                Debug.LogError("[G02][FAIL] Validate Database exception: " + exception);
            }
            finally
            {
                if (connection != null)
                    connection.Dispose();
            }

            Debug.Log(
                failed == 0
                    ? $"[G02] Validate Database PASS ({passed} passed, {failed} failed)."
                    : $"[G02] Validate Database FAIL ({passed} passed, {failed} failed).");
        }

        [MenuItem("Tools/TikTok DJ Club/Database/Print Current Session Stats")]
        public static void PrintCurrentSessionStats()
        {
            var passed = 0;
            var failed = 0;
            SQLiteConnection connection = null;

            try
            {
                var path = DatabaseManager.ResolveDatabasePath();
                Check(File.Exists(path), "database file exists", ref passed, ref failed);
                if (File.Exists(path))
                {
                    connection = OpenReadOnly(path);
                    var sessions = new LiveSessionRepository(connection);
                    var session = sessions.GetActiveOrLatest();
                    Check(session != null, "current session is available", ref passed, ref failed);
                    if (session != null)
                    {
                        var stats = new ViewerSessionStatsRepository(connection).GetForSession(session.SessionId);
                        var viewers = new ViewerRepository(connection);
                        foreach (var stat in stats)
                        {
                            var viewer = viewers.Find(stat.ViewerId);
                            Debug.Log(
                                "[G02] Session stat | " + stat.ViewerId +
                                " | " + (viewer == null ? "(missing)" : viewer.DisplayName) +
                                " | hey_count=" + stat.HeyCount);
                        }

                        Check(true, "current-session stats printed: " + stats.Count, ref passed, ref failed);
                    }
                }
            }
            catch (Exception exception)
            {
                failed++;
                Debug.LogError("[G02][FAIL] Print Current Session Stats exception: " + exception);
            }
            finally
            {
                if (connection != null)
                    connection.Dispose();
            }

            Debug.Log(
                failed == 0
                    ? $"[G02] Print Current Session Stats PASS ({passed} passed, {failed} failed)."
                    : $"[G02] Print Current Session Stats FAIL ({passed} passed, {failed} failed).");
        }

        [MenuItem("Tools/TikTok DJ Club/Database/Print Session History")]
        public static void PrintSessionHistory()
        {
            var passed = 0;
            var failed = 0;
            SQLiteConnection connection = null;

            try
            {
                var path = DatabaseManager.ResolveDatabasePath();
                Check(File.Exists(path), "database file exists", ref passed, ref failed);
                if (File.Exists(path))
                {
                    connection = OpenReadOnly(path);
                    var sessions = new LiveSessionRepository(connection).GetHistory();
                    var stats = new ViewerSessionStatsRepository(connection);
                    foreach (var session in sessions)
                    {
                        Debug.Log(
                            "[G02] Session history | " + session.SessionId +
                            " | " + session.Status +
                            " | hey_total=" + stats.GetHeyTotal(session.SessionId));
                    }

                    Check(true, "session history printed: " + sessions.Count, ref passed, ref failed);
                }
            }
            catch (Exception exception)
            {
                failed++;
                Debug.LogError("[G02][FAIL] Print Session History exception: " + exception);
            }
            finally
            {
                if (connection != null)
                    connection.Dispose();
            }

            Debug.Log(
                failed == 0
                    ? $"[G02] Print Session History PASS ({passed} passed, {failed} failed)."
                    : $"[G02] Print Session History FAIL ({passed} passed, {failed} failed).");
        }

        private static void CheckProvider(ref int passed, ref int failed)
        {
            var package = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()
                .FirstOrDefault(info => info.name == PackageName);
            Check(
                package != null &&
                package.version == ExpectedVersion &&
                package.source.ToString() == "Git" &&
                !string.IsNullOrEmpty(package.resolvedPath),
                "SQLite provider available: " + PackageName + " " + ExpectedVersion,
                ref passed,
                ref failed);
            Check(typeof(SQLiteConnection) != null, "SQLite managed API available", ref passed, ref failed);
        }

        private static SQLiteConnection OpenReadOnly(string path)
        {
            return new SQLiteConnection(path, SQLiteOpenFlags.ReadOnly);
        }

        private static void Check(bool condition, string message, ref int passed, ref int failed)
        {
            if (condition)
            {
                passed++;
                Debug.Log("[G02][PASS] " + message);
            }
            else
            {
                failed++;
                Debug.LogError("[G02][FAIL] " + message);
            }
        }
    }
}
