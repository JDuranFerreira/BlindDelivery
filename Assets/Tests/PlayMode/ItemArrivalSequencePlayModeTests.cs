using System.Collections;
using System.Collections.Generic;
using BlindDelivery.Gameplay.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace BlindDelivery.Tests.PlayMode
{
    public sealed class ItemArrivalSequencePlayModeTests
    {
        /// <summary>
        /// When an item settles, the in-game sprite appears on the midground item renderer at the
        /// same time the destroyCrate animation starts on the foreground animation renderer. There
        /// is no delay where the UI sprite lingers on the item renderer.
        /// </summary>
        [UnityTest]
        public IEnumerator PlayDestroyCrate_ItemAppearsImmediatelyWithAnimation()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Items/item_bridge.prefab");
            GameObject instance = Object.Instantiate(prefab);
            var renderer = instance.GetComponent<SpriteRenderer>();
            var animation = instance.GetComponent<ItemArrivalAnimation>();
            var animator = instance.GetComponent<Animator>();
            string inGame = animation.InGameSprite != null ? animation.InGameSprite.name : "";
            string ui = animation.UiSprite != null ? animation.UiSprite.name : "";

            animation.ShowUiSprite();
            Assert.That(renderer.sprite.name, Is.EqualTo(ui), "drag preview should show the UI sprite");

            animation.PlayDestroyCrate();

            // The in-game sprite should appear immediately on the item renderer.
            Assert.That(renderer.sprite.name, Is.EqualTo(inGame),
                "item sprite should appear on the midground renderer as soon as the animation starts");

            // The animator should transition into the destroy state.
            bool sawDestroy = false;
            for (int i = 0; i < 45; i++)
            {
                bool inDestroy = animator.GetCurrentAnimatorStateInfo(0).IsName(ItemArrivalAnimation.DestroyCrateState);
                if (inDestroy) { sawDestroy = true; break; }
                yield return null;
            }

            Assert.That(sawDestroy, Is.True, "animator should enter the destroyCrate state");

            Object.Destroy(instance);
            Assert.That(ui, Is.Not.Empty);
            Assert.That(inGame, Is.Not.Empty);
        }
    }
}
