using BlindDelivery.Gameplay.Levels;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>World routing is data-driven from the authored WorldData assets in Resources.</summary>
    public sealed class WorldRouteTests
    {
        [Test]
        public void FirstLevel_AdvancesToSecondLevel()
        {
            Assert.That(WorldRoute.Next("MountainsTraining1"), Is.EqualTo("MountainsTraining2"));
        }

        [Test]
        public void LastLevelWorld_HasNoNextLevel()
        {
            Assert.That(WorldRoute.Next("MountainsTraining2"), Is.Null);
        }

        [Test]
        public void WorldFor_ReturnsOwningWorld()
        {
            Assert.That(WorldRoute.WorldFor("MountainsTraining1").Id, Is.EqualTo("MountainsTraining"));
            Assert.That(WorldRoute.WorldFor("Unknown"), Is.Null);
        }
    }
}
