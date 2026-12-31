using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GravityDebt.Board;
using GravityDebt.Core;
using GravityDebt.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GravityDebt.App
{
    /// <summary>
    /// Development builds only. Sliders for the base numbers that take effect at once, a switch between Base and Arcade, and what
    /// the last jump measured. Mouse only, so the sticks keep riding the board.
    /// </summary>
    public sealed class TuningPanel : MonoBehaviour
    {
        /// <summary>One number of the base.</summary>
        public sealed class Knob
        {
            public string Name;
            public float Least, Most;
            public Func<BasePhysics, float> Get;
            public Action<BasePhysics, float> Set;
        }

        static Knob Stat(string name, StatId id, float least, float most) =>
            new Knob { Name = name, Least = least, Most = most, Get = b => b.Stats[id], Set = (b, v) => b.Stats[id] = v };

        static Knob Of(string name, float least, float most, Func<BasePhysics, float> get, Action<BasePhysics, float> set) =>
            new Knob { Name = name, Least = least, Most = most, Get = get, Set = set };

        public static readonly Knob[] Knobs =
        {
            Stat("PopSpeed", StatId.PopSpeed, 1f, 8f),
            Of("PopTime", 0f, 0.2f, b => b.Tuning.PopTime, (b, v) => b.Tuning.PopTime = v),
            Of("GravityScale", 0.2f, 2.5f, b => b.Tuning.GravityScale, (b, v) => b.Tuning.GravityScale = v),
            Of("FallGravity", 0.5f, 2.5f, b => b.Tuning.FallGravity, (b, v) => b.Tuning.FallGravity = v),
            Of("FlipTime", 0.4f, 1.5f, b => b.Tuning.FlipTime, (b, v) => b.Tuning.FlipTime = v),
            Stat("SpinSpeed", StatId.SpinSpeed, 120f, 900f),
            Stat("TopSpeed", StatId.TopSpeed, 3f, 20f),
            Stat("PushAcceleration", StatId.PushAcceleration, 1f, 12f),
            Of("RollingDrag", 0f, 1f, b => b.Tuning.RollingDrag, (b, v) => b.Tuning.RollingDrag = v),
            Of("BrakeDeceleration", 1f, 15f, b => b.Tuning.BrakeDeceleration, (b, v) => b.Tuning.BrakeDeceleration = v),
            Stat("TurnRate", StatId.TurnRate, 40f, 300f),
            Of("TurnG", 0f, 16f, b => b.Tuning.TurnG, (b, v) => b.Tuning.TurnG = v),
            Of("LeanTime", 0f, 0.2f, b => b.Tuning.LeanTime, (b, v) => b.Tuning.LeanTime = v),
            Stat("Grip", StatId.Grip, 1f, 30f),
            Of("PumpTravel", 0f, 2f, b => b.Tuning.PumpTravel, (b, v) => b.Tuning.PumpTravel = v),
            Of("SettleTime", 0f, 0.6f, b => b.Tuning.SettleTime, (b, v) => b.Tuning.SettleTime = v),
            Of("SketchySpeedKeep", 0.2f, 1f, b => b.Tuning.SketchySpeedKeep, (b, v) => b.Tuning.SketchySpeedKeep = v),
            Of("Camera Closer", 0.5f, 1.5f, b => b.Look.Closer, (b, v) => b.Look.Closer = v),
            Of("Camera FollowTime", 0.02f, 0.3f, b => b.Look.FollowTime, (b, v) => b.Look.FollowTime = v),
            Of("Camera AirTurnTime", 0.05f, 1f, b => b.Look.AirTurnTime, (b, v) => b.Look.AirTurnTime = v),
            Of("Camera HopTime", 0f, 1f, b => b.Look.HopTime, (b, v) => b.Look.HopTime = v)
        };

        RiderController rider;
        GameObject window;
        Text jump, note, title;
        readonly Slider[] sliders = new Slider[Knobs.Length];
        readonly Text[] values = new Text[Knobs.Length];
        bool filling;
        string landed = "";

        public bool Open => window.activeSelf;

        public static TuningPanel Create(RiderController rider)
        {
            var host = new GameObject("TuningPanel", typeof(RectTransform));
            UiFactory.AddCanvas(host, 500);
            UiFactory.EnsureEventSystem();
            var panel = host.AddComponent<TuningPanel>();
            panel.rider = rider;
            panel.Build();
            GameEvents.TrickLanded += panel.OnLanded;
            GameEvents.Bailed += panel.OnBailed;
            return panel;
        }

        void OnDestroy()
        {
            GameEvents.TrickLanded -= OnLanded;
            GameEvents.Bailed -= OnBailed;
        }

        void OnLanded(TrickResult t) => landed = t.Shown + (t.Cleanliness >= 0.6f ? ", clean" : ", sloppy");
        void OnBailed() => landed = "Fell";

        public void SetNote(string text) => note.text = text;

        public void Toggle()
        {
            window.SetActive(!window.activeSelf);
            if (window.activeSelf) Fill();
        }

        void Build()
        {
            var bottom = new Vector2(0.5f, 0f);
            note = UiFactory.Outlined(UiFactory.MakeText("Note", transform, "", 22, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold), 1.5f);
            UiFactory.Place(note.rectTransform, bottom, new Vector2(0f, 20f), new Vector2(1500f, 34f));

            FacetPanel back = UiFactory.MakePanel("Window", transform, PanelStyle.Slab, UiFactory.Slab);
            back.raycastTarget = true;
            window = back.gameObject;
            var corner = new Vector2(1f, 1f);
            UiFactory.Place(back.rectTransform, corner, new Vector2(-20f, -20f), new Vector2(560f, 1000f));
            var left = new Vector2(0f, 1f);
            title = UiFactory.MakeText("Title", window.transform, "", 24, UiFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(title.rectTransform, left, new Vector2(24f, -16f), new Vector2(500f, 32f));
            MakeButton("BASE", 24f, -54f, () => Use(BasePhysics.Real()));
            MakeButton("ARCADE", 154f, -54f, () => Use(BasePhysics.Arcade()));
            MakeButton("RESET", 284f, -54f, () => Use(Fresh()));
            MakeButton("COPY VALUES", 414f, -54f, () => GUIUtility.systemCopyBuffer = Copy());
            jump = UiFactory.MakeText("Jump", window.transform, "", 19, UiFactory.Mint, TextAnchor.UpperLeft, FontStyle.Bold);
            UiFactory.Place(jump.rectTransform, left, new Vector2(24f, -106f), new Vector2(512f, 82f));

            for (int i = 0; i < Knobs.Length; i++)
            {
                int k = i;
                float y = -196f - i * 37.5f;
                Text name = UiFactory.MakeText("Name", window.transform, Knobs[i].Name, 18, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Normal);
                UiFactory.Place(name.rectTransform, left, new Vector2(24f, y), new Vector2(210f, 30f));
                values[i] = UiFactory.MakeText("Value", window.transform, "", 18, UiFactory.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
                UiFactory.Place(values[i].rectTransform, left, new Vector2(456f, y), new Vector2(80f, 30f));
                sliders[i] = MakeSlider(left, new Vector2(238f, y - 7f));
                sliders[i].minValue = Knobs[i].Least;
                sliders[i].maxValue = Knobs[i].Most;
                sliders[i].onValueChanged.AddListener(v => { if (!filling) Turn(k, v); });
            }
            window.SetActive(false);
        }

        void MakeButton(string label, float x, float y, Action pressed)
        {
            Button button = UiFactory.MakeButton(label, window.transform, label, () =>
            {
                pressed();
                EventSystem.current.SetSelectedGameObject(null);
            });
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            UiFactory.Place((RectTransform)button.transform, new Vector2(0f, 1f), new Vector2(x, y), new Vector2(122f, 42f));
        }

        Slider MakeSlider(Vector2 anchor, Vector2 at)
        {
            Image track = UiFactory.MakeFlat("Slider", window.transform, new Color(0f, 0f, 0f, 0.5f));
            track.raycastTarget = true;
            UiFactory.Place(track.rectTransform, anchor, at, new Vector2(210f, 16f));
            Image fill = UiFactory.MakeFlat("Fill", track.transform, UiFactory.Ember);
            UiFactory.Stretch(fill.rectTransform);
            var slider = track.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.targetGraphic = track;
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        BasePhysics Fresh() => rider.Base.Name == "Arcade" ? BasePhysics.Arcade() : BasePhysics.Real();

        public void Use(BasePhysics basis)
        {
            rider.SetBase(basis);
            Fill();
        }

        public void Turn(int knob, float value)
        {
            Knobs[knob].Set(rider.Base, value);
            rider.Refresh();
            Show(knob);
        }

        void Fill()
        {
            filling = true;
            for (int i = 0; i < Knobs.Length; i++) { sliders[i].value = Knobs[i].Get(rider.Base); Show(i); }
            filling = false;
        }

        void Show(int i) => values[i].text = Text(Knobs[i].Get(rider.Base));

        static string Text(float value) => value.ToString(Mathf.Abs(value) >= 10f ? "0.#" : "0.###", CultureInfo.InvariantCulture);

        /// <summary>Changed numbers as "name: old -> new" lines, ready to paste into a brief.</summary>
        public string Copy()
        {
            BasePhysics fresh = Fresh();
            var text = new StringBuilder(rider.Base.Name).AppendLine();
            foreach (Knob k in Knobs)
                if (!Mathf.Approximately(k.Get(fresh), k.Get(rider.Base))) text.AppendLine(k.Name + ": " + Text(k.Get(fresh)) + " -> " + Text(k.Get(rider.Base)));
            return text.ToString();
        }

        void Update()
        {
            if (!Open) return;
            // A dragged slider stays selected, and the stick would move it while riding.
            if (EventSystem.current != null && !Input() && EventSystem.current.currentSelectedGameObject != null) EventSystem.current.SetSelectedGameObject(null);
            title.text = rider.Base.Name + "    " + rider.Velocity.magnitude.ToString("0.0") + " m/s    " + rider.State;
            JumpReport j = rider.LastJump;
            jump.text = "Last jump: " + j.Height.ToString("0.00") + " m high, " + j.AirTime.ToString("0.00") + " s in the air\nLanded at " + j.LandingSpeed.ToString("0.0")
                + " m/s. Flick " + Mathf.RoundToInt(j.Strength * 100f) + "%, on screen after " + Mathf.RoundToInt(j.InputDelay * 1000f) + " ms\n" + landed;
        }

        static bool Input() => UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
    }
}
