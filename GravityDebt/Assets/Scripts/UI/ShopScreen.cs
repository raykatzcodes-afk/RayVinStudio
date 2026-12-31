using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>Spends banked coins. Kept to the left so the real board, wearing the highlighted look, shows on the right.</summary>
    internal sealed class ShopScreen : Page
    {
        const int CardCount = 8, WideCount = 5, MaxPips = 8;
        const float Width = 880f;
        static readonly string[] tabNames = { "PERKS", "DECK", "ACCENT", "WHEELS", "TRAIL", "PATTERN", "SHAPE" };
        static readonly Color ownedColor = new Color(0.17f, 0.32f, 0.25f, 1f), ownedFocus = new Color(0.22f, 0.42f, 0.32f, 1f);

        sealed class Card
        {
            public FacetPanel Back, Tile;
            public Image Icon, Coin;
            public Button Button;
            public FocusStyle Focus;
            public Text Title, State, Strength, Weakness;
            public Image StrengthArrow, WeaknessArrow;
            public readonly Image[] Pips = new Image[MaxPips];
        }

        readonly IShop shop;
        readonly Func<IRider> rider;
        readonly TabBar tabs;
        readonly Card[] cards = new Card[CardCount];
        readonly List<ShopItem> items = new List<ShopItem>();
        readonly Button back, previous, next;
        readonly Text coins, pageText, detailTitle, detail, message;
        int page, focused = -1, shownCoins = -1;
        float messageAge = 10f;
        bool open;

        public ShopScreen(Transform parent, IShop shop, Func<IRider> rider, Action goBack)
        {
            this.shop = shop;
            this.rider = rider;
            Screen = new UiScreen("Shop", parent, Color.clear, 0.1f);
            var topLeft = new Vector2(0, 1);
            FacetPanel panel = UiFactory.MakePanel("Panel", Screen.Root, PanelStyle.Slab, UiFactory.Slab);
            UiFactory.Place(panel.rectTransform, new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(Width, 1000));
            Text title = UiFactory.MakeText("Title", panel.transform, "BOARD SHOP", UiFactory.Heading, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(title.rectTransform, topLeft, new Vector2(40, -28), new Vector2(520, 66));
            Image purse = UiFactory.MakeIcon("Purse", panel.transform, UiIcons.Get(UiIcon.Coin), UiFactory.Gold);
            UiFactory.Place(purse.rectTransform, new Vector2(1, 1), new Vector2(-40, -46), new Vector2(34, 34));
            coins = UiFactory.MakeText("Coins", panel.transform, "", 34, UiFactory.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Place(coins.rectTransform, new Vector2(1, 1), new Vector2(-94, -34), new Vector2(240, 52));

            for (int i = 0; i < CardCount; i++) cards[i] = MakeCard(panel.transform, i);

            FacetPanel note = UiFactory.MakePanel("Detail", panel.transform, PanelStyle.Slab, new Color(0.09f, 0.07f, 0.1f, 0.7f));
            UiFactory.Place(note.rectTransform, topLeft, new Vector2(34, -716), new Vector2(Width - 68, 170));
            detailTitle = UiFactory.MakeText("Title", note.transform, "", UiFactory.Strong, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(detailTitle.rectTransform, topLeft, new Vector2(24, -12), new Vector2(Width - 120, 40));
            UiFactory.Fit(detailTitle, 18);
            detail = UiFactory.MakeText("Text", note.transform, "", UiFactory.Body, UiFactory.Muted, TextAnchor.UpperLeft);
            UiFactory.Place(detail.rectTransform, topLeft, new Vector2(24, -54), new Vector2(Width - 120, 66));
            UiFactory.Fit(detail, UiFactory.Small);
            message = UiFactory.MakeText("Message", note.transform, "", UiFactory.Body, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(message.rectTransform, topLeft, new Vector2(24, -122), new Vector2(Width - 120, 38));
            UiFactory.Fit(message, UiFactory.Small);

            back = UiFactory.MakeButton("Back", panel.transform, "BACK", () => goBack());
            UiFactory.Place((RectTransform)back.transform, topLeft, new Vector2(34, -904), new Vector2(300, 66));
            previous = UiFactory.MakeButton("Previous", panel.transform, "PREVIOUS", () => Turn(-1));
            UiFactory.Place((RectTransform)previous.transform, topLeft, new Vector2(390, -904), new Vector2(180, 66));
            pageText = UiFactory.MakeText("Page", panel.transform, "", 24, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(pageText.rectTransform, topLeft, new Vector2(576, -904), new Vector2(84, 66));
            next = UiFactory.MakeButton("Next", panel.transform, "NEXT", () => Turn(1));
            UiFactory.Place((RectTransform)next.transform, topLeft, new Vector2(666, -904), new Vector2(180, 66));

            tabs = new TabBar(panel.transform, new Vector2(34, -104), Width - 68, 52, tabNames, _ => { page = 0; Fill(); });
            Fill();
        }

        Card MakeCard(Transform parent, int index)
        {
            var left = new Vector2(0, 0.5f);
            var topLeft = new Vector2(0, 1);
            var card = new Card { Back = UiFactory.MakePanel("Card" + index, parent, PanelStyle.Block, UiFactory.Panel) };
            Transform root = card.Back.transform;
            card.Tile = UiFactory.MakePanel("Tile", root, PanelStyle.Block, Color.white);
            UiFactory.Place(card.Tile.rectTransform, left, new Vector2(16, 0), new Vector2(90, 90));
            card.Icon = UiFactory.MakeIcon("Icon", card.Tile.transform, null, Color.white);
            UiFactory.Stretch(card.Icon.rectTransform, 13f);
            card.Title = UiFactory.MakeText("Title", root, "", 24, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(card.Title.rectTransform, topLeft, new Vector2(120, -14), new Vector2(264, 38));
            UiFactory.Fit(card.Title, UiFactory.Small);
            for (int i = 0; i < MaxPips; i++)
            {
                card.Pips[i] = UiFactory.MakeFlat("Pip", root, UiFactory.Gold);
                UiFactory.Place(card.Pips[i].rectTransform, topLeft, new Vector2(120 + i * 27, -58), new Vector2(21, 9));
            }
            card.Coin = UiFactory.MakeIcon("Coin", root, UiIcons.Get(UiIcon.Coin), UiFactory.Gold);
            UiFactory.Place(card.Coin.rectTransform, topLeft, new Vector2(120, -78), new Vector2(28, 28));
            card.State = UiFactory.MakeText("State", root, "", UiFactory.Body, UiFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(card.State.rectTransform, topLeft, new Vector2(154, -76), new Vector2(230, 32));
            UiFactory.Fit(card.State, UiFactory.Small);
            card.Strength = MakeTrade(root, -7f, UiFactory.Mint, 0f, out card.StrengthArrow);
            card.Weakness = MakeTrade(root, -50f, new Color(1f, 0.66f, 0.55f), 180f, out card.WeaknessArrow);
            card.Button = UiFactory.MakeClickable(card.Back, () => Press(index));
            card.Focus = card.Back.gameObject.AddComponent<FocusStyle>();
            return card;
        }

        /// <summary>One line of a deck's trade: what it is good at, or what that costs.</summary>
        static Text MakeTrade(Transform root, float y, Color color, float angle, out Image arrow)
        {
            var topLeft = new Vector2(0, 1);
            arrow = UiFactory.MakeIcon("Arrow", root, UiFactory.ArrowSprite, color);
            UiFactory.Place(arrow.rectTransform, topLeft, new Vector2(370, y - 7f), new Vector2(26, 26));
            // Turned about its middle, so it stays where it was put.
            arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.anchoredPosition = new Vector2(383, y - 20f);
            arrow.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
            Text text = UiFactory.MakeText("Trade", root, "", 20, color, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(text.rectTransform, topLeft, new Vector2(406, y), new Vector2(388, 41));
            return UiFactory.Fit(text, UiFactory.Small);
        }

        /// <summary>Decks are compared one under another, full width; everything else is two to a row.</summary>
        bool Wide => tabs != null && tabs.Current == (int)ShopCategory.Shape;
        int PerPage => Wide ? WideCount : CardCount;
        int Columns => Wide ? 1 : 2;

        void Arrange()
        {
            var topLeft = new Vector2(0, 1);
            bool wide = Wide;
            for (int i = 0; i < CardCount; i++)
            {
                Card card = cards[i];
                if (wide) UiFactory.Place(card.Back.rectTransform, topLeft, new Vector2(34, -174 - i * 106), new Vector2(812, 99));
                else UiFactory.Place(card.Back.rectTransform, topLeft, new Vector2(34 + i % 2 * 409, -176 - i / 2 * 132), new Vector2(401, 124));
                float tile = wide ? 78f : 90f;
                card.Tile.rectTransform.sizeDelta = new Vector2(tile, tile);
                card.Title.rectTransform.sizeDelta = new Vector2(wide ? 236f : 264f, 38f);
                card.Strength.gameObject.SetActive(wide);
                card.Weakness.gameObject.SetActive(wide);
                card.StrengthArrow.gameObject.SetActive(wide);
                card.WeaknessArrow.gameObject.SetActive(wide);
            }
        }

        /// <summary>
        /// Reads "strength but cost", "Strength: a. Cost: b", two sentences, or two lines. Anything else is all strength.
        /// </summary>
        internal static void SplitTrade(string text, out string strength, out string cost)
        {
            text = (text ?? "").Trim();
            int at = -1, skip = 0;
            foreach (string mark in new[] { "\n", "Cost:", ", but ", " but ", "; ", ". " })
            {
                at = text.IndexOf(mark, StringComparison.OrdinalIgnoreCase);
                skip = mark.Length;
                if (at > 0) break;
            }
            strength = Tidy(at > 0 ? text.Substring(0, at) : text);
            cost = at > 0 ? Tidy(text.Substring(at + skip)) : "";
        }

        static string Tidy(string part)
        {
            part = part.Trim();
            foreach (string label in new[] { "Strength:", "Cost:" })
                if (part.StartsWith(label, StringComparison.OrdinalIgnoreCase)) part = part.Substring(label.Length);
            part = part.Trim(' ', '.', ',', ';');
            return part.Length > 0 ? char.ToUpperInvariant(part[0]) + part.Substring(1) : "";
        }

        int PageCount => Mathf.Max(1, (items.Count + PerPage - 1) / PerPage);

        void Turn(int step)
        {
            page = (page + step + PageCount) % PageCount;
            Fill();
        }

        ShopItem ItemAt(int card)
        {
            int at = page * PerPage + card;
            return card >= 0 && card < PerPage && at < items.Count ? items[at] : null;
        }

        // ---- Showing ----

        void Fill()
        {
            var category = (ShopCategory)(tabs != null ? tabs.Current : 0);
            items.Clear();
            IReadOnlyList<ShopItem> all = shop.Items;
            if (all != null)
                for (int i = 0; i < all.Count; i++)
                    if (all[i] != null && all[i].Category == category) items.Add(all[i]);
            page = Mathf.Clamp(page, 0, PageCount - 1);

            Arrange();
            int visible = 0;
            for (int i = 0; i < CardCount; i++)
            {
                ShopItem item = ItemAt(i);
                cards[i].Back.gameObject.SetActive(item != null);
                if (item == null) continue;
                visible++;
                FillCard(cards[i], item);
            }

            if (shownCoins != shop.BankedCoins)
            {
                shownCoins = shop.BankedCoins;
                coins.text = Hud.Format(shownCoins);
            }
            bool turning = PageCount > 1;
            previous.gameObject.SetActive(turning);
            next.gameObject.SetActive(turning);
            pageText.text = turning ? Hud.Format(page + 1) + " / " + Hud.Format(PageCount) : "";
            LinkCards(visible, turning);
            focused = -1;   // the next Tick writes the details again
        }

        void LinkCards(int visible, bool turning)
        {
            Selectable tab = tabs?.Active;
            int columns = Columns, lastRow = (visible - 1) / columns;
            for (int i = 0; i < visible; i++)
            {
                int column = i % columns;
                Selectable below = i + columns < visible ? cards[i + columns].Button : i / columns < lastRow ? cards[visible - 1].Button
                    : column == 1 && turning ? next : (Selectable)back;
                UiFactory.Link(cards[i].Button, i >= columns ? cards[i - columns].Button : tab, below,
                    column > 0 ? cards[i - 1].Button : null, column + 1 < columns && i + 1 < visible ? cards[i + 1].Button : null);
            }
            Selectable last = visible > 0 ? cards[visible - 1].Button : tab;
            Selectable lastLeft = visible > 0 ? cards[lastRow * columns].Button : tab;
            UiFactory.Link(back, lastLeft, null, turning ? next : null, turning ? previous : null);
            UiFactory.Link(previous, last, null, back, next);
            UiFactory.Link(next, last, null, previous, back);
            Selectable first = visible > 0 ? cards[0].Button : (Selectable)back;
            tabs?.Link(first);
            Screen.First = first;
        }

        static bool IsLook(ShopItem item) => item.Category != ShopCategory.Upgrade;

        static bool Finished(ShopItem item) => IsLook(item) ? item.Owned : item.Level >= Mathf.Max(1, item.MaxLevel);

        void FillCard(Card card, ShopItem item)
        {
            BoardStyle style = shop.Style;
            Color deck = style != null ? style.Deck : UiFactory.Ember, accent = style != null ? style.Accent : UiFactory.Gold;
            card.Icon.enabled = true;
            switch (item.Category)
            {
                case ShopCategory.Upgrade:
                    UiIcon icon = UiIcons.Guess(item.Id, item.Description);
                    card.Icon.sprite = UiIcons.Get(icon);
                    card.Icon.color = UiFactory.Night;
                    card.Tile.color = UiIcons.FamilyColor(UiIcons.FamilyOf(icon));
                    break;
                case ShopCategory.Pattern:
                    card.Icon.sprite = UiIcons.Pattern(item.Value);
                    card.Icon.color = accent;
                    card.Tile.color = deck;
                    break;
                case ShopCategory.Shape:
                    card.Icon.sprite = UiIcons.Shape(item.Value);
                    card.Icon.color = deck;
                    card.Tile.color = UiFactory.Parchment;
                    break;
                default:
                    card.Icon.enabled = false;
                    card.Tile.color = Opaque(item.Swatch);
                    break;
            }

            card.Title.text = item.Title ?? "";
            if (item.Category == ShopCategory.Shape)
            {
                SplitTrade(item.Description, out string strength, out string cost);
                // "Speed deck: +15% top speed": the numbers go here, the whole sentence stays in the detail below.
                int colon = strength.IndexOf(": ", StringComparison.Ordinal);
                if (colon > 0) strength = Tidy(strength.Substring(colon + 2));
                card.Strength.text = strength;
                card.Weakness.text = cost;
                card.StrengthArrow.enabled = strength.Length > 0 && cost.Length > 0;
                card.WeaknessArrow.enabled = cost.Length > 0;
            }
            int levels = !IsLook(item) && item.MaxLevel > 1 ? Mathf.Min(item.MaxLevel, MaxPips) : 0;
            // More levels than pips: each pip then stands for a share of them.
            int filled = levels == 0 ? 0 : item.MaxLevel <= MaxPips ? item.Level : Mathf.FloorToInt((float)item.Level / item.MaxLevel * MaxPips);
            for (int i = 0; i < MaxPips; i++)
            {
                card.Pips[i].enabled = i < levels;
                card.Pips[i].color = i < filled ? UiFactory.Gold : new Color(0f, 0f, 0f, 0.45f);
            }

            bool finished = Finished(item), worn = IsLook(item) && item.Equipped, affordable = shop.BankedCoins >= item.Cost;
            card.Coin.enabled = !finished;
            float stateY = Wide ? -53f : -76f;
            card.Coin.rectTransform.anchoredPosition = new Vector2(120, stateY - 2f);
            card.State.rectTransform.anchoredPosition = new Vector2(finished ? 120 : 154, stateY);
            card.State.text = worn ? "EQUIPPED" : finished ? (IsLook(item) ? "OWNED" : "MAXED OUT") : Hud.Format(item.Cost);
            card.State.color = finished ? UiFactory.Mint : affordable ? UiFactory.Gold : UiFactory.Alarm;
            card.Coin.color = affordable ? UiFactory.Gold : UiFactory.Alarm;
            bool lit = worn || (finished && !IsLook(item));
            card.Focus.Configure(card.Back, lit ? ownedColor : UiFactory.Panel, lit ? ownedFocus : UiFactory.Raised, null, Color.white, Color.white, 1f);
        }

        static Color Opaque(Color c) => new Color(c.r, c.g, c.b, 1f);

        // ---- Buying ----

        void Press(int index)
        {
            ShopItem item = ItemAt(index);
            if (item == null) return;
            string id = item.Id;
            string title = item.Title;
            if (Finished(item))
            {
                if (!IsLook(item)) Say("That one is as good as it gets.", UiFactory.Paper, UiSound.Denied);
                else if (item.Equipped) Say("Already on your board.", UiFactory.Paper, UiSound.Confirm);
                else if (shop.Equip(id)) Say(title + " is on your board.", UiFactory.Paper, UiSound.Confirm);
                else Say("That could not be fitted.", UiFactory.Paper, UiSound.Denied);
                return;
            }

            int missing = item.Cost - shop.BankedCoins;
            if (missing > 0)
            {
                Say("Not enough coins. You need " + Hud.Format(missing) + " more.", UiFactory.Alarm, UiSound.Denied);
                return;
            }
            bool look = IsLook(item);
            if (!shop.Buy(id))
            {
                Say("That could not be bought.", UiFactory.Paper, UiSound.Denied);
                return;
            }
            // A new look goes straight on. Harmless if the shop already did it.
            if (look) shop.Equip(id);
            Say(look ? "Yours, and on your board." : "Bought. It counts from your next run.", UiFactory.Mint, UiSound.Purchase);
        }

        void Say(string words, Color color, UiSound sound)
        {
            message.text = words;
            message.color = color;
            messageAge = 0f;
            UiSignals.Raise(sound);
        }

        void OnChanged() => Fill();

        // ---- Page ----

        public override void Open()
        {
            if (!open) shop.Changed += OnChanged;
            open = true;
            message.text = "";
            tabs.Show(0);
            base.Open();
        }

        public override void Close()
        {
            if (open)
            {
                shop.Changed -= OnChanged;
                Wear(shop.Style);
            }
            open = false;
            base.Close();
        }

        public override void Tick()
        {
            base.Tick();
            if (tabs.Tick()) UiScreen.Select(Screen.First);

            int now = FocusedCard();
            if (now != focused)
            {
                if (focused != -1) message.text = "";
                focused = now;
                ShowDetail(ItemAt(now));
            }

            // The line shakes when it says no; the coins flash with it.
            messageAge += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool refused = messageAge < 0.45f && message.color == UiFactory.Alarm;
            message.rectTransform.anchoredPosition = new Vector2(24f + (refused ? Mathf.Sin(messageAge * 60f) * 9f * (1f - messageAge / 0.45f) : 0f), -122f);
            coins.color = refused ? UiFactory.Alarm : UiFactory.Gold;
        }

        int FocusedCard()
        {
            EventSystem system = EventSystem.current;
            GameObject selected = system != null ? system.currentSelectedGameObject : null;
            if (selected == null) return -2;
            for (int i = 0; i < CardCount; i++)
                if (cards[i].Back.gameObject == selected) return i;
            return -2;
        }

        void ShowDetail(ShopItem item)
        {
            if (item == null)
            {
                detailTitle.text = items.Count == 0 ? "Nothing here yet" : tabNames[tabs.Current];
                detail.text = "Coins from your runs are spent here. Looks are tried on as you browse.";
                Wear(shop.Style);
                return;
            }
            detailTitle.text = item.Title ?? "";
            detail.text = item.Description ?? "";
            Wear(TriedOn(item));
        }

        /// <summary>The player's board with this item on it, bought or not.</summary>
        BoardStyle TriedOn(ShopItem item)
        {
            BoardStyle style = shop.Style;
            if (style == null || !IsLook(item)) return style;
            style = style.Copy();
            switch (item.Category)
            {
                case ShopCategory.Deck: style.Deck = item.Swatch; break;
                case ShopCategory.Accent: style.Accent = item.Swatch; break;
                case ShopCategory.Wheels: style.Wheels = item.Swatch; break;
                case ShopCategory.Trail: style.Trail = item.Swatch; break;
                case ShopCategory.Pattern: style.Pattern = item.Value; break;
                case ShopCategory.Shape: style.Shape = item.Value; break;
            }
            return style;
        }

        void Wear(BoardStyle style)
        {
            IRider wearer = rider();
            if (style != null && UiFactory.Alive(wearer)) wearer.SetStyle(style);
        }
    }
}
