using System.Collections.Generic;
using PipHop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// The shop ("Лавка"): wardrobe for leaves, leaf packs and bundles for money, collections with a 20% discount.
    /// Port of GameView.drawShop; coordinates inside the scrolling area are measured from the top of its content.
    /// </summary>
    public sealed partial class GameApp
    {
        private static readonly string[] ShopTabs = { "Оформление", "Листья", "Наборы" };

        private RectTransform shopContent;
        private float shopScroll;
        private bool shopScrollReset;

        private void ResetShopScroll()
        {
            shopScroll = 0;
            shopScrollReset = true;
        }

        /// <summary>Keeps the scroll position across rebuilds of the same tab (for example after a purchase).</summary>
        private void RememberShopScroll()
        {
            if (shopContent != null && !shopScrollReset) shopScroll = shopContent.anchoredPosition.y;
            shopContent = null;
            shopScrollReset = false;
        }

        private void ShopButton(Transform parent, string label, float x, float y, float w, float h, bool primary, System.Action action, string icon = null)
        {
            Ui.MakeButton(parent, label, x, y, w, h, primary, action, icon, 15, 18);
        }

        private void BuildShop()
        {
            Image fill = Ui.Stretch("Fill", uiRoot).gameObject.AddComponent<Image>();
            fill.color = Ui.Rgb(0xF1F4E6);

            float contentTop = top + 115 + (shopTab == 0 ? 48 : 0), contentBottom = H - bottom, viewHeight = contentBottom - contentTop;
            RectTransform viewport = Ui.Box("Viewport", uiRoot, 0, contentTop, 390, viewHeight);
            Image dragSurface = viewport.gameObject.AddComponent<Image>();
            dragSurface.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Ui.Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            Transform c = content;

            float y = 15;
            Ui.Panel(c, 16, y, 358, 91, Ui.Paper, 22);
            Pip(c, 65, y + 44, 55, Selected(Catalog.Apples), Selected(Catalog.Hats), null, Selected(Catalog.Wings), true);
            Ui.Label(c, L.T("Новый образ Пипа"), 119, y + 28, 17, Ui.Ink, true, false);
            Ui.Paragraph(c, L.T("Все 14 миров бесплатны. Украшения — на твой вкус."), 119, y + 51, 233, 12, Ui.Ink, false);
            y += 107;

            if (shopTab == 0) y = BuildWardrobe(c, y);
            else if (shopTab == 1) y = BuildLeafPacks(c, y);
            else y = BuildBundles(c, y);

            if (Config.QaMode)
                y = Ui.Paragraph(c, L.Custom("QA-сборка: покупки и рекламные награды имитируются. Деньги не списываются. Настоящие покупки проверяем отдельно.", "QA build: purchases and ad rewards are simulated. No money is charged. Real purchases require a separate test."), 22, y + 15, 346, 12, Ui.Ink, true) + 15;
            ShopButton(c, L.T("Восстановить покупки"), 26, y, 338, 46, false, () => Store.Restore(true));
            y += 67;

            content.sizeDelta = new Vector2(0, y);
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(shopScroll, 0, Mathf.Max(0, y - viewHeight)));
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;
            shopContent = content;

            // Fixed header above the scrolling area.
            Transform p = uiRoot;
            Image header = Ui.Panel(p, 0, 0, 390, contentTop, Ui.Paper, 0);
            header.raycastTarget = true;
            Ui.Label(p, L.T("Лавка"), 18, top + 31, 27, Ui.Ink, true, false);
            LeafBalance(p, Wallet.Balance, 241, top, 84, 43, () => ShowShopTab(1));
            Ui.MakeButton(p, "", 335, top, 43, 43, false, OpenMenu, "icon-close");
            for (int i = 0; i < 3; i++)
            {
                int tab = i;
                Ui.MakeButton(p, L.T(ShopTabs[i]), 16 + i * 123, top + 55, 115, 41, i == shopTab, () => ShowShopTab(tab));
            }
            if (shopTab == 0)
            {
                // One white track with five equal segments; only the chosen one is filled.
                const float trackLeft = 12, trackWidth = 366, segment = trackWidth / 5;
                Ui.Panel(p, trackLeft, top + 106, trackWidth, 40, Color.white, 20);
                for (int i = 0; i < 5; i++)
                {
                    int index = i;
                    Button pill = Ui.MakeButton(p, L.T(Catalog.Categories[i]), trackLeft + i * segment + 2, top + 108, segment - 4, 36, i == category, () => { category = index; ResetShopScroll(); dirty = true; }, null, 14, 18, true);
                    if (i != category)
                    {
                        Shadow shadow = pill.GetComponent<Shadow>();
                        if (shadow != null) shadow.enabled = false;
                    }
                }
            }
        }

        // ---------- tab 0: wardrobe ----------

        private float BuildWardrobe(Transform c, float y)
        {
            List<Catalog.Item> items = new List<Catalog.Item>();
            items.Add(null); // "nothing equipped" card
            foreach (Catalog.Item item in Catalog.Items)
                if (item.Category == Catalog.Categories[category]) items.Add(item);
            for (int i = 0; i < items.Count; i++)
                CosmeticCard(c, items[i], 16 + (i % 2) * 185, y + (i / 2) * 216);
            y += ((items.Count + 1) / 2) * 216;
            ShopButton(c, L.T("Пополнить листья"), 16, y, 358, 50, true, () => ShowShopTab(1));
            return y + 67;
        }

        private void CosmeticCard(Transform c, Catalog.Item item, float left, float cardTop)
        {
            const float width = 173, height = 202;
            string slot = Catalog.Categories[category];
            bool owned = item == null || Wallet.Owns(item);
            bool selected = item == null ? Wallet.Selected(slot) == null : item.Id == Wallet.Selected(item.Category);
            Ui.Panel(c, left, cardTop, width, height, Color.white, 24);
            if (selected) Ui.Ring(c, left, cardTop, width, height, Ui.Ink, 24);

            float previewWidth = width - 20, previewHeight = 115;
            if (category == Catalog.Weather)
            {
                RectTransform preview = Ui.Box("Preview", c, left + 10, cardTop + 10, previewWidth, previewHeight);
                Image sky = preview.gameObject.AddComponent<Image>();
                sky.color = Ui.Rgb(WeatherMotion.Night(menuWorld) ? 0x223B50 : 0x729589);
                sky.raycastTarget = false;
                preview.gameObject.AddComponent<RectMask2D>();
                Texture2D thumbnail = Art.World(menuWorld);
                if (thumbnail != null)
                {
                    RawImage picture = Ui.Stretch("World", preview).gameObject.AddComponent<RawImage>();
                    picture.texture = thumbnail;
                    picture.raycastTarget = false;
                }
                preview.gameObject.AddComponent<WeatherPreview>().Show(ParticleField.Create(preview, Art), menuWorld, item == null ? null : item.Id, previewWidth, previewHeight);
            }
            else
            {
                Ui.Panel(c, left + 10, cardTop + 10, previewWidth, previewHeight, Ui.Rgb(category == Catalog.Apples ? 0xFFEED8 : category == Catalog.Hats ? 0xE7F2DA : 0xE9EAF8), 18);
                // Trails and wings are wider than the picture area; keep them inside it.
                RectTransform clip = Ui.Box("Clip", c, left + 10, cardTop + 10, previewWidth, previewHeight);
                clip.gameObject.AddComponent<RectMask2D>();
                // Show the candidate item on top of what Pip is wearing now.
                string apple = Selected(Catalog.Apples), hat = Selected(Catalog.Hats), trail = Selected(Catalog.Trails), wings = Selected(Catalog.Wings);
                string candidate = item == null ? null : item.Id;
                if (category == Catalog.Apples) apple = candidate;
                else if (category == Catalog.Hats) hat = candidate;
                else if (category == Catalog.Trails) trail = candidate;
                else wings = candidate;
                Pip(clip, previewWidth / 2 + (category == Catalog.Trails ? 16 : 0), 60, 69, apple, hat, trail, wings, true);
            }

            string title = item == null
                ? L.T(category == Catalog.Apples ? "Пип" : category == Catalog.Hats ? "Без шляпки" : category == Catalog.Trails ? "Без следа" : category == Catalog.Wings ? "Без крыльев" : "Погода локации")
                : L.T(item.Title);
            Ui.Fitted(c, title, left + 2, cardTop + 130, width - 4, 27, 14, Ui.Ink, true);

            float bx = left + 10, by = cardTop + 162, bw = width - 20, bh = 30;
            if (selected) ShopButton(c, L.T("Выбрано ✓"), bx, by, bw, bh, false, null);
            else if (item == null) ShopButton(c, L.T("Выбрать"), bx, by, bw, bh, false, () => { Wallet.Unequip(slot); dirty = true; });
            else if (owned) ShopButton(c, L.T("Выбрать"), bx, by, bw, bh, false, () => { Wallet.Equip(item); dirty = true; });
            else if (item.IsReward)
            {
                // Earned, not sold: the button names the achievement step that unlocks the look.
                string need = L.T(TrackNames[item.RewardTrack]) + ": " + Achievements.StepTarget(item.RewardTrack, item.RewardSteps);
                ShopButton(c, need, bx, by, bw, bh, false, OpenAchievements);
            }
            else if (item.Product != null) ShopButton(c, L.T("Посмотреть набор"), bx, by, bw, bh, true, () => ShowShopTab(2));
            else ShopButton(c, item.Price.ToString(), bx, by, bw, bh, true, () => BuyCosmetic(item), "GoldenLeaf");
        }

        private void BuyCosmetic(Catalog.Item item)
        {
            if (Wallet.Balance < item.Price)
            {
                Dialogs.Alert(null, L.Format("missing_format", item.Price - Wallet.Balance), null,
                    new DialogButton(L.T("Пополнить листья"), () => ShowShopTab(1), true),
                    new DialogButton(L.T("Отмена"), null));
                return;
            }
            Dialogs.Alert(L.T(item.Title), L.T("Купить за") + " " + item.Price + " · " + L.Format("balance_after_format", Wallet.Balance - item.Price), null,
                new DialogButton(L.T("Купить"), () => { Wallet.Buy(item); Haptic(); dirty = true; }, true),
                new DialogButton(L.T("Отмена"), null));
        }

        // ---------- tab 1: leaf packs ----------

        private float BuildLeafPacks(Transform c, float y)
        {
            y = Ui.Paragraph(c, L.T("Листья можно заработать в игре или купить. Они нужны для украшений Пипа."), 23, y + 14, 344, 14, Ui.Ink, true) + 12;
            foreach (string id in Catalog.LeafPacks)
            {
                string product = id;
                Ui.Panel(c, 16, y, 358, 112, Color.white, 24);
                Ui.Picture(c, "GoldenLeaf", 54, y + 38, 37, 40);
                Ui.Label(c, Catalog.LeavesFor(id) + " " + L.T("Листья"), 86, y + 45, 24, Ui.Ink, true, false);
                ShopButton(c, Store.Price(id), 32, y + 62, 326, 40, true, () => Store.Buy(product));
                y += 126;
            }
            return Ui.Paragraph(c, L.T("Покупные листья сохраняются на этом устройстве. Не удаляй игру: облачного кошелька пока нет."), 23, y + 15, 344, 12, Ui.Ink, true) + 18;
        }

        // ---------- tab 2: paid bundles and leaf collections ----------

        private float BuildBundles(Transform c, float y)
        {
            foreach (string id in Catalog.Permanent)
            {
                string product = id;
                bool noAds = id == Catalog.NoAds, winter = id == Catalog.Winter;
                float cardHeight = noAds ? 161 : 240;
                Ui.Panel(c, 16, y, 358, cardHeight, Color.white, 24);
                if (noAds)
                {
                    Ui.Label(c, L.T("Без рекламы"), 33, y + 33, 23, Ui.Ink, true, false);
                    Ui.Paragraph(c, L.T("Все ролики отключены. Одно продолжение и ×2 листиков за попытку — без видео."), 33, y + 59, 324, 12, Ui.Ink, false);
                }
                else
                {
                    Ui.Panel(c, 30, y + 12, 330, 121, Ui.Rgb(winter ? 0xDEF4FB : 0xE9DDF6), 18);
                    Pip(c, 195, y + 73, 88, winter ? "apple-ice" : "apple-cosmic", winter ? "hat-wizard" : "hat-crown", winter ? "trail-snow" : "trail-star", winter ? "wings-ice" : "wings-star", false);
                    Ui.Label(c, L.T(winter ? "Зимняя сказка" : "Звёздный сад"), 34, y + 164, 22, Ui.Ink, true, false);
                    Ui.Label(c, L.T("6 предметов в наборе"), 34, y + 184, 12, Ui.Ink, false, false);
                }
                if (Wallet.Entitlements.Contains(id)) ShopButton(c, L.T("Куплено ✓"), 30, y + cardHeight - 49, 330, 40, false, null);
                else ShopButton(c, Store.Price(id), 30, y + cardHeight - 49, 330, 40, true, () => Store.Buy(product));
                y += cardHeight + 15;
            }

            foreach (Catalog.Collection collection in Catalog.Collections)
            {
                Catalog.Collection group = collection;
                int cost = group.Cost(Wallet.Owned);
                Ui.Panel(c, 16, y, 358, 200, Color.white, 24);
                Ui.Panel(c, 30, y + 10, 330, 96, Ui.Rgb(0xE8F1D6), 18);
                // Collection ids are ordered apple, hat, wings, trail, weather.
                Pip(c, 195, y + 62, 68, group.Ids[0], group.Ids[1], group.Ids[3], group.Ids[2], true);
                Ui.Label(c, L.T(group.Title), 33, y + 134, 19, Ui.Ink, true, false);
                Ui.Label(c, L.T("5 предметов • скидка 20%"), 33, y + 153, 12, Ui.Ink, false, false);
                if (cost == 0) ShopButton(c, L.T("Выбрать"), 30, y + 162, 330, 31, false, () => { Wallet.EquipCollection(group); dirty = true; });
                else ShopButton(c, cost.ToString(), 30, y + 162, 330, 31, true, () => BuyCollection(group), "GoldenLeaf");
                y += 215;
            }
            return y;
        }

        private void BuyCollection(Catalog.Collection group)
        {
            Dialogs.Alert(L.T(group.Title), L.T("Купить за") + " " + group.Cost(Wallet.Owned), null,
                new DialogButton(L.T("Купить"), () =>
                {
                    if (Wallet.BuyCollection(group)) Haptic();
                    else ShowShopTab(1); // not enough leaves: go to the leaf packs
                    dirty = true;
                }, true),
                new DialogButton(L.T("Отмена"), null));
        }
    }
}
