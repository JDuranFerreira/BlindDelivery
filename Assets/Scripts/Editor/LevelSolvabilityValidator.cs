using System;
using System.Collections.Generic;
using BlindDelivery.Core.Levels;
using BlindDelivery.Gameplay.Items;
using BlindDelivery.Gameplay.Levels;
using BlindDelivery.Gameplay.Movement;
using BlindDelivery.Gameplay.Physics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlindDelivery.Editor
{
    /// <summary>
    /// Tech Plan §4.10 / Phase 9: runs each level's stored reference solution through the real
    /// SimulationRunner in EditMode and fails when the deliveryman cannot reach B with all crates.
    /// No pointer, input service or Play Mode is involved; the same command is callable headlessly
    /// with -executeMethod so CI fails an unsolvable level.
    /// </summary>
    public static class LevelSolvabilityValidator
    {
        const float StepSeconds = 0.02f;
        const int MaxSteps = 6000; // 120 simulated seconds

        [MenuItem("BlindDelivery/Validate/Solvable Levels")]
        public static void ValidateAllSolvable()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelData", new[] { LevelValidator.LevelsFolder });
            if (guids.Length == 0)
            {
                throw new InvalidOperationException("[Solvability] No LevelData assets found.");
            }

            string previous = SceneManager.GetActiveScene().path;
            int failures = 0;
            try
            {
                // Prefabs are the runtime source of truth; the host scene supplies the shared
                // systems (runner, placement controller, balance) that used to live in every level.
                EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity", OpenSceneMode.Single);
                foreach (string guid in guids)
                {
                    string dataPath = AssetDatabase.GUIDToAssetPath(guid);
                    var data = AssetDatabase.LoadAssetAtPath<LevelData>(dataPath);
                    if (data == null) continue;
                    LevelConfig config = data.ToLevelConfig();

                    // Skip levels that require runtime item movement (e.g. move a crate during play).
                    if (config.SkipSolvabilityCheck)
                    {
                        Debug.Log("[Solvability] " + config.Id + " - skipped (requires runtime item moves).");
                        continue;
                    }

                    string prefabPath = "Assets/Resources/" + LevelHost.LevelsResourceFolder + config.Id + ".prefab";
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (prefab == null)
                    {
                        Debug.LogError("[Solvability] " + dataPath + " - missing " + prefabPath);
                        failures++;
                        continue;
                    }

                    try
                    {
                        SolvabilityResult result = RunOne(prefab, data, config);
                        if (result.Solvable)
                        {
                            Debug.Log("[Solvability] " + config.Id + " - reached B with " +
                                      result.Crates + " crate(s) in " + result.Steps + " steps.");
                        }
                        else
                        {
                            Debug.LogError("[Solvability] " + config.Id + " - " + result.Reason);
                            failures++;
                        }
                    }
                    catch (Exception error)
                    {
                        Debug.LogError("[Solvability] " + config.Id + " - " + error.Message);
                        failures++;
                    }
                    finally
                    {
                        ReleaseBodies();
                    }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                {
                    EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
                }
                var world = Unity.U2D.Physics.PhysicsWorld.defaultWorld;
                world.Reset();
                world.simulationType = Unity.U2D.Physics.PhysicsWorld.SimulationType.FixedUpdate;
            }

            if (failures > 0)
            {
                throw new InvalidOperationException(
                    "[Solvability] " + failures + " of " + guids.Length + " level(s) are not solvable.");
            }

            Debug.Log("[Solvability] All " + guids.Length + " level(s) solvable.");
        }

        static SolvabilityResult RunOne(GameObject prefab, LevelData data, LevelConfig config)
        {
            // EditMode never raises OnDisable, so bodies from a previous run can survive.
            var world = Unity.U2D.Physics.PhysicsWorld.defaultWorld;
            world.Reset();
            UnityEngine.Object.FindAnyObjectByType<ItemPlacementController>()?.ResetForValidation();
            UnityEngine.Object.FindAnyObjectByType<ItemInteractionSystem>()?.ResetForValidation();

            GameObject instance = null;
            System.Action deliveredHandler = null;
            System.Action failedHandler = null;
            try
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
                Level level = instance.GetComponent<Level>();
                if (level == null) return SolvabilityResult.Fail("prefab has no Level component");

                if (level.Deliveryman == null && level.SpawnDeliveryman() == null)
                {
                    return SolvabilityResult.Fail("the deliveryman could not be spawned");
                }

                EnsureBodies();

                ItemPlacementController items = UnityEngine.Object.FindFirstObjectByType<ItemPlacementController>();
                if (items == null || !items.InitializeForValidation())
                {
                    return SolvabilityResult.Fail("item controller could not initialize");
                }

                for (int i = 0; i < data.ReferenceSolution.Count; i++)
                {
                    LevelData.ReferencePlacement placement = data.ReferenceSolution[i];
                    Vector3 position = new Vector3(placement.Position.x, placement.Position.y, 0f);
                    if (items.PlaceForValidation(placement.Type, position) == null)
                    {
                        return SolvabilityResult.Fail("reference placement " + (i + 1) + " (" +
                                                      placement.Type + ") is not a granted tool");
                    }
                }

                EnsureBodies(); // reference items instantiated in EditMode have no body yet

                SimulationRunner runner = UnityEngine.Object.FindFirstObjectByType<SimulationRunner>();
                if (runner == null || !runner.InitializeForValidation())
                {
                    return SolvabilityResult.Fail("simulation runner could not initialize");
                }

                bool delivered = false;
                bool failed = false;
                deliveredHandler = () => delivered = true;
                failedHandler = () => failed = true;
                runner.RunDelivered += deliveredHandler;
                runner.RunFailed += failedHandler;

                int steps = 0;
                for (; steps < MaxSteps && !delivered && !failed; steps++)
                {
                    runner.StepForValidation(StepSeconds);
                }

                if (!delivered) return SolvabilityResult.Fail("deliveryman did not reach B (steps=" + steps + ")");

                int crates = runner.Crates != null ? runner.Crates.Count : 0;
                if (crates < config.CrateTarget)
                {
                    return SolvabilityResult.Fail("reached B with only " + crates + " of " +
                                                  config.CrateTarget + " crates");
                }

                return SolvabilityResult.Ok(crates, steps);
            }
            finally
            {
                SimulationRunner activeRunner = UnityEngine.Object.FindAnyObjectByType<SimulationRunner>();
                if (activeRunner != null)
                {
                    if (deliveredHandler != null) activeRunner.RunDelivered -= deliveredHandler;
                    if (failedHandler != null) activeRunner.RunFailed -= failedHandler;
                }

                ReleaseBodies();
                if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        static void EnsureBodies()
        {
            foreach (CoreBody2D body in UnityEngine.Object.FindObjectsByType<CoreBody2D>(
                         FindObjectsSortMode.None))
            {
                body.EnsureBodyCreated();
            }
        }

        static void ReleaseBodies()
        {
            foreach (CoreBody2D body in UnityEngine.Object.FindObjectsByType<CoreBody2D>(
                         FindObjectsSortMode.None))
            {
                body.ReleaseBodyForValidation();
            }
        }

        readonly struct SolvabilityResult
        {
            public bool Solvable { get; }
            public int Crates { get; }
            public int Steps { get; }
            public string Reason { get; }

            SolvabilityResult(bool solvable, int crates, int steps, string reason)
            {
                Solvable = solvable;
                Crates = crates;
                Steps = steps;
                Reason = reason;
            }

            public static SolvabilityResult Ok(int crates, int steps) => new SolvabilityResult(true, crates, steps, "");
            public static SolvabilityResult Fail(string reason) => new SolvabilityResult(false, 0, 0, reason);
        }
    }
}
