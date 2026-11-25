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

            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Idle), Is.False);
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Falling), Is.False);
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Launched), Is.False);
            Assert.That(DeliverymanAnimationRules.WalkCycle(MovementState.Delivered), Is.False);
        }

        [Test]
        public void WalkCycle_RejectsUnknownState()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => DeliverymanAnimationRules.WalkCycle((MovementState)99));
        }
    }
}
