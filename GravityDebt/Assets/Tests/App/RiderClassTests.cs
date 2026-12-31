using System.Collections;
using System.IO;
using System.Linq;
using GravityDebt.App;
using GravityDebt.Core;
using GravityDebt.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>The BMX and the Moonboard in the real game, picked with the menu button like a player would.</summary>
public sealed class RiderClassTests
{
    static readonly Vector3 Base = new Vector3(0f, 500f, 0f);

    GameApp app;
    Gamepad pad;
    GameObject floor;
    string savePath;
    LandingHelp savedHelp;
    TrickResult last;
    int landed, bails;

    [UnitySetUp]
    public IEnumerator Open()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        pad = InputSystem.AddDevice<Gamepad>();
        savePath = Path.Combine(Application.temporaryCachePath, "rider-class-save.json");
        File.Delete(savePath);
        GameApp.SavePathForTests = savePath;
        savedHelp = GameSettings.LandingHelp;
        GameSettings.LandingHelp = LandingHelp.Standard;
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        app = Object.FindAnyObjectByType<GameApp>();
        floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = Base + Vector3.down * 0.5f;
        floor.transform.localScale = new Vector3(400f, 1f, 400f);
        GameEvents.TrickLanded += OnLanded;
        GameEvents.Bailed += OnBail;
        landed = bails = 0;
    }

    [UnityTearDown]
    public IEnumerator Close()
    {
        GameEvents.TrickLanded -= OnLanded;
        GameEvents.Bailed -= OnBail;
        GameSettings.LandingHelp = savedHelp;
        InputSystem.RemoveDevice(pad);
        Object.Destroy(floor);
        GameApp.SavePathForTests = null;
        File.Delete(savePath);
        yield return null;
    }

    void OnLanded(TrickResult t) { last = t; landed++; }
    void OnBail() => bails++;
    void Stick(Vector2 right) => InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = right });

    IEnumerator Flick(Vector2 load, Vector2 end)
    {
        Stick(load);
        yield return new WaitForSeconds(0.2f);
        Stick(end);
        yield return new WaitForSeconds(0.08f);
        Stick(Vector2.zero);
    }

    IEnumerator Pick(RiderClass rider)
    {
        Button button = Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).First(b => b.name == "RiderClass");
        for (int i = 0; i < (int)rider; i++) button.onClick.Invoke();
        app.Director.StartRun(11);
        yield return null;
        Assert.AreEqual(rider, app.Rider.Stats.Class);
        Assert.AreEqual("bellwater-commons", app.Level.BiomeId);
    }

    IEnumerator Rides(RiderClass rider, string flip, string grind)
    {
        yield return Pick(rider);
        app.Rider.Respawn(Base + Vector3.up * 0.1f, Quaternion.identity);
        yield return new WaitForSeconds(0.6f);
        app.Rider.Launch(Vector3.forward, 7f);
        yield return new WaitForSeconds(0.2f);
        float from = app.Rider.Transform.position.y, top = 0f;
        yield return Flick(Vector2.down, new Vector2(-0.71f, 0.71f));
        for (float t = 0f; t < 1.6f && landed + bails == 0; t += Time.deltaTime)
        {
            top = Mathf.Max(top, app.Rider.Transform.position.y - from);
            yield return null;
        }
        Debug.Log("CLASS " + rider + " ride height " + (from - Base.y) + " pop " + top + " landed " + last.Name + " shown " + last.Shown + " bails " + bails);
        Assert.AreEqual(0, bails);
        Assert.AreEqual(1, landed);
        Assert.IsTrue(last.Name == "Kickflip" || last.Name == "Heelflip", "scoring needs the skate name, got " + last.Name);
        Assert.AreEqual(last.Name == "Kickflip" ? flip : flip == "Tailwhip" ? "Opposite Tailwhip" : "Reverse Moon Flip", last.Shown);
        Assert.Greater(top, 0.3f);

        // As high as a street rail, or that much above where the Moonboard floats.
        float rail = 0.3f + from - Base.y;
        var holder = new GameObject("Rail");
        holder.SetActive(false);
        holder.AddComponent<GrindRail>().Points = new[] { Base + new Vector3(0f, rail, 0f), Base + new Vector3(0f, rail, 14f) };
        holder.SetActive(true);
        landed = 0;
        app.Rider.Respawn(Base + new Vector3(0f, 0.1f, -4.5f), Quaternion.identity);
        yield return new WaitForSeconds(0.6f);
        app.Rider.Launch(Vector3.forward, 8f);
        yield return Flick(Vector2.down, Vector2.up);
        float ground = 0f;
        for (float t = 0f; t < 4f && landed + bails == 0; t += Time.deltaTime)
        {
            if (app.Rider.State == RiderState.Grinding) ground += Time.deltaTime;
            yield return null;
        }
        Object.Destroy(holder);
        Debug.Log("CLASS " + rider + " ground for " + ground + " landed " + last.Name + " shown " + last.Shown + " bails " + bails);
        Assert.Greater(ground, 0.5f, "never got onto the rail");
        StringAssert.Contains(grind, last.Shown);
        StringAssert.Contains("50-50", last.Name);
    }

    [UnityTest]
    public IEnumerator BmxDoesItsTricks() => Rides(RiderClass.BMX, "Tailwhip", "Double Peg Grind");

    [UnityTest]
    public IEnumerator MoonboardDoesItsTricks() => Rides(RiderClass.Moonboard, "Moon Flip", "Twin Rail Glide");
}
