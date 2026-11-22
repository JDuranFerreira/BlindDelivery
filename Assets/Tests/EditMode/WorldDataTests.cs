using BlindDelivery.Core.Levels;
using BlindDelivery.Gameplay.Levels;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>World data is design-only; these tests keep its pure projection honest.</summary>
    public sealed class WorldDataTests
    {
        [Test]
        public void Create_ProjectsOrderedLevelsAndStarGate()
        {
            WorldData data = WorldData.Create("Downtown", "Downtown", "Beacons and wind", 6,
                "Level01", "Downtown01", "Downtown02");

            WorldConfig config = data.ToConfig();

            Assert.That(config.Id, Is.EqualTo("Downtown"));
            Assert.That(config.DisplayName, Is.EqualTo("Downtown"));
            Assert.That(config.NewMechanics, Is.EqualTo("Beacons and wind"));
            Assert.That(config.RequiredStars, Is.EqualTo(6));
            Assert.That(config.LevelIds.Count, Is.EqualTo(3));
            Assert.That(config.LevelIds[0], Is.EqualTo("Level01"));
            Assert.That(config.LevelIds[2], Is.EqualTo("Downtown02"));
        }

        [Test]
        public void NullLevelList_ProjectsAsEmpty()
        {
            WorldConfig config = new WorldConfig("Empty", "Empty", "", 0, null);

            Assert.That(config.LevelIds, Is.Empty);
        }
    }
}
