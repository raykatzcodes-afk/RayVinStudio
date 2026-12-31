using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>All screens. Follows GameEvents.PhaseChanged; only ever tells the director what the player chose.</summary>
    [DisallowMultipleComponent]
    public sealed class GameUi : MonoBehaviour
    {
        const string TitleTop = "GRAVITY";

        /// <summary>True when the pause overlay opens, false when it closes. The listener owns Time.timeScale.</summary>
        public event Action<bool> PauseRequested;

        /// <summary>Raised once per district, when the score goal is met and the gate opens.</summary>
        public event Action GoalMet;

        /// <summary>True while the shop is open, so the camera can frame the board. It shows right of the middle.</summary>
        public event Action<bool> ShopOpened;

        public event Action<RiderClass> RiderClassSelected;

        /// <summary>Supplies the seed for each new run. Random when null.</summary>
        public Func<int> SeedProvider { get; set; }

        public bool IsPaused { get; private set; }

        IRunDirector director;
        IRider rider;
        RunPhase phase;
        Hud hud;
        UpgradeScreen upgrades;
        UiScreen menu, pause, active;
        EndScreen end;
        RecordsPanel records;
        IShop shop;
        SettingsScreen settings;
        GuideScreen guide;
        ShopScreen shopPage;
        Page page;
        UiScreen pageOpener;
        Selectable pageButton;
        Text menuCoins;
        Button classButton;
        RiderClass riderClass = RiderClass.Skater;
        int shownMenuCoins = -1;
        readonly RectTransform[] titleLetters = new RectTransform[TitleTop.Length];

        // Run totals for the end screen. The director's score may restart with each district.
        int bankedScore, lastScore, tricksLanded, bails;
        int endShownOnFrame = -1;
        bool endNeedsRefill;

        /// <summary>rider may be null and set later with SetRider. Without a shop its menu button is left out.</summary>
        public static GameUi Create(IRunDirector director, IRider rider, IShop shop = null)
        {
            if (director == null) throw new ArgumentNullException(nameof(director));
            UiFactory.EnsureEventSystem();
            // Inactive while it is built, so OnEnable runs once with everything in place.
            var host = new GameObject("GameUi");
            host.SetActive(false);
            var ui = host.AddComponent<GameUi>();
            ui.director = director;
            ui.rider = rider;
            ui.shop = shop;
            ui.Build();
            host.SetActive(true);
            return ui;
        }

        public void SetRider(IRider newRider) => rider = newRider;

        /// <summary>Optional: lets the HUD name the district and point at the gate. Call after each level is built.</summary>
        public void SetLevel(LevelInfo level) => hud.SetLevel(level);

        /// <summary>Fills the trick guide page and the riding reminders. Rows are kept, not copied.</summary>
        public void SetTrickGuide(IReadOnlyList<(string Trick, string Gamepad, string Keyboard)> rows)
        {
            guide.SetRows(rows);
            hud.SetTrickGuide(rows);
        }

        void OnEnable()
        {
            if (director == null) return;
            GameEvents.PhaseChanged += OnPhaseChanged;
            GameEvents.TrickStarted += OnTrickStarted;
            GameEvents.TrickLanded += OnTrickLanded;
            GameEvents.Bailed += OnBailed;
            GameEvents.ExitReached += OnExitReached;
            GameEvents.NearMiss += OnNearMiss;
            GameEvents.EnemyDestroyed += OnEnemyDestroyed;
            GameEvents.BoosterUsed += OnBoosterUsed;
            Show(director.Phase);
        }

        void OnDisable()
        {
            GameEvents.PhaseChanged -= OnPhaseChanged;
            GameEvents.TrickStarted -= OnTrickStarted;
            GameEvents.TrickLanded -= OnTrickLanded;
            GameEvents.Bailed -= OnBailed;
            GameEvents.ExitReached -= OnExitReached;
            GameEvents.NearMiss -= OnNearMiss;
            GameEvents.EnemyDestroyed -= OnEnemyDestroyed;
            GameEvents.BoosterUsed -= OnBoosterUsed;
            if (page != null) ClosePage(false);
            if (!IsPaused) return;
            // The overlay is left alone while objects are being switched off; Show closes it if this is enabled again.
            IsPaused = false;
            PauseRequested?.Invoke(false);
        }

        void OnDestroy()
        {
            PauseRequested = null;
            GoalMet = null;
            ShopOpened = null;
            RiderClassSelected = null;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            UiInput.Tick();
            if (page != null)
            {
                if (UiInput.PausePressed() || UiInput.BackPressed()) GoBack();
                else page.Tick();
                return;
            }
            if (phase == RunPhase.Riding)
            {
                if (UiInput.PausePressed()) SetPaused(!IsPaused);
                else if (IsPaused && UiInput.BackPressed()) SetPaused(false);

                if (!IsPaused)
                {
                    TrackScore();
                    if (hud.Tick(director, rider, dt)) GoalMet?.Invoke();
                }
            }

            if (phase == RunPhase.ChoosingUpgrade) upgrades.Tick(director.Offers);
            else active?.Tick();
            if (endNeedsRefill && Time.frameCount > endShownOnFrame)
            {
                // Once more a frame later, when everyone has heard that the run ended and the recap is final.
                endNeedsRefill = false;
                if (active == end.Screen) FillEnd(phase == RunPhase.Victory);
            }
            if (active != menu) return;
            FloatTitle();
            ShowMenuCoins();
            records.Refresh(director.Records);
        }

        // ---- Pages over the menu and pause ----

        void OpenPage(Page next, Selectable from)
        {
            if (page != null) return;
            pageOpener = active;
            pageButton = from;
            active?.Close();
            page = next;
            page.Open();
            if (page == shopPage) ShopOpened?.Invoke(true);
        }

        void GoBack()
        {
            if (page == null) return;
            UiSignals.Raise(UiSound.Back);
            ClosePage(true);
        }

        void ClosePage(bool reopen)
        {
            Page closing = page;
            page = null;
            closing.Close();
            if (closing == shopPage) ShopOpened?.Invoke(false);
            if (!reopen || pageOpener == null) return;
            pageOpener.Open();
            pageOpener.Resume = pageButton;
        }

        void ShowMenuCoins()
        {
            if (shop == null || shop.BankedCoins == shownMenuCoins) return;
            shownMenuCoins = shop.BankedCoins;
            menuCoins.text = Hud.Format(shownMenuCoins) + (shownMenuCoins == 1 ? " coin" : " coins");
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
            hud.TrickLanded(result);
        }

        void OnNearMiss(Vector3 at, float closeness)
        {
            if (phase == RunPhase.Riding) hud.NearMiss(closeness);
        }

        void OnEnemyDestroyed(Vector3 at)
        {
            if (phase == RunPhase.Riding) hud.EnemyDestroyed();
        }

        void OnBoosterUsed(Vector3 at)
        {
            if (phase == RunPhase.Riding) hud.BoosterUsed();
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
            bankedScore = lastScore = tricksLanded = bails = 0;
            hud.BeginRun();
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
            if (page != null) ClosePage(false);
            SetPaused(false);
            if (phase == RunPhase.Riding) TrackScore();
            phase = next;
            active?.Close();
            active = null;
            UiScreen.Select(null);

            hud.Root.SetActive(next == RunPhase.Riding);
            switch (next)
            {
                case RunPhase.Menu:
                    active = menu;
                    records.Refresh(director.Records);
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
                    endNeedsRefill = true;
                    active = end.Screen;
                    end.Screen.Open();
                    break;
            }
        }

        void SetPaused(bool value)
        {
            if (IsPaused == value) return;
            if (page != null) ClosePage(false);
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
                UiScreen.Select(null);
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
            settings = new SettingsScreen(transform, GoBack);
            guide = new GuideScreen(transform, GoBack);
            if (shop != null) shopPage = new ShopScreen(transform, shop, () => rider, GoBack);
            upgrades = new UpgradeScreen(transform, index => director.ChooseUpgrade(index));
            BuildMenu();
            end = new EndScreen(transform, StartRun, ReturnToMenu);
            BuildPause();
        }

        void BuildMenu()
        {
            menu = new UiScreen("Menu", transform, new Color(0.1f, 0.08f, 0.09f, 0.28f), 0.2f);
            var topLeft = new Vector2(0, 1);

            // The top word has come loose, block by block, and drifts; the bottom one is a slab that stays put.
            for (int i = 0; i < TitleTop.Length; i++)
            {
                FacetPanel block = UiFactory.MakePanel("Letter" + i, menu.Root, PanelStyle.Block, i % 2 == 0 ? UiFactory.Panel : UiFactory.Raised);
                UiFactory.Place(block.rectTransform, topLeft, new Vector2(110 + i * 110, -84), new Vector2(104, 132));
                Text letter = UiFactory.MakeText("Text", block.transform, TitleTop[i].ToString(), 104, UiFactory.Paper,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.Stretch(letter.rectTransform);
                titleLetters[i] = block.rectTransform;
            }
            FacetPanel slab = UiFactory.MakePanel("Slab", menu.Root, PanelStyle.Stone, UiFactory.Ember);
            UiFactory.Place(slab.rectTransform, topLeft, new Vector2(110, -244), new Vector2(764, 146));
            Text debt = UiFactory.MakeText("Debt", slab.transform, "D  E  B  T", 104, UiFactory.Night,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(debt.rectTransform);
            Text tagline = UiFactory.Outlined(UiFactory.MakeText("Tagline", menu.Root, "You borrowed the sky. Skate it back.", 32,
                UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic));
            UiFactory.Place(tagline.rectTransform, topLeft, new Vector2(116, -406), new Vector2(760, 44));

            float y = -486f;
            menu.First = AddMenuButton(menu, topLeft, ref y, "START RUN", _ => StartRun());
            classButton = UiFactory.MakeButton("RiderClass", menu.Root, "RIDER: SKATER", CycleRiderClass);
            UiFactory.Place((RectTransform)classButton.transform, topLeft, new Vector2(590, -486), new Vector2(350, 84));
            if (shop != null)
            {
                Button shopButton = AddMenuButton(menu, topLeft, ref y, "BOARD SHOP", b => OpenPage(shopPage, b));
                menuCoins = UiFactory.Outlined(UiFactory.MakeText("Coins", shopButton.transform, "", 30, UiFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold));
                UiFactory.Place(menuCoins.rectTransform, new Vector2(0, 0.5f), new Vector2(480, 0), new Vector2(300, 44));
            }
            AddMenuButton(menu, topLeft, ref y, "TRICK GUIDE", b => OpenPage(guide, b));
            AddMenuButton(menu, topLeft, ref y, "SETTINGS", b => OpenPage(settings, b));
            AddMenuButton(menu, topLeft, ref y, "QUIT", _ => Quit());

            records = new RecordsPanel(menu.Root, new Vector2(-70, -44), new Vector2(860, 160));
            FacetPanel panel = UiFactory.MakePanel("Controls", menu.Root, PanelStyle.Plank, UiFactory.Panel);
            UiFactory.Place(panel.rectTransform, new Vector2(1, 1), new Vector2(-70, -224), new Vector2(860, 780));
            Text heading = UiFactory.MakeText("Heading", panel.transform, "CONTROLS", 38, UiFactory.Gold,
                TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            UiFactory.Place(heading.rectTransform, topLeft, new Vector2(44, -28), new Vector2(400, 46));
            ControlsList.Build(panel.transform, new Vector2(44, -84), 780f, 24, UiFactory.Muted, UiFactory.Paper);
            Text note = UiFactory.MakeText("Note", panel.transform, "Boost and glide come with later boards.", 24,
                UiFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(note.rectTransform, new Vector2(0, 0), new Vector2(44, 26), new Vector2(700, 34));
        }

        /// <summary>Adds one of a column of buttons and moves y down for the next.</summary>
        static Button AddMenuButton(UiScreen screen, Vector2 anchor, ref float y, string label, Action<Button> pressed)
        {
            Button button = null;
            button = UiFactory.MakeButton(label, screen.Root, label, () => { UiSignals.Raise(UiSound.Confirm); pressed(button); });
            UiFactory.Place((RectTransform)button.transform, anchor, new Vector2(anchor.x > 0f ? 0f : 110f, y), new Vector2(460, 84));
            y -= 98f;
            return button;
        }

        public void SetRiderClass(RiderClass value)
        {
            riderClass = value;
            if (classButton == null) return;
            string name = value == RiderClass.BMX ? "BMX" : value == RiderClass.Moonboard ? "MOONBOARD" : "SKATER";
            Text label = classButton.GetComponentInChildren<Text>();
            if (label != null) label.text = "RIDER: " + name;
        }

        void CycleRiderClass()
        {
            riderClass = RiderClasses.Next(riderClass);
            SetRiderClass(riderClass);
            RiderClassSelected?.Invoke(riderClass);
        }

        void FloatTitle()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < titleLetters.Length; i++)
            {
                float lift = Mathf.Sin(now * 0.9f + i * 1.7f);
                titleLetters[i].anchoredPosition = new Vector2(110 + i * 110, -78 + lift * 11f);
                titleLetters[i].localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 0.6f + i * 2.3f) * 4f);
            }
        }

        void BuildPause()
        {
            pause = new UiScreen("Pause", transform, UiFactory.Backdrop, 0.05f);
            var centre = new Vector2(0.5f, 0.5f);
            Text title = UiFactory.Outlined(UiFactory.MakeText("Title", pause.Root, "PAUSED", 96, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 4f);
            UiFactory.Place(title.rectTransform, centre, new Vector2(0, 270), new Vector2(900, 110));
            float y = 130f;
            pause.First = AddMenuButton(pause, centre, ref y, "RESUME", _ => SetPaused(false));
            AddMenuButton(pause, centre, ref y, "TRICK GUIDE", b => OpenPage(guide, b));
            AddMenuButton(pause, centre, ref y, "SETTINGS", b => OpenPage(settings, b));
            AddMenuButton(pause, centre, ref y, "END RUN", _ => ReturnToMenu());
        }

        void FillEnd(bool won)
        {
            TrackScore();
            end.Fill(won, director, bankedScore + lastScore, tricksLanded, bails);
        }
    }
}
