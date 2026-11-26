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
        [Test]
        public void TileDefinition_ResolvesForbiddenPrefabsIntoRuleIds()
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
                Assert.That(data.Right.ForbiddenIds, Is.EqualTo(new[] { "b" }));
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

            var surface = new GameObject("Surface tile");
            surface.AddComponent<TileDefinition>().id = "surface";
            var filler = new GameObject("Filler tile");
            filler.AddComponent<TileDefinition>().id = "filler";
            var ramp = new GameObject("Ramp tile");
            ramp.AddComponent<TileDefinition>().id = "ramp";

            TileSet tileSet = ScriptableObject.CreateInstance<TileSet>();
            tileSet.surfaceTiles = new[] { surface };
            tileSet.fillerTiles = new[] { filler };
            tileSet.rampPrefab = ramp;
            builder.tileSet = tileSet;

            try
            {
                PlatformBuilderEditor.Build(builder);

                Assert.That(builder.generatedRoot, Is.Not.Null, "a generated root was created");
                string[] names = builder.generatedRoot.Cast<Transform>()
                    .Select(child => child.name).ToArray();
                Assert.That(names, Is.EquivalentTo(new[]
                {
                    "Tile_0_0_surface", "Tile_1_0_surface", "Tile_2_0_surface",
                    "Tile_2_-1_surface", "Tile_3_-1_surface", "Tile_4_-1_surface",
                }));
                Assert.That(names.Any(name => name.StartsWith("Tile_3_0_")), Is.False,
                    "no tile in the gap at x=3,y=0");
            }
            finally
            {
                if (builder.generatedRoot != null) Object.DestroyImmediate(builder.generatedRoot.gameObject);
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(surface);
                Object.DestroyImmediate(filler);
                Object.DestroyImmediate(ramp);
                Object.DestroyImmediate(tileSet);
            }
        }
    }
}
