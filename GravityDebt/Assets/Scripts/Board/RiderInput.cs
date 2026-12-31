using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GravityDebt.Board
{
    /// <summary>What the player wants during one physics step.</summary>
    public struct RiderCommand
    {
        public float Steer;     // -1 left .. 1 right
        public float Lean;      // -1 back .. 1 forward
        public float Pitch;     // like Lean, but stick only: W doubles as push and must not tip the board
        public int Manual;      // -1 manual, 1 nose manual
        public bool PushRight, PushLeft, Brake, Crouch, Loading, GrabLeft, GrabRight, Boost, BoostPressed, Glide, Reset;
        public bool HasFlick;
        public Flick Flick;
        /// <summary>Corrects the flip of an earlier flick that physics has already acted on.</summary>
        public bool HasRefinement;
        public FlipType Refinement;

        public bool Push => PushRight || PushLeft;
        public bool WantsPop => HasFlick && Flick.IsPop;
    }

    /// <summary>Reads devices every frame and keeps short presses until physics asks for them.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class RiderInput : MonoBehaviour
    {
        /// <summary>A button that stays "held" until consumed at least once after a press.</summary>
        sealed class Hold
        {
            readonly InputAction action;
            bool latched;
            public Hold(InputAction action) { this.action = action; }
            public void Sample() { if (action.WasPressedThisFrame()) latched = true; }
            public bool Take() => Take(out _);
            public bool Take(out bool pressed)
            {
                pressed = latched;
                bool on = latched || action.IsPressed();
                latched = false;
                return on;
            }
            public void Clear() { latched = false; }
        }

        readonly List<InputAction> actions = new List<InputAction>();
        readonly List<Hold> holds = new List<Hold>();
        readonly FlickRecognizer recognizer = new FlickRecognizer();
        readonly KeyboardFlicks keyFlicks = new KeyboardFlicks();

        InputAction stick, keys, flickStick, arrows, popKey, crouchKey, nollieKey, scoopKey;
        Hold pushRight, pushLeft, brake, grabLeft, grabRight, boost, glide, reset;
        float lastFed;
        bool listening = true, hasFlick, hasRefinement;
        Flick flick;
        FlipType refinement;

        /// <summary>When the stick made the latest flick, on the Time.realtimeSinceStartup clock.</summary>
        public float FlickAt { get; private set; }

        /// <summary>In the air a flick needs no load. Set by the rider after every step.</summary>
        public bool Airborne { get; set; }

        /// <summary>While false every command is empty, and nothing pressed meanwhile is remembered.</summary>
        public bool Listening
        {
            get => listening;
            set { if (listening != value) { listening = value; Clear(); } }
        }

        void Awake()
        {
            stick = Vector("Steer", "<Gamepad>/leftStick");
            flickStick = Vector("Flick", "<Gamepad>/rightStick");
            // Every report of the stick counts, not only the last one before a frame: a flick can be over in two frames.
            flickStick.performed += OnFlickStick;
            flickStick.canceled += OnFlickStick;
            keys = Composite("SteerKeys", "w", "s", "a", "d");
            arrows = Composite("FlickKeys", "upArrow", "downArrow", "leftArrow", "rightArrow");
            popKey = Button("Pop", "<Keyboard>/space");
            crouchKey = Button("Crouch", "<Keyboard>/leftCtrl");
            nollieKey = Button("Nollie", "<Keyboard>/q");
            scoopKey = Button("Scoop", "<Keyboard>/e");
            pushRight = HoldButton("PushRight", "<Gamepad>/buttonSouth", "<Keyboard>/w");
            pushLeft = HoldButton("PushLeft", "<Gamepad>/buttonWest");
            brake = HoldButton("Brake", "<Gamepad>/buttonEast", "<Keyboard>/s");
            grabLeft = HoldButton("GrabLeft", "<Gamepad>/leftTrigger", "<Keyboard>/c");
            grabRight = HoldButton("GrabRight", "<Gamepad>/rightTrigger", "<Keyboard>/v");
            boost = HoldButton("Boost", "<Gamepad>/rightShoulder", "<Keyboard>/leftShift");
            glide = HoldButton("Glide", "<Gamepad>/leftShoulder", "<Keyboard>/f");
            reset = HoldButton("Reset", "<Gamepad>/buttonNorth", "<Keyboard>/r");
        }

        void OnEnable()
        {
            foreach (InputAction a in actions) a.Enable();
            EarlyInput.Read += Sample;
        }

        void OnDisable()
        {
            EarlyInput.Read -= Sample;
            foreach (InputAction a in actions) a.Disable();
            Clear();
        }

        void OnDestroy() { foreach (InputAction a in actions) a.Dispose(); }

        void OnFlickStick(InputAction.CallbackContext context)
        {
            if (!listening || Time.timeScale <= 0f) return;
            FeedStick(context.ReadValue<Vector2>(), (float)context.time);
        }

        void FeedStick(Vector2 value, float at)
        {
            recognizer.Sensitivity = GameSettings.FlickSensitivity;
            recognizer.Goofy = GameSettings.Goofy;
            lastFed = at;
            if (recognizer.Feed(value, at, Airborne, out Flick made)) Store(made);
        }

        /// <summary>Runs right after the devices are read, before the frame's physics steps.</summary>
        void Sample()
        {
            if (!listening) return;
            if (Time.timeScale <= 0f) { Clear(); return; }

            foreach (Hold h in holds) h.Sample();

            float now = Time.realtimeSinceStartup;      // the clock that device reports are stamped with
            FeedStick(flickStick.ReadValue<Vector2>(), now);

            Vector2 arrow = arrows.ReadValue<Vector2>();
            int x = arrow.x > 0.3f ? 1 : arrow.x < -0.3f ? -1 : 0, y = arrow.y > 0.3f ? 1 : arrow.y < -0.3f ? -1 : 0;
            if (GameSettings.Goofy) x = -x;
            // A tap of Space between two frames still counts as a pop.
            lastFed = now;
            bool space = popKey.IsPressed() || popKey.WasPressedThisFrame();
            if (keyFlicks.Feed(x, y, space, nollieKey.IsPressed(), scoopKey.IsPressed(), Airborne, now, out Flick made)) Store(made);
        }

        void Store(Flick value)
        {
            if (!value.Refines)
            {
                flick = value;
                FlickAt = lastFed;
                hasFlick = true;
                hasRefinement = false;
            }
            else if (hasFlick) flick = new Flick(flick.Strength, value.Flip, flick.Nollie, false, flick.Accuracy);    // not acted on yet
            else
            {
                refinement = value.Flip;
                hasRefinement = true;
            }
        }

        /// <summary>Call once per physics step.</summary>
        public RiderCommand Consume()
        {
            var c = new RiderCommand();
            if (!listening || !isActiveAndEnabled) return c;
            Vector2 left = stick.ReadValue<Vector2>();
            Vector2 wasd = keys.ReadValue<Vector2>();
            c.Steer = Mathf.Clamp(left.x + wasd.x, -1f, 1f);
            c.Lean = Mathf.Clamp(left.y + wasd.y, -1f, 1f);
            c.Pitch = Mathf.Clamp(left.y, -1f, 1f);
            c.Manual = recognizer.Manual != 0 ? recognizer.Manual : keyFlicks.Manual;
            c.PushRight = pushRight.Take();
            c.PushLeft = pushLeft.Take();
            reset.Take(out c.Reset);
            c.Brake = brake.Take();
            c.GrabLeft = grabLeft.Take();
            c.GrabRight = grabRight.Take();
            c.Boost = boost.Take(out c.BoostPressed);
            c.Glide = glide.Take();
            c.Crouch = left.y < -0.35f || crouchKey.IsPressed();
            c.Loading = recognizer.Loaded || keyFlicks.Loaded;
            c.HasFlick = hasFlick;
            c.Flick = flick;
            c.HasRefinement = hasRefinement;
            c.Refinement = refinement;
            hasFlick = hasRefinement = false;
            return c;
        }

        public void Clear()
        {
            foreach (Hold h in holds) h.Clear();
            recognizer.Reset();
            keyFlicks.Reset();
            hasFlick = hasRefinement = false;
        }

        InputAction Button(string id, params string[] paths)
        {
            var a = new InputAction(id, InputActionType.Button);
            foreach (string path in paths) a.AddBinding(path);
            actions.Add(a);
            return a;
        }

        Hold HoldButton(string id, params string[] paths)
        {
            var h = new Hold(Button(id, paths));
            holds.Add(h);
            return h;
        }

        InputAction Vector(string id, string path)
        {
            var a = new InputAction(id, InputActionType.Value, expectedControlType: "Vector2");
            a.AddBinding(path);
            actions.Add(a);
            return a;
        }

        InputAction Composite(string id, string up, string down, string left, string right)
        {
            var a = new InputAction(id, InputActionType.Value, expectedControlType: "Vector2");
            a.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/" + up)
                .With("Down", "<Keyboard>/" + down)
                .With("Left", "<Keyboard>/" + left)
                .With("Right", "<Keyboard>/" + right);
            actions.Add(a);
            return a;
        }
    }
}
