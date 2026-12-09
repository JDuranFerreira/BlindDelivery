using BlindDelivery.Gameplay.Items;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>Sound presentation relies on these calls reporting only real transitions.</summary>
    public sealed class CardboxDestroyEffectTests
    {
        [Test]
        public void Play_ReturnsTrueOnlyWhenTheSquashStarts()
        {
            GameObject gameObject = new GameObject("cardbox");
            try
            {
                CardboxDestroyEffect effect = gameObject.AddComponent<CardboxDestroyEffect>();

                Assert.That(effect.Play(), Is.True);
                Assert.That(effect.Play(), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void CollapseFromSide_ReturnsTrueOnlyWhenTheSquashStarts()
        {
            GameObject gameObject = new GameObject("cardbox");
            try
            {
                CardboxDestroyEffect effect = gameObject.AddComponent<CardboxDestroyEffect>();

                Assert.That(effect.CollapseFromSide(), Is.True);
                Assert.That(effect.CollapseFromSide(), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
