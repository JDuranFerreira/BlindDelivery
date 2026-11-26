using System.Collections.Generic;
using System.Linq;
using BlindDelivery.Core.Levels;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class TilePlacementRulesTests
    {
        static TileDefinitionData Tile(string id, bool filler = false,
            TileSideRule left = null, TileSideRule right = null,
            TileSideRule up = null, TileSideRule down = null) => new TileDefinitionData
        {
            Id = id,
            IsFiller = filler,
            Left = left ?? TileSideRule.None(),
            Right = right ?? TileSideRule.None(),
            Up = up ?? TileSideRule.None(),
            Down = down ?? TileSideRule.None(),
        };

        static GridCell[] Floor(params int[] xs) => xs.Select(x => new GridCell(x, 0)).ToArray();

        /// <summary>One tile per horizontal position, with caps at the ends of the run.</summary>
        static TileDefinitionData[] RunTiles(int count, string prefix, bool filler = false, int choices = 1)
        {
            var result = new List<TileDefinitionData>();
            for (int i = 0; i < count; i++)
            {
                for (int choice = 0; choice < choices; choice++)
                {
                    result.Add(new TileDefinitionData
                    {
                        Id = prefix + i + (choices > 1 ? "_" + choice : string.Empty),
                        IsFiller = filler,
                        Left = i == 0 ? TileSideRule.None() : TileSideRule.Any(),
                        Right = i == count - 1 ? TileSideRule.None() : TileSideRule.Any(),
                        Up = filler ? TileSideRule.Any() : TileSideRule.None(),
                        Down = TileSideRule.None(),
                    });
                    if (filler)
                    {
                        result.Add(new TileDefinitionData
                        {
                            Id = prefix + i + "_lower",
                            IsFiller = true,
                            Left = i == 0 ? TileSideRule.None() : TileSideRule.Any(),
                            Right = i == count - 1 ? TileSideRule.None() : TileSideRule.Any(),
                            Up = TileSideRule.Any(),
                            Down = TileSideRule.Any(),
                        });
                    }
                }
            }
            return result.ToArray();
        }

        [Test]
        public void SingleValidTile_FillsItsCell()
        {
            TilePlacementResult result = TilePlacementRules.Resolve(
                Floor(0), new[] { Tile("floor") }, null, 1, 7);

            Assert.That(result.Success, Is.True, result.Error);
            Assert.That(result.Placements.Select(p => p.TileId), Is.EqualTo(new[] { "floor" }));
        }

        [Test]
        public void NoneSide_IsRejectedWhenNeighbourExists()
        {
            TilePlacementResult blocked = TilePlacementRules.Resolve(
                Floor(0, 1), new[] { Tile("cap", right: TileSideRule.None()) }, null, 1, 1);
            TilePlacementResult edge = TilePlacementRules.Resolve(
                Floor(0), new[] { Tile("cap", right: TileSideRule.None()) }, null, 1, 1);

            Assert.That(blocked.Success, Is.False, "a cap cannot sit in the middle of a run");
            Assert.That(edge.Success, Is.True, edge.Error);
        }

        [Test]
        public void AnySide_RequiresANeighbouringTile()
        {
            TilePlacementResult isolated = TilePlacementRules.Resolve(
                Floor(0), new[] { Tile("a", left: TileSideRule.Any()) }, null, 1, 1);
            TilePlacementResult paired = TilePlacementRules.Resolve(
                Floor(0, 1), new[]
                {
                    Tile("a", right: TileSideRule.Any()),
                    Tile("b", left: TileSideRule.Any()),
                }, null, 1, 1);

            Assert.That(isolated.Success, Is.False, "Any with no tile on that side is invalid");
            Assert.That(paired.Success, Is.True, paired.Error,
                "Any is satisfied when a neighbour exists on that side");
        }

        [Test]
        public void ExceptRule_AllowsOnlyListedNeighbours()
        {
            var tiles = new[]
            {
                Tile("a", right: TileSideRule.Except("b")),
                Tile("b", left: TileSideRule.Except("a")),
            };
            var mismatched = new[]
            {
                Tile("a", right: TileSideRule.Except("c")),
                Tile("b", left: TileSideRule.Except("c")),
            };

            TilePlacementResult matchingResult = TilePlacementRules.Resolve(Floor(0, 1), tiles, null, 1, 3);
            TilePlacementResult mismatchingResult = TilePlacementRules.Resolve(Floor(0, 1), mismatched, null, 1, 3);

            Assert.That(matchingResult.Success, Is.True, matchingResult.Error,
                "each side accepts the listed neighbour id");
            Assert.That(mismatchingResult.Success, Is.False,
                "a neighbour outside the list is rejected");
        }

        [Test]
        public void VerticalPair_EmitsColumnCellsIncludingBothEnds()
        {
            IReadOnlyList<GridCell> cells = PlatformPathRules.Decompose(new[]
            {
                new GridPoint(1, 1), new GridPoint(1, -1),
            });

            Assert.That(cells.Select(c => c.ToString()),
                Is.EqualTo(new[] { "(1,1)", "(1,0)", "(1,-1)" }));
        }

        [Test]
        public void SameSeed_ProducesTheSameTileChoices()
        {
            var tiles = RunTiles(4, "t", choices: 3);

            TilePlacementResult first = TilePlacementRules.Resolve(Floor(0, 1, 2, 3), tiles, null, 1, 42);
            TilePlacementResult second = TilePlacementRules.Resolve(Floor(0, 1, 2, 3), tiles, null, 1, 42);

            Assert.That(first.Success && second.Success, Is.True);
            Assert.That(second.Placements.Select(p => p.TileId),
                Is.EqualTo(first.Placements.Select(p => p.TileId)));
        }

        [Test]
        public void HeightCells_AddsFillerRowsUnderTheSurface()
        {
            TilePlacementResult result = TilePlacementRules.Resolve(
                Floor(0, 1),
                RunTiles(2, "surface").Concat(RunTiles(2, "body", filler: true)).ToArray(),
                null, 3, 5);

            Assert.That(result.Success, Is.True, result.Error);
            Assert.That(result.Placements.Count, Is.EqualTo(6));
            Assert.That(result.Placements.Count(p => p.Cell.IsFiller), Is.EqualTo(4));
        }

        [Test]
        public void SurfaceTileWithDownNone_IsValidAboveItsOwnFillerRows()
        {
            TilePlacementResult result = TilePlacementRules.Resolve(
                Floor(0, 1),
                RunTiles(2, "surface").Concat(RunTiles(2, "body", filler: true)).ToArray(),
                null, 2, 1);

            Assert.That(result.Success, Is.True, result.Error,
                "the filler is the platform body, not a terrain neighbour below the surface");
        }

        [Test]
        public void SurfaceCellWinsWhenItCollidesWithAnUpperRunsFiller()
        {
            var cells = new[]
            {
                new GridCell(0, 0), new GridCell(2, 0), new GridCell(2, -1), new GridCell(4, -1),
            };

            var tiles = new[]
            {
                Tile("surfaceFlat", up: TileSideRule.None(), down: TileSideRule.Any()),
                Tile("surfaceMid", up: TileSideRule.Any(), down: TileSideRule.Any()),
                Tile("body", filler: true, up: TileSideRule.Any()),
            };

            TilePlacementResult result = TilePlacementRules.Resolve(cells, tiles, null, 2, 1);

            Assert.That(result.Success, Is.True, result.Error);
            Assert.That(result.Placements.Count, Is.EqualTo(7),
                "six surface cells plus four filler cells; the lower run's surface occupies one filler slot");
            Assert.That(result.Placements.Single(p => p.Cell.X == 2 && p.Cell.Y == -1).TileId,
                Is.EqualTo("surfaceMid"), "the lower run keeps its own surface cell");
        }

        [Test]
        public void RampCell_UsesTheAssignedRampTileAndKeepsMirroring()
        {
            var cells = new[] { new GridCell(1, 1, true, true) };
            TilePlacementResult result = TilePlacementRules.Resolve(
                cells, new[] { Tile("floor") }, "ramp", 1, 1);

            Assert.That(result.Success, Is.True, result.Error);
            Assert.That(result.Placements.Single().TileId, Is.EqualTo("ramp"));
            Assert.That(result.Placements.Single().Cell.MirrorRamp, Is.True);
        }
    }
}
