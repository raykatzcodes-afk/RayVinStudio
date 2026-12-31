using GravityDebt.Board;
using GravityDebt.Core;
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
        const string MutedKey = "muted";

        readonly DistrictGenerator generator = new DistrictGenerator();
        Transform level;
        ChaseCamera chase;
        GameUi ui;
        SynthAudio sound;

        public RunDirector Director { get; private set; }
        public RiderController Rider { get; private set; }
        public LevelInfo Level { get; private set; }

        /// <summary>Starts muted until the player presses M; the choice is remembered.</summary>
        static bool Muted
        {
            get => PlayerPrefs.GetInt(MutedKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                AudioListener.volume = value ? 0f : 1f;
            }
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) Muted = !Muted;
        }

        void Awake()
        {
            // Automated runs in the background are always silent.
            AudioListener.volume = Muted || Application.isBatchMode ? 0f : 1f;
            Director = gameObject.AddComponent<RunDirector>();
            Rider = RiderFactory.Create(Vector3.zero, Quaternion.identity);
            chase = ChaseCamera.Create(Rider);
            BuildDistrict(MenuSeed, 1, BoardTier.Skateboard);   // something to look at behind the menu

            ui = GameUi.Create(Director, Rider);
            ui.SetLevel(Level);
            sound = SynthAudio.Create(Rider, Director.Phase);

            Director.StatsChanged += Rider.ApplyStats;
            Director.DistrictRequested += BuildDistrict;
            ui.PauseRequested += OnPause;
            ui.GoalMet += sound.PlayGoalMet;
            GameEvents.PhaseChanged += OnPhase;
            GameEvents.CheckpointReached += OnCheckpoint;
            OnPhase(Director.Phase);
        }

        void OnDestroy()
        {
            GameEvents.PhaseChanged -= OnPhase;
            GameEvents.CheckpointReached -= OnCheckpoint;
            Time.timeScale = 1f;
        }

        void BuildDistrict(int seed, int depth, BoardTier tier)
        {
            if (level != null)
            {
                level.gameObject.SetActive(false);   // Destroy waits for the end of the frame; its colliders must not
                Destroy(level.gameObject);
            }
            level = new GameObject("District").transform;
            Level = generator.Build(seed, depth, tier, level);
            Physics.SyncTransforms();

            DistrictAtmosphere.Apply(depth);
            if (chase.TryGetComponent(out Camera lens)) DistrictAtmosphere.ApplyTo(lens, depth);

            Rider.KillHeight = Level.KillHeight;
            Rider.Respawn(Level.SpawnPosition, Level.SpawnRotation);
            chase.Snap();
            if (ui != null) ui.SetLevel(Level);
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
