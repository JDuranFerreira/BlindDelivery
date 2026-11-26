using BlindDelivery.Gameplay.Crates;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class DroppedCrateTests
    {
        [Test]
        public void FallingBox_IgnoresTheGroundAndDisappearsBelowTheWorld()
        {
            var box = new GameObject("Lost box");
            box.transform.position = Vector3.zero;
            DroppedCrate drop = box.AddComponent<DroppedCrate>();
            drop.Initialize(10f, -5f, 1f);

            bool gone = false;
            for (int i = 0; i < 100 && !gone; i++) gone = drop.Step(0.02f);

            Assert.That(gone, Is.True, "it must leave the world instead of resting on a floor");
            Assert.That(box.transform.position.y, Is.LessThan(-6f));
        }
    }
}
