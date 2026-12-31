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
        static readonly string[] smallNumbers = new string[2000], clock = new string[1200];
        static readonly string[] times = new string[3000], nextTimes = new string[3000];

        sealed class Popup
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Text Title, Detail;
            public float Age = PopupSeconds;
        }

        public readonly GameObject Root;
        readonly Text score, time, district, coins, speed, trick, notice, noticeSub, gateLabel, gateDistance, gateUnit;
        readonly Image scoreFill, boostFill;
        readonly GameObject boostRoot;
        readonly FacetPanel gateChip;
        readonly RectTransform healthRow, gateArrow;
        readonly Image gateArrowImage;
        readonly PlaceIntro intro;
        readonly ShoutFeed shouts;
        readonly ComboMeter combo;
        readonly AbilityChips abilities;
        readonly TrickStrip strip;
        readonly ChallengeList challenges;
        readonly BestTrickCard bestTrick;
        readonly CanvasGroup noticeGroup;
        readonly List<FacetPanel> pips = new List<FacetPanel>();
        readonly Popup[] popups = new Popup[4];

        int shownScore, shownGoal, shownSeconds, shownDepth, shownCoins, shownSpeed, shownHealth, shownMaxHealth, shownDistance;
        float shownBoost, noticeAge = NoticeSeconds, groundedFor;
        string districtName, shownDistrictName;
        Vector3? exitPosition;
        RideKind rideKind;
        Popup awaitingScore;
        bool goalMet, introPending;
        int landed;
        bool landedSinceTick;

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

            FacetPanel scorePanel = UiFactory.MakePanel("Score", root, PanelStyle.Plank, UiFactory.Panel);
            UiFactory.Place(scorePanel.rectTransform, topLeft, new Vector2(40, -36), new Vector2(430, 128));
            Text scoreLabel = UiFactory.MakeText("Label", scorePanel.transform, "DEBT PAID", 22, UiFactory.Muted,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(scoreLabel.rectTransform, topLeft, new Vector2(30, -12), new Vector2(370, 28));
            score = UiFactory.MakeText("Value", scorePanel.transform, "", 40, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(score.rectTransform, topLeft, new Vector2(30, -40), new Vector2(370, 48));
            UiFactory.Fit(score, 22);
            scoreFill = UiFactory.MakeBar("Progress", scorePanel.transform, UiFactory.Ember, out RectTransform scoreTrack);
            UiFactory.Place(scoreTrack, topLeft, new Vector2(30, -94), new Vector2(370, 16));

            time = UiFactory.Outlined(UiFactory.MakeText("Time", root, "", 72, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold), 3f);
            UiFactory.Place(time.rectTransform, topCentre, new Vector2(0, -30), new Vector2(400, 80));
            district = UiFactory.Outlined(UiFactory.MakeText("District", root, "", 26, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold), 2f);
            UiFactory.Place(district.rectTransform, topCentre, new Vector2(0, -112), new Vector2(900, 34));

            gateChip = UiFactory.MakePanel("GateChip", root, PanelStyle.Block, UiFactory.Slab);
            UiFactory.Place(gateChip.rectTransform, topCentre, new Vector2(0, -156), new Vector2(380, 54));
            gateArrowImage = UiFactory.MakeIcon("Arrow", gateChip.transform, UiFactory.ArrowSprite, UiFactory.Paper);
            gateArrow = gateArrowImage.rectTransform;
            UiFactory.Place(gateArrow, new Vector2(0.5f, 0.5f), new Vector2(-158, 0), new Vector2(32, 32));
            gateLabel = UiFactory.MakeText("Label", gateChip.transform, "", 26, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(gateLabel.rectTransform, new Vector2(0, 0.5f), new Vector2(58, 0), new Vector2(200, 40));
            gateDistance = UiFactory.MakeText("Distance", gateChip.transform, "", 28, UiFactory.Paper, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Place(gateDistance.rectTransform, new Vector2(1, 0.5f), new Vector2(-46, 0), new Vector2(90, 40));
            gateUnit = UiFactory.MakeText("Unit", gateChip.transform, "m", 24, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(gateUnit.rectTransform, new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(26, 40));

            FacetPanel vitals = UiFactory.MakePanel("Vitals", root, PanelStyle.Plank, UiFactory.Panel);
            UiFactory.Place(vitals.rectTransform, topRight, new Vector2(-40, -36), new Vector2(340, 110));
            healthRow = UiFactory.NewRect("Health", vitals.transform);
            UiFactory.Place(healthRow, topRight, new Vector2(-22, -18), new Vector2(296, 30));
            coins = UiFactory.MakeText("Coins", vitals.transform, "", 30, UiFactory.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Place(coins.rectTransform, topRight, new Vector2(-22, -60), new Vector2(296, 36));

            speed = UiFactory.Outlined(UiFactory.MakeText("Speed", root, "", 72, UiFactory.Paper, TextAnchor.MiddleRight, FontStyle.BoldAndItalic), 3f);
            UiFactory.Place(speed.rectTransform, bottomRight, new Vector2(-140, 70), new Vector2(260, 80));
            Text unit = UiFactory.Outlined(UiFactory.MakeText("Unit", root, "km/h", 28, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold), 2f);
            UiFactory.Place(unit.rectTransform, bottomRight, new Vector2(-40, 78), new Vector2(86, 40));
            RectTransform boost = UiFactory.NewRect("Boost", root);
            UiFactory.Place(boost, bottomRight, new Vector2(-40, 36), new Vector2(360, 24));
            boostRoot = boost.gameObject;
            Text boostLabel = UiFactory.Outlined(UiFactory.MakeText("Label", boost, "BOOST", 20, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold), 2f);
            UiFactory.Place(boostLabel.rectTransform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(80, 24));
            boostFill = UiFactory.MakeBar("Bar", boost, UiFactory.Mint, out RectTransform boostTrack);
            UiFactory.Place(boostTrack, new Vector2(1, 0.5f), Vector2.zero, new Vector2(270, 14));

            trick = UiFactory.Outlined(UiFactory.MakeText("Trick", root, "", 44, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 3f);
            UiFactory.Place(trick.rectTransform, bottomCentre, new Vector2(0, 112), new Vector2(960, 56));
            UiFactory.Fit(trick, 18);
            for (int i = 0; i < popups.Length; i++) popups[i] = MakePopup(root, bottomCentre);

            RectTransform noticeRect = UiFactory.NewRect("Notice", root);
            UiFactory.Place(noticeRect, new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1200, 140));
            noticeGroup = noticeRect.gameObject.AddComponent<CanvasGroup>();
            noticeGroup.alpha = 0f;
            notice = UiFactory.Outlined(UiFactory.MakeText("Title", noticeRect, "", 72, UiFactory.Mint, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 4f);
            UiFactory.Place(notice.rectTransform, topCentre, Vector2.zero, new Vector2(1200, 80));
            noticeSub = UiFactory.Outlined(UiFactory.MakeText("Sub", noticeRect, "", 32, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold));
            UiFactory.Place(noticeSub.rectTransform, topCentre, new Vector2(0, -84), new Vector2(1200, 44));

            combo = new ComboMeter(root);
            abilities = new AbilityChips(root);
            strip = new TrickStrip(root);
            challenges = new ChallengeList(root);
            bestTrick = new BestTrickCard(root);
            shouts = new ShoutFeed(root);
            intro = new PlaceIntro(root);
            BeginDistrict();
        }

        static Popup MakePopup(Transform root, Vector2 anchor)
        {
            var popup = new Popup { Rect = UiFactory.NewRect("Popup", root) };
            UiFactory.Place(popup.Rect, anchor, new Vector2(0, 184), new Vector2(1000, 90));
            popup.Group = popup.Rect.gameObject.AddComponent<CanvasGroup>();
            popup.Group.alpha = 0f;
            popup.Title = UiFactory.Outlined(UiFactory.MakeText("Title", popup.Rect, "", 46, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 3f);
            UiFactory.Place(popup.Title.rectTransform, new Vector2(0.5f, 1), Vector2.zero, new Vector2(960, 54));
            UiFactory.Fit(popup.Title, 18);
            popup.Detail = UiFactory.Outlined(UiFactory.MakeText("Detail", popup.Rect, "", 30, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold));
            UiFactory.Place(popup.Detail.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -54), new Vector2(960, 38));
            return popup;
        }

        /// <summary>Before the first district of a run.</summary>
        public void BeginRun() => bestTrick.BeginRun();

        /// <summary>Forgets everything shown, so the next Tick writes it all again.</summary>
        public void BeginDistrict()
        {
            shownScore = shownGoal = shownSeconds = shownDepth = shownCoins = shownSpeed = int.MinValue;
            shownHealth = shownMaxHealth = shownDistance = int.MinValue;
            shownBoost = -1f;
            shownDistrictName = null;
            goalMet = false;
            introPending = true;
            ShowGate(false);
            combo.Clear();
            challenges.Clear();
            bestTrick.Hide();
            landedSinceTick = false;
            shouts.Clear();
            intro.Hide();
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
            districtName = level == null ? null : string.IsNullOrEmpty(level.BiomeName) ? level.DistrictName : level.BiomeName;
            rideKind = level != null ? level.RideKind : RideKind.Street;
            introPending = true;
            exitPosition = level != null ? level.ExitPosition : (Vector3?)null;
            shownDepth = int.MinValue;
            shownDistance = int.MinValue;
        }

        public void SetTrickGuide(IReadOnlyList<(string Trick, string Gamepad, string Keyboard)> rows) => strip.SetRows(rows);

        /// <summary>closeness is GameEvents.NearMiss's number: 0 a graze, 1 only just near.</summary>
        public void NearMiss(float closeness)
        {
            if (closeness < 0.35f) shouts.Say("SHAVED IT!", UiFactory.Gold);
            else shouts.Say("NEAR MISS", UiFactory.Sky);
        }

        public void EnemyDestroyed() => shouts.Say("FLATTENED!", UiFactory.Alarm);

        public void BoosterUsed() => shouts.Say("BOOSTED", UiFactory.Mint);

        void ShowGate(bool open)
        {
            Color ink = open ? UiFactory.Night : UiFactory.Paper;
            gateChip.color = open ? UiFactory.Mint : UiFactory.Slab;
            gateArrowImage.color = gateLabel.color = gateDistance.color = gateUnit.color = ink;
            gateLabel.text = open ? "GATE OPEN" : "GATE LOCKED";
            shownDistance = int.MinValue;
        }

        void ShowIntro(IRunDirector director)
        {
            introPending = false;
            if (string.IsNullOrEmpty(districtName)) return;
            string board = rideKind == RideKind.Snow ? "Snowboard on. " : rideKind == RideKind.Sand ? "Sandboard on. " : "";
            intro.Show("DISTRICT " + Format(director.Depth) + " OF " + Format(director.DistrictCount), districtName.ToUpperInvariant(),
                board + "Pay " + Format(director.ScoreGoal) + " to open the exit gate.");
        }

        public void ShowNotice(string title, string sub, Color color)
        {
            introPending = false;
            intro.Hide();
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
            landedSinceTick = true;
            Popup popup = popups[0];
            foreach (Popup candidate in popups)
                if (candidate.Age > popup.Age) popup = candidate;

            // Move the ones still showing up a line.
            foreach (Popup other in popups)
                if (other != popup && other.Age < PopupSeconds) other.Rect.anchoredPosition += new Vector2(0, 92);
            popup.Rect.anchoredPosition = new Vector2(0, 184);
            popup.Age = 0f;
            popup.Rect.localEulerAngles = new Vector3(0, 0, landed++ % 2 == 0 ? 2.5f : -2f);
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
            if (introPending) ShowIntro(director);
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
                ShowGate(true);
                ShowNotice("THE EXIT GATE IS OPEN", "Debt covered. Get there before the clock runs out.", UiFactory.Mint);
            }
            scoreFill.color = goalMet ? UiFactory.Mint : UiFactory.Ember;

            int seconds = Mathf.Max(0, Mathf.CeilToInt(director.TimeLeft));
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                time.text = Clock(seconds);
                time.color = seconds <= LowTimeSeconds ? UiFactory.Alarm : UiFactory.Paper;
            }

            int depth = director.Depth;
            if (depth != shownDepth || districtName != shownDistrictName)
            {
                shownDepth = depth;
                shownDistrictName = districtName;
                string text = "DISTRICT " + Format(depth) + " OF " + Format(director.DistrictCount);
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

            bool canPoint = hasRider && exitPosition.HasValue;
            if (gateChip.gameObject.activeSelf != canPoint) gateChip.gameObject.SetActive(canPoint);
            if (canPoint) PointAtGate(rider);
            combo.Tick(director, dt);
            if (challenges.Tick(director.Challenges, dt))
            {
                shouts.Say("JOB DONE!", UiFactory.Mint);
                UiSignals.Raise(UiSound.Achieved);
            }
            // Asked only after a landing: the director may put the recap together each time.
            if (landedSinceTick && bestTrick.Check(director.Recap)) UiSignals.Raise(UiSound.Achieved);
            landedSinceTick = false;
            bestTrick.Tick(dt);
            abilities.Tick(stats != null ? stats.Abilities : Ability.None);
            strip.Tick(dt);
            shouts.Tick(dt);
            intro.Tick(dt);
            Animate(dt);
            return justMet;
        }

        void ShowHealth(int health, int maxHealth)
        {
            shownHealth = health;
            shownMaxHealth = maxHealth;
            const float width = 34f, gap = 10f;
            while (pips.Count < maxHealth) pips.Add(UiFactory.MakePanel("Pip", healthRow, PanelStyle.Block, UiFactory.Alarm));
            // Shrinks the pips when upgrades add more than the row holds.
            float step = Mathf.Min(width + gap, 296f / Mathf.Max(1, maxHealth));
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < maxHealth);
                pips[i].color = i < health ? UiFactory.Alarm : new Color(0.17f, 0.11f, 0.08f, 0.9f);
                UiFactory.Place(pips[i].rectTransform, new Vector2(1, 0.5f), new Vector2(-(maxHealth - 1 - i) * step, 0),
                    new Vector2(step * width / (width + gap), 28));
            }
        }

        void PointAtGate(IRider rider)
        {
            Vector3 toGate = exitPosition.Value - rider.Transform.position;
            int metres = Mathf.Min(Mathf.RoundToInt(toGate.magnitude), smallNumbers.Length - 1);
            if (metres != shownDistance)
            {
                shownDistance = metres;
                gateDistance.text = Format(metres);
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

        static string Clock(int seconds)
        {
            seconds = Mathf.Min(seconds, clock.Length - 1);
            int rest = seconds % 60;
            return clock[seconds] ?? (clock[seconds] = seconds / 60 + (rest < 10 ? ":0" : ":") + rest);
        }

        /// <summary>A multiplier such as x1.25, kept so that repeats make no garbage.</summary>
        internal static string Times(float value)
        {
            int hundredths = Mathf.Clamp(Mathf.RoundToInt(value * 100f), 0, times.Length - 1);
            return times[hundredths] ?? (times[hundredths] = "x" + (hundredths / 100f).ToString("0.##", CultureInfo.InvariantCulture));
        }

        internal static string NextTimes(float value)
        {
            int hundredths = Mathf.Clamp(Mathf.RoundToInt(value * 100f), 0, nextTimes.Length - 1);
            return nextTimes[hundredths] ?? (nextTimes[hundredths] = "NEXT TRICK  " + Times(value));
        }

        internal static string Format(int value)
        {
            if (value < 0 || value >= smallNumbers.Length) return value.ToString("N0", CultureInfo.InvariantCulture);
            return smallNumbers[value] ?? (smallNumbers[value] = value.ToString("N0", CultureInfo.InvariantCulture));
        }
    }
}
