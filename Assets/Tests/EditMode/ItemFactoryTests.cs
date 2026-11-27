using BlindDelivery.Core.Balance;
using BlindDelivery.Gameplay.Items;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>The definition type is authoritative even when a reused prefab has a stale type.</summary>
    public sealed class ItemFactoryTests
    {
        [Test]
        public void Create_AssignsTheRequestedTypeToTheRuntimeInstance()
        {
            var root = new GameObject("Root");
            var prefab = new GameObject("Bridge");
            var authored = prefab.AddComponent<GuidanceItem>();
            authored.AssignType(ItemType.Ramp); // stale, as on a reused prefab
            var factory = new ItemFactory(new[]
            {
                new ItemFactoryEntry(ItemType.Bridge, prefab),
            });

            GuidanceItem created = factory.Create(ItemType.Bridge, Vector3.zero, root.transform, 7);

            Assert.That(created.Type, Is.EqualTo(ItemType.Bridge));
            Assert.That(created.InstanceId, Is.EqualTo(7));
        }
    }
}
