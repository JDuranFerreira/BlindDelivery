using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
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
        const string TemplatePrefab = "Assets/Prefabs/Levels/Level.prefab";
        const string LevelsFolder = "Assets/Data/Levels";
        const string ScenesFolder = "Assets/Scenes";

        string levelName = "Level02";
        LevelData template = null;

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
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("New level from template", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Creates Assets/Data/Levels/<Name>.asset and Assets/Scenes/<Name>.unity from the " +
                "Level prefab, copies the template's tools and tuning, and enables the scene in " +
                "Build Settings. Then use PlatformBuilder to author the layout.",
                MessageType.Info);

            levelName = EditorGUILayout.TextField("Level name", levelName);
            template = (LevelData)EditorGUILayout.ObjectField("Template level", template, typeof(LevelData), false);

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

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefab);
            if (prefab == null || prefab.GetComponent<Level>() == null)
            {
                throw new System.InvalidOperationException("Template prefab " + TemplatePrefab + " is missing or has no Level component.");
            }

            EnsureFolder(LevelsFolder);
            EnsureFolder(ScenesFolder);

            string dataPath = AssetDatabase.GenerateUniqueAssetPath(LevelsFolder + "/" + name + ".asset");
            string scenePath = AssetDatabase.GenerateUniqueAssetPath(ScenesFolder + "/" + name + ".unity");

            LevelData data = Object.Instantiate(source);
            data.name = name;
            var dataSerialized = new SerializedObject(data);
            dataSerialized.FindProperty("id").stringValue = name;
            dataSerialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(data, dataPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            root.name = name;
            var levelSerialized = new SerializedObject(root.GetComponent<Level>());
            levelSerialized.FindProperty("data").objectReferenceValue = data;
            levelSerialized.ApplyModifiedPropertiesWithoutUndo();

            if (!EditorSceneManager.SaveScene(scene, scenePath))
            {
                throw new System.InvalidOperationException("Could not save " + scenePath + ".");
            }

            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.SaveAssets();

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            if (openScene)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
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
