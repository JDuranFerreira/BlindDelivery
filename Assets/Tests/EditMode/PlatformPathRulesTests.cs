using System.Linq;
using BlindDelivery.Core.Levels;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class PlatformPathRulesTests
    {
        static string[] Describe(System.Collections.Generic.IReadOnlyList<GridCell> cells)
            => cells.Select(c => c.X + "," + c.Y + (c.IsRamp ? (c.MirrorRamp ? ",rampL" : ",rampR") : "")).ToArray();

        [Test]
        public void HorizontalPair_EmitsBothCells()
        {
            var cells = PlatformPathRules.Decompose(new[] { new GridPoint(0, 0), new GridPoint(2, 0) });

            Assert.That(Describe(cells), Is.EqualTo(new[] { "0,0", "1,0", "2,0" }));
        }

        [Test]
        public void VerticalPair_EmitsBothCells()
        {
            var cells = PlatformPathRules.Decompose(new[] { new GridPoint(2, 0), new GridPoint(2, -1) });

            Assert.That(Describe(cells), Is.EqualTo(new[] { "2,0", "2,-1" }));
        }

        [Test]
        public void DiagonalPair_EmitsOneRamp()
        {
            var cells = PlatformPathRules.Decompose(new[] { new GridPoint(0, 0), new GridPoint(1, 1) });

            Assert.That(Describe(cells), Is.EqualTo(new[] { "0,0", "1,0", "1,1,rampR" }));
        }

        [Test]
        public void NonOneToOneDiagonal_DecomposesIntoRampsThenFloor()
        {
            var cells = PlatformPathRules.Decompose(new[] { new GridPoint(0, 0), new GridPoint(3, 2) });

            Assert.That(Describe(cells), Is.EqualTo(new[]
            {
                "0,0", "1,0", "1,1,rampR", "2,1", "2,2,rampR", "3,2",
            }));
        }

        [Test]
        public void DetourPath_LeavesAGapAtX3Y0()
        {
            var cells = PlatformPathRules.Decompose(new[]
            {
                new GridPoint(0, 0), new GridPoint(2, 0), new GridPoint(2, -1),
                new GridPoint(4, -1), new GridPoint(4, 0),
            });

            Assert.That(Describe(cells), Is.EqualTo(new[]
            {
                "0,0", "1,0", "2,0", "2,-1", "3,-1", "4,-1", "4,0",
            }));
            Assert.That(cells.Any(c => c.X == 3 && c.Y == 0), Is.False, "the hole in the upper floor");
        }
    }
}
