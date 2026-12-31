using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GravityDebt.App;
using GravityDebt.Core;
using GravityDebt.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// An automatic rider with a gamepad rides Old Town Heights on the plain Base: push, steer along the middle of the route, and
/// ollie at gaps. It is no better than a careful beginner, so what it finishes a player can finish.
/// </summary>
public sealed class OldTownRideTests
{
    const float Limit = 130f;       // district 2, see DepthRules
    GameApp app;
    Gamepad pad;
    string savePath;
    LandingHelp savedHelp;
    int bails;
    bool arrived;

    [UnitySetUp]
    public IEnumerator Open()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        pad = InputSystem.AddDevice<Gamepad>();
        savePath = Path.Combine(Application.temporaryCachePath, "old-town-save.json");
        File.Delete(savePath);
        GameApp.SavePathForTests = savePath;
        savedHelp = GameSettings.LandingHelp;
        GameSettings.LandingHelp = LandingHelp.Standard;
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        app = Object.FindAnyObjectByType<GameApp>();
        GameEvents.Bailed += OnBail;
        GameEvents.ExitReached += OnExit;
    }

    [UnityTearDown]
    public IEnumerator Close()
    {
        Time.captureDeltaTime = 0f;
        GameEvents.Bailed -= OnBail;
        GameEvents.ExitReached -= OnExit;
        GameSettings.LandingHelp = savedHelp;
        InputSystem.RemoveDevice(pad);
        GameApp.SavePathForTests = null;
        File.Delete(savePath);
        yield return null;
    }

    void OnBail() => bails++;
    void OnExit() => arrived = true;

    DistrictPlan Enter(int seed, bool enemies)
    {
        app.Director.StartRun(seed);
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(GameApp).GetMethod("BuildDistrict", hidden).Invoke(app, new object[] { seed, 2, BoardTier.Skateboard });
        if (!enemies) app.Hazards.Clear();
        Assert.AreEqual("Base", app.Rider.Base.Name);
        Assert.AreEqual("old-town-heights", app.Level.BiomeId);
        return ((DistrictGenerator)typeof(GameApp).GetField("generator", hidden).GetValue(app)).LastPlan;
    }

    /// <summary>The run's own clock would end the ride during the seconds spent stuck. The ride keeps its own time.</summary>
    void KeepClock()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        object Get(object from, string name) => from.GetType().GetField(name, any)?.GetValue(from) ?? from.GetType().GetProperty(name, any).GetValue(from);
        object state = Get(Get(app.Director, "logic"), "State");
        var field = state.GetType().GetField("TimeLeft", any);
        if (field != null) field.SetValue(state, 100f); else state.GetType().GetProperty("TimeLeft", any).SetValue(state, 100f);
    }

    struct Mark { public Vector3 At; public float Along; public bool Gap; public string Where; }

    /// <summary>The middle of the chosen way, a point every half metre. Route 0 is the street, 1 the roofs, 2 the canal.</summary>
    static List<Mark> Way(DistrictPlan plan, int route)
    {
        var way = new List<Mark>();
        void Add(Vector3 p, bool gap, string where)
        {
            float along = way.Count == 0 ? 0f : way[way.Count - 1].Along + Vector3.Distance(p, way[way.Count - 1].At);
            way.Add(new Mark { At = p, Along = along, Gap = gap, Where = where });
        }
        foreach (var m in plan.Modules)
        {
            string name = m.Index + " " + m.Kind;
            if (m.IsHub)
            {
                Vector3 a = m.Entry, b = m.ToDistrict(new Vector3(0f, 0f, m.HubHalf)), c = m.ExitPoint;
                for (int i = 0; i < 24; i++) Add(Vector3.Lerp(a, b, i / 24f), false, name);
                for (int i = 0; i < 24; i++) Add(Vector3.Lerp(b, c, i / 24f), false, name);
                continue;
            }
            Strip strip = m.HasOldTownBranches ? m.Strips[route] : m.Main;
            if (m.HasOldTownBranches) name += " branch";
            float from = m.Kind == ModuleKind.Spawn ? DistrictGenerator.SpawnZ : 0f;
            for (float z = from; z < m.Length; z += 0.5f)
            {
                bool gap = false;
                foreach (var g in strip.Gaps) gap |= z > g.Start && z < g.End;
                Add(m.ToDistrict(new Vector3(strip.Centre.At(z), strip.ProfileAt(z), z)), gap, name + " z" + z.ToString("0"));
            }
        }
        return way;
    }

    IEnumerator Ride(int seed, int route, string name)
    {
        var way = Way(Enter(seed, false), route);
        Time.captureDeltaTime = 1f / 60f;       // the same ride every time, as fast as the PC can work it out
        yield return new WaitForSeconds(0.5f);
        arrived = false;
        bails = 0;
        Camera.main.enabled = false;            // nothing to look at, and it rides faster
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        int at = 0, best = 0, wasBails = 0, blocks = 0;
        float time = 0f, bestTime = 0f, top = 0f, crouched = 0f, off = 0f;
        int offRoute = 0, frames = 0;
        var trouble = new List<string>();
        float total = 0f;
        int turns = 0;
        while (!arrived && app.Director.Phase == RunPhase.Riding && ++turns < 15000 && total < 200f && bails < 12 && best < way.Count - 4)
        {
            total += Time.deltaTime;
            KeepClock();
            // Stuck: note it, and carry on a little further along at riding speed, to learn about the rest of the way.
            if (time - bestTime > 6f)
            {
                blocks++;
                trouble.Add("BLOCKED at " + way[best].Where);
                float past = way[best].Along + 6f;
                while (best < way.Count - 3 && way[best].Along < past) best++;
                at = best;
                Vector3 on = Vector3.ProjectOnPlane(way[best + 2].At - way[best].At, Vector3.up).normalized;
                app.Rider.Respawn(way[best].At + Vector3.up * 0.3f, Quaternion.LookRotation(on));
                app.Rider.Launch(on, 5.5f);
                time -= 6f;
                bestTime = time;
            }
            Vector3 p = app.Rider.Transform.position, v = app.Rider.Velocity;
            float speed = new Vector2(v.x, v.z).magnitude;
            top = Mathf.Max(top, speed);
            if (bails != wasBails)
            {
                trouble.Add("fell at " + way[at].Where + " doing " + speed.ToString("0.0"));
                wasBails = bails;
                best = 0;       // back at a checkpoint: catch up before anything counts as stuck
                bestTime = time;
            }
            // Search a little either way, and everywhere after a fall put us back at a checkpoint.
            int low = Mathf.Max(0, at - 10), high = Mathf.Min(way.Count - 1, at + 16);
            if ((way[at].At - p).sqrMagnitude > 100f) { low = 0; high = way.Count - 1; }
            float near = float.MaxValue;
            for (int i = low; i <= high; i++) { float d = (way[i].At - p).sqrMagnitude; if (d < near) { near = d; at = i; } }
            off = Mathf.Sqrt(near);
            frames++;
            if (off > 2.2f) offRoute++;
            if (at > best) { best = at; bestTime = time; }

            int ahead = at;
            while (ahead < way.Count - 1 && way[ahead].Along < way[at].Along + 2.5f + speed * 0.35f) ahead++;
            Vector3 aim = Vector3.ProjectOnPlane(way[ahead].At - p, Vector3.up), facing = speed > 0.5f ? new Vector3(v.x, 0f, v.z) : Vector3.ProjectOnPlane(app.Rider.Transform.forward, Vector3.up);
            float turn = Vector3.SignedAngle(facing, aim, Vector3.up);
            bool ground = app.Rider.State == RiderState.Grounded;
            var state = new GamepadState { leftStick = new Vector2(ground ? Mathf.Clamp(turn / 18f, -1f, 1f) : 0f, 0f) };

            // Ollie: crouch on the way in, flick just before the edge.
            float edge = float.MaxValue;
            for (int i = at; i < Mathf.Min(way.Count, at + 14); i++) if (way[i].Gap) { edge = way[i].Along - way[at].Along; break; }
            if (ground && edge < 0.35f + speed * 0.1f && crouched > 0.12f) { state.rightStick = Vector2.up; crouched = 0f; }
            else if (ground && edge < 5f) { state.rightStick = Vector2.down; crouched += Time.deltaTime; }
            else { crouched = 0f; if (ground) state = state.WithButton(GamepadButton.South); }
            InputSystem.QueueStateEvent(pad, state);
            yield return null;
            time += Time.deltaTime;
        }
        float length = way[way.Count - 1].Along;
        string said = "ROUTE " + name + " seed " + seed + ": " + (arrived ? blocks > 0 ? "only by skipping " + blocks + " blocks" : "FINISHED" : "NOT finished, got to " + way[best].Where) + " in " + time.ToString("0.0") + " s of " + Limit
            + ", " + way[at].Along.ToString("0") + "/" + length.ToString("0") + " m, falls " + bails + ", top " + top.ToString("0.0") + " m/s, off the line " + (100f * offRoute / Mathf.Max(1, frames)).ToString("0")
            + "%, now at " + app.Rider.Transform.position + " wanted " + way[at].At + " " + app.Rider.State + " " + app.Director.Phase + (trouble.Count > 0 ? " | " + string.Join("; ", trouble) : "");
        File.AppendAllText("../routes.txt", said + "\n");
        Debug.Log(said);
        Assert.IsTrue(arrived, said);
        Assert.AreEqual(0, blocks, said);
        Assert.Less(time, Limit, said);
    }

    IEnumerator Meet(bool grinds)
    {
        app.EnterPark();
        var holder = new GameObject("Collector");
        var collector = new GravityDebt.Hazards.OldTownCollector(holder.transform, app.Rider, new Vector3(-12f, 0f, -36f));
        Transform body = holder.transform.GetChild(0);
        int warnings = 0, rides = 0, grindsDone = 0;
        bool warned = false, wasGrinding = false;
        float time = 0f, closest = float.MaxValue, defeatedAt = -1f;
        for (; time < 70f && !collector.Defeated; time += Time.fixedDeltaTime)
        {
            if (grinds)
            {
                Vector3 p = app.Rider.Transform.position;
                if (rides == 0 || p.z > 3f || app.Rider.State == RiderState.Bailed || app.Rider.Velocity.magnitude < 1f && p.z > -14f)
                {
                    rides++;
                    app.Rider.Respawn(new Vector3(-12f, 0.05f, -16f), Quaternion.identity);
                    app.Rider.Launch(Vector3.forward, 5.5f);
                }
                InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = p.z < -12f ? Vector2.zero : p.z < -8.9f ? Vector2.down : p.z < -8.3f ? Vector2.up : Vector2.zero });
            }
            bool grinding = app.Rider.State == RiderState.Grinding;
            if (grinding && !wasGrinding) grindsDone++;
            wasGrinding = grinding;
            yield return new WaitForFixedUpdate();
            collector.Step(Time.fixedDeltaTime);
            closest = Mathf.Min(closest, Vector3.Distance(body.position, app.Rider.Transform.position + Vector3.up));
            if (collector.Warning && !warned) warnings++;
            warned = collector.Warning;
            if (!grinds && bails > 0) break;
        }
        if (collector.Defeated) defeatedAt = time;
        string said = "COLLECTOR " + (grinds ? "against a grinder" : "against someone standing still") + ": defeated at " + defeatedAt.ToString("0.0") + " s, grinds " + grindsDone + ", warnings " + warnings
            + ", falls " + bails + ", closest " + closest.ToString("0.0") + " m, time " + time.ToString("0.0");
        Debug.Log(said);
        if (grinds) { Assert.IsTrue(collector.Defeated, said); Assert.GreaterOrEqual(grindsDone, 3, said); }
        else { Assert.AreEqual(1, warnings, said); Assert.AreEqual(1, bails, said); }
    }

    [UnityTest] public IEnumerator CollectorIsBeatenByThreeGrinds() => Meet(true);
    [UnityTest] public IEnumerator CollectorWarnsThenHitsWhoeverStandsStill() => Meet(false);
    [UnityTest, Timeout(400000)] public IEnumerator StreetCanBeFinished([Values(11, 23, 42)] int seed) => Ride(seed, 0, "street");
    [UnityTest, Timeout(400000)] public IEnumerator RoofsCanBeFinished([Values(11, 23, 42)] int seed) => Ride(seed, 1, "roof");
    [UnityTest, Timeout(400000)] public IEnumerator CanalCanBeFinished([Values(11, 23, 42)] int seed) => Ride(seed, 2, "canal");
}
