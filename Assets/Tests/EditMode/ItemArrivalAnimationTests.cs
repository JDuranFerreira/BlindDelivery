using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlindDelivery.Gameplay.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class ItemArrivalAnimationTests
    {
        readonly List<Object> spawned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }

            spawned.Clear();
        }

        [Test]
        public void DestroyCrate_IsARealUnityAnimationClip_WithSpriteFramesAndInGameAnimationEvent()
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/destroyCrate.anim");
            Assert.That(clip, Is.Not.Null);

            EditorCurveBinding[] spriteBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip)
                .Where(binding => binding.type == typeof(SpriteRenderer) && binding.propertyName == "m_Sprite")
                .ToArray();
            Assert.That(spriteBindings, Has.Length.EqualTo(1), "destroyCrate must drive SpriteRenderer.m_Sprite");

            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, spriteBindings[0]);
            Assert.That(keys, Has.Length.EqualTo(10));
            for (int i = 0; i < keys.Length; i++)
            {
                Assert.That(keys[i].value, Is.InstanceOf<Sprite>());
                Assert.That(((Sprite)keys[i].value).name, Is.EqualTo("crateDestroyAnimation_" + i));
                Assert.That(keys[i].time, Is.EqualTo(i / 20f).Within(0.0001f));
            }

            AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
            Assert.That(events.Any(e =>
                e.functionName == nameof(ItemArrivalAnimation.ShowInGameSprite) &&
                e.time > keys[keys.Length - 1].time), Is.True, "Unity Animation Event must restore inGameSprite at clip end");
            Assert.That(clip.length, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void DestroyCrateTrigger_TargetsUnityDestroyCrateState()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/ItemArrival.controller");
            Assert.That(controller, Is.Not.Null);

            Assert.That(controller.parameters.Any(p =>
                p.name == ItemArrivalAnimation.DestroyCrateTrigger &&
                p.type == AnimatorControllerParameterType.Trigger), Is.True);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState idle = stateMachine.states.FirstOrDefault(s => s.state.name == ItemArrivalAnimation.IdleState).state;
            AnimatorState destroy = stateMachine.states.FirstOrDefault(s => s.state.name == ItemArrivalAnimation.DestroyCrateState).state;
            Assert.That(idle, Is.Not.Null);
            Assert.That(destroy, Is.Not.Null);
            Assert.That(destroy.motion, Is.EqualTo(AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/destroyCrate.anim")));
            Assert.That(idle.transitions.Any(t =>
                t.destinationState == destroy &&
                t.conditions.Any(c => c.parameter == ItemArrivalAnimation.DestroyCrateTrigger)), Is.True);
        }

        [Test]
        public void Cardbox_AddsDestroyCrate_WithoutReplacingCardboxDestroy()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Cardbox.controller");
            Assert.That(controller, Is.Not.Null);

            Assert.That(controller.parameters.Any(p => p.name == "Destroy"), Is.True);
            Assert.That(controller.parameters.Any(p => p.name == ItemArrivalAnimation.DestroyCrateTrigger), Is.True);
            Assert.That(controller.layers[0].stateMachine.states.Any(s => s.state.name == "Destroy"), Is.True);
            Assert.That(controller.layers[0].stateMachine.states.Any(s => s.state.name == ItemArrivalAnimation.DestroyCrateState), Is.True);
        }

        [Test]
        public void PlayDestroyCrate_ShowsUiAndLeavesSwapToUnityAnimationEvent()
        {
            GameObject gameObject = NewGameObject();
            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            Animator animator = gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/ItemArrival.controller");
            GameObject animationChild = new GameObject("ArrivalAnimation");
            animationChild.transform.SetParent(gameObject.transform, false);
            SpriteRenderer animationRenderer = animationChild.AddComponent<SpriteRenderer>();
            ItemArrivalAnimation animation = gameObject.AddComponent<ItemArrivalAnimation>();
            Sprite ui = NewSprite("ui");
            Sprite inGame = NewSprite("in_game");
            SetReference(animation, "spriteRenderer", renderer);
            SetReference(animation, "animationRenderer", animationRenderer);
            SetReference(animation, "animator", animator);
            SetReference(animation, "uiSprite", ui);
            SetReference(animation, "inGameSprite", inGame);

            animation.ShowUiSprite();
            Assert.That(renderer.sprite, Is.EqualTo(ui));
            Assert.That(animation.PlayDestroyCrate(), Is.True);
            // Item appears immediately on the midground renderer at the same time the animation starts.
            Assert.That(renderer.sprite, Is.EqualTo(inGame));
            Assert.That(animation.IsPlaying, Is.True);
            Assert.That(animation.PlayDestroyCrate(), Is.False, "an in-flight animation is not restarted");

            animation.ShowInGameSprite();
            Assert.That(renderer.sprite, Is.EqualTo(inGame));
            Assert.That(animation.IsPlaying, Is.False);
            Assert.That(animationRenderer.enabled, Is.False);
        }

        [Test]
        public void PlayDestroyCrate_WithNoAnimator_SwapsDirectlyToInGameSprite()
        {
            GameObject gameObject = NewGameObject();
            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            ItemArrivalAnimation animation = gameObject.AddComponent<ItemArrivalAnimation>();
            Sprite inGame = NewSprite("in_game");
            SetReference(animation, "spriteRenderer", renderer);
            SetReference(animation, "inGameSprite", inGame);

            animation.ShowUiSprite();
            Assert.That(animation.PlayDestroyCrate(), Is.True);
            Assert.That(renderer.sprite, Is.EqualTo(inGame));
        }

        [Test]
        public void GuidanceItemPlacement_TriggersArrivalAnimation()
        {
            GameObject gameObject = NewGameObject();
            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            GuidanceItem item = gameObject.AddComponent<GuidanceItem>();
            Animator animator = gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/ItemArrival.controller");
            GameObject animationChild = new GameObject("ArrivalAnimation");
            animationChild.transform.SetParent(gameObject.transform, false);
            SpriteRenderer animationRenderer = animationChild.AddComponent<SpriteRenderer>();
            ItemArrivalAnimation animation = gameObject.AddComponent<ItemArrivalAnimation>();
            Sprite ui = NewSprite("ui");
            Sprite inGame = NewSprite("in_game");
            SetReference(animation, "spriteRenderer", renderer);
            SetReference(animation, "animationRenderer", animationRenderer);
            SetReference(animation, "animator", animator);
            SetReference(animation, "uiSprite", ui);
            SetReference(animation, "inGameSprite", inGame);

            item.SetGhost(true);
            Assert.That(renderer.sprite, Is.EqualTo(ui));
            item.Commit();
            item.MarkSettled();
            // Item appears immediately on the midground renderer when the animation starts.
            Assert.That(renderer.sprite, Is.EqualTo(inGame));
            Assert.That(animation.IsPlaying, Is.True);
        }

        [Test]
        public void SceneSettledItem_SkipsArrivalAnimation()
        {
            GameObject gameObject = NewGameObject();
            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            GuidanceItem item = gameObject.AddComponent<GuidanceItem>();
            GameObject animationChild = new GameObject("ArrivalAnimation");
            animationChild.transform.SetParent(gameObject.transform, false);
            SpriteRenderer animationRenderer = animationChild.AddComponent<SpriteRenderer>();
            ItemArrivalAnimation animation = gameObject.AddComponent<ItemArrivalAnimation>();
            Sprite inGame = NewSprite("in_game");
            SetReference(animation, "spriteRenderer", renderer);
            SetReference(animation, "animationRenderer", animationRenderer);
            SetReference(animation, "inGameSprite", inGame);

            item.Commit();
            item.MarkSettled(playArrivalAnimation: false);
            Assert.That(renderer.sprite, Is.EqualTo(inGame));
            Assert.That(animation.IsPlaying, Is.False);
        }

        [Test]
        public void EveryGuidancePrefab_HasUnityArrivalAnimation_AndSharedController()
        {
            string prefabFolder = Path.Combine(Application.dataPath, "Prefabs", "Items");
            string[] prefabPaths = Directory.GetFiles(prefabFolder, "*.prefab", SearchOption.TopDirectoryOnly);
            int checkedPrefabs = 0;

            foreach (string prefabPath in prefabPaths)
            {
                string assetPath = "Assets/Prefabs/Items/" + Path.GetFileName(prefabPath);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab == null || prefab.GetComponent<GuidanceItem>() == null) continue;

                ItemArrivalAnimation animation = prefab.GetComponent<ItemArrivalAnimation>();
                Assert.That(animation, Is.Not.Null, assetPath + " has no ItemArrivalAnimation");
                Assert.That(animation.UiSprite, Is.Not.Null, assetPath + " has no uiSprite");
                Assert.That(animation.InGameSprite, Is.Not.Null, assetPath + " has no inGameSprite");
                Assert.That(animation.Animator, Is.Not.Null, assetPath + " has no Animator");
                Assert.That(animation.Animator.runtimeAnimatorController, Is.Not.Null, assetPath + " has no controller");
                // The animationRenderer child and sorting layers are applied by ItemAnimationBuilder.Rebuild
                // and also set up at runtime in ItemArrivalAnimation.Awake as a fallback.
                checkedPrefabs++;
            }

            Assert.That(checkedPrefabs, Is.GreaterThanOrEqualTo(6));
        }

        GameObject NewGameObject()
        {
            var gameObject = new GameObject("item-arrival-test");
            spawned.Add(gameObject);
            return gameObject;
        }

        Sprite NewSprite(string name)
        {
            var texture = new Texture2D(1, 1);
            spawned.Add(texture);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
            sprite.name = name;
            spawned.Add(sprite);
            return sprite;
        }

        static void SetReference(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
