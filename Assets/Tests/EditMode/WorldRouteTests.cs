using BlindDelivery.Gameplay.Levels;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>World routing is data-driven from the authored WorldData assets in Resources.</summary>
    public sealed class WorldRouteTests
    {
        [Test]
        public void SingleLevelWorld_HasNoNextLevel()
        {
            Assert.That(WorldRoute.Next("MountainsTraining"), Is.Null);
        }

        [Test]
        public void WorldFor_ReturnsOwningWorld()
        {
            Assert.That(WorldRoute.WorldFor("MountainsTraining").Id, Is.EqualTo("Tutorial"));
            Assert.That(WorldRoute.WorldFor("Unknown"), Is.Null);
        }
    }
}
