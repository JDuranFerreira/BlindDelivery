using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using BlindDelivery.Gameplay.Balance;
using BlindDelivery.Gameplay.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlindDelivery.Editor
{
    /// <summary>
    /// Phase 9 authoring entry point (Tech Plan §4.10): one click duplicates the level template
    /// prefab into a new scene, gives it a LevelData asset copied from a template level, and adds
    /// the scene to Build Settings. The designer then authors the layout with the existing
    /// PlatformBuilder and plays immediately. No procedural generation, no runtime code changes.
    /// </summary>
    public sealed class LevelAuthoringWindow : EditorWindow
    {
        const string LevelsFolder = "Assets/Data/Levels";
        const string TemplateLevelsFolder = "Assets/Resources/Levels/";
        const string EditorScene = "Assets/Scenes/Editor.unity";

        string levelName = "Level02";
        LevelData template = null;
        static bool showGuides = true;

        [MenuItem("BlindDelivery/Level Authoring/Open Editor Scene")]
        public static void OpenEditorScene()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Editor.unity", OpenSceneMode.Single);
        }

        [MenuItem("BlindDelivery/Level Authoring/Create Level...")]
        public static void Open()
        {
            GetWindow<LevelAuthoringWindow>("Create Level").Show();
        }

        void OnEnable()
        {
            if (template == null)
            {
                template = AssetDatabase.LoadAssetAtPath<LevelData>(LevelsFolder + "/MountainsTraining 1.asset");
                if (template == null)
                {
                    string[] guids = AssetDatabase.FindAssets("t:LevelData", new[] { LevelsFolder });
                    if (guids.Length > 0)
                    {
                        template = AssetDatabase.LoadAssetAtPath<LevelData>(AssetDatabase.GUIDToAssetPath(guids[0]));
                    }
                }
            }

            SceneView.duringSceneGui += DrawGuides;
        }

        void OnDisable()
        {
            SceneView.duringSceneGui -= DrawGuides;
        }

        /// <summary>Shows A, B and the safe-fall threshold while authoring a layout (Tech Plan §4.10).</summary>
        static void DrawGuides(SceneView view)
        {
            if (!showGuides || EditorApplication.isPlaying) return;
            Level level = Object.FindAnyObjectByType<Level>();
            if (level == null || level.StartPoint == null || level.EndPoint == null) return;

            Vector3 a = level.StartPoint.position;
            Vector3 b = level.EndPoint.position;
            Handles.color = Color.green;
            Handles.Label(a + Vector3.up * 0.4f, "A / Start");
            Handles.DrawWireDisc(a, Vector3.forward, 0.45f);
            Handles.color = Color.cyan;
            Handles.Label(b + Vector3.up * 0.4f, "B / End");
            Handles.DrawWireDisc(b, Vector3.forward, 0.45f);

            GameBalanceAsset balance = Object.FindAnyObjectByType<GameBalanceAsset>();
            int safeCells = balance != null ? balance.ToGameBalance().SafeFallHeightCells : 3;
            float limitY = a.y - safeCells; // platforms are one world unit per cell
            Handles.color = new Color(1f, 0.65f, 0f, 0.85f);
            Handles.DrawLine(new Vector3(-20f, limitY, 0f), new Vector3(20f, limitY, 0f));
            Handles.Label(new Vector3(-8f, limitY, 0f), "Safe fall: " + safeCells + " cells");
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("New level from template", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Creates Assets/Data/Levels/<Name>.asset and a runtime prefab in Resources/Levels by " +
                "cloning the template level, then opens the Editor scene ready to play the new level. " +
                "Edit the prefab directly — Gameplay loads prefabs, not scenes.",
                MessageType.Info);

            levelName = EditorGUILayout.TextField("Level name", levelName);
            template = (LevelData)EditorGUILayout.ObjectField("Template level", template, typeof(LevelData), false);
            showGuides = EditorGUILayout.Toggle("Show level guides", showGuides);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(levelName) || template == null))
            {
                if (GUILayout.Button("Create Level", GUILayout.Height(30)))
                {
                    try
                    {
                        string path = CreateLevel(levelName, template, true);
                        Debug.Log("[LevelAuthoring] Created " + path);
                    }
                    catch (System.Exception error)
                    {
                        Debug.LogError("[LevelAuthoring] " + error.Message);
                    }
                }
            }

            if (GUILayout.Button("Play Open Level"))
            {
                if (!EditorApplication.isPlaying)
                {
                    EditorSceneManager.SaveOpenScenes();
                    EditorApplication.isPlaying = true;
                }
            }

            if (GUILayout.Button("Validate All Levels"))
            {
                LevelValidator.ValidateAllLevels();
            }
        }

        /// <summary>
        /// Creates only the two runtime assets: LevelData plus the level prefab the Gameplay host
        /// loads. No authoring scene is created — scenes are hosts, not level content.
        /// Returns the new prefab path.
        /// </summary>
        public static string CreateLevel(string requestedName, LevelData source, bool openScene)
        {
            if (source == null) throw new System.ArgumentException("A template LevelData is required.", nameof(source));

            string name = Regex.Replace(requestedName ?? string.Empty, @"[^A-Za-z0-9_]", string.Empty);
            if (name.Length == 0 || !char.IsLetter(name[0]))
            {
                throw new System.ArgumentException("Level name must start with a letter and use letters, digits or underscores.", nameof(requestedName));
            }

            string templatePrefab = TemplateLevelsFolder + source.Id + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(templatePrefab) == null)
            {
                throw new System.InvalidOperationException("Template level prefab " + templatePrefab + " is missing.");
            }

            EnsureFolder(LevelsFolder);

            string dataPath = AssetDatabase.GenerateUniqueAssetPath(LevelsFolder + "/" + name + ".asset");
            string prefabPath = AssetDatabase.GenerateUniqueAssetPath(TemplateLevelsFolder + name + ".prefab");

            LevelData data = Object.Instantiate(source);
            data.name = name;
            var dataSerialized = new SerializedObject(data);
            dataSerialized.FindProperty("id").stringValue = name;
            dataSerialized.ApplyModifiedProperties();
            AssetDatabase.CreateAsset(data, dataPath);

            if (!AssetDatabase.CopyAsset(templatePrefab, prefabPath))
            {
                throw new System.InvalidOperationException("Could not clone " + templatePrefab + ".");
            }

            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            Level level = contents.GetComponent<Level>();
            if (level == null)
            {
                PrefabUtility.UnloadPrefabContents(contents);
                throw new System.InvalidOperationException("Cloned prefab has no Level component.");
            }

            var levelSerialized = new SerializedObject(level);
            levelSerialized.FindProperty("data").objectReferenceValue = data;
            levelSerialized.ApplyModifiedProperties();
            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
            AssetDatabase.SaveAssets();

            // GDD §6: a newly authored level must be reachable through the NEXT action.
            WorldData world = WorldRoute.WorldFor(source.Id);
            if (world != null)
            {
                SerializedObject worldSerialized = new SerializedObject(world);
                SerializedProperty ids = worldSerialized.FindProperty("levelIds");
                bool registered = false;
                for (int i = 0; i < ids.arraySize; i++)
                {
                    if (ids.GetArrayElementAtIndex(i).stringValue == name)
                    {
                        registered = true;
                        break;
                    }
                }
                if (!registered)
                {
                    ids.InsertArrayElementAtIndex(ids.arraySize);
                    ids.GetArrayElementAtIndex(ids.arraySize - 1).stringValue = name;
                    worldSerialized.ApplyModifiedProperties();
                    EditorUtility.SetDirty(world);
                    AssetDatabase.SaveAssets();
                }
            }

            if (openScene)
            {
                EditorSceneManager.OpenScene(EditorScene, OpenSceneMode.Single);
                LevelHost host = Object.FindAnyObjectByType<LevelHost>();
                if (host != null)
                {
                    var hostSerialized = new SerializedObject(host);
                    hostSerialized.FindProperty("startLevelId").stringValue = name;
                    hostSerialized.ApplyModifiedProperties();
                    var scene = SceneManager.GetActiveScene();
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            return prefabPath;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            string leaf = path.Substring(path.LastIndexOf('/') + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
