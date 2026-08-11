using System;
using System.Collections.Generic;
using System.IO;
using SQLite;
using TikTokV1.Core;
using UnityEngine;

namespace TikTokV1.Database
{
    public sealed class DatabaseManager : MonoBehaviour
    {
        private SQLiteConnection connection;
        private LiveSessionRepository liveSessionRepository;
        private ViewerRepository viewerRepository;
        private ViewerSessionStatsRepository viewerSessionStatsRepository;
        private bool initialized;
        private bool sessionEnded;
        private bool pathLogged;

        public string DatabasePath { get; private set; }
        public string CurrentSessionId { get; private set; }
        public bool IsReady => initialized && connection != null && !sessionEnded;
        public SQLiteConnection Connection => connection;

        private void Awake()
        {
            InitializeDatabase();
        }

        private void Start()
        {
            StartSession();
        }

        private void OnApplicationQuit()
        {
            EndSessionAndDispose();
        }

        private void OnDestroy()
        {
            EndSessionAndDispose();
        }

        public static string ResolveDatabasePath()
        {
            return Path.Combine(Application.persistentDataPath, "djclub.db");
        }

        public bool TryPersistHey(string viewerId, string displayName, long timestampMs)
        {
            if (!IsReady || string.IsNullOrEmpty(CurrentSessionId))
            {
                Debug.LogError("[DB][FAIL] Cannot persist HEY because the database session is not ready.");
                return false;
            }

            try
            {
                connection.BeginTransaction();
                viewerRepository.Upsert(viewerId, displayName, timestampMs);
                viewerSessionStatsRepository.EnsureRow(CurrentSessionId, viewerId);
                var updated = viewerSessionStatsRepository.IncrementHey(
                    CurrentSessionId,
                    viewerId,
                    timestampMs);
                if (updated != 1)
                    throw new InvalidOperationException("The viewer session statistic row was not updated.");

                connection.Commit();
                return true;
            }
            catch (Exception exception)
            {
                if (connection != null && connection.IsInTransaction)
                    connection.Rollback();
                Debug.LogError("[DB][FAIL] HEY persistence failed: " + exception);
                return false;
            }
        }

        public List<ViewerSessionStatsRecord> GetCurrentSessionStats()
        {
            if (!IsReady || string.IsNullOrEmpty(CurrentSessionId))
                return new List<ViewerSessionStatsRecord>();
            return viewerSessionStatsRepository.GetForSession(CurrentSessionId);
        }

        public int GetCurrentSessionHeyTotal()
        {
            if (!IsReady || string.IsNullOrEmpty(CurrentSessionId))
                return 0;
            return viewerSessionStatsRepository.GetHeyTotal(CurrentSessionId);
        }

        public List<LiveSessionRecord> GetSessionHistory()
        {
            if (!initialized || connection == null)
                return new List<LiveSessionRecord>();
            return liveSessionRepository.GetHistory();
        }

        private void InitializeDatabase()
        {
            if (initialized)
                return;

            DatabasePath = ResolveDatabasePath();
            if (!pathLogged)
            {
                Debug.Log("[DB] Path: " + DatabasePath);
                pathLogged = true;
            }

            try
            {
                var parentDirectory = Path.GetDirectoryName(DatabasePath);
                if (!string.IsNullOrEmpty(parentDirectory))
                    Directory.CreateDirectory(parentDirectory);

                connection = new SQLiteConnection(DatabasePath);
                DatabaseSchema.Initialize(connection);
                liveSessionRepository = new LiveSessionRepository(connection);
                viewerRepository = new ViewerRepository(connection);
                viewerSessionStatsRepository = new ViewerSessionStatsRepository(connection);
                initialized = true;
                Debug.Log("[DB] Schema ready: v" + DatabaseSchema.CurrentSchemaVersion);
            }
            catch (Exception exception)
            {
                Debug.LogError("[DB][FAIL] Database initialization failed: " + exception);
                DisposeConnection();
            }
        }

        private void StartSession()
        {
            if (!initialized || connection == null || sessionEnded)
                return;

            try
            {
                CurrentSessionId = Guid.NewGuid().ToString("N");
                liveSessionRepository.Create(
                    CurrentSessionId,
                    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                Debug.Log("[DB] Session started: " + CurrentSessionId);
            }
            catch (Exception exception)
            {
                CurrentSessionId = null;
                Debug.LogError("[DB][FAIL] Session start failed: " + exception);
            }
        }

        private void EndSessionAndDispose()
        {
            if (sessionEnded)
                return;

            sessionEnded = true;
            try
            {
                if (connection != null && !string.IsNullOrEmpty(CurrentSessionId))
                {
                    liveSessionRepository.End(
                        CurrentSessionId,
                        DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                    Debug.Log("[DB] Session ended: " + CurrentSessionId);
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("[DB][FAIL] Session end failed: " + exception);
            }
            finally
            {
                DisposeConnection();
            }
        }

        private void DisposeConnection()
        {
            if (connection == null)
                return;

            try
            {
                connection.Dispose();
            }
            catch (Exception exception)
            {
                Debug.LogError("[DB][FAIL] SQLite connection dispose failed: " + exception);
            }
            finally
            {
                connection = null;
                initialized = false;
            }
        }
    }
}
