using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>The choice between districts. Tier-ups get a gold pulsing rim, a banner and a taller card.</summary>
    internal sealed class UpgradeScreen
    {
        const int MaxCards = 4;
        const float CardWidth = 400f, CardGap = 40f;
        static readonly Color TierInner = new Color(0.31f, 0.19f, 0.2f, 1f);
        static readonly Color TierInnerFocus = new Color(0.47f, 0.29f, 0.23f, 1f);

        sealed class Card
        {
            public RectTransform Rect;
            public Image Rim, Inner;
            public Button Button;
            public FocusStyle Focus;
            public Text Rarity, Title, Description;
            public GameObject Banner;
            public bool IsTierUp;
        }

        public readonly UiScreen Screen;
        readonly Card[] cards = new Card[MaxCards];
        readonly Action<int> chosen;
        IReadOnlyList<UpgradeOffer> shown;
        UpgradeOffer shownFirst;
        int shownCount = -1;

        public UpgradeScreen(Transform parent, Action<int> chosen)
        {
            this.chosen = chosen;
            Screen = new UiScreen("UpgradeScreen", parent, new Color(0.086f, 0.063f, 0.153f, 0.9f), 0.5f);

            Text heading = UiFactory.MakeText("Heading", Screen.Root, "CHOOSE YOUR UPGRADE", 64, UiFactory.Paper,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(1400, 80));
            Text sub = UiFactory.MakeText("Sub", Screen.Root, "The gate lets you carry one thing through.", 28,
                UiFactory.Muted);
            UiFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(1400, 40));
            Text hint = UiFactory.MakeText("Hint", Screen.Root, "Left / Right to compare     A or Enter to take it", 26,
                UiFactory.Muted);
            UiFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(1400, 40));

            for (int i = 0; i < MaxCards; i++) cards[i] = MakeCard(i);
        }

        Card MakeCard(int index)
        {
            var card = new Card { Rim = UiFactory.MakePanel("Card" + index, Screen.Root, Color.white) };
            card.Rim.raycastTarget = true;
            card.Rect = card.Rim.rectTransform;
            card.Inner = UiFactory.MakePanel("Inner", card.Rect, UiFactory.Panel);
            UiFactory.Stretch(card.Inner.rectTransform, 6f);

            card.Rarity = UiFactory.MakeText("Rarity", card.Rect, "", 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(card.Rarity.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -34), new Vector2(340, 34));
            card.Title = UiFactory.MakeText("Title", card.Rect, "", 40, UiFactory.Paper, TextAnchor.MiddleCenter,
                FontStyle.Bold, true);
            UiFactory.Place(card.Title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(340, 110));
            card.Description = UiFactory.MakeText("Description", card.Rect, "", 28, UiFactory.Paper, TextAnchor.UpperCenter,
                FontStyle.Normal, true);
            UiFactory.Place(card.Description.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(330, 220));

            Image banner = UiFactory.MakePanel("Banner", card.Rect, UiFactory.Gold);
            UiFactory.Place(banner.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 28), new Vector2(330, 60));
            Text bannerText = UiFactory.MakeText("Text", banner.transform, "NEW BOARD", 28, UiFactory.Night,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(bannerText.rectTransform);
            card.Banner = banner.gameObject;

            card.Button = card.Rim.gameObject.AddComponent<Button>();
            card.Button.targetGraphic = card.Rim;
            card.Button.transition = Selectable.Transition.None;
            card.Button.onClick.AddListener(() => Choose(index));
            card.Focus = card.Rim.gameObject.AddComponent<FocusStyle>();
            card.Rim.gameObject.SetActive(false);
            return card;
        }

        void Choose(int index)
        {
            // Locked first: choosing usually switches the phase, and closes this screen, before it returns.
            Screen.Lock(0.6f);
            chosen(index);
        }

        public void Open(IReadOnlyList<UpgradeOffer> offers)
        {
            Fill(offers);
            Screen.Open();
        }

        public void Tick(IReadOnlyList<UpgradeOffer> offers)
        {
            // Offers may be filled in just after the phase event.
            UpgradeOffer first = offers != null && offers.Count > 0 ? offers[0] : null;
            if (offers != shown || (offers != null ? offers.Count : 0) != shownCount || first != shownFirst) Fill(offers);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            for (int i = 0; i < MaxCards; i++)
                if (cards[i].IsTierUp) cards[i].Rim.color = Color.Lerp(UiFactory.Ember, UiFactory.Gold, pulse);
            Screen.Tick();
        }

        void Fill(IReadOnlyList<UpgradeOffer> offers)
        {
            shown = offers;
            shownCount = offers != null ? offers.Count : 0;
            shownFirst = shownCount > 0 ? offers[0] : null;
            int visible = Mathf.Min(shownCount, MaxCards);
            int preferred = 0;
            for (int i = 0; i < MaxCards; i++)
            {
                Card card = cards[i];
                bool used = i < visible && offers[i] != null;
                card.IsTierUp = used && offers[i].IsTierUp;
                card.Rim.gameObject.SetActive(used);
                if (!used) continue;

                UpgradeOffer offer = offers[i];
                if (offer.IsTierUp) preferred = i;
                Color rarity = offer.IsTierUp ? UiFactory.Gold : RarityColor(offer.Rarity);
                card.Rim.color = rarity;
                card.Rarity.color = rarity;
                card.Rarity.text = offer.IsTierUp ? "TIER UP" : (offer.Rarity ?? "").ToUpperInvariant();
                card.Title.text = offer.Title ?? "";
                card.Description.text = offer.Description ?? "";
                card.Banner.SetActive(offer.IsTierUp);
                card.Focus.Configure(card.Inner, offer.IsTierUp ? TierInner : UiFactory.Panel,
                    offer.IsTierUp ? TierInnerFocus : UiFactory.Raised, null, Color.white, Color.white, 1.06f);

                float x = (i - (visible - 1) * 0.5f) * (CardWidth + CardGap);
                UiFactory.Place(card.Rect, new Vector2(0.5f, 0.5f), new Vector2(x, -20),
                    new Vector2(CardWidth, offer.IsTierUp ? 620f : 540f));
            }
            Screen.First = visible > 0 ? cards[preferred].Button : null;
        }

        static Color RarityColor(string rarity)
        {
            switch ((rarity ?? "").ToLowerInvariant())
            {
                case "uncommon": return UiFactory.Mint;
                case "rare": return new Color(0.45f, 0.7f, 1f);
                case "epic": return new Color(0.83f, 0.5f, 1f);
                case "legendary": return UiFactory.Ember;
                default: return new Color(0.74f, 0.72f, 0.8f);
            }
        }
    }
}
