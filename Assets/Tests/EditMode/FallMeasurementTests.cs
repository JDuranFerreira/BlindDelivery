using BlindDelivery.Core.Movement;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class FallMeasurementTests
    {
        [Test]
        public void LedgeFall_MeasuresFromWhereTheCourierLeftTheGround()
        {
            var fall = new FallMeasurement(1f);
            fall.Begin(4f);
            fall.NoteVertical(3f, -2f);

            Assert.That(fall.End(1f), Is.EqualTo(3f).Within(0.001f));
        }

        [Test]
        public void Launch_MeasuresFromApex_NotFromTheSpring()
        {
            var fall = new FallMeasurement(1f);
            fall.Begin(1f);
            fall.NoteVertical(4f, 1f);
            fall.NoteVertical(5f, 0f);

            Assert.That(fall.End(0f), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void LandingAboveOrigin_ClampsToZero()
        {
            var fall = new FallMeasurement(1f);
            fall.Begin(1f);
            Assert.That(fall.End(2f), Is.Zero);
        }

        [Test]
        public void EndWithoutBegin_IsZero()
        {
            var fall = new FallMeasurement(1f);
            Assert.That(fall.End(0f), Is.Zero);
        }
    }
}
