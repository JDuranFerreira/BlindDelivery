using BlindDelivery.Gameplay.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    public class LevelTests
    {
        const string LevelPrefabPath = "Assets/Prefabs/Levels/Level.prefab";

        GameObject instance;

        [TearDown]
        public void TearDown()
        {
            if (instance != null)
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void LevelPrefab_HasStartAndEndMarkers()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LevelPrefabPath);
            Assert.That(prefab, Is.Not.Null, "Level prefab is missing.");

            Assert.That(prefab.transform.Find("StartPoint"), Is.Not.Null, "StartPoint GameObject is missing.");
            Assert.That(prefab.transform.Find("EndPoint"), Is.Not.Null, "EndPoint GameObject is missing.");
        }

        [Test]
        public void SpawnDeliveryman_PlacesCharacterOnStartPoint()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LevelPrefabPath);
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Level level = instance.GetComponent<Level>();

            GameObject deliveryman = level.SpawnDeliveryman();

            Assert.That(deliveryman, Is.Not.Null);
            Assert.That(deliveryman.GetComponent<Deliveryman>(), Is.Not.Null);
            Assert.That(deliveryman.transform.position, Is.EqualTo(level.StartPoint.position));
            Assert.That(deliveryman.transform.parent, Is.EqualTo(instance.transform));
        }

        [Test]
        public void MountainsTraining1_SpawnsDeliverymanOnStartPoint()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Resources/Levels/MountainsTraining1.prefab");
            Assert.That(prefab, Is.Not.Null, "MountainsTraining1 prefab is missing.");
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Level level = instance.GetComponent<Level>();

            GameObject deliveryman = level.SpawnDeliveryman();

            Assert.That(deliveryman, Is.Not.Null);
            Assert.That(deliveryman.transform.position, Is.EqualTo(level.StartPoint.position));
        }

        [Test]
        public void HazardPrefabs_AreAuthoredTriggerLevelObjects()
        {
            string[] paths =
            {
                "Assets/Prefabs/Levels/LevelBuilder/sprite_Spikes.prefab",
                "Assets/Prefabs/Levels/LevelBuilder/sprite_FallingObject.prefab",
            };

            foreach (string path in paths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, path + " is missing.");
                var item = prefab.GetComponent<BlindDelivery.Gameplay.Items.GuidanceItem>();
                Assert.That(item, Is.Not.Null, path + " has no GuidanceItem.");
                Assert.That(item.StartsInLevel, Is.True,
                    path + " must be registered as an authored level item so interactions see it.");

                var core = prefab.GetComponent<BlindDelivery.Gameplay.Physics.CoreBody2D>();
                Assert.That(core, Is.Not.Null, path + " has no CoreBody2D.");
                Assert.That(new SerializedObject(core).FindProperty("isTrigger").boolValue, Is.True,
                    path + " must be a hazard trigger, not a solid platform.");
            }
        }
    }
}
