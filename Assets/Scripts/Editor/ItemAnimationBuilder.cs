using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlindDelivery.Core.Balance;
using BlindDelivery.Gameplay.Items;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

namespace BlindDelivery.Editor
{
    /// <summary>Rebuilds the shared crate-destruction strip and wires two-sprite arrival presentation onto every GuidanceItem prefab.</summary>
    public static class ItemAnimationBuilder
    {
        public const string DestroyCrateSpriteSheet = "Assets/Art/Sprites/crateDestroyAnimation.png";
        public const string DestroyCrateClipPath = "Assets/Animations/destroyCrate.anim";
        public const string ItemArrivalControllerPath = "Assets/Animations/ItemArrival.controller";
        const int DestroyCrateFrameCount = 10;
        const int FrameSize = 50;
        const float FramesPerSecond = 20f;

        [MenuItem("BlindDelivery/Items/Rebuild Arrival Animation")]
        public static void Rebuild()
        {
            Sprite[] frames = SliceDestroyCrate();
            AnimationClip destroyCrateClip = BuildDestroyCrateClip(frames);
            AnimatorController sharedController = CreateItemArrivalController(destroyCrateClip);
            Sprite[] allSprites = LoadAllSprites();
            int prefabCount = 0;
            int missingUi = 0;
            int missingInGame = 0;

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            foreach (string guid in prefabGuids)
            {
                string prefabPath = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    GuidanceItem item = prefab.GetComponent<GuidanceItem>();
                    if (item == null) item = prefab.GetComponentInChildren<GuidanceItem>(true);
                    if (item == null) continue;

                    SpriteRenderer renderer = item.GetComponent<SpriteRenderer>();
                    if (renderer == null) renderer = item.GetComponentInChildren<SpriteRenderer>(true);
                    if (renderer == null)
                    {
                        Debug.LogWarning("[ItemAnimationBuilder] No SpriteRenderer on " + prefabPath);
                        continue;
                    }

                    ItemType type = ReadItemType(item);
                    Sprite current = renderer.sprite;
                    Sprite uiSprite = FindUiSprite(type, allSprites) ?? current;
                    Sprite inGameSprite = FindInGameSprite(type, allSprites) ?? current;
                    if (FindUiSprite(type, allSprites) == null) missingUi++;
                    if (FindInGameSprite(type, allSprites) == null) missingInGame++;

                    // Item renderer on the Middleground layer.
                    renderer.sortingLayerName = "Middleground";
                    renderer.sortingOrder = 0;

                    // Ensure a Foreground animation renderer child exists for the destroyCrate animation.
                    GameObject animationChild = prefab.transform.Find("ArrivalAnimation")?.gameObject;
                    if (animationChild == null)
                    {
                        animationChild = new GameObject("ArrivalAnimation");
                        animationChild.transform.SetParent(prefab.transform, false);
                        animationChild.AddComponent<SpriteRenderer>();
                    }
                    SpriteRenderer animationRenderer = animationChild.GetComponent<SpriteRenderer>();
                    animationRenderer.sortingLayerName = "Foreground";
                    animationRenderer.sortingOrder = 0;
                    animationRenderer.enabled = false;

                    ItemArrivalAnimation arrival = prefab.GetComponent<ItemArrivalAnimation>();
                    if (arrival == null) arrival = prefab.AddComponent<ItemArrivalAnimation>();

                    Animator animator = prefab.GetComponent<Animator>();
                    if (animator == null) animator = prefab.AddComponent<Animator>();
                    AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
                    if (controller == null)
                    {
                        controller = sharedController;
                        animator.runtimeAnimatorController = controller;
                    }
                    else
                    {
                        EnsureController(controller, destroyCrateClip);
                    }

                    var serialized = new SerializedObject(arrival);
                    SetReference(serialized, "spriteRenderer", renderer);
                    SetReference(serialized, "animationRenderer", animationRenderer);
                    SetReference(serialized, "uiSprite", uiSprite);
                    SetReference(serialized, "inGameSprite", inGameSprite);
                    SetReference(serialized, "animator", animator);
                    serialized.ApplyModifiedPropertiesWithoutUndo();

                    if (inGameSprite != null) renderer.sprite = inGameSprite;
                    PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
                    prefabCount++;
                    Debug.Log("[ItemAnimationBuilder] " + prefabPath + " type=" + type +
                              " ui=" + NameOf(uiSprite) + " inGame=" + NameOf(inGameSprite));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefab);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[ItemAnimationBuilder] frames=" + frames.Length + " prefabs=" + prefabCount +
                      " missingUi=" + missingUi + " missingInGame=" + missingInGame);
        }

        static Sprite[] SliceDestroyCrate()
        {
            var importer = AssetImporter.GetAtPath(DestroyCrateSpriteSheet) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing sprite sheet " + DestroyCrateSpriteSheet);

            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 32;

            var importerSerialized = new SerializedObject(importer);
            SerializedProperty spriteMode = importerSerialized.FindProperty("m_SpriteMode");
            if (spriteMode != null) spriteMode.intValue = (int)SpriteImportMode.Multiple;
            importerSerialized.ApplyModifiedPropertiesWithoutUndo();

            var sprites = new SpriteRect[DestroyCrateFrameCount];
            for (int i = 0; i < DestroyCrateFrameCount; i++)
            {
                sprites[i] = new SpriteRect
                {
                    name = "crateDestroyAnimation_" + i,
                    rect = new Rect(i * FrameSize, 0, FrameSize, FrameSize),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = GUID.Generate(),
                };
            }

            var spriteDataFactories = new SpriteDataProviderFactories();
            spriteDataFactories.Init();
            ISpriteEditorDataProvider spriteDataProvider = spriteDataFactories.GetSpriteEditorDataProviderFromObject(importer);
            spriteDataProvider.InitSpriteEditorDataProvider();
            spriteDataProvider.SetSpriteRects(sprites);
            spriteDataProvider.Apply();
            importer.SaveAndReimport();

            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(DestroyCrateSpriteSheet)
                .OfType<Sprite>()
                .Where(s => s.name.StartsWith("crateDestroyAnimation_", StringComparison.Ordinal))
                .OrderBy(FrameIndex)
                .ToArray();

            if (frames.Length != DestroyCrateFrameCount)
            {
                throw new InvalidOperationException("Expected " + DestroyCrateFrameCount + " frames, found " + frames.Length);
            }

            return frames;
        }

        static int FrameIndex(Sprite sprite)
        {
            int split = sprite.name.LastIndexOf('_');
            return split >= 0 && int.TryParse(sprite.name.Substring(split + 1), out int index) ? index : 0;
        }

        static Sprite[] LoadAllSprites()
        {
            var sprites = new List<Sprite>();
            string[] assetGuids = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets" });
            foreach (string guid in assetGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                sprites.AddRange(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>());
            }

            return sprites.ToArray();
        }

        static Sprite FindUiSprite(ItemType type, Sprite[] sprites)
        {
            switch (type)
            {
                case ItemType.Crate:
                    return FindSprite(sprites, "sprite_crate", "Sprite_Crate");
                case ItemType.Cardbox:
                    return FindSprite(sprites, "sprite_crate_cardbox", "sprite_crate_cardbox");
                case ItemType.JumpPad:
                    return FindSprite(sprites, "sprite_crate_jumppad");
                case ItemType.Oil:
                    return FindSprite(sprites, "sprite_crate_oil");
                case ItemType.BubbleGum:
                    return FindSprite(sprites, "sprite_crate_glue", "glue");
                case ItemType.Bridge:
                    return FindSprite(sprites, "sprite_crate_bridge");
                case ItemType.Ramp:
                    return FindSprite(sprites, "sprite_crate_wallbounce", "sprite_crate_ramp");
                default:
                    return null;
            }
        }

        static Sprite FindInGameSprite(ItemType type, Sprite[] sprites)
        {
            switch (type)
            {
                case ItemType.Crate:
                    return FindSprite(sprites, "sprite_crate_craked", "sprite_crate_cracked", "Sprite_crate_cracked", "sprite_destroyed_Crate");
                case ItemType.Cardbox:
                    return FindSprite(sprites, "sprite_cardbox");
                case ItemType.JumpPad:
                    return FindSprite(sprites, "sprite_jumppad");
                case ItemType.Oil:
                    return FindSprite(sprites, "sprite_oil", "sprite_oil_drop");
                case ItemType.BubbleGum:
                    return FindSprite(sprites, "glue", "sprite_glue");
                case ItemType.Bridge:
                    return FindSprite(sprites, "sprite_bridge");
                case ItemType.Ramp:
                    return FindSprite(sprites, "sprite_wallbounce", "sprite_ramp");
                default:
                    return null;
            }
        }

        static Sprite FindSprite(Sprite[] sprites, params string[] names)
        {
            foreach (string name in names)
            {
                Sprite match = sprites.FirstOrDefault(s => s.name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
            }

            // Standalone PNGs often name the sprite inside Unity, not after the file; match the asset file too.
            string[] assetGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
            foreach (string name in names)
            {
                foreach (string guid in assetGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!Path.GetFileNameWithoutExtension(path).Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
                    Sprite match = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
                    if (match != null) return match;
                }
            }

            return null;
        }

        static ItemType ReadItemType(GuidanceItem item)
        {
            var serialized = new SerializedObject(item);
            SerializedProperty property = serialized.FindProperty("type");
            if (property == null || property.enumValueIndex < 0 || property.enumValueIndex >= property.enumNames.Length)
                return ItemType.Crate;
            return Enum.TryParse(property.enumNames[property.enumValueIndex], out ItemType type) ? type : ItemType.Crate;
        }

        static void SetReference(SerializedObject serialized, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null) property.objectReferenceValue = value;
        }

        static AnimationClip BuildDestroyCrateClip(Sprite[] frames)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DestroyCrateClipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, DestroyCrateClipPath);
            }

            clip.name = ItemArrivalAnimation.DestroyCrateState;
            clip.frameRate = FramesPerSecond;
            clip.wrapMode = WrapMode.Once;

            float frameSeconds = 1f / FramesPerSecond;
            float duration = frames.Length / FramesPerSecond;
            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe
                {
                    time = i * frameSeconds,
                    value = frames[i],
                };
            }

            EditorCurveBinding spriteBinding = EditorCurveBinding.PPtrCurve("ArrivalAnimation", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keys);

            AnimationEvent[] events =
            {
                new AnimationEvent
                {
                    time = duration,
                    functionName = nameof(ItemArrivalAnimation.ShowInGameSprite),
                },
            };
            AnimationUtility.SetAnimationEvents(clip, events);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.startTime = 0f;
            settings.stopTime = duration;
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssets();
            return clip;
        }

        static AnimatorController CreateItemArrivalController(AnimationClip clip)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ItemArrivalControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ItemArrivalControllerPath);
            }

            controller.name = "ItemArrival";
            EnsureController(controller, clip);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        static void EnsureController(AnimatorController controller, AnimationClip clip)
        {
            const string triggerName = ItemArrivalAnimation.DestroyCrateTrigger;
            bool hasTrigger = false;
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                if (parameter.name == triggerName && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    hasTrigger = true;
                    break;
                }
            }

            if (!hasTrigger) controller.AddParameter(triggerName, AnimatorControllerParameterType.Trigger);
            if (controller.layers.Length == 0) controller.AddLayer("Base Layer");

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState idle = FindState(stateMachine, ItemArrivalAnimation.IdleState);
            if (idle == null) idle = stateMachine.AddState(ItemArrivalAnimation.IdleState);
            idle.motion = null;
            idle.writeDefaultValues = false;

            AnimatorState destroyCrate = FindState(stateMachine, ItemArrivalAnimation.DestroyCrateState);
            if (destroyCrate == null) destroyCrate = stateMachine.AddState(ItemArrivalAnimation.DestroyCrateState);
            destroyCrate.motion = clip;
            destroyCrate.speed = 1f;
            destroyCrate.writeDefaultValues = true;

            if (stateMachine.defaultState == null) stateMachine.defaultState = idle;
            if (stateMachine.defaultState != destroyCrate && stateMachine.defaultState != idle)
                stateMachine.defaultState = idle;

            bool hasTransition = false;
            foreach (AnimatorStateTransition transition in idle.transitions)
            {
                if (transition.destinationState != destroyCrate) continue;
                foreach (AnimatorCondition condition in transition.conditions)
                {
                    if (condition.parameter == triggerName && condition.mode == AnimatorConditionMode.If)
                    {
                        hasTransition = true;
                        break;
                    }
                }

                if (hasTransition) break;
            }

            if (!hasTransition)
            {
                AnimatorStateTransition transition = idle.AddTransition(destroyCrate);
                transition.hasExitTime = false;
                transition.duration = 0f;
                transition.offset = 0f;
                transition.hasFixedDuration = true;
                transition.interruptionSource = TransitionInterruptionSource.None;
                transition.orderedInterruption = true;
                transition.canTransitionToSelf = true;
                transition.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
            }

            EditorUtility.SetDirty(controller);
        }

        static AnimatorState FindState(AnimatorStateMachine stateMachine, string name)
        {
            foreach (ChildAnimatorState child in stateMachine.states)
            {
                if (child.state != null && child.state.name == name) return child.state;
            }

            return null;
        }

        static string NameOf(Sprite sprite) => sprite == null ? "<missing>" : sprite.name;
    }
}
