using BlindDelivery.Core.Scoring;
using BlindDelivery.Core.UI;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public class ResultPresentationTests
    {
        [Test]
        public void DeliveredRun_FormatsTitleRatingScoreTimeAndBest()
        {
            ResultPresentation presentation = ResultPresentation.Create(
                StarCalculator.Calculate(3), 200, 4.33f, 7f);

            Assert.That(presentation.Title, Is.EqualTo("DELIVERED"));
            Assert.That(presentation.Status, Is.EqualTo("3 / 3 STARS"));
            Assert.That(presentation.Bonus, Is.Empty);
            Assert.That(presentation.Score, Is.EqualTo("Score  200"));
            Assert.That(presentation.Time, Is.EqualTo("Time  4.3s"));
            Assert.That(presentation.Best, Is.EqualTo("Best  7.0s"));
        }

        [Test]
        public void FailedRun_ExplainsThatNoCratesWereDelivered()
        {
            ResultPresentation presentation = ResultPresentation.Create(
                StarCalculator.Calculate(0), 0, 4.3f, 7f);

            Assert.That(presentation.Title, Is.EqualTo("RUN FAILED"));
            Assert.That(presentation.Status, Is.EqualTo("No crates reached the door"));
            Assert.That(presentation.Bonus, Is.Empty);
        }

        [Test]
        public void FourthCrate_ShowsOneGoldBonus()
        {
            ResultPresentation presentation = ResultPresentation.Create(
                StarCalculator.Calculate(4), 150, 5f, 0f);

            Assert.That(presentation.Bonus, Is.EqualTo("+ GOLD BONUS"));
        }

        [Test]
        public void FifthCrate_ShowsDoublePlusGoldBonus()
        {
            ResultPresentation presentation = ResultPresentation.Create(
                StarCalculator.Calculate(5), 100, 5f, 0f);

            Assert.That(presentation.Bonus, Is.EqualTo("++ GOLD BONUS"));
        }

        [Test]
        public void MissingBestTime_ShowsDash()
        {
            ResultPresentation presentation = ResultPresentation.Create(
                StarCalculator.Calculate(2), 80, 6.25f, 0f);

            Assert.That(presentation.Best, Is.EqualTo("Best  -"));
        }

        [Test]
        public void NonDefaultTarget_IsShownInTheStatusLine()
        {
            ResultPresentation presentation = ResultPresentation.Create(
                StarCalculator.Calculate(2, target: 2), 80, 6f, 0f);

            Assert.That(presentation.Status, Is.EqualTo("2 / 2 STARS"));
        }
    }
}
