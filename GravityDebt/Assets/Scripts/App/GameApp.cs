using System.Linq;
using GravityDebt.Board;
using GravityDebt.Core;
using GravityDebt.Hazards;
using GravityDebt.Run;
using GravityDebt.UI;
using GravityDebt.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GravityDebt.App
{
    /// <summary>Builds the game in the start scene and passes messages between the modules.</summary>
    public sealed class GameApp : MonoBehaviour
    {
        const int MenuSeed = 7;

        /// <summary>Tests set this before the scene loads, to keep the player's save out of it.</summary>
        public static string SavePathForTests;

        readonly DistrictGenerator generator = new DistrictGenerator();
        Transform level;
        ChaseCamera chase;
        Camera lens;
        HazardDirector hazards;
        GameUi ui;
        SynthAudio sound;
        TuningPanel tuning;
        bool shopOpen;
        RiderClass selectedClass = RiderClass.Skater;

        public RunDirector Director { get; private set; }
        public RiderController Rider { get; private set; }
        public LevelInfo Level { get; private set; }
        public HazardDirector Hazards => hazards;
        public TuningPanel Tuning => tuning;
        /// <summary>Free riding in the test park. Development builds only.</summary>
        public bool InPark { get; private set; }

        void Awake()
        {
            Director = gameObject.AddComponent<RunDirector>();
            if (SavePathForTests != null) Director.UseSave(new MetaStore(SavePathForTests));
            Rider = RiderFactory.Create(Vector3.zero, Quaternion.identity);
            chase = ChaseCamera.Create(Rider);
            lens = chase.GetComponent<Camera>();
            hazards = HazardDirector.Create();
            CameraLook.Attach(lens);
            BuildDistrict(MenuSeed, 1, BoardTier.Skateboard);   // something to look at behind the menu

            ui = GameUi.Create(Director, Rider, Director.Shop);
            ui.RiderClassSelected += SetRiderClass;
            ui.SetRiderClass(selectedClass);
            ApplySelectedStats(Director.Stats);
            ShowTricks();
            sound = SynthAudio.Create(Rider, Director.Phase);
            AnnounceLevel();

            Director.StatsChanged += ApplySelectedStats;
            Director.DistrictRequested += BuildDistrict;
            Director.Shop.Changed += WearStyle;
            ui.PauseRequested += OnPause;
            ui.ShopOpened += OnShop;
            ui.GoalMet += sound.PlayGoalMet;
            GameEvents.PhaseChanged += OnPhase;
            GameEvents.CheckpointReached += OnCheckpoint;
            GameSettings.Changed += ApplyDisplay;
            GameSettings.Changed += ShowTricks;
            WearStyle();
            ApplyDisplay();
            OnPhase(Director.Phase);
            if (!Debug.isDebugBuild) return;
            tuning = TuningPanel.Create(Rider);
            if (!Application.isEditor) EnterPark();     // playtest builds open here
        }

        public void EnterPark()
        {
            if (InPark) return;
            if (Director.Phase != RunPhase.Menu) Director.ReturnToMenu();
            hazards.Clear();
            level.gameObject.SetActive(false);
            Destroy(level.gameObject);
            level = TestPark.Build();
            Physics.SyncTransforms();
            InPark = true;
            ui.gameObject.SetActive(false);
            sound.FreeRide = true;
            Rider.SetRideKind(RideKind.Street);
            ApplySelectedStats(BoardStats.Default());
            Rider.KillHeight = TestPark.KillHeight;
            Rider.Respawn(TestPark.Start, Quaternion.identity);
            Rider.InputEnabled = true;
            chase.Snap();
            tuning.SetNote("TEST PARK    F1 tuning    F2 to the game    F3 Old Town    Y or R start over    M sound");
        }

        /// <summary>Straight to Old Town Heights for testing, on the first district's clock. Development builds and the editor only.</summary>
        public void RideOldTown(int seed)
        {
            LeavePark();
            if (Director.Phase != RunPhase.Menu) Director.ReturnToMenu();
            Director.StartRun(seed);
            BuildDistrict(seed, 2, BoardTier.Skateboard);
            tuning.SetNote("OLD TOWN, layout " + seed + "    F1 tuning    F2 test park    F3 another layout    M sound");
        }

        public void LeavePark()
        {
            if (!InPark) return;
            InPark = false;
            sound.FreeRide = false;
            ui.gameObject.SetActive(true);
            BuildDistrict(MenuSeed, 1, BoardTier.Skateboard);
            ApplySelectedStats(Director.Stats);
            OnPhase(Director.Phase);
            tuning.SetNote("");
        }

        void OnDestroy()
        {
            GameEvents.PhaseChanged -= OnPhase;
            GameEvents.CheckpointReached -= OnCheckpoint;
            GameSettings.Changed -= ApplyDisplay;
            GameSettings.Changed -= ShowTricks;
            if (Director != null) Director.StatsChanged -= ApplySelectedStats;
            if (ui != null) ui.RiderClassSelected -= SetRiderClass;
            Time.timeScale = 1f;
        }

        void Update()
        {
            // Long descents: a fall counts by how far below the nearby route it is.
            if (!InPark) Rider.KillHeight = generator.KillHeightAt(Rider.Transform.position);
            if (Keyboard.current == null) return;
            if (tuning != null && Keyboard.current.f1Key.wasPressedThisFrame) tuning.Toggle();
            if (tuning != null && Keyboard.current.f2Key.wasPressedThisFrame) { if (InPark) LeavePark(); else EnterPark(); }
            if (tuning != null && Keyboard.current.f3Key.wasPressedThisFrame) RideOldTown(Random.Range(1, 100000));
            if (!Keyboard.current.mKey.wasPressedThisFrame) return;
            GameSettings.Muted = !GameSettings.Muted;
            GameSettings.Apply();
        }

        void LateUpdate()
        {
            if (!shopOpen) return;
            // The shop covers the left half, so aim left of the board to show it on the right.
            Transform board = Rider.Transform;
            Vector3 target = board.position + Vector3.up * 0.55f;
            Quaternion turn = Quaternion.Euler(0f, Time.unscaledTime * 18f, 0f);
            Vector3 eye = target + turn * new Vector3(0f, 0.7f, 3.1f);
            Quaternion facing = Quaternion.LookRotation(target - eye);
            lens.transform.SetPositionAndRotation(eye, facing * Quaternion.Euler(0f, -17f, 0f));
            lens.fieldOfView = 50f;
        }

        void BuildDistrict(int seed, int depth, BoardTier tier)
        {
            if (level != null)
            {
                hazards.Clear();
                level.gameObject.SetActive(false);   // Destroy waits for the end of the frame; its colliders must not
                Destroy(level.gameObject);
            }
            level = new GameObject("District").transform;
            Level = generator.Build(seed, depth, tier, level);
            Physics.SyncTransforms();

            Rider.SetRideKind(Level.RideKind);
            Rider.KillHeight = Level.KillHeight;
            Rider.Respawn(Level.SpawnPosition, Level.SpawnRotation);
            hazards.Populate(Level, seed, depth, tier, Rider, level);
            DistrictAtmosphere.ApplyTo(lens, generator.LastBiome);
            chase.Snap();
            if (ui != null) AnnounceLevel();
        }

        void AnnounceLevel()
        {
            ui.SetLevel(Level);
            sound.SetBiome(Level.BiomeId, Level.RideKind);
        }

        void SetRiderClass(RiderClass value)
        {
            selectedClass = value;
            if (ui != null) ui.SetRiderClass(value);
            ApplySelectedStats(Director.Stats);
            ShowTricks();
        }

        void ApplySelectedStats(BoardStats source)
        {
            if (source == null || Rider == null) return;
            BoardStats chosen = source.Copy();
            chosen.Class = selectedClass;
            Rider.ApplyStats(chosen);
        }

        /// <summary>The flicks mirror with the stance, so this runs again when settings change.</summary>
        void ShowTricks() => ui.SetTrickGuide(TrickGuide.All.Select(t => (RideNames.Show(t.Name, selectedClass), t.Gamepad, t.Keyboard)).ToList());

        void WearStyle() => Rider.SetStyle(Director.Shop.Style);

        void OnShop(bool open)
        {
            shopOpen = open;
            chase.enabled = !open;
            if (!open)
            {
                WearStyle();    // drop whatever was only being previewed
                chase.Snap();
            }
        }

        static void ApplyDisplay()
        {
            int levels = QualitySettings.names.Length;
            int wanted = Mathf.RoundToInt(GameSettings.Quality / 2f * (levels - 1));
            if (QualitySettings.GetQualityLevel() != wanted) QualitySettings.SetQualityLevel(wanted, true);
            QualitySettings.vSyncCount = GameSettings.VSync ? 1 : 0;
            if (Application.isEditor || Screen.fullScreen == GameSettings.Fullscreen) return;
            Resolution native = Screen.currentResolution;
            if (GameSettings.Fullscreen) Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(native.width * 3 / 4, native.height * 3 / 4, FullScreenMode.Windowed);
        }

        void OnCheckpoint(Transform point) => Rider.SetSafeSpot(point.position, point.rotation);

        void OnPhase(RunPhase phase)
        {
            bool riding = phase == RunPhase.Riding;
            Rider.InputEnabled = riding;
            Time.timeScale = riding || phase == RunPhase.Menu ? 1f : 0f;
        }

        void OnPause(bool paused)
        {
            if (Director.Phase != RunPhase.Riding) return;
            Rider.InputEnabled = !paused;
            Time.timeScale = paused ? 0f : 1f;
        }
    }
}
