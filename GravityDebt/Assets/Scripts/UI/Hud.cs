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
        const float PopupSeconds = 1.5f, PopupY = 150f, PopupStep = 74f, HealthWidth = 320f;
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
        readonly Text score, goalText, time, coins, speed, trick, gateLabel, gateDistance, gateUnit;
        readonly Image scoreFill, boostFill;
        readonly GameObject boostRoot, gateRoot;
        readonly RectTransform healthRow, gateArrow;
        readonly Image gateArrowImage;
        readonly Headline headline;
        readonly ShoutFeed shouts;
        readonly ComboMeter combo;
        readonly AbilityChips abilities;
        readonly TrickStrip strip;
        readonly ChallengeList challenges;
        readonly BestTrickCard bestTrick;
        readonly List<Image> pips = new List<Image>();
        readonly Popup[] popups = new Popup[2];

        int shownScore, shownGoal, shownSeconds, shownCoins, shownSpeed, shownHealth, shownMaxHealth, shownDistance;
        float shownBoost, groundedFor;
        string districtName;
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

            score = UiFactory.Outlined(UiFactory.MakeText("Score", root, "", UiFactory.Heading, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold));
            UiFactory.Place(score.rectTransform, topLeft, new Vector2(40, -24), new Vector2(230, 54));
            UiFactory.Fit(score, 24);
            goalText = UiFactory.Outlined(UiFactory.MakeText("Goal", root, "", UiFactory.Body, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold), 2f);
            UiFactory.Place(goalText.rectTransform, topLeft, new Vector2(40, -36), new Vector2(170, 34));
            scoreFill = UiFactory.MakeBar("Progress", root, UiFactory.Ember, out RectTransform scoreTrack);
            UiFactory.Place(scoreTrack, topLeft, new Vector2(40, -84), new Vector2(330, 9));

            time = UiFactory.Outlined(UiFactory.MakeText("Time", root, "", 52, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold));
            UiFactory.Place(time.rectTransform, topCentre, new Vector2(0, -18), new Vector2(300, 64));

            // The gate: which way, how far, and by its colour whether it is open.
            RectTransform gate = UiFactory.NewRect("Gate", root);
            UiFactory.Place(gate, topCentre, new Vector2(0, -84), new Vector2(220, 34));
            gateRoot = gate.gameObject;
            gateArrowImage = UiFactory.MakeIcon("Arrow", gate, UiFactory.ArrowSprite, UiFactory.Paper);
            gateArrow = gateArrowImage.rectTransform;
            UiFactory.Place(gateArrow, new Vector2(0.5f, 0.5f), new Vector2(-88, 0), new Vector2(26, 26));
            gateLabel = UiFactory.Outlined(UiFactory.MakeText("Label", gate, "", UiFactory.Body, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold), 2f);
            UiFactory.Place(gateLabel.rectTransform, new Vector2(0, 0.5f), new Vector2(42, 0), new Vector2(70, 34));
            gateDistance = UiFactory.Outlined(UiFactory.MakeText("Distance", gate, "", UiFactory.Body, UiFactory.Paper, TextAnchor.MiddleRight, FontStyle.Bold), 2f);
            UiFactory.Place(gateDistance.rectTransform, new Vector2(1, 0.5f), new Vector2(-34, 0), new Vector2(76, 34));
            gateUnit = UiFactory.Outlined(UiFactory.MakeText("Unit", gate, "m", UiFactory.Body, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold), 2f);
            UiFactory.Place(gateUnit.rectTransform, new Vector2(1, 0.5f), new Vector2(-4, 0), new Vector2(24, 34));

            healthRow = UiFactory.NewRect("Health", root);
            UiFactory.Place(healthRow, topRight, new Vector2(-40, -32), new Vector2(HealthWidth, 34));
            Image purse = UiFactory.MakeIcon("Purse", root, UiIcons.Get(UiIcon.Coin), UiFactory.Gold);
            UiFactory.Place(purse.rectTransform, topRight, new Vector2(-41, -79), new Vector2(30, 30));
            coins = UiFactory.Outlined(UiFactory.MakeText("Coins", root, "", 26, UiFactory.Gold, TextAnchor.MiddleRight, FontStyle.Bold), 2f);
            UiFactory.Place(coins.rectTransform, topRight, new Vector2(-80, -72), new Vector2(180, 38));

            speed = UiFactory.Outlined(UiFactory.MakeText("Speed", root, "", 50, UiFactory.Paper, TextAnchor.MiddleRight, FontStyle.Bold));
            UiFactory.Place(speed.rectTransform, bottomRight, new Vector2(-104, 48), new Vector2(200, 62));
            Text unit = UiFactory.Outlined(UiFactory.MakeText("Unit", root, "km/h", UiFactory.Body, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold), 2f);
            UiFactory.Place(unit.rectTransform, bottomRight, new Vector2(-40, 54), new Vector2(56, 32));
            RectTransform boost = UiFactory.NewRect("Boost", root);
            UiFactory.Place(boost, bottomRight, new Vector2(-40, 26), new Vector2(260, 24));
            boostRoot = boost.gameObject;
            Text boostLabel = UiFactory.Outlined(UiFactory.MakeText("Label", boost, "BOOST", UiFactory.Small, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold), 2f);
            UiFactory.Place(boostLabel.rectTransform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(72, 26));
            boostFill = UiFactory.MakeBar("Bar", boost, UiFactory.Mint, out RectTransform boostTrack);
            UiFactory.Place(boostTrack, new Vector2(1, 0.5f), Vector2.zero, new Vector2(180, 9));

            trick = UiFactory.Outlined(UiFactory.MakeText("Trick", root, "", 30, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 2.5f);
            UiFactory.Place(trick.rectTransform, bottomCentre, new Vector2(0, 106), new Vector2(760, 42));
            UiFactory.Fit(trick, 18);
            for (int i = 0; i < popups.Length; i++) popups[i] = MakePopup(root, bottomCentre);

            combo = new ComboMeter(root);
            abilities = new AbilityChips(root);
            strip = new TrickStrip(root);
            challenges = new ChallengeList(root);
            bestTrick = new BestTrickCard(root);
            shouts = new ShoutFeed(root);
            headline = new Headline(root);
            BeginDistrict();
        }

        static Popup MakePopup(Transform root, Vector2 anchor)
        {
            var popup = new Popup { Rect = UiFactory.NewRect("Popup", root) };
            UiFactory.Place(popup.Rect, anchor, new Vector2(0, PopupY), new Vector2(760, 72));
            popup.Group = popup.Rect.gameObject.AddComponent<CanvasGroup>();
            popup.Group.alpha = 0f;
            popup.Title = UiFactory.Outlined(UiFactory.MakeText("Title", popup.Rect, "", 34, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 2.5f);
            UiFactory.Place(popup.Title.rectTransform, new Vector2(0.5f, 1), Vector2.zero, new Vector2(760, 44));
            UiFactory.Fit(popup.Title, 18);
            popup.Detail = UiFactory.Outlined(UiFactory.MakeText("Detail", popup.Rect, "", UiFactory.Body, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold), 2f);
            UiFactory.Place(popup.Detail.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(760, 30));
            return popup;
        }

        /// <summary>Before the first district of a run.</summary>
        public void BeginRun() => bestTrick.BeginRun();

        /// <summary>Forgets everything shown, so the next Tick writes it all again.</summary>
        public void BeginDistrict()
        {
            shownScore = shownGoal = shownSeconds = shownCoins = shownSpeed = int.MinValue;
            shownHealth = shownMaxHealth = shownDistance = int.MinValue;
            shownBoost = -1f;
            goalMet = false;
            introPending = true;
            ShowGate(false);
            combo.Clear();
            challenges.Clear();
            bestTrick.Hide();
            landedSinceTick = false;
            shouts.Clear();
            headline.Hide();
            trick.text = "";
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
            gateArrowImage.color = gateLabel.color = gateDistance.color = gateUnit.color = open ? UiFactory.Mint : UiFactory.Paper;
            gateLabel.text = open ? "OPEN" : "GATE";
            shownDistance = int.MinValue;
        }

        void ShowIntro(IRunDirector director)
        {
            introPending = false;
            if (string.IsNullOrEmpty(districtName)) return;
            string board = rideKind == RideKind.Snow ? "Snowboard on. " : rideKind == RideKind.Sand ? "Sandboard on. " : "";
            headline.Show(districtName, "District " + Format(director.Depth) + " of " + Format(director.DistrictCount) + ".  " + board
                + "Pay " + Format(director.ScoreGoal) + " to open the gate.", UiFactory.Paper);
        }

        public void ShowNotice(string title, string sub, Color color)
        {
            introPending = false;
            headline.Show(title, sub, color);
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
                if (other != popup && other.Age < PopupSeconds) other.Rect.anchoredPosition = new Vector2(0, PopupY + PopupStep);
            popup.Rect.anchoredPosition = new Vector2(0, PopupY);
            popup.Age = 0f;
            popup.Rect.localEulerAngles = new Vector3(0, 0, landed++ % 2 == 0 ? 1.2f : -1.2f);
            popup.Title.text = result.Shown ?? "";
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
                score.text = Format(currentScore);
                goalText.text = "/ " + Format(goal);
                // The goal follows the end of the score, however long that is.
                goalText.rectTransform.anchoredPosition = new Vector2(52f + Mathf.Min(score.preferredWidth, 230f), -40f);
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

            int coinCount = director.Coins;
            if (coinCount != shownCoins)
            {
                shownCoins = coinCount;
                coins.text = Format(coinCount);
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
            if (gateRoot.activeSelf != canPoint) gateRoot.SetActive(canPoint);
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
            abilities.Tick(stats != null ? stats.Abilities : Ability.None, dt);
            strip.Tick(dt);
            shouts.Tick(dt);
            headline.Tick(dt);
            Animate(dt);
            return justMet;
        }

        void ShowHealth(int health, int maxHealth)
        {
            shownHealth = health;
            shownMaxHealth = maxHealth;
            while (pips.Count < maxHealth) pips.Add(UiFactory.MakeIcon("Heart", healthRow, UiIcons.Get(UiIcon.HeartFull), UiFactory.Alarm));
            // Closer together when upgrades add more than the row holds.
            float step = Mathf.Min(40f, HealthWidth / Mathf.Max(1, maxHealth));
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < maxHealth);
                pips[i].color = i < health ? UiFactory.Alarm : new Color(0.1f, 0.08f, 0.11f, 0.6f);
                UiFactory.Place(pips[i].rectTransform, new Vector2(1, 0.5f), new Vector2(-(maxHealth - 1 - i) * step, 0), new Vector2(step - 6f, 32));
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
                // The older of two steps back: smaller and fainter.
                bool older = popup.Rect.anchoredPosition.y > PopupY + 1f;
                popup.Group.alpha = Mathf.Clamp01((PopupSeconds - popup.Age) / 0.4f) * (older ? 0.7f : 1f);
                float scale = (older ? 0.8f : 1f) + 0.25f * Mathf.Clamp01(1f - popup.Age / 0.15f);
                popup.Rect.localScale = new Vector3(scale, scale, 1f);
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
