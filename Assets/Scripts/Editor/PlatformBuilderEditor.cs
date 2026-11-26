using System.Collections.Generic;
using BlindDelivery.Core.Levels;
using BlindDelivery.Gameplay.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlindDelivery.Editor
{
    /// <summary>
    /// Inspector for PlatformBuilder. Core decides which tile occupies each cell; this adapter
    /// only instantiates the chosen prefabs under the builder's generated root.
    /// </summary>
    [CustomEditor(typeof(PlatformBuilder))]
    public sealed class PlatformBuilderEditor : UnityEditor.Editor
    {
        const string GeneratedRootName = "GeneratedPlatform";

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            if (GUILayout.Button("Add Point (duplicate Start)"))
            {
                AddPoint((PlatformBuilder)target);
            }
            if (GUILayout.Button("Build Platform", GUILayout.Height(24))) Build((PlatformBuilder)target);
            if (GUILayout.Button("Clear Generated Platform")) Clear((PlatformBuilder)target);
        }

        /// <summary>Prefab assets inspected in Project need their own contents edited and saved.</summary>
        static bool IsPrefabAssetObject(GameObject gameObject)
            => PrefabUtility.IsPartOfPrefabAsset(gameObject)
               && PrefabStageUtility.GetPrefabStage(gameObject) == null;

        static string AssetPathOf(PlatformBuilder builder)
        {
            string path = AssetDatabase.GetAssetPath(builder.gameObject);
            return string.IsNullOrEmpty(path)
                ? PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(builder.gameObject)
                : path;
        }

        public static void AddPoint(PlatformBuilder builder)
        {
            if (builder == null) return;
            if (!IsPrefabAssetObject(builder.gameObject))
            {
                AddPointCore(builder);
                return;
            }

            string path = AssetPathOf(builder);
            if (string.IsNullOrEmpty(path)) { Debug.LogError("[PlatformBuilder] Could not resolve the prefab path.", builder); return; }
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                PlatformBuilder target = contents.GetComponentInChildren<PlatformBuilder>(true);
                if (target == null) { Debug.LogError("[PlatformBuilder] No PlatformBuilder in the prefab.", builder); return; }
                AddPointCore(target);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                Debug.Log("[PlatformBuilder] Saved point into " + path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>Appends a copy of the Start marker to the waypoint list so it can be dragged into place.</summary>
        static void AddPointCore(PlatformBuilder builder)
        {
            if (builder == null || builder.start == null)
            {
                Debug.LogError("[PlatformBuilder] Assign the Start marker before adding points.", builder);
                return;
            }

            int number = 1;
            Transform[] current = builder.points ?? System.Array.Empty<Transform>();
            foreach (Transform point in current)
            {
                if (point == null || !point.name.StartsWith("Point")) continue;
                string suffix = point.name.Substring("Point".Length);
                if (int.TryParse(suffix, out int used) && used >= number) number = used + 1;
            }

            GameObject duplicate = Object.Instantiate(builder.start.gameObject, builder.start.parent);
            duplicate.name = "Point" + number;
            duplicate.transform.SetSiblingIndex(builder.start.GetSiblingIndex() + number);
            Undo.RegisterCreatedObjectUndo(duplicate, "Add platform point");
            Undo.RecordObject(builder, "Add platform point");

            var serialized = new SerializedObject(builder);
            SerializedProperty points = serialized.FindProperty("points");
            if (points.arraySize == 0)
            {
                points.InsertArrayElementAtIndex(0);
                points.GetArrayElementAtIndex(0).objectReferenceValue = builder.start;
            }
            int index = points.arraySize;
            points.InsertArrayElementAtIndex(index);
            points.GetArrayElementAtIndex(index).objectReferenceValue = duplicate.transform;
            serialized.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
            Debug.Log("[PlatformBuilder] Added " + duplicate.name + " (" + (index + 1) + " point(s)).");
        }

        public static void Build(PlatformBuilder builder)
        {
            if (builder == null) return;
            if (!IsPrefabAssetObject(builder.gameObject))
            {
                BuildCore(builder);
                return;
            }

            string path = AssetPathOf(builder);
            if (string.IsNullOrEmpty(path)) { Debug.LogError("[PlatformBuilder] Could not resolve the prefab path.", builder); return; }
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                PlatformBuilder target = contents.GetComponentInChildren<PlatformBuilder>(true);
                if (target == null) { Debug.LogError("[PlatformBuilder] No PlatformBuilder in the prefab.", builder); return; }
                BuildCore(target);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                Debug.Log("[PlatformBuilder] Saved generated platform into " + path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static void BuildCore(PlatformBuilder builder)
        {
            if (builder.tileSet == null)
            {
                Debug.LogError("[PlatformBuilder] Assign a TileSet before building.", builder);
                return;
            }

            IReadOnlyList<GridPoint> path = builder.GridPoints();
            if (path.Count < 2)
            {
                Debug.LogError("[PlatformBuilder] A platform needs at least two waypoints.", builder);
                return;
            }

            CollectTiles(builder.tileSet, out var prefabsById, out var definitions, out string rampId);
            if (string.IsNullOrEmpty(rampId))
            {
                Debug.LogError("[PlatformBuilder] The TileSet needs a ramp prefab with a TileDefinition.", builder);
                return;
            }

            IReadOnlyList<GridCell> cells = PlatformPathRules.Decompose(path);
            if (cells.Count == 0)
            {
                Debug.LogWarning(
                    "[PlatformBuilder] No tiles to generate: every waypoint pair is vertical or identical. " +
                    "Move at least one point sideways (different X) to create a floor run.", builder);
                return;
            }

            TilePlacementResult result = TilePlacementRules.Resolve(
                cells, definitions, rampId, builder.heightCells, builder.seed);
            if (!result.Success)
            {
                Debug.LogError("[PlatformBuilder] " + result.Error, builder);
                return;
            }

            Transform root = EnsureRoot(builder);
            ClearChildren(root);
            foreach (TilePlacement placement in result.Placements)
            {
                if (!prefabsById.TryGetValue(placement.TileId, out GameObject prefab) || prefab == null)
                {
                    Debug.LogError("[PlatformBuilder] No prefab for tile '" + placement.TileId + "'.", builder);
                    continue;
                }

                GameObject tile = PrefabUtility.IsPartOfPrefabAsset(prefab)
                    ? (GameObject)PrefabUtility.InstantiatePrefab(prefab)
                    : Object.Instantiate(prefab);
                GridCell cell = placement.Cell;

                tile.name = "Tile_" + cell.X + "_" + cell.Y + "_" + placement.TileId;
                tile.transform.SetParent(root, false);
                Vector3 builderLocal = new Vector3(cell.X * builder.cellSize, cell.Y * builder.cellSize, 0f);
                tile.transform.localPosition = root.InverseTransformPoint(
                    builder.transform.TransformPoint(builderLocal));
                tile.transform.localRotation = prefab.transform.localRotation;
                Vector3 scale = prefab.transform.localScale;
                if (cell.MirrorRamp) scale.x = -scale.x;
                tile.transform.localScale = scale;

                TileSpriteVariants variants = tile.GetComponent<TileSpriteVariants>();
                if (variants != null) variants.Apply(cell.X, cell.Y, builder.seed);
            }

            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
            Debug.Log("[PlatformBuilder] Generated " + result.Placements.Count + " tile(s) from "
                + cells.Count + " cell(s) at height " + builder.heightCells + ".");
        }

        /// <summary>
        /// Collects prefabs, assigns unique ids, then resolves authored prefab references into
        /// Core ids. Two passes are needed so a rule can point at any tile, including one that
        /// comes later in the list.
        /// </summary>
        static void CollectTiles(TileSet set,
            out Dictionary<string, GameObject> prefabsById,
            out List<TileDefinitionData> definitions,
            out string rampId)
        {
            prefabsById = new Dictionary<string, GameObject>();
            definitions = new List<TileDefinitionData>();
            rampId = null;

            var entries = new List<KeyValuePair<GameObject, bool>>();
            AddEntries(set.surfaceTiles, false, entries);
            AddEntries(set.fillerTiles, true, entries);
            if (set.rampPrefab != null) entries.Add(new KeyValuePair<GameObject, bool>(set.rampPrefab, false));

            var idByDefinition = new Dictionary<TileDefinition, string>();
            foreach (var entry in entries)
            {
                GameObject prefab = entry.Key;
                TileDefinition definition = prefab.GetComponent<TileDefinition>();
                if (definition == null) continue;

                string id = definition.Id;
                if (prefabsById.ContainsKey(id))
                {
                    string unique = id + "_" + prefab.name;
                    Debug.LogWarning("[PlatformBuilder] Duplicate tile id '" + id + "' on '" + prefab.name
                        + "'; using '" + unique + "' so both prefabs can be chosen.");
                    id = unique;
                }
                idByDefinition[definition] = id;
                prefabsById[id] = prefab;
            }

            if (set.rampPrefab != null)
            {
                TileDefinition ramp = set.rampPrefab.GetComponent<TileDefinition>();
                if (ramp != null && idByDefinition.TryGetValue(ramp, out string assigned)) rampId = assigned;
            }

            System.Func<GameObject, string> idOf = prefab =>
            {
                if (prefab == null) return null;
                TileDefinition definition = prefab.GetComponent<TileDefinition>();
                if (definition == null) return null;
                return idByDefinition.TryGetValue(definition, out string id) ? id : null;
            };

            foreach (var entry in entries)
            {
                // The ramp is a fixed choice for 45-degree cells, never a floor candidate.
                if (entry.Key == set.rampPrefab) continue;
                TileDefinition definition = entry.Key.GetComponent<TileDefinition>();
                if (definition == null) continue;
                TileDefinitionData data = definition.ToData(idOf);
                data.IsFiller = entry.Value;
                data.Id = idByDefinition[definition];
                MigrateLegacy(data.Left, definition.left, prefabsById);
                MigrateLegacy(data.Right, definition.right, prefabsById);
                MigrateLegacy(data.Up, definition.up, prefabsById);
                MigrateLegacy(data.Down, definition.down, prefabsById);
                definitions.Add(data);
            }
        }

        /// <summary>Old id-based Except lists still work until the designer re-picks prefabs.</summary>
        static void MigrateLegacy(TileSideRule target, PrefabSideRule source,
            Dictionary<string, GameObject> prefabsById)
        {
            if (target.Kind != TileSideRuleKind.Except || target.ForbiddenIds.Length > 0) return;
            if (source == null || source.ForbiddenIds == null || source.ForbiddenIds.Length == 0) return;

            var resolved = new List<string>();
            foreach (string legacyId in source.ForbiddenIds)
            {
                if (prefabsById.TryGetValue(legacyId, out GameObject prefab))
                {
                    TileDefinition definition = prefab.GetComponent<TileDefinition>();
                    if (definition != null) resolved.Add(definition.Id);
                }
                else resolved.Add(legacyId);
            }
            target.ForbiddenIds = resolved.ToArray();
        }

        static void AddEntries(GameObject[] prefabs, bool filler, List<KeyValuePair<GameObject, bool>> entries)
        {
            if (prefabs == null) return;
            foreach (GameObject prefab in prefabs)
            {
                if (prefab == null) continue;
                if (prefab.GetComponent<TileDefinition>() == null)
                {
                    Debug.LogWarning("[PlatformBuilder] Tile prefab '" + prefab.name + "' has no TileDefinition; skipped.");
                    continue;
                }
                entries.Add(new KeyValuePair<GameObject, bool>(prefab, filler));
            }
        }

        public static void Clear(PlatformBuilder builder)
        {
            if (builder == null) return;
            if (!IsPrefabAssetObject(builder.gameObject))
            {
                ClearCore(builder);
                return;
            }

            string path = AssetPathOf(builder);
            if (string.IsNullOrEmpty(path)) return;
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                PlatformBuilder target = contents.GetComponentInChildren<PlatformBuilder>(true);
                if (target == null) return;
                ClearCore(target);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        static void ClearCore(PlatformBuilder builder)
        {
            if (builder.generatedRoot == null) return;
            Object.DestroyImmediate(builder.generatedRoot.gameObject);
            var serialized = new SerializedObject(builder);
            serialized.FindProperty("generatedRoot").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
        }

        static Transform EnsureRoot(PlatformBuilder builder)
        {
            if (builder.generatedRoot != null) return builder.generatedRoot;

            var rootObject = new GameObject(GeneratedRootName);
            rootObject.transform.SetParent(builder.transform, false);
            var serialized = new SerializedObject(builder);
            serialized.FindProperty("generatedRoot").objectReferenceValue = rootObject.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return rootObject.transform;
        }

        static void ClearChildren(Transform root)
        {
            var children = new List<Transform>();
            foreach (Transform child in root) children.Add(child);
            foreach (Transform child in children) Object.DestroyImmediate(child.gameObject);
        }
    }
}
