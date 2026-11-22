using BlindDelivery.Gameplay.Levels;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>World routing is data-driven from the authored WorldData assets in Resources.</summary>
    public sealed class WorldRouteTests
    {
        [Test]
        public void Next_WithinWorld_UsesAuthoredOrder()
        {
            Assert.That(WorldRoute.Next("Tutorial01"), Is.EqualTo("Tutorial02"));
            Assert.That(WorldRoute.Next("Downtown01"), Is.EqualTo("Downtown02"));
        }

        [Test]
        public void Next_AcrossWorlds_UsesStarGateOrder()
        {
            Assert.That(WorldRoute.Next("Tutorial05"), Is.EqualTo("Level01"));
            Assert.That(WorldRoute.Next("Downtown02"), Is.EqualTo("Industrial01"));
        }

        [Test]
        public void WorldFor_ReturnsOwningWorld()
        {
            Assert.That(WorldRoute.WorldFor("Tutorial01").Id, Is.EqualTo("Tutorial"));
            Assert.That(WorldRoute.WorldFor("Downtown02").Id, Is.EqualTo("Downtown"));
            Assert.That(WorldRoute.WorldFor("Industrial01").Id, Is.EqualTo("Industrial"));
            Assert.That(WorldRoute.WorldFor("Unknown"), Is.Null);
        }

        [Test]
        public void Next_AfterFinalLevel_IsNull()
        {
            Assert.That(WorldRoute.Next("Industrial01"), Is.Null);
        }
    }
}
