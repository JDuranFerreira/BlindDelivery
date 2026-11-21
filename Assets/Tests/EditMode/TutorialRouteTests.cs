using BlindDelivery.Core.Levels;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public class TutorialRouteTests
    {
        [Test]
        public void Route_VisitsAllFiveTutorialLevelsInOrder()
        {
            Assert.That(TutorialRoute.LevelIds, Is.EqualTo(new[]
            {
                "Tutorial01", "Tutorial02", "Tutorial03", "Tutorial04", "Tutorial05",
            }));
            for (int i = 0; i < TutorialRoute.LevelIds.Length - 1; i++)
                Assert.That(TutorialRoute.Next(TutorialRoute.LevelIds[i]), Is.EqualTo(TutorialRoute.LevelIds[i + 1]));
        }

        [Test]
        public void LastLevel_AndUnknownLevel_HaveNoNext()
        {
            Assert.That(TutorialRoute.Next("Tutorial05"), Is.Null);
            Assert.That(TutorialRoute.Next("Level01"), Is.Null);
            Assert.That(TutorialRoute.Next(""), Is.Null);
        }
    }
}
