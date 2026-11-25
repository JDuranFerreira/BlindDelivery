using System.Reflection;
using BlindDelivery.Core.Run;
using BlindDelivery.Gameplay.Movement;
using BlindDelivery.Gameplay.UI;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class ItemHudStateTests
    {
        GameObject hudObject;
        GameObject runnerObject;

        [TearDown]
        public void TearDown()
        {
            if (hudObject != null) UnityEngine.Object.DestroyImmediate(hudObject);
            if (runnerObject != null) UnityEngine.Object.DestroyImmediate(runnerObject);
        }

        [Test]
        public void Awake_ResolvesRunner_AndExposesItsPrepState()
        {
            hudObject = new GameObject("HUD");
            ItemHudState hud = hudObject.AddComponent<ItemHudState>();

            var provider = new RunContextProvider();
            var run = new RunContext();
            run.Begin(new RunConfig(2.5f, 2.5f, 3, 3));
            provider.Set(run);
            SetField(hud, "runs", provider);

            Invoke(hud, "Awake");

            Assert.That(hud.IsPreparing, Is.True, "The HUD reads prep state from the run snapshot.");
            Assert.That(hud.PrepRemainingSeconds, Is.EqualTo(2.5f).Within(0.001f));
        }

        static void Invoke(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method?.Invoke(target, null);
        }

        static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(field, Is.Not.Null, "Missing field: " + name);
            field.SetValue(target, value);
        }
    }
}
