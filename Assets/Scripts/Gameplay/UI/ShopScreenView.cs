using BlindDelivery.Core.Progress;
using BlindDelivery.Core.UI;
using BlindDelivery.Core.Upgrades;
using BlindDelivery.Services.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BlindDelivery.Gameplay.UI
{
    /// <summary>
    /// Shop screen: lists the GDD §7 catalog from data, shows the live star gate and credit cost,
    /// and delegates each purchase to IUpgradeService. The view holds no progression state.
    /// </summary>
    public sealed class ShopScreenView : ToolkitScreenView
    {
        IUpgradeService upgrades;
        Label creditsLabel;
        Label starsLabel;
        readonly VisualElement[] rows = new VisualElement[UpgradeCatalog.All.Length];
        readonly Label[] infoLabels = new Label[UpgradeCatalog.All.Length];
        readonly Button[] buyButtons = new Button[UpgradeCatalog.All.Length];

        protected override void Bind(VisualElement root)
        {
            Root?.AddToClassList("screen-hidden");

            if (AppBootstrap.Instance != null)
                AppBootstrap.Instance.Services.TryGet<IUpgradeService>(out upgrades);

            if (upgrades == null)
                Debug.LogError("[ShopScreenView] IUpgradeService is not registered.", this);

            creditsLabel = Find<Label>("Credits");
            starsLabel = Find<Label>("Stars");
            ScrollView list = Find<ScrollView>("UpgradeList");

            if (list != null)
            {
                for (int i = 0; i < UpgradeCatalog.All.Length; i++)
                {
                    UpgradeDefinition definition = UpgradeCatalog.All[i];
                    VisualElement row = new VisualElement();
                    row.AddToClassList("shop-row");

                    Label name = new Label(definition.Name);
                    name.AddToClassList("shop-row-name");
                    row.Add(name);

                    Label info = new Label();
                    info.AddToClassList("shop-row-info");
                    row.Add(info);

                    Button buy = new Button();
                    buy.AddToClassList("hud-button");
                    buy.AddToClassList("shop-row-buy");
                    int kindIndex = i;
                    buy.clicked += () => Buy((UpgradeKind)kindIndex);
                    row.Add(buy);

                    rows[i] = row;
                    infoLabels[i] = info;
                    buyButtons[i] = buy;
                    list.Add(row);
                }
            }

            Button close = Find<Button>("CloseShop");
            if (close != null)
            {
                close.clicked += () =>
                {
                    if (AppBootstrap.Instance != null &&
                        AppBootstrap.Instance.Services.TryGet<UIManager>(out UIManager ui))
                    {
                        _ = ui.CloseTopAsync();
                    }
                };
            }

            Refresh();
        }

        public void Refresh()
        {
            if (upgrades == null) return;

            SetText(creditsLabel, "Credits " + upgrades.Credits);
            SetText(starsLabel, "Stars " + upgrades.TotalStars);

            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                UpgradeDefinition definition = UpgradeCatalog.All[i];
                UpgradeKind kind = definition.Kind;
                int level = upgrades.Level(kind);
                PurchaseBlock block = upgrades.CanPurchase(kind);
                bool maxed = block == PurchaseBlock.Maxed;
                int next = Mathf.Min(level, definition.MaxLevel - 1);

                string info = maxed ? "MAX" :
                    "Lv " + level + "/" + definition.MaxLevel + " · " +
                    definition.CreditCosts[next] + "c · " + definition.StarGates[next] + "★";
                SetText(infoLabels[i], info);
                rows[i].EnableInClassList("locked", block != PurchaseBlock.None && !maxed);

                buyButtons[i].text = maxed ? "—" : "BUY";
                buyButtons[i].SetEnabled(block == PurchaseBlock.None);
            }
        }

        async void Buy(UpgradeKind kind)
        {
            if (upgrades == null) return;
            await upgrades.TryPurchaseAsync(kind);
            Refresh();
        }
    }
}
