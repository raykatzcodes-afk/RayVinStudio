using System.Collections.Generic;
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
        public float Spin;      // -1 left .. 1 right
        public bool Push, Brake, Crouch, Loading, GrabLeft, GrabRight, Boost, Glide;
        public bool HasFlick;
        public Flick Flick;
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
            public bool Take()
            {
                bool on = latched || action.IsPressed();
                latched = false;
                return on;
            }
            public void Clear() { latched = false; }
        }

        readonly List<InputAction> actions = new List<InputAction>();
        readonly List<Hold> holds = new List<Hold>();
        readonly FlickRecognizer recognizer = new FlickRecognizer();

        InputAction stick, keys, flickStick, arrows, popKey, crouchKey;
        Hold push, brake, grabLeft, grabRight, spinLeft, spinRight, boost, glide;
        bool listening = true, hasFlick, keyLoading;
        Flick flick;
        float keyLoadedAt;
        Vector2 lastArrows, recentArrows;
        float recentArrowsAt = -1f;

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
            keys = Composite("SteerKeys", "w", "s", "a", "d");
            arrows = Composite("FlickKeys", "upArrow", "downArrow", "leftArrow", "rightArrow");
            popKey = Button("Pop", "<Keyboard>/space");
            crouchKey = Button("Crouch", "<Keyboard>/leftCtrl");
            push = HoldButton("Push", "<Gamepad>/buttonSouth", "<Keyboard>/w");
            brake = HoldButton("Brake", "<Gamepad>/buttonEast", "<Keyboard>/s");
            grabLeft = HoldButton("GrabLeft", "<Gamepad>/leftTrigger", "<Keyboard>/c");
            grabRight = HoldButton("GrabRight", "<Gamepad>/rightTrigger", "<Keyboard>/v");
            spinLeft = HoldButton("SpinLeft", "<Gamepad>/leftShoulder", "<Keyboard>/q");
            spinRight = HoldButton("SpinRight", "<Gamepad>/rightShoulder", "<Keyboard>/e");
            boost = HoldButton("Boost", "<Gamepad>/buttonWest", "<Keyboard>/leftShift");
            glide = HoldButton("Glide", "<Gamepad>/buttonNorth", "<Keyboard>/f");
        }

        void OnEnable() { foreach (InputAction a in actions) a.Enable(); }

        void OnDisable()
        {
            foreach (InputAction a in actions) a.Disable();
            Clear();
        }

        void OnDestroy() { foreach (InputAction a in actions) a.Dispose(); }

        void Update()
        {
            if (!listening) return;
            if (Time.timeScale <= 0f) { Clear(); return; }

            foreach (Hold h in holds) h.Sample();

            float now = Time.unscaledTime;
            if (recognizer.Feed(flickStick.ReadValue<Vector2>(), now, out Flick fromStick)) Store(fromStick);

            Vector2 arrow = arrows.ReadValue<Vector2>();
            bool newArrow = arrow != Vector2.zero && arrow != lastArrows;
            lastArrows = arrow;
            if (arrow != Vector2.zero) { recentArrows = arrow; recentArrowsAt = now; }

            if (popKey.WasPressedThisFrame()) { keyLoading = true; keyLoadedAt = now; }
            if (keyLoading && !popKey.IsPressed())
            {
                keyLoading = false;
                Vector2 pick = now - recentArrowsAt < 0.2f ? recentArrows : Vector2.zero;
                Store(FlickRecognizer.FromKeyboard(now - keyLoadedAt, pick));
            }
            else if (newArrow && !keyLoading)
            {
                // An arrow on its own flips the board in the air. Strength 0 marks it as not a pop.
                FlipType flip = FlickRecognizer.KeyboardFlip(arrow);
                if (flip != FlipType.None) Store(new Flick(0f, flip));
            }
        }

        void Store(Flick value) { flick = value; hasFlick = true; }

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
            c.Spin = (spinRight.Take() ? 1f : 0f) - (spinLeft.Take() ? 1f : 0f);
            c.Push = push.Take();
            c.Brake = brake.Take();
            c.GrabLeft = grabLeft.Take();
            c.GrabRight = grabRight.Take();
            c.Boost = boost.Take();
            c.Glide = glide.Take();
            c.Crouch = left.y < -0.35f || crouchKey.IsPressed();
            c.Loading = recognizer.Loaded || keyLoading;
            c.HasFlick = hasFlick;
            c.Flick = flick;
            hasFlick = false;
            return c;
        }

        public void Clear()
        {
            foreach (Hold h in holds) h.Clear();
            recognizer.Reset();
            hasFlick = keyLoading = false;
            lastArrows = Vector2.zero;
            recentArrowsAt = -1f;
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
