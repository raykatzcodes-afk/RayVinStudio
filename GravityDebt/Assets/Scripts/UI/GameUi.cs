using System;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>All screens. Follows GameEvents.PhaseChanged; only ever tells the director what the player chose.</summary>
    [DisallowMultipleComponent]
    public sealed class GameUi : MonoBehaviour
    {
        internal const int DistrictCount = 8;
        const string TitleTop = "GRAVITY";

        /// <summary>True when the pause overlay opens, false when it closes. The listener owns Time.timeScale.</summary>
        public event Action<bool> PauseRequested;

        /// <summary>Raised once per district, when the score goal is met and the gate opens.</summary>
        public event Action GoalMet;

        /// <summary>Supplies the seed for each new run. Random when null.</summary>
        public Func<int> SeedProvider { get; set; }

        public bool IsPaused { get; private set; }

        IRunDirector director;
        IRider rider;
        RunPhase phase;
        Hud hud;
        UpgradeScreen upgrades;
        UiScreen menu, pause, end, active;
        readonly RectTransform[] titleLetters = new RectTransform[TitleTop.Length];
        Text endTitle, endSub, endValues;

        // Run totals for the end screen. The director's score may restart with each district.
        int bankedScore, lastScore, tricksLanded, bestTrickScore, bails;
        string bestTrick;
        int endShownOnFrame = -1;

        /// <summary>rider may be null and set later with SetRider.</summary>
        public static GameUi Create(IRunDirector director, IRider rider)
        {
            if (director == null) throw new ArgumentNullException(nameof(director));
            UiFactory.EnsureEventSystem();
            // Inactive while it is built, so OnEnable runs once with everything in place.
            var host = new GameObject("GameUi");
            host.SetActive(false);
            var ui = host.AddComponent<GameUi>();
            ui.director = director;
            ui.rider = rider;
            ui.Build();
            host.SetActive(true);
            return ui;
        }

        public void SetRider(IRider newRider) => rider = newRider;

        /// <summary>Optional: lets the HUD name the district and point at the gate. Call after each level is built.</summary>
        public void SetLevel(LevelInfo level) => hud.SetLevel(level);

        void OnEnable()
        {
            if (director == null) return;
            GameEvents.PhaseChanged += OnPhaseChanged;
            GameEvents.TrickStarted += OnTrickStarted;
            GameEvents.TrickLanded += OnTrickLanded;
            GameEvents.Bailed += OnBailed;
            GameEvents.ExitReached += OnExitReached;
            Show(director.Phase);
        }

        void OnDisable()
        {
            GameEvents.PhaseChanged -= OnPhaseChanged;
            GameEvents.TrickStarted -= OnTrickStarted;
            GameEvents.TrickLanded -= OnTrickLanded;
            GameEvents.Bailed -= OnBailed;
            GameEvents.ExitReached -= OnExitReached;
            if (!IsPaused) return;
            // The overlay is left alone while objects are being switched off; Show closes it if this is enabled again.
            IsPaused = false;
            PauseRequested?.Invoke(false);
        }

        void OnDestroy()
        {
            PauseRequested = null;
            GoalMet = null;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (phase == RunPhase.Riding)
            {
                if (PausePressed()) SetPaused(!IsPaused);
                else if (IsPaused && BackPressed()) SetPaused(false);

                if (!IsPaused)
                {
                    TrackScore();
                    if (hud.Tick(director, rider, dt)) GoalMet?.Invoke();
                }
            }

            if (phase == RunPhase.ChoosingUpgrade) upgrades.Tick(director.Offers);
            else active?.Tick();
            if (active == menu) FloatTitle();
        }

        static bool PausePressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                || (gamepad != null && gamepad.startButton.wasPressedThisFrame);
        }

        static bool BackPressed()
        {
            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonEast.wasPressedThisFrame;
        }

        // ---- Game events ----

        void OnPhaseChanged(RunPhase next)
        {
            if (next == RunPhase.Riding && phase != RunPhase.ChoosingUpgrade && phase != RunPhase.Riding) ResetTotals();
            Show(next);
        }

        void OnTrickStarted(string trickName)
        {
            if (phase == RunPhase.Riding) hud.TrickStarted(trickName);
        }

        void OnTrickLanded(TrickResult result)
        {
            if (phase != RunPhase.Riding) return;
            tricksLanded++;
            if (bestTrick == null || result.BaseScore > bestTrickScore)
            {
                bestTrick = result.Name;
                bestTrickScore = result.BaseScore;
            }
            hud.TrickLanded(result);
        }

        void OnBailed()
        {
            if (phase == RunPhase.Riding)
            {
                bails++;
                hud.Bailed();
            }
            else if (endShownOnFrame == Time.frameCount)
            {
                // The director heard about this last bail first and has already ended the run.
                bails++;
                FillEnd(phase == RunPhase.Victory);
            }
        }

        void OnExitReached()
        {
            int missing = director.ScoreGoal - director.Score;
            if (phase == RunPhase.Riding && missing > 0)
                hud.ShowNotice("GATE LOCKED", Hud.Format(missing) + " more to pay before it opens.", UiFactory.Ember);
        }

        void ResetTotals()
        {
            bankedScore = lastScore = tricksLanded = bestTrickScore = bails = 0;
            bestTrick = null;
        }

        void TrackScore()
        {
            int score = director.Score;
            if (score < lastScore) bankedScore += lastScore;
            lastScore = score;
        }

        // ---- Switching ----

        void Show(RunPhase next)
        {
            SetPaused(false);
            if (phase == RunPhase.Riding) TrackScore();
            phase = next;
            active?.Close();
            active = null;
            EventSystem system = EventSystem.current;
            if (system != null && !system.alreadySelecting) system.SetSelectedGameObject(null);

            hud.Root.SetActive(next == RunPhase.Riding);
            switch (next)
            {
                case RunPhase.Menu:
                    active = menu;
                    menu.Open();
                    break;
                case RunPhase.Riding:
                    hud.BeginDistrict();
                    break;
                case RunPhase.ChoosingUpgrade:
                    active = upgrades.Screen;
                    upgrades.Open(director.Offers);
                    break;
                case RunPhase.GameOver:
                case RunPhase.Victory:
                    FillEnd(next == RunPhase.Victory);
                    endShownOnFrame = Time.frameCount;
                    active = end;
                    end.Open();
                    break;
            }
        }

        void SetPaused(bool value)
        {
            if (IsPaused == value) return;
            IsPaused = value;
            if (value)
            {
                active = pause;
                pause.Open();
            }
            else
            {
                pause.Close();
                active = null;
                EventSystem system = EventSystem.current;
                if (system != null && !system.alreadySelecting) system.SetSelectedGameObject(null);
            }
            PauseRequested?.Invoke(value);
        }

        void StartRun()
        {
            active?.Lock(0.6f);
            director.StartRun(SeedProvider != null ? SeedProvider() : UnityEngine.Random.Range(1, int.MaxValue));
        }

        void ReturnToMenu()
        {
            SetPaused(false);
            active?.Lock(0.6f);
            director.ReturnToMenu();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---- Building ----

        void Build()
        {
            UiFactory.AddCanvas(gameObject, 100);
            hud = new Hud(transform);
            upgrades = new UpgradeScreen(transform, index => director.ChooseUpgrade(index));
            BuildMenu();
            BuildEnd();
            BuildPause();
        }

        void BuildMenu()
        {
            menu = new UiScreen("Menu", transform, new Color(0.086f, 0.063f, 0.153f, 0.82f), 0.2f);
            var topLeft = new Vector2(0, 1);

            // The top word has come loose and drifts; the bottom one is a slab that stays put.
            for (int i = 0; i < TitleTop.Length; i++)
            {
                Text letter = UiFactory.MakeText("Letter" + i, menu.Root, TitleTop[i].ToString(), 130, UiFactory.Paper,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.Place(letter.rectTransform, topLeft, new Vector2(130 + i * 108, -110), new Vector2(108, 150));
                titleLetters[i] = letter.rectTransform;
            }
            Image slab = UiFactory.MakePanel("Slab", menu.Root, UiFactory.Ember);
            UiFactory.Place(slab.rectTransform, topLeft, new Vector2(130, -275), new Vector2(756, 140));
            Text debt = UiFactory.MakeText("Debt", slab.transform, "D  E  B  T", 110, UiFactory.Night,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(debt.rectTransform);
            Text tagline = UiFactory.MakeText("Tagline", menu.Root, "You borrowed the sky. Skate it back.", 32,
                UiFactory.Muted, TextAnchor.MiddleLeft);
            UiFactory.Place(tagline.rectTransform, topLeft, new Vector2(134, -435), new Vector2(760, 44));

            Button start = UiFactory.MakeButton("Start", menu.Root, "START RUN", StartRun);
            UiFactory.Place((RectTransform)start.transform, topLeft, new Vector2(130, -560), new Vector2(460, 90));
            Button quit = UiFactory.MakeButton("Quit", menu.Root, "QUIT", Quit);
            UiFactory.Place((RectTransform)quit.transform, topLeft, new Vector2(130, -674), new Vector2(460, 90));
            menu.First = start;

            Image panel = UiFactory.MakePanel("Controls", menu.Root, UiFactory.Panel);
            UiFactory.Place(panel.rectTransform, new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(800, 740));
            Text heading = UiFactory.MakeText("Heading", panel.transform, "CONTROLS", 36, UiFactory.Ember,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(heading.rectTransform, topLeft, new Vector2(44, -34), new Vector2(400, 44));
            AddColumn(panel.transform, 44, UiFactory.Muted,
                "\nSteer / lean\nPop\nFlip\nPush\nBrake\nGrab\nSpin\nBoost\nGlide\nPause");
            AddColumn(panel.transform, 250, UiFactory.Paper,
                "GAMEPAD\nLeft stick\nR stick down, up\nFlick direction\nA\nB\nTriggers\nBumpers\nX\nHold Y in air\nStart");
            AddColumn(panel.transform, 530, UiFactory.Paper,
                "KEYBOARD\nWASD\nHold, release Space\nArrow keys\nW\nS\nC / V\nQ / E\nShift\nF\nEsc");
            Text note = UiFactory.MakeText("Note", panel.transform, "Boost and glide come with later boards.", 24,
                UiFactory.Muted, TextAnchor.MiddleLeft);
            UiFactory.Place(note.rectTransform, new Vector2(0, 0), new Vector2(44, 34), new Vector2(700, 34));
        }

        static void AddColumn(Transform parent, float x, Color color, string lines)
        {
            Text column = UiFactory.MakeText("Column", parent, lines, 27, color, TextAnchor.UpperLeft);
            column.lineSpacing = 1.55f;
            UiFactory.Place(column.rectTransform, new Vector2(0, 1), new Vector2(x, -100), new Vector2(270, 560));
        }

        void FloatTitle()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < titleLetters.Length; i++)
            {
                float lift = Mathf.Sin(now * 0.9f + i * 1.7f);
                titleLetters[i].anchoredPosition = new Vector2(130 + i * 108, -104 + lift * 12f);
                titleLetters[i].localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 0.6f + i * 2.3f) * 4f);
            }
        }

        void BuildPause()
        {
            pause = new UiScreen("Pause", transform, new Color(0.086f, 0.063f, 0.153f, 0.78f), 0.05f);
            var centre = new Vector2(0.5f, 0.5f);
            Text title = UiFactory.MakeText("Title", pause.Root, "PAUSED", 84, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(title.rectTransform, centre, new Vector2(0, 190), new Vector2(900, 100));
            Button resume = UiFactory.MakeButton("Resume", pause.Root, "RESUME", () => SetPaused(false));
            UiFactory.Place((RectTransform)resume.transform, centre, new Vector2(0, 40), new Vector2(460, 90));
            Button leave = UiFactory.MakeButton("Leave", pause.Root, "END RUN", ReturnToMenu);
            UiFactory.Place((RectTransform)leave.transform, centre, new Vector2(0, -74), new Vector2(460, 90));
            pause.First = resume;
        }

        void BuildEnd()
        {
            end = new UiScreen("End", transform, new Color(0.086f, 0.063f, 0.153f, 0.92f), 0.6f);
            var top = new Vector2(0.5f, 1f);
            endTitle = UiFactory.MakeText("Title", end.Root, "", 96, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(endTitle.rectTransform, top, new Vector2(0, -110), new Vector2(1500, 120));
            endSub = UiFactory.MakeText("Sub", end.Root, "", 32, UiFactory.Muted);
            UiFactory.Place(endSub.rectTransform, top, new Vector2(0, -235), new Vector2(1500, 44));

            Image panel = UiFactory.MakePanel("Stats", end.Root, UiFactory.Panel);
            UiFactory.Place(panel.rectTransform, top, new Vector2(0, -320), new Vector2(900, 400));
            Text labels = UiFactory.MakeText("Labels", panel.transform,
                "Points this run\nDistrict reached\nTricks landed\nBest trick\nBails\nCoins", 32, UiFactory.Muted, TextAnchor.UpperLeft);
            labels.lineSpacing = 1.5f;
            UiFactory.Place(labels.rectTransform, new Vector2(0, 1), new Vector2(50, -36), new Vector2(330, 340));
            endValues = UiFactory.MakeText("Values", panel.transform, "", 32, UiFactory.Paper, TextAnchor.UpperRight, FontStyle.Bold);
            endValues.lineSpacing = 1.5f;
            UiFactory.Place(endValues.rectTransform, new Vector2(1, 1), new Vector2(-50, -36), new Vector2(520, 340));

            Button retry = UiFactory.MakeButton("Retry", end.Root, "NEW RUN", StartRun);
            UiFactory.Place((RectTransform)retry.transform, top, new Vector2(-240, -790), new Vector2(440, 90));
            Button leave = UiFactory.MakeButton("Menu", end.Root, "MAIN MENU", ReturnToMenu);
            UiFactory.Place((RectTransform)leave.transform, top, new Vector2(240, -790), new Vector2(440, 90));
            end.First = retry;
        }

        void FillEnd(bool won)
        {
            TrackScore();
            endTitle.text = won ? "PAID IN FULL" : "GRAVITY COLLECTS";
            endTitle.color = won ? UiFactory.Gold : UiFactory.Alarm;
            endSub.text = won ? "Every district crossed. The sky is yours." : "The run is over, but your credit is still good.";
            string shortName = bestTrick != null && bestTrick.Length > 24 ? bestTrick.Substring(0, 22) + "..." : bestTrick;
            string best = shortName == null ? "-" : shortName + " (" + Hud.Format(bestTrickScore) + " base)";
            endValues.text = Hud.Format(bankedScore + lastScore) + "\n"
                + Hud.Format(director.Depth) + " of " + Hud.Format(DistrictCount) + "\n"
                + Hud.Format(tricksLanded) + "\n" + best + "\n" + Hud.Format(bails) + "\n" + Hud.Format(director.Coins);
        }
    }
}
