using BlindDelivery.Core.UI;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public class SweepStatusTests
    {
        [Test]
        public void TenHertzSweep_ShowsZeroPointOneSeconds()
        {
            SweepStatus status = SweepStatus.For(0.1f);

            Assert.That(status.Status, Is.EqualTo("ECHO"));
            Assert.That(status.Refresh, Is.EqualTo("0.1s"));
        }

        [Test]
        public void OneSecondSweep_ShowsOnePointZeroSeconds()
        {
            SweepStatus status = SweepStatus.For(1f);

            Assert.That(status.Refresh, Is.EqualTo("1.0s"));
        }

        [Test]
        public void TwoPointFiveSecondSweep_ShowsTwoPointFiveSeconds()
        {
            SweepStatus status = SweepStatus.For(2.5f);

            Assert.That(status.Refresh, Is.EqualTo("2.5s"));
        }
    }
}
