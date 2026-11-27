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
        public void ApplyFacing_MirrorsAnchorAndBoxSpritesWithTheCourier()
        {
            CarriedCrateStack stack = NewStack();
            stack.SyncTo(2);
            Transform anchor = stack.transform.GetChild(0);

            stack.ApplyFacing(1);
            Assert.That(anchor.localPosition.x, Is.EqualTo(0.35f).Within(0.0001f));
            Assert.That(anchor.GetChild(0).GetComponent<SpriteRenderer>().flipX, Is.False);
            Assert.That(anchor.GetChild(1).GetComponent<SpriteRenderer>().flipX, Is.False);

            stack.ApplyFacing(-1);
            Assert.That(anchor.localPosition.x, Is.EqualTo(-0.35f).Within(0.0001f));
            Assert.That(anchor.GetChild(0).GetComponent<SpriteRenderer>().flipX, Is.True);
            Assert.That(anchor.GetChild(1).GetComponent<SpriteRenderer>().flipX, Is.True);
        }

        [Test]
        public void SpriteFor_CyclesTheAuthoredBoxSprites()
        {
            Sprite a = Sprite.Create(new Texture2D(1, 1), new Rect(0, 0, 1, 1), Vector2.zero);
            Sprite b = Sprite.Create(new Texture2D(1, 1), new Rect(0, 0, 1, 1), Vector2.zero);
            Sprite c = Sprite.Create(new Texture2D(1, 1), new Rect(0, 0, 1, 1), Vector2.zero);
            var sprites = new[] { a, b, c };

            Assert.That(CarriedCrateStack.SpriteFor(0, sprites), Is.SameAs(a));
            Assert.That(CarriedCrateStack.SpriteFor(1, sprites), Is.SameAs(b));
            Assert.That(CarriedCrateStack.SpriteFor(2, sprites), Is.SameAs(c));
            Assert.That(CarriedCrateStack.SpriteFor(3, sprites), Is.SameAs(a), "fourth crate repeats the first");
            Assert.That(CarriedCrateStack.SpriteFor(4, sprites), Is.SameAs(b), "fifth repeats the second");
            Assert.That(CarriedCrateStack.SpriteFor(0, null), Is.Null);
        }

        [Test]
        public void SyncTo_AssignsCycledSpritesToCarriedBoxes()
        {
            Sprite a = Sprite.Create(new Texture2D(1, 1), new Rect(0, 0, 1, 1), Vector2.zero);
            Sprite b = Sprite.Create(new Texture2D(1, 1), new Rect(0, 0, 1, 1), Vector2.zero);
            var root = new GameObject("Courier");
            var anchor = new GameObject("Hands");
            anchor.transform.SetParent(root.transform, false);
            var box = new GameObject("Box");
            box.AddComponent<SpriteRenderer>();
            var stack = root.AddComponent<CarriedCrateStack>();
            stack.Configure(anchor.transform, box, 0.5f, new[] { a, b });

            stack.SyncTo(3);

            Transform boxes = stack.transform.GetChild(0);
            Assert.That(boxes.GetChild(0).GetComponent<SpriteRenderer>().sprite, Is.SameAs(a));
            Assert.That(boxes.GetChild(1).GetComponent<SpriteRenderer>().sprite, Is.SameAs(b));
            Assert.That(boxes.GetChild(2).GetComponent<SpriteRenderer>().sprite, Is.SameAs(a));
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
