using System.Collections;
using System.IO;
using GravityDebt.App;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Ollies, grinds and falls in the real game, on test floors high above the district.</summary>
public sealed class RidePhysicsTests
{
    static readonly Vector3 Base = new Vector3(0f, 500f, 0f);

    GameApp app;
    Gamepad pad;
    GameObject floor;
    string savePath;
    LandingHelp savedHelp;
    int bails, landed;
    string lastTrick = "";

    [UnitySetUp]
    public IEnumerator Open()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        pad = InputSystem.AddDevice<Gamepad>();
        savePath = Path.Combine(Application.temporaryCachePath, "ride-physics-save.json");
        File.Delete(savePath);
        GameApp.SavePathForTests = savePath;
        savedHelp = GameSettings.LandingHelp;
        GameSettings.LandingHelp = LandingHelp.Standard;
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        app = Object.FindAnyObjectByType<GameApp>();
        app.Director.StartRun(11);
        floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.localScale = new Vector3(400f, 1f, 400f);
        Tilt(0f);
        GameEvents.Bailed += OnBail;
        GameEvents.TrickLanded += OnLanded;
    }

    [UnityTearDown]
    public IEnumerator Close()
    {
        GameEvents.Bailed -= OnBail;
        GameEvents.TrickLanded -= OnLanded;
        GameSettings.LandingHelp = savedHelp;
        InputSystem.RemoveDevice(pad);
        Object.Destroy(floor);
        GameApp.SavePathForTests = null;
        File.Delete(savePath);
        yield return null;
    }

    void OnBail() => bails++;
    void OnLanded(TrickResult trick) { landed++; lastTrick = trick.Name; }

    void Pad(Vector2 right, Vector2 left = default, float trigger = 0f) =>
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = right, leftStick = left, rightTrigger = trigger });

    /// <summary>Leaning down toward +z, with the surface through Base.</summary>
    void Tilt(float degrees)
    {
        var turn = Quaternion.Euler(degrees, 0f, 0f);
        floor.transform.SetPositionAndRotation(Base - turn * Vector3.up * 0.5f, turn);
        Physics.SyncTransforms();
    }

    IEnumerator Ollie()
    {
        Pad(Vector2.down);
        yield return new WaitForSeconds(0.2f);
        Pad(Vector2.up);
        yield return new WaitForSeconds(0.06f);
        Pad(Vector2.zero);
    }

    [UnityTest]
    public IEnumerator OlliesAreAsHighDownhillAndAtSpeed()
    {
        float flat = 0f;
        var low = new System.Text.StringBuilder();
        foreach (float slope in new[] { 0f, 8f, 16f })
            foreach (float speed in new[] { 5f, 12f, 20f })
            {
                Tilt(slope);
                var down = floor.transform.rotation;
                app.Rider.Respawn(Base + Vector3.up * 0.1f, Quaternion.identity);
                yield return new WaitForSeconds(0.15f);
                app.Rider.Launch(down * Vector3.forward, speed);
                yield return new WaitForSeconds(0.1f);
                yield return Ollie();
                float top = 0f;
                for (float t = 0f; t < 1.3f; t += Time.deltaTime)
                {
                    top = Mathf.Max(top, Vector3.Dot(app.Rider.Transform.position - Base, down * Vector3.up));
                    yield return null;
                }
                Debug.Log("OLLIE slope " + slope + " speed " + speed + " height " + top.ToString("0.00"));
                if (flat == 0f) flat = top;
                else if (top < flat * 0.9f) low.AppendLine(slope + " deg at " + speed + " m/s: " + top + " against " + flat);
            }
        Assert.That(flat, Is.InRange(0.35f, 0.4f));
        Assert.IsEmpty(low.ToString());
    }

    static GrindRail Rail(params Vector3[] points)
    {
        var holder = new GameObject("Test rail");
        holder.SetActive(false);
        var rail = holder.AddComponent<GrindRail>();
        rail.Points = points;
        holder.SetActive(true);
        return rail;
    }

    [UnityTest]
    public IEnumerator BendsNeverSwapTheBoardRound()
    {
        var wrong = new System.Text.StringBuilder();
        foreach (float bend in new[] { -12f, 12f })
            foreach (float entry in new[] { 0f, 75f, -75f, 88f, -88f, 180f })
            {
                Tilt(0f);
                var points = new Vector3[9];
                points[0] = Base + Vector3.up * 0.5f;
                for (int i = 1; i < points.Length; i++) points[i] = points[i - 1] + Quaternion.Euler(0f, bend * (i - 1), 0f) * Vector3.forward * 1.4f;
                var rail = Rail(points);
                app.Rider.Respawn(points[0] + new Vector3(0f, 0.25f, 0.2f), Quaternion.Euler(0f, entry, 0f));
                app.Rider.Launch(Vector3.forward, 8f);
                bails = 0;
                float worst = 0f, ground = 0f;
                bool ground0 = false, grinding = false;
                Vector3 last = Vector3.zero;
                int entered = 0, steps = 0;
                for (float t = 0f; t < 2.6f && ground < 0.25f && bails == 0; t += Time.fixedDeltaTime)
                {
                    yield return new WaitForFixedUpdate();
                    var state = app.Rider.State;
                    Vector3 nose = app.Rider.Transform.forward;
                    if (state == RiderState.Grinding)
                    {
                        if (!grinding) { entered++; steps = 0; }
                        // The first steps turn into the grind; after that only the rail turns the board.
                        if (++steps > 12) worst = Mathf.Max(worst, Vector3.Angle(last, nose));
                    }
                    grinding = state == RiderState.Grinding;
                    last = nose;
                    if (entered > 0 && state == RiderState.Grounded) { ground0 = true; ground += Time.fixedDeltaTime; }
                }
                Vector3 course = app.Rider.Velocity;
                float with = Vector3.Dot(app.Rider.Transform.forward, course.normalized);
                bool first = Mathf.Abs(entry) < 90f;
                Debug.Log("GRIND bend " + bend + " entry " + entry + " entered " + entered + " sharpest " + worst.ToString("0.0") + " deg a step, out " + with.ToString("0.00") + " bails " + bails);
                string name = "bend " + bend + ", entry " + entry + ": ";
                if (entered != 1) wrong.AppendLine(name + "entered " + entered + " times");
                if (worst > 6f) wrong.AppendLine(name + "jerked " + worst);
                if (bails > 0) wrong.AppendLine(name + "bailed");
                else if (!ground0 || (first ? with < 0.8f : with > -0.8f)) wrong.AppendLine(name + "came off facing " + with);
                Object.Destroy(rail.gameObject);
                yield return null;
            }
        Assert.IsEmpty(wrong.ToString());
    }

    [UnityTest]
    public IEnumerator HoppingOffASlideKeepsTheNoseInFront()
    {
        var wrong = new System.Text.StringBuilder();
        foreach (float entry in new[] { 75f, -75f })
            foreach (float steer in new[] { -1f, 0f, 1f })
            {
                Vector3 at = Base + Vector3.up * 0.5f;
                var rail = Rail(at, at + Vector3.forward * 20f);
                app.Rider.Respawn(at + new Vector3(0f, 0.25f, 0.2f), Quaternion.Euler(0f, entry, 0f));
                app.Rider.Launch(Vector3.forward, 8f);
                bails = 0;
                Pad(Vector2.down);
                yield return new WaitForSeconds(0.3f);
                bool slid = app.Rider.State == RiderState.Grinding;
                Pad(Vector2.up, new Vector2(steer, 0f));
                yield return new WaitForSeconds(0.08f);
                Pad(Vector2.zero);
                Object.Destroy(rail.gameObject);
                yield return new WaitForSeconds(1.2f);
                float with = Vector3.Dot(app.Rider.Transform.forward, app.Rider.Velocity.normalized);
                Debug.Log("HOP entry " + entry + " steer " + steer + " slid " + slid + " out " + with.ToString("0.00") + " bails " + bails);
                if (!slid || bails > 0 || with < 0.8f) wrong.AppendLine("entry " + entry + ", steer " + steer + ": slid " + slid + ", bails " + bails + ", facing " + with);
            }
        Assert.IsEmpty(wrong.ToString());
    }

    [UnityTest]
    public IEnumerator GrindsCarryOnOverJoints()
    {
        Vector3 at = Base + Vector3.up * 0.5f;
        var a = Rail(at, at + Vector3.forward * 5f);
        // The second piece runs the other way and starts a little further on.
        var b = Rail(at + Vector3.forward * 10f, at + Vector3.forward * 5.2f);
        app.Rider.Respawn(at + new Vector3(0f, 0.2f, 0.3f), Quaternion.identity);
        app.Rider.Launch(Vector3.forward, 8f);
        float first = float.MaxValue, last = 0f;
        int left = 0;
        bool grinding = false;
        for (float t = 0f; t < 1.6f; t += Time.fixedDeltaTime)
        {
            yield return new WaitForFixedUpdate();
            bool now = app.Rider.State == RiderState.Grinding;
            if (now) { first = Mathf.Min(first, app.Rider.Transform.position.z); last = Mathf.Max(last, app.Rider.Transform.position.z); }
            if (grinding && !now) left++;
            grinding = now;
        }
        Debug.Log("JOINT from " + first + " to " + last + ", left " + left);
        Object.Destroy(a.gameObject);
        Object.Destroy(b.gameObject);
        Assert.AreEqual(1, left);
        Assert.Greater(last, 9.3f);
    }

    IEnumerator Jump(string what, System.Func<float, (Vector2 right, Vector2 left, float trigger)> play)
    {
        if (bails > 0)
        {
            // Every fall costs health, and the game pauses when it runs out: each one gets a new run.
            app.Director.ReturnToMenu();
            app.Director.StartRun(11);
            yield return null;
            yield return null;
        }
        Assert.AreEqual(1f, Time.timeScale, "the game is paused before: " + what);
        Tilt(0f);
        app.Rider.Respawn(Base + Vector3.up * 0.1f, Quaternion.identity);
        yield return new WaitForSeconds(0.2f);
        app.Rider.Launch(Vector3.forward, 7f);
        yield return Ollie();
        bails = landed = 0;
        lastTrick = "";
        for (float t = 0f; t < 1.1f; t += Time.deltaTime)
        {
            var (right, left, trigger) = play(t);
            Pad(right, left, trigger);
            yield return null;
        }
        Pad(Vector2.zero);
        Debug.Log("FALL " + what + " on " + GameSettings.LandingHelp + ": bails " + bails + " landed " + landed + " " + lastTrick);
        yield return new WaitForSeconds(0.2f);
    }

    [UnityTest]
    public IEnumerator BadLandingsFall()
    {
        var nothing = (Vector2.zero, Vector2.zero, 0f);
        yield return Jump("plain ollie", t => nothing);
        Assert.AreEqual(0, bails, "a plain ollie");
        yield return Jump("half spin, let go sideways", t => t < 0.2f ? (Vector2.zero, Vector2.right, 0f) : nothing);
        Assert.AreEqual(1, bails, "landing sideways");
        yield return Jump("half spin all the way round", t => t < 0.4f ? (Vector2.zero, Vector2.right, 0f) : nothing);
        Assert.AreEqual(0, bails, "a whole half spin");
        StringAssert.Contains("180", lastTrick);
        // Early enough lands with its name; from some moment on it cannot be caught any more.
        int caught = 0, missed = 0;
        for (float at = 0.05f; at < 0.5f; at += 0.04f)
        {
            float start = at;
            yield return Jump("flip at " + start.ToString("0.00"), t => t > start && t < start + 0.1f ? (Vector2.left, Vector2.zero, 0f) : nothing);
            if (bails > 0) missed++;
            else if (lastTrick.Contains("Shove-it")) caught++;
        }
        Assert.Greater(caught, 3, "flips started in time");
        Assert.Greater(missed, 0, "flips that cannot be caught");
        yield return Jump("grab never let go", t => (Vector2.zero, Vector2.zero, 1f));
        Assert.AreEqual(1, bails, "holding a grab");
        yield return Jump("grab let go in time", t => t < 0.25f ? (Vector2.zero, Vector2.zero, 1f) : nothing);
        Assert.AreEqual(0, bails, "a grab let go in time");
        GameSettings.LandingHelp = LandingHelp.Relaxed;
        yield return Jump("half spin, let go sideways", t => t < 0.2f ? (Vector2.zero, Vector2.right, 0f) : nothing);
        Assert.AreEqual(0, bails, "Relaxed forgives");
    }
}
