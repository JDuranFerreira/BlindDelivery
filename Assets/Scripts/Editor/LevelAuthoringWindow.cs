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
        const string TemplateScene = "Assets/Scenes/Level01.unity";
        const string LevelsFolder = "Assets/Data/Levels";
        const string ScenesFolder = "Assets/Scenes";

        string levelName = "Level02";
        LevelData template = null;
        static bool showGuides = true;

        [MenuItem("BlindDelivery/Level Authoring/Create Level...")]
        public static void Open()
        {
            GetWindow<LevelAuthoringWindow>("Create Level").Show();
        }

        void OnEnable()
        {
            if (template == null)
            {
                template = AssetDatabase.LoadAssetAtPath<LevelData>(LevelsFolder + "/Level01.asset");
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
                "Creates Assets/Data/Levels/<Name>.asset and Assets/Scenes/<Name>.unity by cloning " +
                "the playable Level01 scene, copies the template's tools and tuning, and enables the " +
                "scene in Build Settings. Then use PlatformBuilder to author the layout.",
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
        /// Headless-friendly creation entry point. Returns the new scene path.
        /// </summary>
        public static string CreateLevel(string requestedName, LevelData source, bool openScene)
        {
            if (source == null) throw new System.ArgumentException("A template LevelData is required.", nameof(source));

            string name = Regex.Replace(requestedName ?? string.Empty, @"[^A-Za-z0-9_]", string.Empty);
            if (name.Length == 0 || !char.IsLetter(name[0]))
            {
                throw new System.ArgumentException("Level name must start with a letter and use letters, digits or underscores.", nameof(requestedName));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TemplateScene) == null)
            {
                throw new System.InvalidOperationException("Template scene " + TemplateScene + " is missing.");
            }

            EnsureFolder(LevelsFolder);
            EnsureFolder(ScenesFolder);

            string dataPath = AssetDatabase.GenerateUniqueAssetPath(LevelsFolder + "/" + name + ".asset");
            string scenePath = AssetDatabase.GenerateUniqueAssetPath(ScenesFolder + "/" + name + ".unity");

            LevelData data = Object.Instantiate(source);
            data.name = name;
            var dataSerialized = new SerializedObject(data);
            dataSerialized.FindProperty("id").stringValue = name;
            dataSerialized.ApplyModifiedProperties();
            AssetDatabase.CreateAsset(data, dataPath);

            // Clone the playable template scene, not the bare Level prefab: the scene carries the
            // runner, placement controller, sensors and balance asset that make a level playable.
            string previous = SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(TemplateScene, OpenSceneMode.Single);
            Level level = Object.FindAnyObjectByType<Level>();
            if (level == null)
            {
                throw new System.InvalidOperationException("No Level component in " + TemplateScene + ".");
            }

            level.gameObject.name = name;
            var levelSerialized = new SerializedObject(level);
            levelSerialized.FindProperty("data").objectReferenceValue = data;
            levelSerialized.ApplyModifiedProperties();
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), scenePath))
            {
                throw new System.InvalidOperationException("Could not save " + scenePath + ".");
            }

            AssetDatabase.SaveAssets();

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            if (!openScene && !string.IsNullOrEmpty(previous))
            {
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            }

            return scenePath;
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
