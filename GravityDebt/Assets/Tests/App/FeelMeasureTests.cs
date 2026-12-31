using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GravityDebt.App;
using GravityDebt.Board;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// A scripted ride on a flat test floor, measured from what is drawn: how long input takes to show, how high and long jumps
/// are, how fast control comes back after a landing, and how the camera follows. Prints FEEL lines.
/// </summary>
public sealed class FeelMeasureTests
{
    static readonly Vector3 Base = new Vector3(0f, 500f, 0f);
    const int FrameRate = 120;

    /// <summary>Records the rider and the camera after everything has moved for the frame.</summary>
    [DefaultExecutionOrder(5000)]
    sealed class Recorder : MonoBehaviour
    {
        public struct Frame
        {
            public float Time, Yaw, Lean, Squash, Tip;
            public Vector3 At, Nose, Velocity, Eye;
            public RiderState State;
        }

        public RiderController Rider;
        public Transform Eye;
        public BoardVisual Look;
        // Only the drawn pose knows these, and nothing in the game needs them.
        static readonly FieldInfo lean = typeof(BoardVisual).GetField("leanNow", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo pivot = typeof(BoardVisual).GetField("boardPivot", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo squash = typeof(BoardVisual).GetField("squash", BindingFlags.NonPublic | BindingFlags.Instance);
        public readonly List<Frame> Frames = new List<Frame>();
        public int Steps;

        void FixedUpdate() => Steps++;

        void LateUpdate() => Frames.Add(new Frame
        {
            Time = Time.time, At = Rider.transform.position, Nose = Rider.transform.forward, Velocity = Rider.Velocity,
            State = Rider.State, Eye = Eye.position, Yaw = Eye.eulerAngles.y,
            Lean = (float)lean.GetValue(Look), Squash = (float)squash.GetValue(Look),
            Tip = Quaternion.Angle(Quaternion.identity, ((Transform)pivot.GetValue(Look)).localRotation)
        });
    }

    GameApp app;
    Gamepad pad;
    GameObject floor;
    Recorder film;
    string savePath;
    int oldRate, oldSync;

    [UnitySetUp]
    public IEnumerator Open()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        pad = InputSystem.AddDevice<Gamepad>();
        savePath = Path.Combine(Application.temporaryCachePath, "feel-save.json");
        File.Delete(savePath);
        GameApp.SavePathForTests = savePath;
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        app = Object.FindAnyObjectByType<GameApp>();
        app.Director.StartRun(11);
        floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.localScale = new Vector3(600f, 1f, 600f);
        Tilt(0f);
        film = new GameObject("Recorder").AddComponent<Recorder>();
        film.Rider = app.Rider;
        film.Look = app.Rider.GetComponentInChildren<BoardVisual>();
        film.Eye = Object.FindAnyObjectByType<ChaseCamera>().transform;
        oldRate = Application.targetFrameRate;
        oldSync = QualitySettings.vSyncCount;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FrameRate;
    }

    [UnityTearDown]
    public IEnumerator Close()
    {
        Application.targetFrameRate = oldRate;
        QualitySettings.vSyncCount = oldSync;
        InputSystem.RemoveDevice(pad);
        Object.Destroy(floor);
        Object.Destroy(film.gameObject);
        GameApp.SavePathForTests = null;
        File.Delete(savePath);
        yield return null;
    }

    void Tilt(float degrees)
    {
        var turn = Quaternion.Euler(degrees, 0f, 0f);
        floor.transform.SetPositionAndRotation(Base - turn * Vector3.up * 0.5f, turn);
        Physics.SyncTransforms();
    }

    void Pad(Vector2 left = default, Vector2 right = default, params GamepadButton[] buttons)
    {
        var state = new GamepadState { leftStick = left, rightStick = right };
        foreach (GamepadButton b in buttons) state = state.WithButton(b);
        InputSystem.QueueStateEvent(pad, state);
    }

    IEnumerator Roll(float speed, float phase = 0f)
    {
        Pad();
        app.Rider.Respawn(Base + Vector3.up * 0.05f, Quaternion.identity);
        yield return new WaitForSeconds(0.2f);
        app.Rider.Launch(floor.transform.forward, speed);
        yield return new WaitForSeconds(0.35f + phase);
        film.Frames.Clear();
    }

    static string label;
    static readonly Dictionary<string, float> said = new Dictionary<string, float>();
    static void Say(string what, float value, string unit)
    {
        said[what] = value;
        Debug.Log("FEEL " + label + "| " + what + ": " + value.ToString("0.000") + " " + unit);
    }


    static float Median(List<float> all) { var s = all.OrderBy(v => v).ToList(); return s.Count == 0 ? float.NaN : s[s.Count / 2]; }

    /// <summary>Median and worst wait, over presses that fall at different moments between physics steps.</summary>
    IEnumerator Delay(string what, float speed, System.Action press, System.Func<Recorder.Frame, Recorder.Frame, bool> shows)
    {
        var waits = new List<float>();
        for (int i = 0; i < 10; i++)
        {
            yield return Roll(speed, i * 0.0037f);
            press();
            float at = Time.time;
            yield return new WaitForSeconds(0.4f);
            Recorder.Frame first = film.Frames[0];
            foreach (var f in film.Frames) if (shows(first, f)) { waits.Add((f.Time - at) * 1000f); break; }
        }
        Say(what + " shows after, median of " + waits.Count, Median(waits), "ms");
        Say(what + " shows after, worst", waits.Count > 0 ? waits.Max() : float.NaN, "ms");
    }

    static float YawRate(List<Recorder.Frame> f, int i, int span = 3) => i < span ? 0f
        : Vector3.SignedAngle(f[i - span].Nose, f[i].Nose, Vector3.up) / Mathf.Max(1e-4f, f[i].Time - f[i - span].Time);

    static Vector3 Drawn(List<Recorder.Frame> f, int i, int span = 3) => i < span ? Vector3.zero
        : (f[i].At - f[i - span].At) / Mathf.Max(1e-4f, f[i].Time - f[i - span].Time);

    IEnumerator Ride()
    {
        // ---- Input to screen
        yield return Delay("Steer", 8f, () => Pad(Vector2.right), (a, f) => Vector3.Angle(a.Nose, f.Nose) > 1f);
        var pops = new List<float>();
        var tips = new List<float>();
        var airs = new List<float>();
        var tops = new List<float>();
        var falls = new List<float>();
        var rises = new List<float>();
        var pulls = new List<float>();
        var lefts = new List<float>();
        for (int i = 0; i < 8; i++)
        {
            yield return Roll(8f, i * 0.0037f);
            Pad(default, Vector2.down);
            yield return new WaitForSeconds(0.2f);
            film.Frames.Clear();
            Pad(default, Vector2.up);
            float at = Time.time;
            yield return new WaitForSeconds(0.06f);
            Pad();
            yield return new WaitForSeconds(1.2f);
            // The tail cracking down is what the eye catches first.
            tips.Add((film.Frames.First(f => f.Tip > 4f).Time - at) * 1000f);
            float up = -1f, left = -1f, down = -1f, top = 0f, fall = 0f;
            foreach (var f in film.Frames)
            {
                float height = f.At.y - Base.y;
                top = Mathf.Max(top, height);
                if (up < 0f && height > 0.03f) up = f.Time;
                if (left < 0f && f.State == RiderState.Airborne) left = f.Time;
                if (left >= 0f && down < 0f && f.State == RiderState.Grounded) down = f.Time;
                if (down < 0f) fall = Mathf.Min(fall, f.Velocity.y);
            }
            pops.Add((up - at) * 1000f);
            airs.Add(down - left);
            tops.Add(top);
            falls.Add(-fall);
            // The pull on the way down, from two moments of the fall.
            var drop = film.Frames.Where(f => f.Time < down && f.State == RiderState.Airborne && f.Velocity.y < -0.3f).ToList();
            pulls.Add((drop[0].Velocity.y - drop[drop.Count - 1].Velocity.y) / (drop[drop.Count - 1].Time - drop[0].Time));
            rises.Add(film.Frames.First(f => f.At.y - Base.y >= top - 0.005f).Time - left);
            lefts.Add(film.Frames.Max(f => f.At.y - f.Eye.y) - (film.Frames[0].At.y - film.Frames[0].Eye.y));
        }
        Say("Board tail moves after, median", Median(tips), "ms");
        Say("Board tail moves after, worst", tips.Max(), "ms");
        Say("Pop lifts 3 cm after, median", Median(pops), "ms");
        Say("Pop lifts 3 cm after, worst", pops.Max(), "ms");
        Say("Ollie air time", Median(airs), "s");
        Say("Ollie height", Median(tops), "m");
        Say("Ollie landing speed", Median(falls), "m/s");
        Say("Falling speed-up", Median(pulls), "m/s^2");
        Say("Ollie time to the top", Median(rises), "s");
        Say("Ollie rises in the picture by", Median(lefts), "m, the camera follows the rest");
        yield return Delay("Push", app.Rider.Base.Cruise * 0.38f, () => Pad(default, default, GamepadButton.South), (a, f) => f.Velocity.z > a.Velocity.z + 0.15f);
        yield return Delay("Brake", 10f, () => Pad(default, default, GamepadButton.East), (a, f) => f.Velocity.z < a.Velocity.z - 0.25f);

        // ---- Steering: how long until the turn is at full strength, and until it has stopped
        yield return Roll(9f);
        Pad(Vector2.right);
        float pressed = Time.time;
        yield return new WaitForSeconds(0.7f);
        Pad();
        float released = Time.time;
        yield return new WaitForSeconds(0.6f);
        var all = film.Frames;
        int hold = all.FindLastIndex(f => f.Time < released);
        float full = YawRate(all, hold);
        int grown = Enumerable.Range(3, all.Count - 3).First(i => YawRate(all, i) > full * 0.9f);
        int gone = Enumerable.Range(hold, all.Count - hold).First(i => Mathf.Abs(YawRate(all, i)) < full * 0.1f);
        Say("Turn rate at 9 m/s", full, "deg/s");
        Say("Turn at 90% after", (all[grown].Time - pressed) * 1000f, "ms");
        Say("Turn stopped after", (all[gone].Time - released) * 1000f, "ms");

        // The body's lean and the camera, for the same press.
        int settled = all.FindIndex(f => f.Time >= released) - 1;
        float leaned = all[settled].Lean;
        Say("Body leans in a carve", Mathf.Abs(leaned), "deg");
        Say("Body at 50% of its lean after", (all.First(f => f.Lean / leaned > 0.5f).Time - pressed) * 1000f, "ms");
        Say("Body at 90% of its lean after", (all.First(f => f.Lean / leaned > 0.9f).Time - pressed) * 1000f, "ms");
        Say("Body upright again after", (all.Skip(settled).First(f => Mathf.Abs(f.Lean) < Mathf.Abs(leaned) * 0.1f).Time - released) * 1000f, "ms");
        float turned = 0f;
        for (int i = 1; i < all.Count && turned == 0f; i++)
            if (Mathf.Abs(Mathf.DeltaAngle(all[0].Yaw, all[i].Yaw)) > 1f) turned = all[i].Time - pressed;
        Say("Camera starts turning after", turned * 1000f, "ms");

        // ---- A long carve: speed kept, how far the board slides, how far the camera swings behind
        foreach (float speed in new[] { 7f, 12f })
        {
            yield return Roll(speed);
            Pad(Vector2.right);
            float started = app.Rider.Velocity.magnitude;
            yield return new WaitForSeconds(1.5f);
            var last = film.Frames[film.Frames.Count - 1];
            Say("Carve at " + speed + ": speed kept", last.Velocity.magnitude / started, "of start");
            Say("Carve at " + speed + ": board points off its path by", Vector3.Angle(last.Nose, last.Velocity), "deg");
            var some = film.Frames;
            float bent = 0f;
            for (int i = 1; i < some.Count; i++) bent += Vector3.Angle(some[i - 1].Velocity, some[i].Velocity);
            float took = last.Time - some[0].Time, pathRate = bent * Mathf.Deg2Rad / took;
            Say("Carve at " + speed + ": turning circle radius", last.Velocity.magnitude / pathRate, "m");
            Say("Carve at " + speed + ": sideways push", last.Velocity.magnitude * pathRate / 9.81f, "g");
            Say("Carve at " + speed + ": path turned", Vector3.SignedAngle(Vector3.forward, last.Velocity, Vector3.up), "deg wrapped");
            Say("Carve at " + speed + ": camera trails the path by", Mathf.DeltaAngle(last.Yaw, Quaternion.LookRotation(last.Velocity).eulerAngles.y), "deg");
        }

        // ---- Rolling, pushing, braking, hills
        yield return Roll(10f);
        yield return new WaitForSeconds(2f);
        Say("Coasting 2 s from 10 m/s leaves", app.Rider.Velocity.magnitude, "m/s");
        yield return Roll(0f);
        Pad(default, default, GamepadButton.South);
        yield return new WaitForSeconds(2f);
        Say("Pushing 2 s from standing gives", app.Rider.Velocity.magnitude, "m/s");
        yield return new WaitForSeconds(label == "Base" ? 6f : 14f);
        film.Frames.Clear();
        yield return new WaitForSeconds(1.6f);
        Say("Pushing for good settles at", film.Frames.Average(f => f.Velocity.magnitude), "m/s");
        yield return Roll(10f);
        Pad(default, default, GamepadButton.East);
        float brakedAt = Time.time;
        while (app.Rider.Velocity.magnitude > 1f && Time.time - brakedAt < 4f) yield return null;
        Say("Braking from 10 to 1 m/s takes", Time.time - brakedAt, "s");
        Tilt(12f);
        yield return Roll(3f);
        float before = app.Rider.Velocity.magnitude;
        yield return new WaitForSeconds(1.5f);
        Say("12 degree hill, gained in 1.5 s", app.Rider.Velocity.magnitude - before, "m/s");
        Tilt(0f);

        // ---- Landing: full steer from the first grounded frame
        var backs = new List<float>();
        var grips = new List<float>();
        var dips = new List<float>();
        var stands = new List<float>();
        for (int i = 0; i < 5; i++)
        {
            yield return Roll(8f, i * 0.0037f);
            Pad(default, Vector2.down);
            yield return new WaitForSeconds(0.2f);
            Pad(default, Vector2.up);
            yield return new WaitForSeconds(0.06f);
            Pad();
            yield return new WaitForSeconds(0.2f);
            while (app.Rider.State != RiderState.Grounded) yield return null;
            film.Frames.Clear();
            Pad(Vector2.right);
            float at = Time.time;
            yield return new WaitForSeconds(0.7f);
            all = film.Frames;
            float turn = YawRate(all, all.Count - 1);
            int back = Enumerable.Range(3, all.Count - 3).First(k => YawRate(all, k) > turn * 0.9f);
            float most = all.Max(f => f.Squash);
            int peak = all.FindIndex(f => f.Squash >= most - 1e-4f);
            dips.Add(most);
            stands.Add((all.Skip(peak).First(f => f.Squash < most * 0.1f).Time - at) * 1000f);
            backs.Add((all[back].Time - at) * 1000f);
            // The wheels hold again once the path bends as fast as it will.
            float Bend(int k) => k < 8 ? 0f : Vector3.SignedAngle(all[k - 8].Velocity, all[k].Velocity, Vector3.up) / (all[k].Time - all[k - 8].Time);
            float bend = Bend(all.Count - 1);
            int held = Enumerable.Range(8, all.Count - 8).First(k => Bend(k) > bend * 0.9f);
            grips.Add((all[held].Time - at) * 1000f);
        }
        Say("After landing, board turns fully after", Median(backs), "ms");
        Say("After landing, path follows fully after", Median(grips), "ms");

        Say("Landing squash, 1 is the most", Median(dips), "");
        Say("Landing squash gone after", Median(stands), "ms");

        // ---- Camera and smoothness, rolling straight at a steady speed
        yield return Roll(10f, 1f);
        film.Steps = 0;
        yield return new WaitForSeconds(1.5f);
        all = film.Frames;
        float span = all[all.Count - 1].Time - all[0].Time;
        Say("Drawn frames a second", all.Count / span, "");
        Say("Physics steps a second", film.Steps / span, "");
        var speeds = new List<float>();
        var gaps = new List<float>();
        for (int i = 1; i < all.Count; i++)
        {
            speeds.Add((all[i].At - all[i - 1].At).magnitude / Mathf.Max(1e-5f, all[i].Time - all[i - 1].Time));
            gaps.Add(Vector3.Dot(all[i].At - all[i].Eye, Vector3.forward));
        }
        // From one frame to the next, so that slowly losing speed does not count as a wobble.
        float shake = 0f, slip = 0f;
        for (int i = 1; i < speeds.Count; i++) { shake += Mathf.Abs(speeds[i] - speeds[i - 1]); slip = Mathf.Max(slip, Mathf.Abs(gaps[i] - gaps[i - 1])); }
        Say("Drawn speed wobble", shake / (speeds.Count - 1) / speeds.Average() * 100f, "% of speed a frame");
        Say("Camera gap", gaps.Average(), "m");
        Say("Camera gap wobble, worst", slip * 1000f, "mm a frame");
        Say("Drawn board is behind physics by", Vector3.Dot(app.Rider.GetComponent<Rigidbody>().position - app.Rider.transform.position, Vector3.forward) / 10f * 1000f, "ms");

        // ---- Camera on a sudden start: how long it takes to catch up
        yield return Roll(0f);
        float rest = Vector3.Dot(film.Frames.Count > 0 ? film.Frames[0].At - film.Frames[0].Eye : app.Rider.transform.position - film.Eye.position, Vector3.forward);
        film.Frames.Clear();
        app.Rider.Launch(Vector3.forward, 12f);
        yield return new WaitForSeconds(0.8f);
        Say("Camera falls back at most", film.Frames.Max(f => Vector3.Dot(f.At - f.Eye, Vector3.forward)) - rest, "m");
    }

    static readonly string[] Bases = { "Base", "Arcade" };

    [UnityTest]
    public IEnumerator MeasureTheRide([ValueSource(nameof(Bases))] string name)
    {
        app.Rider.SetBase(name == "Base" ? BasePhysics.Real() : BasePhysics.Arcade());
        label = name;
        said.Clear();
        yield return Ride();
        Assert.IsTrue(app.Rider.State != RiderState.Bailed);
        if (name != "Base")
        {
            // Kept as it was in v5, to compare with.
            Assert.That(said["Ollie height"], Is.InRange(1.30f, 1.40f));
            Assert.That(said["Ollie air time"], Is.InRange(0.94f, 0.98f));
            Assert.That(said["Pushing for good settles at"], Is.InRange(12f, 13f));
            yield break;
        }
        // The locked base. Changing one of these is Ray's decision, not a fix for a failing test.
        var off = new System.Text.StringBuilder();
        void In(string what, float least, float most) { if (!(said[what] >= least && said[what] <= most)) off.AppendLine(what + ": " + said[what] + ", wanted " + least + " to " + most); }
        In("Ollie height", 0.36f, 0.38f + 0.005f);
        In("Ollie air time", 0.575f, 0.605f);
        In("Falling speed-up", 10.4f, 11f);
        In("Pushing for good settles at", 5.3f, 5.7f);
        In("Physics steps a second", 60f, 130f);
        // Drawn at 120 frames a second, from the controller's report to the picture.
        In("Board tail moves after, worst", 0f, 25f);
        In("Push shows after, worst", 0f, 45f);
        In("Steer shows after, worst", 0f, 55f);
        In("Brake shows after, worst", 0f, 55f);
        In("Body at 50% of its lean after", 0f, 100f);
        In("After landing, path follows fully after", 0f, 120f);
        In("Carve at 7: board points off its path by", 0f, 3f);
        Assert.IsEmpty(off.ToString());
    }
}
