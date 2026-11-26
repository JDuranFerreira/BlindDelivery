using System;
using BlindDelivery.Core.Movement;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class DeliverymanAnimationRulesTests
    {
        [Test]
        public void WalkCycle_IsOnForGroundLocomotionOnly()
        {
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Walking), Is.True);
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Slowed), Is.True);
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Turning), Is.True);
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Climbing), Is.True);

            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Idle), Is.False);
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Falling), Is.False);
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Launched), Is.False);
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Delivered), Is.False);
        }

        [Test]
        public void CrateLossFlash_BlinksThreeTimesThenStaysOpaque()
        {
            const float halfPeriod = 0.1f;

            Assert.That(DeliverymanAnimationRules.FlashDuration(halfPeriod, 3),
                Is.EqualTo(0.6f).Within(0.0001f), "three full on/off blinks");
            Assert.That(DeliverymanAnimationRules.FlashAlpha(0.05f, halfPeriod, 3), Is.EqualTo(1f), "first on");
            Assert.That(DeliverymanAnimationRules.FlashAlpha(0.15f, halfPeriod, 3), Is.EqualTo(0f), "first off");
            Assert.That(DeliverymanAnimationRules.FlashAlpha(0.25f, halfPeriod, 3), Is.EqualTo(1f), "second on");
            Assert.That(DeliverymanAnimationRules.FlashAlpha(0.35f, halfPeriod, 3), Is.EqualTo(0f), "second off");
            Assert.That(DeliverymanAnimationRules.FlashAlpha(0.45f, halfPeriod, 3), Is.EqualTo(1f), "third on");
            Assert.That(DeliverymanAnimationRules.FlashAlpha(0.55f, halfPeriod, 3), Is.EqualTo(0f), "third off");
            Assert.That(DeliverymanAnimationRules.FlashAlpha(0.6f, halfPeriod, 3), Is.EqualTo(1f), "back to normal");
            Assert.That(DeliverymanAnimationRules.FlashAlpha(-1f, halfPeriod, 3), Is.EqualTo(1f), "no flash pending");
        }

        [Test]
        public void WalkCycle_RejectsUnknownState()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => DeliverymanAnimationRules.WalkCycle((MovementState)99));
        }
    }
}
