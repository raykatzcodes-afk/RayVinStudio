using System.Collections;
using System.IO;
using GravityDebt.App;
using GravityDebt.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Runs the real game. Unity fails these by itself if anything logs an error or exception.</summary>
public sealed class GameSmokeTests
{
    GameApp app;
    Keyboard keyboard;
    string savePath;

    [UnitySetUp]
    public IEnumerator Open()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard = InputSystem.AddDevice<Keyboard>();
        savePath = Path.Combine(Application.temporaryCachePath, "smoke-test-save.json");
        File.Delete(savePath);
        GameApp.SavePathForTests = savePath;
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        app = Object.FindAnyObjectByType<GameApp>();
        Assert.IsNotNull(app);
    }

    [UnityTearDown]
    public IEnumerator Close()
    {
        InputSystem.RemoveDevice(keyboard);
        GameApp.SavePathForTests = null;
        File.Delete(savePath);
        Time.timeScale = 1f;
        yield return null;
    }

    [UnityTest]
    public IEnumerator RiderSettlesOnTheGround()
    {
        app.Director.StartRun(11);
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual(RunPhase.Riding, app.Director.Phase);
        Assert.AreEqual(RiderState.Grounded, app.Rider.State);
        Assert.Less(Vector3.Distance(app.Rider.Transform.position, app.Level.SpawnPosition), 4f);
    }

    [UnityTest]
    public IEnumerator PushingMovesForward()
    {
        app.Director.StartRun(11);
        yield return new WaitForSeconds(1f);
        InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.W));
        yield return null;
        yield return null;
        Assert.IsTrue(keyboard.wKey.isPressed, "The test's key press never reached the game");
        float best = 0f;
        for (float t = 0f; t < 2f; t += Time.deltaTime)
        {
            best = Mathf.Max(best, Vector3.Dot(app.Rider.Velocity, app.Level.SpawnRotation * Vector3.forward));
            yield return null;
        }
        Assert.Greater(best, 3f);
    }

    [UnityTest]
    public IEnumerator WholeRunReachesVictoryWithEveryBoard()
    {
        app.Director.StartRun(23);
        for (int depth = 1; depth <= 8; depth++)
        {
            Assert.AreEqual(depth, app.Director.Depth);
            yield return new WaitForSeconds(0.4f);
            int guard = 0;
            while (app.Director.Score < app.Director.ScoreGoal && guard++ < 500)
                GameEvents.RaiseTrickLanded(new TrickResult("Test " + guard, 5000, 1f));
            GameEvents.RaiseExitReached();
            yield return null;
            if (depth == 8) break;
            Assert.AreEqual(RunPhase.ChoosingUpgrade, app.Director.Phase);
            int pick = 0;
            for (int i = 0; i < app.Director.Offers.Count; i++) if (app.Director.Offers[i].IsTierUp) pick = i;
            app.Director.ChooseUpgrade(pick);
            Assert.AreEqual(app.Director.Stats.Tier, app.Rider.Stats.Tier);
        }
        Assert.AreEqual(RunPhase.Victory, app.Director.Phase);
        Assert.AreEqual(BoardTier.Glider, app.Rider.Stats.Tier);
    }
}
