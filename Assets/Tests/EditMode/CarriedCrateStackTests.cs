using BlindDelivery.Gameplay.Crates;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class CarriedCrateStackTests
    {
        static CarriedCrateStack NewStack()
        {
            var root = new GameObject("Courier");
            var anchor = new GameObject("Hands");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = new Vector3(0.35f, 0.2f, 0f);

            var box = new GameObject("Box");
            box.AddComponent<SpriteRenderer>();

            var stack = root.AddComponent<CarriedCrateStack>();
            stack.Configure(anchor.transform, box, 0.5f);
            return stack;
        }

        [Test]
        public void SyncTo_StacksBoxesUpwardFromTheAnchor()
        {
            CarriedCrateStack stack = NewStack();

            stack.SyncTo(3);

            Assert.That(stack.BoxCount, Is.EqualTo(3));
            Transform first = stack.transform.GetChild(0).GetChild(0);
            Assert.That(first.localPosition.y, Is.EqualTo(0f));
            Assert.That(stack.transform.GetChild(0).GetChild(1).localPosition.y, Is.EqualTo(0.5f));
            Assert.That(stack.transform.GetChild(0).GetChild(2).localPosition.y, Is.EqualTo(1f));
        }

        [Test]
        public void SyncTo_RemovesTopBoxesFirst()
        {
            CarriedCrateStack stack = NewStack();
            stack.SyncTo(3);
            GameObject top = stack.transform.GetChild(0).GetChild(2).gameObject;

            stack.SyncTo(2);

            Assert.That(stack.BoxCount, Is.EqualTo(2));
            Assert.That(top == null, Is.True);
        }

        [Test]
        public void DetachTopBox_ReturnsTheTopVisualWithoutDestroyingIt()
        {
            CarriedCrateStack stack = NewStack();
            stack.SyncTo(3);
            GameObject top = stack.transform.GetChild(0).GetChild(2).gameObject;

            GameObject detached = stack.DetachTopBox();

            Assert.That(detached == top, Is.True, "the existing top box, not a new instance");
            Assert.That(stack.BoxCount, Is.EqualTo(2));
            Assert.That(top == null, Is.False, "it must survive to fall away");
            Assert.That(top.transform.parent, Is.Null, "detached into the scene, not carried");
        }

        [Test]
        public void SyncTo_Zero_RemovesEveryBox()
        {
            CarriedCrateStack stack = NewStack();
            stack.SyncTo(4);
            stack.SyncTo(0);

            Assert.That(stack.BoxCount, Is.Zero);
        }
    }
}
