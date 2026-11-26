using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BlindDelivery.Core.Run;
using BlindDelivery.Gameplay.Levels;
using BlindDelivery.Gameplay.UI;
using BlindDelivery.Services.UI;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>
    /// Guards the composition seams: the host must inject every consumer in a level prefab, and
    /// service lookups must stay in the single composition adapter.
    /// </summary>
    public sealed class CompositionGuardTests
    {
        GameObject hostObject;
        GameObject levelInstance;

        [TearDown]
        public void TearDown()
        {
            if (levelInstance != null) Object.DestroyImmediate(levelInstance);
            if (hostObject != null) Object.DestroyImmediate(hostObject);
        }

        [Test]
        public void ComposeLevelInstance_ConfiguresEveryConsumerInTheLevelPrefab()
        {
            var ui = new UIManager();
            var bundle = new SceneServiceBundle(ui, null, null, null, null, null, null, new RunContextProvider());

            hostObject = new GameObject("Host");
            LevelHost host = hostObject.AddComponent<LevelHost>();
            host.Configure(bundle);

            GameObject[] prefabs = Resources.LoadAll<GameObject>(LevelHost.LevelsResourceFolder);
            Assert.That(prefabs.Length, Is.GreaterThan(0), "At least one level prefab must exist.");
            levelInstance = Object.Instantiate(prefabs[0]);
            typeof(LevelHost).GetField("current", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(host, levelInstance);

            Invoke(host, "ComposeLevelInstance");

            ISceneServiceConsumer[] consumers = levelInstance.GetComponentsInChildren<ISceneServiceConsumer>(true);
            Assert.That(consumers.Length, Is.GreaterThan(0), "The level should contain composed consumers.");
            foreach (ISceneServiceConsumer consumer in consumers)
            {
                Assert.That(IsConfigured(consumer), Is.True,
                    consumer.GetType().Name + " was not configured by the level host.");
            }

            LevelFlowController flow = levelInstance.GetComponentInChildren<LevelFlowController>(true);
            Assert.That(flow, Is.Not.Null);
            Assert.That(ReadField(flow, "ui"), Is.SameAs(ui),
                "LevelFlowController must receive UIManager from the composition bundle.");
        }

        [Test]
        public void ServiceLookups_AreConfinedToTheCompositionAdapter()
        {
            string scripts = Path.Combine(Application.dataPath, "Scripts", "Gameplay");
            IEnumerable<string> sources = Directory.GetFiles(Path.Combine(scripts, "UI"), "*.cs")
                .Concat(Directory.GetFiles(Path.Combine(scripts, "Levels"), "*.cs"));

            var offenders = sources
                .Where(path => Path.GetFileName(path) != "ToolkitScreenRegistry.cs")
                .Where(path => File.ReadAllText(path).Contains("AppBootstrap.Instance"))
                .Select(Path.GetFileName)
                .ToList();

            Assert.That(offenders, Is.Empty,
                "Use the injected bundle instead of global lookups: " + string.Join(", ", offenders));
        }

        static bool IsConfigured(object consumer)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            string[] injectedFields =
            {
                "services", "runs", "ui", "save", "upgrades", "scenes"
            };

            foreach (FieldInfo field in consumer.GetType().GetFields(flags))
            {
                if (System.Array.IndexOf(injectedFields, field.Name) < 0) continue;
                if (field.GetValue(consumer) != null) return true;
            }
            return false;
        }

        static object ReadField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return field?.GetValue(target);
        }

        static void Invoke(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(
                name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method?.Invoke(target, null);
        }
    }
}
