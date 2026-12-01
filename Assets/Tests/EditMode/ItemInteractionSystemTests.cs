using System;
using System.Collections.Generic;
using System.Reflection;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Items;
using BlindDelivery.Core.Movement;
using BlindDelivery.Core.Run;
using BlindDelivery.Gameplay.Items;
using BlindDelivery.Gameplay.Movement;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class ItemInteractionSystemTests
    {
        GameObject root;
        SimulationRunner runner;
        ItemInteractionSystem interactions;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("InteractionTest");
            runner = root.AddComponent<SimulationRunner>();
            var run = new RunContext();
            run.Begin(new RunConfig(2.5f, 0f, 3, 3));
            SetField(runner, "run", run);
            CoreMotor motor = new GameObject("Courier").AddComponent<CoreMotor>();
            SetField(runner, "deliverymanMotor", motor);
            SetField(runner, "machine", new DeliverymanStateMachine(motor, 2.5f));

            interactions = root.AddComponent<ItemInteractionSystem>();
            ItemPlacementController controller = root.AddComponent<ItemPlacementController>();
            motor.transform.position = Vector3.zero;

            SetField(interactions, "balance", new GameBalance());
            SetField(interactions, "runner", runner);
            SetField(interactions, "items", controller);
            SetField(interactions, "deliveryman", motor);

            var placed = (List<GuidanceItem>)GetField(controller, "placedItems");
            placed.Add(NewItem(ItemType.Spikes, 1, new Vector3(100f, 0f, 0f)));
            placed.Add(NewItem(ItemType.Spikes, 2, new Vector3(0f, -1f, 0f)));
        }

        GuidanceItem NewItem(ItemType type, int id, Vector3 position)
        {
            GameObject go = new GameObject("Item" + id);
            go.transform.SetParent(root.transform, false);
            go.transform.position = position;
            GuidanceItem item = go.AddComponent<GuidanceItem>();
            SetField(item, "type", type);
            SetField(item, "instanceId", id);
            SetField(item, "settled", true);
            SetField(item, "<IsPlaced>k__BackingField", true);
            return item;
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
        }

        [Test]
        public void NonTouchingItem_DoesNotStopLaterItemsFromFiring()
        {
            int failures = 0;
            runner.RunFailed += () => failures++;

            interactions.BeforeTick(0.02f, 0f, 0f);

            Assert.That(failures, Is.EqualTo(1),
                "A non-touching item must not skip the items placed after it.");
        }

        [Test]
        public void Spikes_AtCourierBodyHeight_FailRun()
        {
            var placed = (List<GuidanceItem>)GetField(root.GetComponent<ItemPlacementController>(), "placedItems");
            placed.Clear();
            placed.Add(NewItem(ItemType.Spikes, 7, Vector3.zero));
            int failures = 0;
            runner.RunFailed += () => failures++;

            interactions.BeforeTick(0.02f, 0f, 0f);

            Assert.That(failures, Is.EqualTo(1), "Walking into authored spikes must end the run.");
        }

        [Test]
        public void FallingObject_AtCourierBodyHeight_LosesOneCrate()
        {
            var placed = (List<GuidanceItem>)GetField(root.GetComponent<ItemPlacementController>(), "placedItems");
            placed.Clear();
            placed.Add(NewItem(ItemType.FallingObject, 8, Vector3.zero));
            int lost = 0;
            runner.CrateLost += _ => lost++;

            interactions.BeforeTick(0.02f, 0f, 0f);

            Assert.That(lost, Is.EqualTo(1), "Passing a falling-object trigger must cost one crate.");
        }

        [Test]
        public void LeavingOil_ClearsItsSpeedLatch()
        {
            var placed = (List<GuidanceItem>)GetField(root.GetComponent<ItemPlacementController>(), "placedItems");
            placed.Clear();
            GuidanceItem oil = NewItem(ItemType.Oil, 3, new Vector3(0f, -1f, 0f));
            placed.Add(oil);
            var latched = (HashSet<int>)GetField(interactions, "latchedSpeed");

            interactions.BeforeTick(0.02f, 0f, 0f);
            Assert.That(latched.Contains(3), Is.True, "Touching oil should latch its speed effect.");

            oil.transform.position = new Vector3(100f, -1f, 0f);
            interactions.BeforeTick(0.02f, 0f, 0f);

            Assert.That(latched.Contains(3), Is.False,
                "Leaving oil must clear the latch so re-entering it can apply the effect again.");
        }

        static object GetField(object target, string name)
        {
            for (System.Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null) return field.GetValue(target);
            }
            throw new MissingFieldException(target.GetType().Name, name);
        }

        static void SetField(object target, string name, object value)
        {
            for (System.Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
            }
            throw new MissingFieldException(target.GetType().Name, name);
        }
    }
}
