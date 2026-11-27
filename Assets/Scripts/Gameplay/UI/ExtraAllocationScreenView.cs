using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Items;
using BlindDelivery.Core.UI;
using BlindDelivery.Core.Upgrades;
using BlindDelivery.Services.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Pre-level allocation menu. Items on Map tiers are owned outside levels; this screen spends
    /// them on the tool types the next level actually grants, then saves the choice before play.
    /// It is a host-scene screen so the existing screen stack can show and hide it like the shop.
    /// </summary>
    public sealed class ExtraAllocationScreenView : ToolkitScreenView, ISceneServiceConsumer
    {
        IUpgradeService upgrades;
        UIManager ui;
        ScrollView list;
        Button confirmButton;
        IReadOnlyList<ItemType> tools = Array.Empty<ItemType>();
        Action<IReadOnlyDictionary<ItemType, int>> onConfirm;
        readonly Dictionary<ItemType, int> allocation = new Dictionary<ItemType, int>();
        readonly Dictionary<ItemType, Label> countLabels = new Dictionary<ItemType, Label>();
        bool bound;

        public void Configure(SceneServiceBundle services)
        {
            upgrades = services.Upgrades;
            ui = services.UI;
            if (bound) Refresh();
        }

        protected override void Bind(VisualElement root)
        {
            Root?.AddToClassList("screen-hidden");
            list = Find<ScrollView>("ToolList");
            confirmButton = Find<Button>("ConfirmAllocation");
            if (confirmButton != null) confirmButton.clicked += () => _ = ConfirmAsync();
            bound = true;
            Refresh();
        }

        /// <summary>Sets the level's granted tools and the callback that starts the level.</summary>
        public void Prepare(IReadOnlyList<ItemType> grantedTools,
            Action<IReadOnlyDictionary<ItemType, int>> completed)
        {
            tools = grantedTools ?? Array.Empty<ItemType>();
            onConfirm = completed;

            int owned = upgrades != null ? upgrades.Level(UpgradeKind.ItemsOnMap) : 0;
            var saved = new Dictionary<ItemType, int>();
            foreach (ItemType type in tools)
                saved[type] = upgrades != null ? upgrades.ToolExtra(type) : 0;

            allocation.Clear();
            foreach (KeyValuePair<ItemType, int> pair in ItemInventoryRules.NormalizeAllocation(tools, owned, saved))
                allocation[pair.Key] = pair.Value;

            Refresh();
        }

        void Change(ItemType type, int delta)
        {
            int current = allocation.TryGetValue(type, out int value) ? value : 0;
            int owned = upgrades != null ? upgrades.Level(UpgradeKind.ItemsOnMap) : 0;
            int spent = 0;
            foreach (int assigned in allocation.Values) spent += assigned;
            int next = Mathf.Clamp(current + delta, 0, owned - (spent - current));
            allocation[type] = next;
            UpdateCounts();
        }

        void Refresh()
        {
            if (!bound || list == null) return;
            list.Clear();
            countLabels.Clear();

            foreach (ItemType type in tools)
            {
                var row = new VisualElement();
                row.AddToClassList("allocation-row");

                var name = new Label(type.ToString());
                name.AddToClassList("allocation-name");
                row.Add(name);

                var minus = new Button(() => Change(type, -1)) { text = "−" };
                minus.AddToClassList("allocation-step");
                row.Add(minus);

                var count = new Label("0");
                count.AddToClassList("allocation-count");
                row.Add(count);

                var plus = new Button(() => Change(type, 1)) { text = "+" };
                plus.AddToClassList("allocation-step");
                row.Add(plus);

                countLabels[type] = count;
                list.Add(row);
            }

            UpdateCounts();
        }

        void UpdateCounts()
        {
            foreach (KeyValuePair<ItemType, Label> pair in countLabels)
                pair.Value.text = allocation.TryGetValue(pair.Key, out int value) ? value.ToString() : "0";
        }

        async Task ConfirmAsync()
        {
            if (upgrades == null || !await upgrades.SetToolExtrasAsync(allocation)) return;

            Action<IReadOnlyDictionary<ItemType, int>> callback = onConfirm;
            onConfirm = null;
            var snapshot = new Dictionary<ItemType, int>(allocation);
            if (ui != null) await ui.CloseOverlayAsync();
            callback?.Invoke(snapshot);
        }
    }
}
