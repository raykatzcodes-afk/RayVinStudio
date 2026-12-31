using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>
    /// The choice between districts. Cards are dealt in one after another; the picked one jumps forward while the rest
    /// drop away, and only then is the director told. New boards get a taller gold card.
    /// </summary>
    internal sealed class UpgradeScreen
    {
        const int MaxCards = 4, RarityPips = 4;
        const float CardWidth = 410f, CardGap = 36f, DealSeconds = 0.38f, DealGap = 0.11f, PickSeconds = 0.42f;

        sealed class Card
        {
            public RectTransform Holder;
            public CanvasGroup Group;
            public FacetPanel Rim, Inner, Badge, Banner, SetBack;
            public Image Icon, Shine;
            public Button Button;
            public FocusStyle Focus;
            public Text Family, Rarity, Title, Effect, Set;
            public readonly FacetPanel[] Pips = new FacetPanel[RarityPips];
            public bool Used, IsTierUp, Dealt;
            public int Rank;
            public Color Tint;
        }

        public readonly UiScreen Screen;
        readonly Card[] cards = new Card[MaxCards];
        readonly Action<int> chosen;
        IReadOnlyList<UpgradeOffer> shown;
        UpgradeOffer shownFirst;
        int shownCount = -1, picked = -1;
        float age, pickAge;

        public UpgradeScreen(Transform parent, Action<int> chosen)
        {
            this.chosen = chosen;
            Screen = new UiScreen("UpgradeScreen", parent, UiFactory.Backdrop, 0.6f);

            Text heading = UiFactory.Outlined(UiFactory.MakeText("Heading", Screen.Root, "PICK ONE", 88, UiFactory.Paper,
                TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 4f);
            UiFactory.Place(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -56), new Vector2(1400, 100));
            heading.rectTransform.localEulerAngles = new Vector3(0, 0, 1.5f);
            Text sub = UiFactory.Outlined(UiFactory.MakeText("Sub", Screen.Root, "The gate lets you carry one thing through.", 30,
                UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold));
            UiFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -164), new Vector2(1400, 40));
            Text hint = UiFactory.Outlined(UiFactory.MakeText("Hint", Screen.Root, "Left / Right to compare     A or Enter to take it", 26,
                UiFactory.Paper));
            UiFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 44), new Vector2(1400, 40));

            for (int i = 0; i < MaxCards; i++) cards[i] = MakeCard(i);
        }

        Card MakeCard(int index)
        {
            var top = new Vector2(0.5f, 1f);
            // The holder is moved by the dealing; FocusStyle scales the card inside it.
            var card = new Card { Holder = UiFactory.NewRect("Card" + index, Screen.Root) };
            card.Group = card.Holder.gameObject.AddComponent<CanvasGroup>();
            card.Rim = UiFactory.MakePanel("Rim", card.Holder, PanelStyle.Block, Color.white);
            UiFactory.Stretch(card.Rim.rectTransform);
            Transform root = card.Rim.transform;
            card.Inner = UiFactory.MakePanel("Inner", root, PanelStyle.Parchment, UiFactory.Parchment);
            UiFactory.Stretch(card.Inner.rectTransform, 13f);

            card.Badge = UiFactory.MakePanel("Badge", root, PanelStyle.Block, Color.white);
            UiFactory.Place(card.Badge.rectTransform, top, new Vector2(0, -36), new Vector2(136, 136));
            card.Icon = UiFactory.MakeIcon("Icon", card.Badge.transform, null, UiFactory.Night);
            UiFactory.Stretch(card.Icon.rectTransform, 22f);

            card.Family = UiFactory.MakeText("Family", root, "", 22, UiFactory.ParchmentInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(card.Family.rectTransform, top, new Vector2(0, -180), new Vector2(330, 28));
            card.Title = UiFactory.MakeText("Title", root, "", 40, UiFactory.Night, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(card.Title.rectTransform, top, new Vector2(0, -210), new Vector2(348, 88));
            UiFactory.Fit(card.Title, 22);
            card.Effect = UiFactory.MakeText("Effect", root, "", 29, UiFactory.ParchmentInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Fit(card.Effect, 17);
            card.SetBack = UiFactory.MakePanel("Set", root, PanelStyle.Block, UiFactory.Panel);
            UiFactory.Place(card.SetBack.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 104), new Vector2(350, 66));
            card.Set = UiFactory.MakeText("Text", card.SetBack.transform, "", 23, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(card.Set.rectTransform, 7f);
            UiFactory.Fit(card.Set, 13);

            for (int i = 0; i < RarityPips; i++)
            {
                card.Pips[i] = UiFactory.MakePanel("Pip", root, PanelStyle.Block, Color.white);
                UiFactory.Place(card.Pips[i].rectTransform, new Vector2(0.5f, 0f), new Vector2((i - 1.5f) * 34f, 66), new Vector2(26, 26));
                card.Pips[i].rectTransform.localEulerAngles = new Vector3(0, 0, 45f);
            }
            card.Rarity = UiFactory.MakeText("Rarity", root, "", 24, UiFactory.Night, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(card.Rarity.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(330, 32));
            card.Banner = UiFactory.MakePanel("Banner", root, PanelStyle.Block, UiFactory.Ember);
            UiFactory.Place(card.Banner.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 34), new Vector2(330, 66));
            Text bannerText = UiFactory.MakeText("Text", card.Banner.transform, "NEW BOARD!", 32, UiFactory.Night,
                TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            UiFactory.Stretch(bannerText.rectTransform);

            card.Shine = UiFactory.MakeFlat("Shine", root, Color.clear);
            UiFactory.Stretch(card.Shine.rectTransform, 6f);

            card.Button = UiFactory.MakeClickable(card.Rim, () => Choose(index));
            card.Focus = card.Rim.gameObject.AddComponent<FocusStyle>();
            card.Holder.gameObject.SetActive(false);
            return card;
        }

        void Choose(int index)
        {
            if (picked >= 0) return;
            Screen.Lock(PickSeconds + 0.6f);
            picked = index;
            pickAge = 0f;
            UiSignals.Raise(UiSound.Pick);
        }

        public void Open(IReadOnlyList<UpgradeOffer> offers)
        {
            Fill(offers);
            Screen.Open();
        }

        public void Tick(IReadOnlyList<UpgradeOffer> offers)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (picked >= 0)
            {
                pickAge += dt;
                AnimatePick(Mathf.Clamp01(pickAge / PickSeconds));
                Screen.Tick();
                if (pickAge < PickSeconds) return;
                int index = picked;
                picked = -1;
                // If the director takes it, the phase changes and this screen closes before the call returns.
                chosen(index);
                if (Screen.Root.gameObject.activeSelf) Deal();
                return;
            }

            // Offers may be filled in just after the phase event.
            UpgradeOffer first = offers != null && offers.Count > 0 ? offers[0] : null;
            if (offers != shown || (offers != null ? offers.Count : 0) != shownCount || first != shownFirst) Fill(offers);

            age += dt;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            int order = 0;
            foreach (Card card in cards)
            {
                if (!card.Used) continue;
                float t = Mathf.Clamp01((age - order++ * DealGap) / DealSeconds);
                if (t > 0f && !card.Dealt)
                {
                    card.Dealt = true;
                    UiSignals.Raise(UiSound.Reveal);
                }
                float back = t - 1f, eased = 1f + 2.4f * back * back * back + 1.4f * back * back;
                card.Holder.localScale = new Vector3(Mathf.Max(0.02f, Mathf.LerpUnclamped(0f, 1f, eased)), 1f, 1f);
                card.Holder.anchoredPosition = new Vector2(card.Holder.anchoredPosition.x, Mathf.LerpUnclamped(-190f, -40f, eased));
                card.Group.alpha = Mathf.Clamp01(t * 3f);
                // Rarer cards arrive with a brighter flash.
                float flash = t >= 1f ? 0f : (1f - t) * (0.25f + 0.2f * card.Rank);
                card.Shine.color = new Color(1f, 0.97f, 0.85f, flash);
                if (card.IsTierUp) card.Rim.color = Color.Lerp(UiFactory.Ember, UiFactory.Gold, pulse);
                card.Badge.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 1.6f + order * 2f) * 3f);
            }
            Screen.Tick();
        }

        void AnimatePick(float t)
        {
            for (int i = 0; i < MaxCards; i++)
            {
                Card card = cards[i];
                if (!card.Used) continue;
                float x = card.Holder.anchoredPosition.x;
                if (i == picked)
                {
                    float scale = 1f + 0.14f * Mathf.Sin(t * Mathf.PI * 0.5f);
                    card.Holder.localScale = new Vector3(scale, scale, 1f);
                    card.Shine.color = new Color(1f, 0.97f, 0.85f, 0.6f * (1f - t) * (1f - t));
                }
                else
                {
                    card.Holder.anchoredPosition = new Vector2(x, -40f - 260f * t * t);
                    card.Group.alpha = 1f - t;
                }
            }
        }

        void Deal()
        {
            age = 0f;
            foreach (Card card in cards)
            {
                card.Dealt = false;
                card.Group.alpha = 0f;
            }
        }

        void Fill(IReadOnlyList<UpgradeOffer> offers)
        {
            shown = offers;
            shownCount = offers != null ? offers.Count : 0;
            shownFirst = shownCount > 0 ? offers[0] : null;
            picked = -1;
            int visible = Mathf.Min(shownCount, MaxCards);
            int preferred = 0;
            for (int i = 0; i < MaxCards; i++)
            {
                Card card = cards[i];
                card.Used = i < visible && offers[i] != null;
                card.Holder.gameObject.SetActive(card.Used);
                if (!card.Used) continue;
                if (offers[i].IsTierUp) preferred = i;
                float x = (i - (visible - 1) * 0.5f) * (CardWidth + CardGap);
                UiFactory.Place(card.Holder, new Vector2(0.5f, 0.5f), new Vector2(x, -40),
                    new Vector2(CardWidth, offers[i].IsTierUp ? 670f : 610f));
                FillCard(card, offers[i]);
            }
            Screen.First = visible > 0 ? cards[preferred].Button : null;
            Deal();
        }

        static void FillCard(Card card, UpgradeOffer offer)
        {
            card.IsTierUp = offer.IsTierUp;
            card.Rank = offer.IsTierUp ? 4 : RarityRank(offer.Rarity);
            card.Tint = offer.IsTierUp ? UiFactory.Gold : RarityColor(card.Rank);
            card.Rim.color = card.Tint;
            SplitDescription(offer.Description, out string effect, out string set);
            UiIcon icon = UiIcons.Guess(offer.Id, effect);
            string family = set.Length > 0 ? set.Split(' ')[0] : UiIcons.FamilyOf(icon);
            card.Icon.sprite = UiIcons.Get(icon);
            card.Badge.color = UiIcons.FamilyColor(family);
            card.Family.text = offer.IsTierUp ? "YOUR BOARD BECOMES A" : family.ToUpperInvariant();
            card.Title.text = offer.Title ?? "";
            card.Rarity.text = (offer.Rarity ?? "").ToUpperInvariant();
            card.Rarity.enabled = !offer.IsTierUp;
            card.Banner.gameObject.SetActive(offer.IsTierUp);
            for (int i = 0; i < RarityPips; i++)
            {
                card.Pips[i].gameObject.SetActive(!offer.IsTierUp);
                card.Pips[i].color = i < card.Rank ? card.Tint : new Color(0.7f, 0.6f, 0.44f);
            }

            card.Effect.text = effect;
            card.Set.text = set;
            card.SetBack.gameObject.SetActive(set.Length > 0 && !offer.IsTierUp);
            UiFactory.Place(card.Effect.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -304),
                new Vector2(346, set.Length > 0 && !offer.IsTierUp ? 130 : offer.IsTierUp ? 240 : 196));
            card.Focus.Configure(card.Inner, UiFactory.Parchment, new Color(1f, 0.97f, 0.86f), null, Color.white, Color.white, 1.07f);
        }

        /// <summary>The Run module puts what an upgrade does on the first line and its set progress on the second.</summary>
        static void SplitDescription(string text, out string effect, out string set)
        {
            text = text ?? "";
            int line = text.IndexOf('\n');
            effect = line < 0 ? text : text.Substring(0, line);
            set = line < 0 ? "" : text.Substring(line + 1).Trim();
        }

        static int RarityRank(string rarity)
        {
            switch ((rarity ?? "").ToLowerInvariant())
            {
                case "uncommon":
                case "rare": return 2;
                case "epic": return 3;
                case "legendary": return 4;
                default: return 1;
            }
        }

        static Color RarityColor(int rank)
        {
            switch (rank)
            {
                case 2: return new Color(0.27f, 0.62f, 0.95f);
                case 3: return new Color(0.7f, 0.36f, 0.9f);
                case 4: return new Color(1f, 0.56f, 0.14f);
                default: return new Color(0.62f, 0.6f, 0.56f);
            }
        }
    }
}
