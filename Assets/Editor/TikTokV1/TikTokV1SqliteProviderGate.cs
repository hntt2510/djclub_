using System;
using System.Linq;
using SQLite;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace TikTokV1.Editor
{
    public static class TikTokV1SqliteProviderGate
    {
        private const string PackageName = "com.gilzoide.sqlite-net";
        private const string ExpectedVersion = "1.3.2";

        [MenuItem("Tools/TikTok DJ Club/Database/Run SQLite Provider Gate")]
        public static void Run()
        {
            var passed = 0;
            var failed = 0;

            try
            {
                var package = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()
                    .FirstOrDefault(info => info.name == PackageName);

                Check(
                    package != null &&
                    package.version == ExpectedVersion &&
                    package.source.ToString() == "Git" &&
                    !string.IsNullOrEmpty(package.resolvedPath),
                    "com.gilzoide.sqlite-net 1.3.2 resolved",
                    ref passed,
                    ref failed);

                Check(
                    typeof(SQLiteConnection) != null,
                    "SQLite managed API available",
                    ref passed,
                    ref failed);

                SQLiteConnection connection = null;
                try
                {
                    connection = new SQLiteConnection(":memory:");
                    Check(true, "in-memory database opened", ref passed, ref failed);

                    connection.Execute(
                        "CREATE TABLE provider_gate (id INTEGER PRIMARY KEY, value TEXT NOT NULL)");
                    Check(true, "native SQLite backend loaded", ref passed, ref failed);
                    Check(true, "temporary table created", ref passed, ref failed);

                    connection.Execute(
                        "INSERT INTO provider_gate (value) VALUES (?)",
                        "provider-gate");

                    var rows = connection.Query<ProviderProbeRow>(
                        "SELECT id, value FROM provider_gate WHERE value = ?",
                        "provider-gate");

                    Check(
                        rows.Count == 1 &&
                        rows[0].id == 1 &&
                        rows[0].value == "provider-gate",
                        "create/insert/query probe succeeded",
                        ref passed,
                        ref failed);
                }
                finally
                {
                    if (connection != null)
                    {
                        connection.Dispose();
                        Check(true, "SQLite connection disposed", ref passed, ref failed);
                    }
                }
            }
            catch (Exception exception)
            {
                failed++;
                Debug.LogError("[G02][FAIL] provider gate exception: " + exception);
            }

            Debug.Log(
                failed == 0
                    ? $"[G02] Provider gate PASS ({passed} passed, {failed} failed)."
                    : $"[G02] Provider gate FAIL ({passed} passed, {failed} failed). Stop G02 before schema implementation.");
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

        private sealed class ProviderProbeRow
        {
            public int id { get; set; }
            public string value { get; set; }
        }
    }
}
