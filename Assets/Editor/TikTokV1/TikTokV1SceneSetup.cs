using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TikTokV1.Core;
using TikTokV1.Database;
using TikTokV1.Simulation;

namespace TikTokV1.Editor
{
    public static class TikTokV1SceneSetup
    {
        private const string OriginalScenePath = "Assets/Scenes/DJ_Club.unity";
        private const string TikTokScenePath = "Assets/Scenes/DJ_Club_TikTok.unity";
        private const string LoadingScenePath = "Assets/Scenes/Loading.unity";
        private const string LegacySocketName = "LoliSocketServer";
        private const string TikTokRootName = "TikTokV1";
        private const string ManagerName = "LiveEventManager";
        private const string SimulatorName = "LiveEventSimulator";
        private const string DatabaseManagerName = "DatabaseManager";
        private const string LiveEventPersistenceName = "LiveEventPersistence";

        [MenuItem("Tools/TikTok DJ Club/Setup V1 Foundation")]
        public static void SetupV1Foundation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[G01][FAIL] Exit Play Mode before running setup.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[G01][FAIL] Setup cancelled because modified scenes were not saved.");
                return;
            }

            var createdObjects = new List<GameObject>();
            var createdComponents = new List<Component>();
            var createdTikTokScene = false;
            var targetSceneSaved = false;
            Scene tikTokScene = default(Scene);

            try
            {
                var tikTokSceneExisted = File.Exists(ProjectAbsolutePath(TikTokScenePath));
                EnsureSceneAssetExists();
                createdTikTokScene = !tikTokSceneExisted;

                var loadingScene = OpenLoadedOrAdditive(LoadingScenePath, out var loadingOpenedHere);
                try
                {
                    var loads = GetAllGameObjects(loadingScene)
                        .SelectMany(go => go.GetComponents<global::Load>())
                        .ToList();

                    if (loads.Count != 1)
                    {
                        LogCountFailure("Load component in Loading scene", loads.Count, loads.Cast<UnityEngine.Object>());
                        throw new InvalidOperationException("Loading scene must contain exactly one Load component.");
                    }
                }
                finally
                {
                    CloseIfOpenedHere(loadingScene, loadingOpenedHere);
                }

                tikTokScene = EditorSceneManager.OpenScene(TikTokScenePath, OpenSceneMode.Single);
                EnsureNoTikTokDuplicates(tikTokScene);

                var allObjects = GetAllGameObjects(tikTokScene);
                foreach (var legacySocket in allObjects.Where(go => go.name == LegacySocketName))
                {
                    if (legacySocket.activeSelf)
                    {
                        Undo.RecordObject(legacySocket, "Disable legacy LoliSocketServer");
                        legacySocket.SetActive(false);
                    }
                }

                var root = EnsureRoot(tikTokScene, createdObjects);
                EnsureRuntimeObject<LiveEventManager>(
                    tikTokScene,
                    root,
                    ManagerName,
                    createdObjects,
                    createdComponents);
                EnsureRuntimeObject<LiveEventSimulator>(
                    tikTokScene,
                    root,
                    SimulatorName,
                    createdObjects,
                    createdComponents);

                var databaseManagerObject = EnsureRuntimeObject<DatabaseManager>(
                    tikTokScene,
                    root,
                    DatabaseManagerName,
                    createdObjects,
                    createdComponents);
                var persistenceObject = EnsureRuntimeObject<LiveEventPersistence>(
                    tikTokScene,
                    root,
                    LiveEventPersistenceName,
                    createdObjects,
                    createdComponents);
                WireDatabaseManager(
                    persistenceObject.GetComponent<LiveEventPersistence>(),
                    databaseManagerObject.GetComponent<DatabaseManager>());

                EditorSceneManager.MarkSceneDirty(tikTokScene);
                if (!EditorSceneManager.SaveScene(tikTokScene))
                {
                    throw new InvalidOperationException("Could not save DJ_Club_TikTok.unity.");
                }

                targetSceneSaved = true;

                loadingScene = EditorSceneManager.OpenScene(LoadingScenePath, OpenSceneMode.Additive);
                var load = GetAllGameObjects(loadingScene)
                    .SelectMany(go => go.GetComponents<global::Load>())
                    .Single();
                Undo.RecordObject(load, "Route Loading scene to TikTok V1");
                load.nextSceneName = "DJ_Club_TikTok";
                EditorUtility.SetDirty(load);
                EditorSceneManager.MarkSceneDirty(loadingScene);
                if (!EditorSceneManager.SaveScene(loadingScene))
                {
                    throw new InvalidOperationException("Could not save Loading.unity.");
                }

                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(LoadingScenePath, true),
                    new EditorBuildSettingsScene(TikTokScenePath, true)
                };
                AssetDatabase.SaveAssets();

                EditorSceneManager.OpenScene(TikTokScenePath, OpenSceneMode.Single);
                Debug.Log("[G01][PASS] Setup V1 Foundation complete.");
            }
            catch (Exception exception)
            {
                Debug.LogError("[G01][FAIL] Setup aborted: " + exception.Message);

                for (var i = createdComponents.Count - 1; i >= 0; i--)
                {
                    if (createdComponents[i] != null)
                        UnityEngine.Object.DestroyImmediate(createdComponents[i]);
                }

                for (var i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }

                if (targetSceneSaved && tikTokScene.IsValid() && tikTokScene.isLoaded)
                {
                    EditorSceneManager.MarkSceneDirty(tikTokScene);
                    EditorSceneManager.SaveScene(tikTokScene);
                }

                if (createdTikTokScene)
                    AssetDatabase.DeleteAsset(TikTokScenePath);
            }
        }

        [MenuItem("Tools/TikTok DJ Club/Validate V1 Foundation")]
        public static void ValidateV1Foundation()
        {
            var passed = 0;
            var failed = 0;

            Check(File.Exists(ProjectAbsolutePath(OriginalScenePath)), "DJ_Club.unity exists", ref passed, ref failed);
            Check(File.Exists(ProjectAbsolutePath(TikTokScenePath)), "DJ_Club_TikTok.unity exists", ref passed, ref failed);
            Check(File.Exists(ProjectAbsolutePath(LoadingScenePath)), "Loading.unity exists", ref passed, ref failed);
            CheckScript("Assets/Scripts/TiktokV1/Core/LiveEvent.cs", typeof(LiveEvent), ref passed, ref failed);
            CheckScript("Assets/Scripts/TiktokV1/Core/LiveEventManager.cs", typeof(LiveEventManager), ref passed, ref failed);
            CheckScript("Assets/Scripts/TiktokV1/Simulation/LiveEventSimulator.cs", typeof(LiveEventSimulator), ref passed, ref failed);
            CheckScript("Assets/Scripts/TiktokV1/Database/DatabaseManager.cs", typeof(DatabaseManager), ref passed, ref failed);
            CheckScript("Assets/Scripts/TiktokV1/Database/LiveEventPersistence.cs", typeof(LiveEventPersistence), ref passed, ref failed);

            Scene tikTokScene = default(Scene);
            Scene loadingScene = default(Scene);
            var tikTokOpenedHere = false;
            var loadingOpenedHere = false;

            try
            {
                if (File.Exists(ProjectAbsolutePath(TikTokScenePath)))
                {
                    tikTokScene = OpenLoadedOrAdditive(TikTokScenePath, out tikTokOpenedHere);
                    ValidateTikTokScene(tikTokScene, ref passed, ref failed);
                }

                if (File.Exists(ProjectAbsolutePath(LoadingScenePath)))
                {
                    loadingScene = OpenLoadedOrAdditive(LoadingScenePath, out loadingOpenedHere);
                    ValidateLoadingScene(loadingScene, ref passed, ref failed);
                }
            }
            catch (Exception exception)
            {
                Check(false, "Scenes can be opened for validation: " + exception.Message, ref passed, ref failed);
            }
            finally
            {
                CloseIfOpenedHere(loadingScene, loadingOpenedHere);
                CloseIfOpenedHere(tikTokScene, tikTokOpenedHere);
            }

            var buildScenes = EditorBuildSettings.scenes ?? new EditorBuildSettingsScene[0];
            Check(buildScenes.Length == 2, "Build Settings contains exactly two scenes", ref passed, ref failed);
            CheckBuildScene(buildScenes, 0, LoadingScenePath, ref passed, ref failed);
            CheckBuildScene(buildScenes, 1, TikTokScenePath, ref passed, ref failed);
            Check(
                !buildScenes.Any(scene => scene.enabled && scene.path == OriginalScenePath),
                "DJ_Club.unity is not an enabled runtime scene",
                ref passed,
                ref failed);

            Debug.Log(
                failed == 0
                    ? $"[G01] Validation PASS ({passed} passed, {failed} failed)."
                    : $"[G01] Validation FAIL ({passed} passed, {failed} failed).");
        }

        private static void EnsureSceneAssetExists()
        {
            if (File.Exists(ProjectAbsolutePath(TikTokScenePath)))
                return;

            if (!File.Exists(ProjectAbsolutePath(OriginalScenePath)))
                throw new FileNotFoundException("Original scene is missing.", OriginalScenePath);

            if (!AssetDatabase.CopyAsset(OriginalScenePath, TikTokScenePath))
                throw new InvalidOperationException("Could not copy the original scene to the TikTok scene path.");

            AssetDatabase.Refresh();
        }

        private static void EnsureNoTikTokDuplicates(Scene scene)
        {
            var allObjects = GetAllGameObjects(scene);
            var errors = new List<string>();

            var roots = allObjects.Where(go => go.name == TikTokRootName).ToList();
            var managerObjects = allObjects.Where(go => go.name == ManagerName).ToList();
            var simulatorObjects = allObjects.Where(go => go.name == SimulatorName).ToList();
            var databaseManagerObjects = allObjects.Where(go => go.name == DatabaseManagerName).ToList();
            var persistenceObjects = allObjects.Where(go => go.name == LiveEventPersistenceName).ToList();
            var managers = allObjects.SelectMany(go => go.GetComponents<LiveEventManager>()).ToList();
            var simulators = allObjects.SelectMany(go => go.GetComponents<LiveEventSimulator>()).ToList();
            var databaseManagers = allObjects.SelectMany(go => go.GetComponents<DatabaseManager>()).ToList();
            var persistences = allObjects.SelectMany(go => go.GetComponents<LiveEventPersistence>()).ToList();

            AddDuplicateError("TikTokV1 root", roots, errors);
            AddDuplicateError("LiveEventManager GameObject", managerObjects, errors);
            AddDuplicateError("LiveEventSimulator GameObject", simulatorObjects, errors);
            AddDuplicateError("DatabaseManager GameObject", databaseManagerObjects, errors);
            AddDuplicateError("LiveEventPersistence GameObject", persistenceObjects, errors);
            AddDuplicateError("LiveEventManager component", managers, errors);
            AddDuplicateError("LiveEventSimulator component", simulators, errors);
            AddDuplicateError("DatabaseManager component", databaseManagers, errors);
            AddDuplicateError("LiveEventPersistence component", persistences, errors);

            if (managers.Count == 1 && managerObjects.Count == 1 && managers[0].gameObject != managerObjects[0])
            {
                errors.Add("LiveEventManager component and named GameObject are different objects.");
                Debug.LogError("[G01][FAIL] LiveEventManager component candidate: " + GetHierarchyPath(managers[0].gameObject));
                Debug.LogError("[G01][FAIL] LiveEventManager named object candidate: " + GetHierarchyPath(managerObjects[0]));
            }

            if (simulators.Count == 1 && simulatorObjects.Count == 1 && simulators[0].gameObject != simulatorObjects[0])
            {
                errors.Add("LiveEventSimulator component and named GameObject are different objects.");
                Debug.LogError("[G01][FAIL] LiveEventSimulator component candidate: " + GetHierarchyPath(simulators[0].gameObject));
                Debug.LogError("[G01][FAIL] LiveEventSimulator named object candidate: " + GetHierarchyPath(simulatorObjects[0]));
            }

            if (databaseManagers.Count == 1 && databaseManagerObjects.Count == 1 && databaseManagers[0].gameObject != databaseManagerObjects[0])
            {
                errors.Add("DatabaseManager component and named GameObject are different objects.");
                Debug.LogError("[G02][FAIL] DatabaseManager component candidate: " + GetHierarchyPath(databaseManagers[0].gameObject));
                Debug.LogError("[G02][FAIL] DatabaseManager named object candidate: " + GetHierarchyPath(databaseManagerObjects[0]));
            }

            if (persistences.Count == 1 && persistenceObjects.Count == 1 && persistences[0].gameObject != persistenceObjects[0])
            {
                errors.Add("LiveEventPersistence component and named GameObject are different objects.");
                Debug.LogError("[G02][FAIL] LiveEventPersistence component candidate: " + GetHierarchyPath(persistences[0].gameObject));
                Debug.LogError("[G02][FAIL] LiveEventPersistence named object candidate: " + GetHierarchyPath(persistenceObjects[0]));
            }

            if (errors.Count > 0)
                throw new InvalidOperationException("Duplicate or conflicting TikTokV1 objects were found. See the hierarchy paths above.");
        }

        private static GameObject EnsureRoot(Scene scene, List<GameObject> createdObjects)
        {
            var root = GetAllGameObjects(scene).SingleOrDefault(go => go.name == TikTokRootName);
            if (root == null)
            {
                root = new GameObject(TikTokRootName);
                SceneManager.MoveGameObjectToScene(root, scene);
                createdObjects.Add(root);
                return root;
            }

            if (root.transform.parent != null)
            {
                Undo.RecordObject(root.transform, "Move TikTokV1 to scene root");
                root.transform.SetParent(null, true);
            }

            return root;
        }

        private static GameObject EnsureRuntimeObject<T>(
            Scene scene,
            GameObject root,
            string objectName,
            List<GameObject> createdObjects,
            List<Component> createdComponents)
            where T : MonoBehaviour
        {
            var allObjects = GetAllGameObjects(scene);
            var component = allObjects
                .SelectMany(go => go.GetComponents<T>())
                .SingleOrDefault();
            var namedObject = allObjects.SingleOrDefault(go => go.name == objectName);
            var target = component != null ? component.gameObject : namedObject;

            if (target == null)
            {
                target = new GameObject(objectName);
                SceneManager.MoveGameObjectToScene(target, scene);
                createdObjects.Add(target);
            }
            else if (target.name != objectName)
            {
                Undo.RecordObject(target, "Name TikTokV1 runtime object");
                target.name = objectName;
            }

            if (target.transform.parent != root.transform)
            {
                Undo.RecordObject(target.transform, "Parent TikTokV1 runtime object");
                target.transform.SetParent(root.transform, false);
            }

            var components = target.GetComponents<T>();
            if (components.Length == 0)
            {
                var added = target.AddComponent<T>();
                createdComponents.Add(added);
            }

            return target;
        }

        private static void ValidateTikTokScene(Scene scene, ref int passed, ref int failed)
        {
            var allObjects = GetAllGameObjects(scene);
            Check(!scene.isDirty, "DJ_Club_TikTok.unity is saved", ref passed, ref failed);

            var legacySockets = allObjects.Where(go => go.name == LegacySocketName).ToList();
            Check(legacySockets.Count > 0, "LoliSocketServer exists in TikTok scene", ref passed, ref failed);
            Check(
                legacySockets.Count > 0 && legacySockets.All(go => !go.activeSelf),
                "LoliSocketServer disabled",
                ref passed,
                ref failed);
            foreach (var socket in legacySockets.Where(go => go.activeSelf))
                Debug.LogError("[G01][FAIL] Active LoliSocketServer: " + GetHierarchyPath(socket));

            var rootObjects = allObjects.Where(go => go.name == TikTokRootName).ToList();
            Check(rootObjects.Count == 1, "Exactly one TikTokV1 root exists", ref passed, ref failed);
            var root = rootObjects.Count == 1 ? rootObjects[0] : null;
            Check(root != null && root.transform.parent == null, "TikTokV1 is a scene root", ref passed, ref failed);

            var managerObjects = allObjects.Where(go => go.name == ManagerName).ToList();
            var managers = allObjects.SelectMany(go => go.GetComponents<LiveEventManager>()).ToList();
            Check(managerObjects.Count == 1, "Exactly one LiveEventManager GameObject exists", ref passed, ref failed);
            Check(managers.Count == 1, "Exactly one LiveEventManager component exists", ref passed, ref failed);
            var manager = managers.Count == 1 ? managers[0] : null;
            var managerObject = managerObjects.Count == 1 ? managerObjects[0] : null;
            Check(
                manager != null && root != null && manager.gameObject == managerObject && manager.transform.parent == root.transform,
                "LiveEventManager is attached under TikTokV1",
                ref passed,
                ref failed);
            Check(manager != null && manager.enabled && manager.gameObject.activeInHierarchy, "LiveEventManager is enabled", ref passed, ref failed);

            var simulatorObjects = allObjects.Where(go => go.name == SimulatorName).ToList();
            var simulators = allObjects.SelectMany(go => go.GetComponents<LiveEventSimulator>()).ToList();
            Check(simulatorObjects.Count == 1, "Exactly one LiveEventSimulator GameObject exists", ref passed, ref failed);
            Check(simulators.Count == 1, "Exactly one LiveEventSimulator component exists", ref passed, ref failed);
            var simulator = simulators.Count == 1 ? simulators[0] : null;
            var simulatorObject = simulatorObjects.Count == 1 ? simulatorObjects[0] : null;
            Check(
                simulator != null && root != null && simulator.gameObject == simulatorObject && simulator.transform.parent == root.transform,
                "LiveEventSimulator is attached under TikTokV1",
                ref passed,
                ref failed);
            Check(simulator != null && simulator.enabled && simulator.gameObject.activeInHierarchy, "LiveEventSimulator is enabled", ref passed, ref failed);

            var databaseManagerObjects = allObjects.Where(go => go.name == DatabaseManagerName).ToList();
            var databaseManagers = allObjects.SelectMany(go => go.GetComponents<DatabaseManager>()).ToList();
            Check(databaseManagerObjects.Count == 1, "Exactly one DatabaseManager GameObject exists", ref passed, ref failed);
            Check(databaseManagers.Count == 1, "Exactly one DatabaseManager component exists", ref passed, ref failed);
            var databaseManager = databaseManagers.Count == 1 ? databaseManagers[0] : null;
            var databaseManagerObject = databaseManagerObjects.Count == 1 ? databaseManagerObjects[0] : null;
            Check(
                databaseManager != null && root != null && databaseManager.gameObject == databaseManagerObject && databaseManager.transform.parent == root.transform,
                "DatabaseManager is attached under TikTokV1",
                ref passed,
                ref failed);
            Check(databaseManager != null && databaseManager.enabled && databaseManager.gameObject.activeInHierarchy, "DatabaseManager is enabled", ref passed, ref failed);

            var persistenceObjects = allObjects.Where(go => go.name == LiveEventPersistenceName).ToList();
            var persistences = allObjects.SelectMany(go => go.GetComponents<LiveEventPersistence>()).ToList();
            Check(persistenceObjects.Count == 1, "Exactly one LiveEventPersistence GameObject exists", ref passed, ref failed);
            Check(persistences.Count == 1, "Exactly one LiveEventPersistence component exists", ref passed, ref failed);
            var persistence = persistences.Count == 1 ? persistences[0] : null;
            var persistenceObject = persistenceObjects.Count == 1 ? persistenceObjects[0] : null;
            Check(
                persistence != null && root != null && persistence.gameObject == persistenceObject && persistence.transform.parent == root.transform,
                "LiveEventPersistence is attached under TikTokV1",
                ref passed,
                ref failed);
            Check(persistence != null && persistence.enabled && persistence.gameObject.activeInHierarchy, "LiveEventPersistence is enabled", ref passed, ref failed);
            Check(
                persistence != null && databaseManager != null && persistence.DatabaseManager == databaseManager,
                "LiveEventPersistence references the unique DatabaseManager",
                ref passed,
                ref failed);
        }

        private static void ValidateLoadingScene(Scene scene, ref int passed, ref int failed)
        {
            Check(!scene.isDirty, "Loading.unity is saved", ref passed, ref failed);
            var loads = GetAllGameObjects(scene)
                .SelectMany(go => go.GetComponents<global::Load>())
                .ToList();
            Check(loads.Count == 1, "Exactly one Load component exists", ref passed, ref failed);
            Check(
                loads.Count == 1 && loads[0].nextSceneName == "DJ_Club_TikTok",
                "Loading -> DJ_Club_TikTok",
                ref passed,
                ref failed);
        }

        private static void CheckScript(string path, Type expectedType, ref int passed, ref int failed)
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            Check(
                script != null && script.GetClass() == expectedType,
                path + " imports as " + expectedType.Name,
                ref passed,
                ref failed);
        }

        private static void CheckBuildScene(
            EditorBuildSettingsScene[] scenes,
            int index,
            string expectedPath,
            ref int passed,
            ref int failed)
        {
            var valid = scenes.Length > index && scenes[index].enabled && scenes[index].path == expectedPath;
            Check(valid, "Build Settings index " + index + " -> " + expectedPath, ref passed, ref failed);
        }

        private static void WireDatabaseManager(LiveEventPersistence persistence, DatabaseManager databaseManager)
        {
            if (persistence == null || databaseManager == null)
                throw new InvalidOperationException("Could not resolve database components for wiring.");

            var serializedObject = new SerializedObject(persistence);
            var property = serializedObject.FindProperty("databaseManager");
            if (property == null)
                throw new InvalidOperationException("LiveEventPersistence databaseManager field is missing.");

            if (property.objectReferenceValue != databaseManager)
            {
                Undo.RecordObject(persistence, "Wire LiveEventPersistence database manager");
                property.objectReferenceValue = databaseManager;
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void Check(bool condition, string message, ref int passed, ref int failed)
        {
            if (condition)
            {
                passed++;
                Debug.Log("[G01][PASS] " + message);
            }
            else
            {
                failed++;
                Debug.LogError("[G01][FAIL] " + message);
            }
        }

        private static void AddDuplicateError<T>(string label, IReadOnlyCollection<T> items, List<string> errors)
            where T : UnityEngine.Object
        {
            if (items.Count <= 1)
                return;

            errors.Add(label);
            Debug.LogError($"[G01][FAIL] Duplicate {label}: found {items.Count}.");
            foreach (var item in items)
            {
                var gameObject = item as GameObject;
                var component = item as Component;
                var path = gameObject != null
                    ? GetHierarchyPath(gameObject) + " (GameObject)"
                    : component != null
                        ? GetHierarchyPath(component.gameObject) + " (" + component.GetType().Name + ")"
                        : item.name;
                Debug.LogError("[G01][FAIL] Duplicate candidate: " + path);
            }
        }

        private static void LogCountFailure(string label, int count, IEnumerable<UnityEngine.Object> objects)
        {
            Debug.LogError($"[G01][FAIL] {label}: found {count}, expected exactly one.");
            foreach (var item in objects)
            {
                var gameObject = item as GameObject;
                var component = item as Component;
                var path = gameObject != null
                    ? GetHierarchyPath(gameObject)
                    : component != null
                        ? GetHierarchyPath(component.gameObject) + " (" + component.GetType().Name + ")"
                        : item.name;
                Debug.LogError("[G01][FAIL] Candidate: " + path);
            }
        }

        private static Scene OpenLoadedOrAdditive(string path, out bool openedHere)
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var loadedScene = SceneManager.GetSceneAt(i);
                if (loadedScene.path == path)
                {
                    openedHere = false;
                    return loadedScene;
                }
            }

            openedHere = true;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static void CloseIfOpenedHere(Scene scene, bool openedHere)
        {
            if (openedHere && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }

        private static List<GameObject> GetAllGameObjects(Scene scene)
        {
            var result = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
                AddHierarchy(root.transform, result);
            return result;
        }

        private static void AddHierarchy(Transform transform, List<GameObject> result)
        {
            result.Add(transform.gameObject);
            for (var i = 0; i < transform.childCount; i++)
                AddHierarchy(transform.GetChild(i), result);
        }

        private static string GetHierarchyPath(GameObject gameObject)
        {
            var names = new List<string>();
            var current = gameObject.transform;
            while (current != null)
            {
                names.Add(current.name);
                current = current.parent;
            }

            names.Reverse();
            return string.Join("/", names.ToArray());
        }

        private static string ProjectAbsolutePath(string assetPath)
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }
    }
}
