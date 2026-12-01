using System.Reflection;
using BlindDelivery.Core.Run;
using BlindDelivery.Gameplay.Crates;
using BlindDelivery.Gameplay.Items;
using BlindDelivery.Gameplay.Levels;
using BlindDelivery.Gameplay.Movement;
using BlindDelivery.Gameplay.Sensory;
using BlindDelivery.Gameplay.UI;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class LevelHostRebindTests
    {
        GameObject hostObject;
        GameObject systemsObject;
        GameObject oldLevel;
        GameObject newLevel;

        [TearDown]
        public void TearDown()
        {
            if (systemsObject != null) UnityEngine.Object.DestroyImmediate(systemsObject);
            if (hostObject != null) UnityEngine.Object.DestroyImmediate(hostObject);
            if (oldLevel != null) UnityEngine.Object.DestroyImmediate(oldLevel);
            if (newLevel != null) UnityEngine.Object.DestroyImmediate(newLevel);
        }

        [Test]
        public void BindHostSystems_RebindsPersistentSystemsToTheCurrentRunner()
        {
            var provider = new RunContextProvider();
            var bundle = new SceneServiceBundle(null, null, null, null, null, null, null, provider);

            hostObject = new GameObject("Host");
            LevelHost host = hostObject.AddComponent<LevelHost>();
            host.Configure(bundle);
            Invoke(host, "Awake");

            systemsObject = new GameObject("HostSystems");
            ItemHudState hud = systemsObject.AddComponent<ItemHudState>();
            hud.Configure(bundle);
            systemsObject.AddComponent<SensorySystem>();
            systemsObject.AddComponent<CrateVisualSystem>();
            systemsObject.AddComponent<ItemPlacementController>();
            systemsObject.AddComponent<ItemInteractionSystem>();
            foreach (MonoBehaviour system in systemsObject.GetComponents<MonoBehaviour>())
            {
                Invoke(system, "Awake");
                Invoke(system, "OnEnable");
            }

            SimulationRunner firstRunner = UnityEngine.Object.FindAnyObjectByType<SimulationRunner>();
            Assert.That(firstRunner, Is.Not.Null, "The host should have loaded its start level.");
            oldLevel = firstRunner.transform.root.gameObject;
            Assert.That(ReadRuns(hud), Is.SameAs(provider), "The HUD shares the run provider on first load.");

            // Simulate the level swap: old level destroyed, replacement instantiated. The production
            // path awaits a frame here; EditMode has no player loop, so drive it synchronously.
            UnityEngine.Object.DestroyImmediate(oldLevel);
            GameObject prefab = Resources.Load<GameObject>(LevelHost.LevelsResourceFolder + "MountainsTraining1");
            Assert.That(prefab, Is.Not.Null);
            newLevel = UnityEngine.Object.Instantiate(prefab);
            typeof(LevelHost).GetField("current", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(host, newLevel);
            Invoke(host, "ComposeLevelInstance");
            SimulationRunner newRunner = UnityEngine.Object.FindAnyObjectByType<SimulationRunner>();
            Assert.That(newRunner, Is.Not.SameAs(firstRunner));
            Assert.That(ReadServices(newRunner), Is.SameAs(bundle),
                "The new runner receives the same composition bundle after a level swap.");

            Invoke(host, "BindHostSystems");

            foreach (MonoBehaviour system in systemsObject.GetComponents<MonoBehaviour>())
            {
                FieldInfo field = system.GetType().GetField("runner",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field == null) continue; // system has no runner field
                Assert.That(field.GetValue(system), Is.SameAs(newRunner),
                    system.GetType().Name + " still points at the destroyed runner after a level swap.");
            }
        }

        static void Invoke(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method?.Invoke(target, null);
        }

        static SceneServiceBundle ReadServices(object system)
        {
            FieldInfo field = system.GetType().GetField("services",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? (SceneServiceBundle)field.GetValue(system) : null;
        }

        static RunContextProvider ReadRuns(object system)
        {
            FieldInfo field = system.GetType().GetField("runs",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? (RunContextProvider)field.GetValue(system) : null;
        }
    }
}
