using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace GravityDebt.Board
{
    /// <summary>
    /// Reads the devices at the start of each frame. By default Unity reads them after that frame's physics, so everything a
    /// player does would wait one more frame before the board can answer.
    /// </summary>
    public static class EarlyInput
    {
        /// <summary>The devices were just read; physics has not run yet.</summary>
        public static event Action Read;

        struct ReadDevices { }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            Read = null;
            InputSystem.pollingFrequency = 250f;
            InputSettings.UpdateMode before = InputSystem.settings.updateMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;

            PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(EarlyUpdate)) continue;
                PlayerLoopSystem[] old = loop.subSystemList[i].subSystemList;
                old = Array.FindAll(old, s => s.type != typeof(ReadDevices));
                Array.Resize(ref old, old.Length + 1);
                old[old.Length - 1] = new PlayerLoopSystem { type = typeof(ReadDevices), updateDelegate = Step };
                loop.subSystemList[i].subSystemList = old;
            }
            PlayerLoop.SetPlayerLoop(loop);

            void Restore()
            {
                Application.quitting -= Restore;
                Read = null;
                InputSystem.settings.updateMode = before;
            }
            Application.quitting += Restore;
        }

        static void Step()
        {
            if (!Application.isPlaying) return;
            if (InputSystem.settings.updateMode == InputSettings.UpdateMode.ProcessEventsManually) InputSystem.Update();
            Read?.Invoke();
        }
    }
}
