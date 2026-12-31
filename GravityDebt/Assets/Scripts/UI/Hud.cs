using System.Collections.Generic;
using System.Globalization;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>Riding display. Every text remembers the value it shows and is only rewritten when that changes.</summary>
    internal sealed class Hud
    {
        const float PopupSeconds = 2.2f, NoticeSeconds = 4f;
        const int LowTimeSeconds = 15;
        static readonly string[] smallNumbers = new string[400];

        sealed class Popup
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Text Title, Detail;
            public float Age = PopupSeconds;
        }

        public readonly GameObject Root;
        readonly Text score, time, district, coins, speed, trick, notice, noticeSub, gateDistance;
        readonly Image scoreFill, boostFill;
        readonly GameObject boostRoot, gateChip;
        readonly RectTransform healthRow, gateArrow;
        readonly CanvasGroup noticeGroup;
        readonly List<Image> pips = new List<Image>();
        readonly Popup[] popups = new Popup[4];

        int shownScore, shownGoal, shownSeconds, shownDepth, shownCoins, shownSpeed, shownHealth, shownMaxHealth, shownDistance;
        float shownBoost, noticeAge = NoticeSeconds, groundedFor;
        string districtName, shownDistrictName;
        Vector3? exitPosition;
        Popup awaitingScore;
        bool goalMet;

        public Hud(Transform parent)
        {
            RectTransform root = UiFactory.NewRect("Hud", parent);
            UiFactory.Stretch(root);
            Root = root.gameObject;
            var topLeft = new Vector2(0, 1);
            var topCentre = new Vector2(0.5f, 1);
            var topRight = new Vector2(1, 1);
            var bottomRight = new Vector2(1, 0);
            var bottomCentre = new Vector2(0.5f, 0);

            Image scorePanel = UiFactory.MakePanel("Score", root, UiFactory.Panel);
            UiFactory.Place(scorePanel.rectTransform, topLeft, new Vector2(40, -36), new Vector2(430, 128));
            Text scoreLabel = UiFactory.MakeText("Label", scorePanel.transform, "DEBT PAID", 22, UiFactory.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(scoreLabel.rectTransform, topLeft, new Vector2(24, -14), new Vector2(380, 28));
            score = UiFactory.MakeText("Value", scorePanel.transform, "", 40, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(score.rectTransform, topLeft, new Vector2(24, -44), new Vector2(380, 46));
            scoreFill = UiFactory.MakeBar("Progress", scorePanel.transform, UiFactory.Ember, out RectTransform scoreTrack);
            UiFactory.Place(scoreTrack, topLeft, new Vector2(24, -100), new Vector2(382, 10));

            time = UiFactory.MakeText("Time", root, "", 72, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(time.rectTransform, topCentre, new Vector2(0, -30), new Vector2(400, 80));
            district = UiFactory.MakeText("District", root, "", 26, UiFactory.Muted);
            UiFactory.Place(district.rectTransform, topCentre, new Vector2(0, -112), new Vector2(900, 34));

            Image gate = UiFactory.MakePanel("GateChip", root, UiFactory.Mint);
            UiFactory.Place(gate.rectTransform, topCentre, new Vector2(0, -156), new Vector2(360, 54));
            gateChip = gate.gameObject;
            gateDistance = UiFactory.MakeText("Text", gate.transform, "GATE OPEN", 28, UiFactory.Night,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(gateDistance.rectTransform);
            Image arrow = UiFactory.MakePanel("Arrow", gate.transform, UiFactory.Night, false);
            arrow.sprite = UiFactory.ArrowSprite;
            gateArrow = arrow.rectTransform;
            UiFactory.Place(gateArrow, new Vector2(0.5f, 0.5f), new Vector2(-148, 0), new Vector2(32, 32));

            Image vitals = UiFactory.MakePanel("Vitals", root, UiFactory.Panel);
            UiFactory.Place(vitals.rectTransform, topRight, new Vector2(-40, -36), new Vector2(340, 110));
            healthRow = UiFactory.NewRect("Health", vitals.transform);
            UiFactory.Place(healthRow, topRight, new Vector2(-22, -18), new Vector2(296, 30));
            coins = UiFactory.MakeText("Coins", vitals.transform, "", 30, UiFactory.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Place(coins.rectTransform, topRight, new Vector2(-22, -60), new Vector2(296, 36));

            speed = UiFactory.MakeText("Speed", root, "", 72, UiFactory.Paper, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Place(speed.rectTransform, bottomRight, new Vector2(-140, 70), new Vector2(260, 80));
            Text unit = UiFactory.MakeText("Unit", root, "km/h", 28, UiFactory.Muted, TextAnchor.MiddleLeft);
            UiFactory.Place(unit.rectTransform, bottomRight, new Vector2(-40, 78), new Vector2(86, 40));
            RectTransform boost = UiFactory.NewRect("Boost", root);
            UiFactory.Place(boost, bottomRight, new Vector2(-40, 36), new Vector2(360, 24));
            boostRoot = boost.gameObject;
            Text boostLabel = UiFactory.MakeText("Label", boost, "BOOST", 20, UiFactory.Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(boostLabel.rectTransform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(80, 24));
            boostFill = UiFactory.MakeBar("Bar", boost, UiFactory.Mint, out RectTransform boostTrack);
            UiFactory.Place(boostTrack, new Vector2(1, 0.5f), Vector2.zero, new Vector2(270, 14));

            trick = UiFactory.MakeText("Trick", root, "", 44, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(trick.rectTransform, bottomCentre, new Vector2(0, 90), new Vector2(1000, 56));
            FitLongName(trick, 44);
            for (int i = 0; i < popups.Length; i++) popups[i] = MakePopup(root, bottomCentre);

            RectTransform noticeRect = UiFactory.NewRect("Notice", root);
            UiFactory.Place(noticeRect, new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1200, 140));
            noticeGroup = noticeRect.gameObject.AddComponent<CanvasGroup>();
            noticeGroup.alpha = 0f;
            notice = UiFactory.MakeText("Title", noticeRect, "", 68, UiFactory.Mint, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(notice.rectTransform, topCentre, Vector2.zero, new Vector2(1200, 80));
            noticeSub = UiFactory.MakeText("Sub", noticeRect, "", 32, UiFactory.Paper);
            UiFactory.Place(noticeSub.rectTransform, topCentre, new Vector2(0, -84), new Vector2(1200, 44));

            BeginDistrict();
        }

        static Popup MakePopup(Transform root, Vector2 anchor)
        {
            var popup = new Popup { Rect = UiFactory.NewRect("Popup", root) };
            UiFactory.Place(popup.Rect, anchor, new Vector2(0, 170), new Vector2(1000, 90));
            popup.Group = popup.Rect.gameObject.AddComponent<CanvasGroup>();
            popup.Group.alpha = 0f;
            popup.Title = UiFactory.MakeText("Title", popup.Rect, "", 40, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(popup.Title.rectTransform, new Vector2(0.5f, 1), Vector2.zero, new Vector2(1000, 48));
            FitLongName(popup.Title, 40);
            popup.Detail = UiFactory.MakeText("Detail", popup.Rect, "", 28, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(popup.Detail.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(1000, 36));
            return popup;
        }

        /// <summary>Long combos shrink instead of running off the screen.</summary>
        static void FitLongName(Text text, int size)
        {
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = size;
        }

        /// <summary>Forgets everything shown, so the next Tick writes it all again.</summary>
        public void BeginDistrict()
        {
            shownScore = shownGoal = shownSeconds = shownDepth = shownCoins = shownSpeed = int.MinValue;
            shownHealth = shownMaxHealth = shownDistance = int.MinValue;
            shownBoost = -1f;
            shownDistrictName = null;
            goalMet = false;
            gateChip.SetActive(false);
            gateArrow.gameObject.SetActive(false);
            trick.text = "";
            noticeAge = NoticeSeconds;
            noticeGroup.alpha = 0f;
            awaitingScore = null;
            foreach (Popup popup in popups)
            {
                popup.Age = PopupSeconds;
                popup.Group.alpha = 0f;
            }
        }

        public void SetLevel(LevelInfo level)
        {
            districtName = level != null ? level.DistrictName : null;
            exitPosition = level != null ? level.ExitPosition : (Vector3?)null;
            shownDepth = int.MinValue;
            shownDistance = int.MinValue;
        }

        public void ShowNotice(string title, string sub, Color color)
        {
            notice.text = title;
            notice.color = color;
            noticeSub.text = sub;
            noticeAge = 0f;
        }

        public void TrickStarted(string name)
        {
            trick.text = name ?? "";
            groundedFor = 0f;
        }

        public void Bailed()
        {
            trick.text = "";
            ShowNotice("BAILED", "Gravity took its cut.", UiFactory.Alarm);
        }

        public void TrickLanded(TrickResult result)
        {
            trick.text = "";
            Popup popup = popups[0];
            foreach (Popup candidate in popups)
                if (candidate.Age > popup.Age) popup = candidate;

            // Move the ones still showing up a line.
            foreach (Popup other in popups)
                if (other != popup && other.Age < PopupSeconds) other.Rect.anchoredPosition += new Vector2(0, 92);
            popup.Rect.anchoredPosition = new Vector2(0, 170);
            popup.Age = 0f;
            popup.Title.text = result.Name ?? "";
            Grade(result.Cleanliness, out string grade, out Color color);
            popup.Detail.text = grade;
            popup.Detail.color = color;
            awaitingScore = popup;
        }

        static void Grade(float cleanliness, out string word, out Color color)
        {
            if (cleanliness >= 0.92f) { word = "SPOTLESS"; color = UiFactory.Gold; }
            else if (cleanliness >= 0.7f) { word = "TIDY"; color = UiFactory.Mint; }
            else if (cleanliness >= 0.4f) { word = "SCRAPPY"; color = UiFactory.Ember; }
            else { word = "BARELY"; color = UiFactory.Alarm; }
        }

        /// <summary>Returns true on the one frame the goal is reached.</summary>
        public bool Tick(IRunDirector director, IRider rider, float dt)
        {
            int currentScore = director.Score, goal = director.ScoreGoal;
            if (currentScore != shownScore || goal != shownGoal)
            {
                // The director decides what a landing is worth, so the popup shows how far the score really moved.
                int gained = shownScore == int.MinValue ? 0 : currentScore - shownScore;
                if (awaitingScore != null && gained > 0) awaitingScore.Detail.text += "   +" + Format(gained);
                shownScore = currentScore;
                shownGoal = goal;
                score.text = Format(currentScore) + " / " + Format(goal);
                UiFactory.SetBar(scoreFill, goal > 0 ? (float)currentScore / goal : 0f);
            }
            awaitingScore = null;

            bool justMet = !goalMet && goal > 0 && currentScore >= goal;
            if (justMet)
            {
                goalMet = true;
                gateChip.SetActive(true);
                gateArrow.gameObject.SetActive(false);
                gateDistance.text = "GATE OPEN";
                ShowNotice("THE EXIT GATE IS OPEN", "Debt covered. Get there before the clock runs out.", UiFactory.Mint);
            }
            scoreFill.color = goalMet ? UiFactory.Mint : UiFactory.Ember;

            int seconds = Mathf.Max(0, Mathf.CeilToInt(director.TimeLeft));
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                int rest = seconds % 60;
                time.text = Format(seconds / 60) + (rest < 10 ? ":0" : ":") + Format(rest);
                time.color = seconds <= LowTimeSeconds ? UiFactory.Alarm : UiFactory.Paper;
            }

            int depth = director.Depth;
            if (depth != shownDepth || districtName != shownDistrictName)
            {
                shownDepth = depth;
                shownDistrictName = districtName;
                string text = "DISTRICT " + Format(depth) + " OF " + Format(GameUi.DistrictCount);
                district.text = string.IsNullOrEmpty(districtName) ? text : text + "  -  " + districtName;
            }

            int coinCount = director.Coins;
            if (coinCount != shownCoins)
            {
                shownCoins = coinCount;
                coins.text = Format(coinCount) + (coinCount == 1 ? " COIN" : " COINS");
            }

            bool hasRider = UiFactory.Alive(rider);
            BoardStats stats = director.Stats ?? (hasRider ? rider.Stats : null);
            int health = Mathf.Max(0, director.Health);
            int maxHealth = Mathf.Max(health, stats != null ? Mathf.RoundToInt(stats[StatId.MaxHealth]) : 0);
            if (health != shownHealth || maxHealth != shownMaxHealth) ShowHealth(health, maxHealth);

            bool hasBoost = hasRider && stats != null && stats.Tier >= BoardTier.Rocketboard;
            if (boostRoot.activeSelf != hasBoost) boostRoot.SetActive(hasBoost);
            if (hasBoost && Mathf.Abs(rider.BoostFraction - shownBoost) > 0.004f)
            {
                shownBoost = rider.BoostFraction;
                UiFactory.SetBar(boostFill, shownBoost);
            }

            int kmh = hasRider ? Mathf.RoundToInt(rider.Velocity.magnitude * 3.6f) : 0;
            if (kmh != shownSpeed)
            {
                shownSpeed = kmh;
                speed.text = Format(kmh);
            }

            if (hasRider && rider.State == RiderState.Grounded) groundedFor += dt;
            else groundedFor = 0f;
            if (groundedFor > 0.75f && trick.text.Length > 0) trick.text = "";

            if (goalMet && hasRider && exitPosition.HasValue) PointAtGate(rider);
            Animate(dt);
            return justMet;
        }

        void ShowHealth(int health, int maxHealth)
        {
            shownHealth = health;
            shownMaxHealth = maxHealth;
            const float width = 34f, gap = 10f;
            while (pips.Count < maxHealth) pips.Add(UiFactory.MakePanel("Pip", healthRow, UiFactory.Ember));
            // Shrinks the pips when upgrades add more than the row holds.
            float step = Mathf.Min(width + gap, 296f / Mathf.Max(1, maxHealth));
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < maxHealth);
                pips[i].color = i < health ? UiFactory.Ember : new Color(1f, 1f, 1f, 0.14f);
                UiFactory.Place(pips[i].rectTransform, new Vector2(1, 0.5f), new Vector2(-(maxHealth - 1 - i) * step, 0),
                    new Vector2(step * width / (width + gap), 28));
            }
        }

        void PointAtGate(IRider rider)
        {
            Vector3 toGate = exitPosition.Value - rider.Transform.position;
            int metres = Mathf.RoundToInt(toGate.magnitude);
            if (metres != shownDistance)
            {
                shownDistance = metres;
                gateDistance.text = "GATE OPEN  " + Format(metres) + " m";
            }

            Camera view = Camera.main;
            if (gateArrow.gameObject.activeSelf != (view != null)) gateArrow.gameObject.SetActive(view != null);
            if (view == null) return;
            Vector3 forward = view.transform.forward;
            forward.y = 0f;
            toGate.y = 0f;
            gateArrow.localEulerAngles = new Vector3(0, 0, -Vector3.SignedAngle(forward, toGate, Vector3.up));
        }

        void Animate(float dt)
        {
            foreach (Popup popup in popups)
            {
                if (popup.Age >= PopupSeconds) continue;
                popup.Age += dt;
                popup.Group.alpha = Mathf.Clamp01((PopupSeconds - popup.Age) / 0.5f);
                float scale = 1f + 0.25f * Mathf.Clamp01(1f - popup.Age / 0.15f);
                popup.Rect.localScale = new Vector3(scale, scale, 1f);
                popup.Rect.anchoredPosition += new Vector2(0, 14f * dt);
            }

            if (noticeAge < NoticeSeconds)
            {
                noticeAge += dt;
                noticeGroup.alpha = Mathf.Min(Mathf.Clamp01(noticeAge / 0.15f), Mathf.Clamp01((NoticeSeconds - noticeAge) / 0.6f));
            }
        }

        internal static string Format(int value)
        {
            if (value < 0 || value >= smallNumbers.Length) return value.ToString("N0", CultureInfo.InvariantCulture);
            return smallNumbers[value] ?? (smallNumbers[value] = value.ToString(CultureInfo.InvariantCulture));
        }
    }
}
