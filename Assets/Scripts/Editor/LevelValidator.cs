using System;
using System.Collections.Generic;
using System.IO;
using BlindDelivery.Core.Levels;
using BlindDelivery.Gameplay.Items;
using BlindDelivery.Gameplay.Levels;
using UnityEditor;
using UnityEngine;

namespace BlindDelivery.Editor
{
    /// <summary>
    /// Phase 9 validator (Tech Plan §4.10). Checks every authored LevelData asset and the scene
    /// that ships it. Errors throw from the menu command and from the build entry point, so a
    /// headless `-executeMethod` run exits non-zero and a broken level cannot be built.
    /// Data integrity only: proving solvability needs a reference-solution simulation (not yet
    /// implemented).
    /// </summary>
    public static class LevelValidator
    {
        public const string LevelsFolder = "Assets/Data/Levels";
        public const string ScenesFolder = "Assets/Scenes";

        [MenuItem("BlindDelivery/Validate/All Levels")]
        public static void ValidateAllLevels()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelData", new[] { LevelsFolder });
            if (guids.Length == 0)
            {
                throw new InvalidOperationException("[LevelValidator] No LevelData assets under " + LevelsFolder + ".");
            }

            int errors = 0;
            int warnings = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<LevelData>(path);
                List<LevelIssue> issues = ValidateAsset(data);
                foreach (LevelIssue issue in issues)
                {
                    if (issue.Severity == LevelIssueSeverity.Error) errors++;
                    else warnings++;

                    string line = "[LevelValidator] " + path + " - " + issue;
                    if (issue.Severity == LevelIssueSeverity.Error) Debug.LogError(line);
                    else Debug.LogWarning(line);
                }
            }

            var knownLevels = new HashSet<string>();
            foreach (string guid in guids)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelData>(AssetDatabase.GUIDToAssetPath(guid));
                if (level == null) continue;
                string levelId = level.ToLevelConfig().Id;
                if (!string.IsNullOrWhiteSpace(levelId)) knownLevels.Add(levelId);
            }

            string[] worldGuids = AssetDatabase.FindAssets("t:WorldData", new[] { "Assets/Data/Worlds" });
            var claimed = new HashSet<string>();
            foreach (string guid in worldGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var world = AssetDatabase.LoadAssetAtPath<WorldData>(path);
                WorldConfig config = world != null ? world.ToConfig() : null;
                if (config == null || string.IsNullOrWhiteSpace(config.Id))
                {
                    errors++;
                    Debug.LogError("[LevelValidator] " + path + " - WorldData has no id.");
                    continue;
                }

                foreach (string levelId in config.LevelIds)
                {
                    string issue = null;
                    if (string.IsNullOrWhiteSpace(levelId) || !knownLevels.Contains(levelId))
                    {
                        issue = "references unknown level '" + levelId + "'";
                    }
                    else if (!claimed.Add(levelId))
                    {
                        issue = "level '" + levelId + "' is claimed by more than one world";
                    }

                    if (issue != null)
                    {
                        errors++;
                        Debug.LogError("[LevelValidator] " + path + " - " + issue);
                    }
                }
            }

            if (errors > 0)
            {
                throw new InvalidOperationException(
                    "[LevelValidator] " + errors + " error(s) in level/world data; build blocked.");
            }

            Debug.Log("[LevelValidator] " + guids.Length + " level(s), " + worldGuids.Length +
                      " world(s) valid, " + warnings + " warning(s).");
        }

        /// <summary>Validates one asset; reusable from the Inspector, tests and the build gate.</summary>
        public static List<LevelIssue> ValidateAsset(LevelData data)
        {
            LevelConfig config = data != null ? data.ToLevelConfig() : null;
            var issues = new List<LevelIssue>(LevelValidation.Validate(config));
            if (data == null) return issues;

            string assetPath = AssetDatabase.GetAssetPath(data);
            for (int i = 0; i < data.Tools.Count; i++)
            {
                ItemDefinitionAsset tool = data.Tools[i];
                if (tool == null) continue;
                if (tool.Usage != BlindDelivery.Core.Items.ItemUsage.Guidance)
                {
                    issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Tool.Role",
                        "Guidance slot " + (i + 1) + " ('" + tool.Type + "') is a Level Object; move it to Fixtures."));
                }
                else if (tool.Prefab == null)
                {
                    issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Tool.Prefab",
                        "Player tool '" + tool.Type + "' has no prefab; ItemFactory cannot create it."));
                }
            }

            for (int i = 0; i < data.Fixtures.Count; i++)
            {
                ItemDefinitionAsset fixture = data.Fixtures[i];
                if (fixture == null) continue;
                if (fixture.Usage != BlindDelivery.Core.Items.ItemUsage.LevelObject)
                {
                    issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Fixture.Role",
                        "Fixture slot " + (i + 1) + " ('" + fixture.Type + "') is a player tool; it must be a Level Object."));
                }
            }

            if (config == null || string.IsNullOrWhiteSpace(config.Id)) return issues;

            string scenePath = ScenesFolder + "/" + config.Id + ".unity";
            if (!File.Exists(scenePath))
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Scene.Missing",
                    "No scene at " + scenePath + "; this level cannot be played."));
                return issues;
            }

            bool enabled = false;
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && scene.path == scenePath)
                {
                    enabled = true;
                    break;
                }
            }

            if (!enabled)
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Scene.Build",
                    scenePath + " is not enabled in Build Settings."));
            }

            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (!string.IsNullOrEmpty(guid) && !File.ReadAllText(scenePath).Contains(guid))
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Warning, "Scene.Data",
                    scenePath + " does not reference this LevelData; the scene may use code defaults."));
            }

            return issues;
        }
    }
}
