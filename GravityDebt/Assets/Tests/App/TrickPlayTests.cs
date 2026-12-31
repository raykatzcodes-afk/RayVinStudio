using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GravityDebt.App;
using GravityDebt.Board;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>A virtual gamepad does every trick in the real game, on a flat floor high above the district.</summary>
public sealed class TrickPlayTests
{
    const int Repeats = 3;
    static readonly Vector3 Floor = new Vector3(0f, 500f, 0f);

    GameApp app;
    Gamepad pad;
    GameObject floor;
    string savePath;
    int bails;
    readonly List<string> landed = new List<string>();

    [UnitySetUp]
    public IEnumerator Open()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        pad = InputSystem.AddDevice<Gamepad>();
        savePath = Path.Combine(Application.temporaryCachePath, "trick-test-save.json");
        File.Delete(savePath);
        GameApp.SavePathForTests = savePath;
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        app = Object.FindAnyObjectByType<GameApp>();
        app.Director.StartRun(11);
        floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = Floor + Vector3.down * 0.5f;
        floor.transform.localScale = new Vector3(400f, 1f, 400f);
        GameEvents.TrickLanded += OnLanded;
        GameEvents.Bailed += OnBail;
        landed.Clear();
        bails = 0;
    }

    [UnityTearDown]
    public IEnumerator Close()
    {
        GameEvents.TrickLanded -= OnLanded;
        GameEvents.Bailed -= OnBail;
        InputSystem.RemoveDevice(pad);
        Object.Destroy(floor);
        GameApp.SavePathForTests = null;
        File.Delete(savePath);
        Time.timeScale = 1f;
        yield return null;
    }

    void OnLanded(TrickResult trick) => landed.Add(trick.Name);
    void OnBail() => bails++;

    void Stick(Vector2 right) => InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = right });

    static Vector2 LoadPoint(LoadSide side) =>
        side == LoadSide.Left ? new Vector2(-0.71f, -0.71f) : side == LoadSide.Right ? new Vector2(0.71f, -0.71f) : Vector2.down;

    static Vector2 EndPoint(FlickEnd end)
    {
        switch (end)
        {
            case FlickEnd.AheadLeft: return new Vector2(-0.71f, 0.71f);
            case FlickEnd.AheadRight: return new Vector2(0.71f, 0.71f);
            case FlickEnd.Left: return Vector2.left;
            case FlickEnd.Right: return Vector2.right;
            default: return Vector2.up;
        }
    }

    IEnumerator Flick(Vector2 load, Vector2 end, float seconds)
    {
        Stick(load);
        yield return new WaitForSeconds(0.15f);
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            Stick(Vector2.Lerp(load, end, t / seconds));
            yield return null;
        }
        Stick(end);
        yield return new WaitForSeconds(0.08f);
        Stick(Vector2.zero);
    }

    IEnumerator EveryTrick(float flickSeconds)
    {
        var wrong = new StringBuilder();
        foreach (var gesture in TrickGuide.Gestures)
        {
            string name = TrickNamer.FlipName(gesture.Flip);
            for (int i = 0; i < Repeats; i++)
            {
                app.Rider.Respawn(Floor + Vector3.up * 0.1f, Quaternion.identity);
                yield return new WaitForSeconds(0.3f);
                landed.Clear();
                bails = 0;
                yield return Flick(LoadPoint(gesture.Load), EndPoint(gesture.End), flickSeconds);
                for (float t = 0f; t < 1.6f && landed.Count == 0 && bails == 0; t += Time.deltaTime) yield return null;
                if (bails > 0) wrong.AppendLine(name + ": bailed");
                else if (landed.Count == 0) wrong.AppendLine(name + ": nothing landed, state " + app.Rider.State);
                else if (landed[0] != name) wrong.AppendLine(name + ": got " + landed[0]);
            }
        }
        Assert.IsEmpty(wrong.ToString());
    }

    [UnityTest]
    public IEnumerator EveryTrickLandsWithAFastFlick() => EveryTrick(0.05f);

    [UnityTest]
    public IEnumerator EveryTrickLandsWithASlowFlick() => EveryTrick(0.2f);
}
