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
            Left = left ?? TileSideRule.Any(),
            Right = right ?? TileSideRule.Any(),
            Up = up ?? TileSideRule.Any(),
            Down = down ?? TileSideRule.Any(),
        };

        static GridCell[] Floor(params int[] xs) => xs.Select(x => new GridCell(x, 0)).ToArray();

        [Test]
        public void SingleValidTile_FillsEveryCell()
        {
            TilePlacementResult result = TilePlacementRules.Resolve(
                Floor(0, 1, 2), new[] { Tile("floor") }, null, 1, 7);

            Assert.That(result.Success, Is.True, result.Error);
            Assert.That(result.Placements.Select(p => p.TileId), Is.All.EqualTo("floor"));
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
        public void ExceptRule_IsSymmetricBetweenNeighbours()
        {
            TilePlacementResult result = TilePlacementRules.Resolve(
                Floor(0, 1),
                new[] { Tile("a", left: TileSideRule.Except("a"), right: TileSideRule.Except("a")) },
                null, 1, 3);

            Assert.That(result.Success, Is.False, "neither tile accepts the other as a neighbour");
        }

        [Test]
        public void SameSeed_ProducesTheSameTileChoices()
        {
            var tiles = new[] { Tile("a"), Tile("b"), Tile("c") };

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
                new[] { Tile("surface"), Tile("body", filler: true) },
                null, 3, 5);

            Assert.That(result.Success, Is.True, result.Error);
            Assert.That(result.Placements.Count, Is.EqualTo(6));
            Assert.That(result.Placements.Count(p => p.Cell.IsFiller && p.TileId == "body"), Is.EqualTo(4));
        }

        [Test]
        public void SurfaceTileWithDownNone_IsValidAboveItsOwnFillerRows()
        {
            TilePlacementResult result = TilePlacementRules.Resolve(
                Floor(0, 1),
                new[] { Tile("surface", down: TileSideRule.None()), Tile("body", filler: true) },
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

            TilePlacementResult result = TilePlacementRules.Resolve(
                cells, new[] { Tile("surface"), Tile("body", filler: true) }, null, 2, 1);

            Assert.That(result.Success, Is.True, result.Error);
            Assert.That(result.Placements.Count, Is.EqualTo(7),
                "six surface cells plus four filler cells; the lower run's surface occupies one filler slot");
            Assert.That(result.Placements.Single(p => p.Cell.X == 2 && p.Cell.Y == -1).TileId,
                Is.EqualTo("surface"), "the lower run keeps its own surface cell");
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
