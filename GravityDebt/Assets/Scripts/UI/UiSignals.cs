using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GravityDebt.UI
{
    internal enum UiSound { Move, Confirm, Back, Purchase, Denied, Reveal, Pick, Achieved }

    /// <summary>Lets screens make a sound without knowing SynthAudio.</summary>
    internal static class UiSignals
    {
        public static event Action<UiSound> Raised;

        /// <summary>True while the game, not the player, moves the selection.</summary>
        public static bool Quiet;

        public static void Raise(UiSound sound) => Raised?.Invoke(sound);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Raised = null; Quiet = false; }
    }

    /// <summary>Menu keys shared by the screens, and which device the player touched last.</summary>
    internal static class UiInput
    {
        public static bool UsingGamepad { get; private set; }

        public static void Tick()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) UsingGamepad = false;
            else if (pad == null) UsingGamepad = false;
            else if (pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
                || pad.leftStick.ReadValue().sqrMagnitude > 0.25f || pad.rightStick.ReadValue().sqrMagnitude > 0.25f
                || pad.dpad.ReadValue().sqrMagnitude > 0.25f) UsingGamepad = true;
        }

        public static bool PausePressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
        }

        public static bool BackPressed()
        {
            Gamepad pad = Gamepad.current;
            return pad != null && pad.buttonEast.wasPressedThisFrame;
        }

        /// <summary>-1 or 1 on the frame a bumper, Q or E is pressed; otherwise 0.</summary>
        public static int TabStep()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((keyboard != null && keyboard.qKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame)) return -1;
            if ((keyboard != null && keyboard.eKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame)) return 1;
            return 0;
        }
    }
}
