using System.Collections;
using System.IO;
using GravityDebt.App;
using GravityDebt.Board;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Everything in the test park can be ridden on the plain base, and the tuning panel does what it says.</summary>
public sealed class TestParkTests
{
    GameApp app;
    Gamepad pad;
    string savePath;
    LandingHelp savedHelp;
    int bails;

    [UnitySetUp]
    public IEnumerator Open()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        pad = InputSystem.AddDevice<Gamepad>();
        savePath = Path.Combine(Application.temporaryCachePath, "park-save.json");
        File.Delete(savePath);
        GameApp.SavePathForTests = savePath;
        savedHelp = GameSettings.LandingHelp;
        GameSettings.LandingHelp = LandingHelp.Standard;
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        app = Object.FindAnyObjectByType<GameApp>();
        app.EnterPark();
        GameEvents.Bailed += OnBail;
        bails = 0;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Close()
    {
        GameEvents.Bailed -= OnBail;
        GameSettings.LandingHelp = savedHelp;
        InputSystem.RemoveDevice(pad);
        GameApp.SavePathForTests = null;
        File.Delete(savePath);
        yield return null;
    }

    void OnBail() => bails++;
    void Pad(Vector2 right) => InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = right });

    IEnumerator From(float x, float z, float speed, bool back = false)
    {
        app.Rider.Respawn(new Vector3(x, 0.05f, z), Quaternion.Euler(0f, back ? 180f : 0f, 0f));
        yield return new WaitForSeconds(0.15f);
        app.Rider.Launch(back ? Vector3.back : Vector3.forward, speed);
    }

    IEnumerator OllieAt(float z)
    {
        Pad(Vector2.down);
        while (app.Rider.Transform.position.z < z) yield return null;
        Pad(Vector2.up);
        yield return new WaitForSeconds(0.06f);
        Pad(Vector2.zero);
    }

    float grindTime, top, air;
    IEnumerator Watch(float seconds)
    {
        grindTime = top = air = 0f;
        float said = 0f;
        var path = new System.Text.StringBuilder();
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            if (app.Rider.State == RiderState.Grinding) grindTime += Time.deltaTime;
            if (app.Rider.State == RiderState.Airborne) air += Time.deltaTime;
            top = Mathf.Max(top, app.Rider.Transform.position.y);
            if (Time.time > said) { said = Time.time + 0.2f; path.Append(app.Rider.State.ToString()[0]).Append(app.Rider.Transform.position.ToString("0.0")).Append(app.Rider.Velocity.magnitude.ToString("0.0 ")); }
            yield return null;
        }
        Debug.Log("PARK top " + top + " air " + air + " grind " + grindTime + " bails " + bails + " speed " + app.Rider.Velocity.magnitude + " at " + app.Rider.Transform.position + " path " + path);
    }

    [UnityTest]
    public IEnumerator EveryPieceRidesOnThePlainBase()
    {
        Assert.AreEqual("Base", app.Rider.Base.Name);
        yield return From(-12f, -13f, 5.5f);
        yield return OllieAt(-8.9f);
        yield return Watch(1.6f);
        Assert.Greater(grindTime, 0.6f, "the flat bar");
        yield return From(-6.55f, -11f, 5.5f);
        yield return OllieAt(-7.4f);
        yield return Watch(1.4f);
        Assert.Greater(grindTime, 0.5f, "the ledge");
        yield return From(0f, -5f, 5f);
        yield return OllieAt(-2f);
        yield return Watch(1f);
        Assert.Greater(top, 0.35f, "onto the kerb");
        yield return From(7f, -12f, 5.5f);
        yield return OllieAt(0.2f);
        yield return Watch(1.4f);
        Assert.Greater(air, 0.6f, "down the stairs");
        yield return From(14f, -12f, 7f);
        yield return Watch(2f);
        Assert.Greater(top, 0.9f, "off the kicker");
        Assert.AreEqual(0, bails);
    }

    [UnityTest]
    public IEnumerator AQuarterPipeSendsYouBack()
    {
        yield return From(2f, 14f, 5f);
        yield return Watch(5.2f);
        Assert.AreEqual(0, bails);
        Assert.Greater(top, 0.8f);
        Assert.Less(app.Rider.Transform.position.z, 20f);
        Assert.Less(app.Rider.Velocity.z, -2f, "rolls back out");
        // Fast enough to leave the lip, and land on the pipe again.
        yield return From(2f, 14f, 8f);
        yield return Watch(4.5f);
        Assert.AreEqual(0, bails);
        Assert.Greater(top, TestPark.PipeHeight + 0.3f);
        Assert.Less(app.Rider.Velocity.z, -2f, "lands on the pipe and rolls back out");
    }

    [UnityTest]
    public IEnumerator ThePanelChangesTheRideAndTellsWhatChanged()
    {
        TuningPanel panel = app.Tuning;
        panel.Toggle();
        panel.Use(BasePhysics.Real());
        Assert.AreEqual("Base", panel.Copy().Trim(), "nothing changed yet");
        int pop = System.Array.FindIndex(TuningPanel.Knobs, k => k.Name == "PopSpeed");
        panel.Turn(pop, 3f);
        Assert.AreEqual(3f, app.Rider.Ride[StatId.PopSpeed]);
        StringAssert.Contains("PopSpeed: 2.34 -> 3", panel.Copy());
        yield return From(-3f, -15f, 5f);
        yield return OllieAt(-13f);
        yield return new WaitForSeconds(1.2f);
        Assert.Greater(app.Rider.LastJump.Height, 0.45f);
        Assert.That(app.Rider.LastJump.InputDelay, Is.InRange(0f, 0.1f));
        panel.Use(BasePhysics.Arcade());
        Assert.AreEqual(0.02f, Time.fixedDeltaTime, 1e-5f);
        Assert.AreEqual(4.6f, app.Rider.Ride[StatId.PopSpeed]);
        panel.Use(BasePhysics.Real());
        Assert.AreEqual(2.34f, app.Rider.Ride[StatId.PopSpeed]);
        app.LeavePark();
        yield return null;
        Assert.IsFalse(app.InPark);
        app.Director.StartRun(11);
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(RiderState.Grounded, app.Rider.State);
    }
}
