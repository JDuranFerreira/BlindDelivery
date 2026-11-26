using System.Linq;
using BlindDelivery.Core.Levels;
using BlindDelivery.Editor;
using BlindDelivery.Gameplay.Levels;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class PlatformBuilderEditorTests
    {
        static void ApplyRuleMask(TileDefinition definition, int mask)
        {
            definition.left = (mask & 1) != 0 ? PrefabSideRule.Any() : PrefabSideRule.None();
            definition.right = (mask & 2) != 0 ? PrefabSideRule.Any() : PrefabSideRule.None();
            definition.up = (mask & 4) != 0 ? PrefabSideRule.Any() : PrefabSideRule.None();
            definition.down = (mask & 8) != 0 ? PrefabSideRule.Any() : PrefabSideRule.None();
        }

        [Test]
        public void TileDefinition_ResolvesAllowedPrefabsIntoRuleIds()
        {
            var a = new GameObject("A");
            var b = new GameObject("B");
            TileDefinition definitionA = a.AddComponent<TileDefinition>();
            TileDefinition definitionB = b.AddComponent<TileDefinition>();
            definitionA.id = "a";
            definitionB.id = "b";
            definitionA.right = PrefabSideRule.Except(b);

            try
            {
                TileDefinitionData data = definitionA.ToData(
                    prefab => prefab != null && prefab.GetComponent<TileDefinition>() != null
                        ? prefab.GetComponent<TileDefinition>().Id
                        : null);

                Assert.That(data.Right.Kind, Is.EqualTo(TileSideRuleKind.Except));
                Assert.That(data.Right.AllowedIds, Is.EqualTo(new[] { "b" }));
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void GridPoints_UseBuilderLocalCoordinatesSoAnOffsetParentStaysAligned()
        {
            var host = new GameObject("Offset host");
            host.transform.position = new Vector3(10f, 5f, 0f);
            var builder = host.AddComponent<PlatformBuilder>();
            var first = new GameObject("First");
            first.transform.SetParent(host.transform, false);
            first.transform.localPosition = new Vector3(-4f, -1f, 0f);
            var last = new GameObject("Last");
            last.transform.SetParent(host.transform, false);
            last.transform.localPosition = new Vector3(4f, -1f, 0f);
            builder.points = new[] { first.transform, last.transform };

            try
            {
                var grid = builder.GridPoints();
                Assert.That(grid[0].X, Is.EqualTo(-4));
                Assert.That(grid[0].Y, Is.EqualTo(-1));
                Assert.That(grid[1].X, Is.EqualTo(4));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Build_GeneratesCellsFromThePathAndLeavesTheGapEmpty()
        {
            var host = new GameObject("Builder host");
            var builder = host.AddComponent<PlatformBuilder>();
            var coordinates = new[]
            {
                new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(2f, -1f, 0f),
                new Vector3(4f, -1f, 0f), new Vector3(4f, 0f, 0f),
            };
            builder.points = coordinates.Select((position, index) =>
            {
                var point = new GameObject("Point" + index);
                point.transform.SetParent(host.transform, false);
                point.transform.localPosition = position;
                return point.transform;
            }).ToArray();

            var surfaces = new System.Collections.Generic.List<GameObject>();
            var fillers = new System.Collections.Generic.List<GameObject>();
            for (int mask = 0; mask < 16; mask++)
            {
                var surface = new GameObject("Surface" + mask);
                TileDefinition surfaceDefinition = surface.AddComponent<TileDefinition>();
                surfaceDefinition.id = "surface" + mask;
                ApplyRuleMask(surfaceDefinition, mask);
                surfaces.Add(surface);

                var filler = new GameObject("Filler" + mask);
                TileDefinition fillerDefinition = filler.AddComponent<TileDefinition>();
                fillerDefinition.id = "filler" + mask;
                fillerDefinition.isFiller = true;
                ApplyRuleMask(fillerDefinition, mask);
                fillers.Add(filler);
            }
            var ramp = new GameObject("Ramp");
            ramp.AddComponent<TileDefinition>().id = "ramp";

            TileSet tileSet = ScriptableObject.CreateInstance<TileSet>();
            tileSet.surfaceTiles = surfaces.ToArray();
            tileSet.fillerTiles = fillers.ToArray();
            tileSet.rampPrefab = ramp;
            builder.tileSet = tileSet;
            // This test covers path decomposition and the empty gap, not single-height tile
            // selection; a two-cell-high platform keeps the generic surface/filler tiles valid.
            builder.heightCells = 2;

            try
            {
                PlatformBuilderEditor.Build(builder);

                Assert.That(builder.generatedRoot, Is.Not.Null, "a generated root was created");
                string[] names = builder.generatedRoot.Cast<Transform>()
                    .Select(child => child.name).ToArray();
                Assert.That(names.Length, Is.GreaterThan(0), "some tiles were generated");
                Assert.That(names.Any(name => name.StartsWith("Tile_3_0_")), Is.False,
                    "no tile in the gap at x=3,y=0");
            }
            finally
            {
                if (builder.generatedRoot != null) Object.DestroyImmediate(builder.generatedRoot.gameObject);
                Object.DestroyImmediate(host);
                foreach (var surface in surfaces) Object.DestroyImmediate(surface);
                foreach (var filler in fillers) Object.DestroyImmediate(filler);
                Object.DestroyImmediate(ramp);
                Object.DestroyImmediate(tileSet);
            }
        }

        [Test]
        public void SingleHeightHorizontalRun_UsesStartMiddleEndTilesInOrder()
        {
            GameObject Tile(string id, PrefabSideRule left, PrefabSideRule right,
                PrefabSideRule up, PrefabSideRule down)
            {
                var tile = new GameObject(id);
                TileDefinition definition = tile.AddComponent<TileDefinition>();
                definition.id = id;
                definition.left = left;
                definition.right = right;
                definition.up = up;
                definition.down = down;
                return tile;
            }

            var host = new GameObject("Single-height host");
            var builder = host.AddComponent<PlatformBuilder>();
            builder.points = new[]
            {
                new Vector3(-2f, 0f, 0f), new Vector3(2f, 0f, 0f),
            }.Select((position, index) =>
            {
                var point = new GameObject("Point" + index);
                point.transform.SetParent(host.transform, false);
                point.transform.localPosition = position;
                return point.transform;
            }).ToArray();
            builder.heightCells = 1;

            GameObject startTile = Tile("singleStart", PrefabSideRule.None(), PrefabSideRule.Any(),
                PrefabSideRule.None(), PrefabSideRule.None());
            GameObject middleTile = Tile("singleMiddle", PrefabSideRule.Any(), PrefabSideRule.Any(),
                PrefabSideRule.None(), PrefabSideRule.None());
            GameObject endTile = Tile("singleEnd", PrefabSideRule.Any(), PrefabSideRule.None(),
                PrefabSideRule.None(), PrefabSideRule.None());
            var ramp = new GameObject("Ramp");
            ramp.AddComponent<TileDefinition>().id = "ramp";

            TileSet tileSet = ScriptableObject.CreateInstance<TileSet>();
            tileSet.surfaceTiles = new[] { startTile, middleTile, endTile };
            tileSet.rampPrefab = ramp;
            builder.tileSet = tileSet;

            try
            {
                PlatformBuilderEditor.Build(builder);

                Assert.That(builder.generatedRoot, Is.Not.Null, "a generated root was created");
                string[] ids = builder.generatedRoot.Cast<Transform>()
                    .Select(child => child.name).ToArray();
                Assert.That(ids, Is.EqualTo(new[]
                {
                    "Tile_-2_0_singleStart", "Tile_-1_0_singleMiddle", "Tile_0_0_singleMiddle",
                    "Tile_1_0_singleMiddle", "Tile_2_0_singleEnd",
                }), "the open-right cap starts the run, middles fill it, the closed-right cap ends it");
            }
            finally
            {
                if (builder.generatedRoot != null) Object.DestroyImmediate(builder.generatedRoot.gameObject);
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(startTile);
                Object.DestroyImmediate(middleTile);
                Object.DestroyImmediate(endTile);
                Object.DestroyImmediate(ramp);
                Object.DestroyImmediate(tileSet);
            }
        }
    }
}
