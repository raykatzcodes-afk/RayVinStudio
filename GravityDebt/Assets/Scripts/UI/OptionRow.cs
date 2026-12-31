using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>
    /// One setting: a slider, or a choice between named options (a toggle is a choice of two). Left and right change it
    /// from a keyboard or gamepad; confirm steps a choice on; the mouse can click or drag.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class OptionRow : Selectable, ISubmitHandler, IPointerClickHandler, IDragHandler, IInitializePotentialDragHandler
    {
        const float ValueWidth = 330f;

        public string Hint { get; private set; }

        Func<float> read;
        Action<float> write;
        Func<float, string> format;
        string[] names;
        float min, max, step, shown = float.NaN;
        Text value;
        Image fill;
        RectTransform track, valueZone;
        bool dragging;

        public static OptionRow Slider(Transform parent, string label, string hint, float min, float max, float step,
            Func<float> read, Action<float> write, Func<float, string> format)
        {
            OptionRow row = Make(parent, label, hint, read, write);
            row.min = min; row.max = max; row.step = step; row.format = format;
            row.fill = UiFactory.MakeBar("Track", row.valueZone, UiFactory.Ember, out row.track);
            UiFactory.Place(row.track, new Vector2(0, 0.5f), Vector2.zero, new Vector2(220, 12));
            UiFactory.Place(row.value.rectTransform, new Vector2(1, 0.5f), Vector2.zero, new Vector2(100, 40));
            row.value.alignment = TextAnchor.MiddleRight;
            row.Refresh();
            return row;
        }

        public static OptionRow Choice(Transform parent, string label, string hint, string[] names, Func<int> read, Action<int> write)
        {
            OptionRow row = Make(parent, label, hint, () => read(), v => write(Mathf.RoundToInt(v)));
            row.max = names.Length - 1; row.step = 1f; row.names = names;
            UiFactory.Stretch(row.value.rectTransform);
            MakeArrow(row.valueZone, 0f, 90f);
            MakeArrow(row.valueZone, 1f, -90f);
            row.Refresh();
            return row;
        }

        public static OptionRow Toggle(Transform parent, string label, string hint, Func<bool> read, Action<bool> write) =>
            Choice(parent, label, hint, new[] { "Off", "On" }, () => read() ? 1 : 0, v => write(v == 1));

        static OptionRow Make(Transform parent, string label, string hint, Func<float> read, Action<float> write)
        {
            FacetPanel back = UiFactory.MakePanel("Row " + label, parent, PanelStyle.Block, UiFactory.Panel);
            back.raycastTarget = true;
            var row = back.gameObject.AddComponent<OptionRow>();
            row.targetGraphic = back;
            row.transition = Transition.None;
            row.Hint = hint;
            row.read = read;
            row.write = write;
            Text caption = UiFactory.MakeText("Label", back.transform, label, 24, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(caption.rectTransform, new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(290, 44));
            UiFactory.Fit(caption, UiFactory.Small);
            row.valueZone = UiFactory.NewRect("Value", back.transform);
            UiFactory.Place(row.valueZone, new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(ValueWidth, 48));
            row.value = UiFactory.MakeText("Text", row.valueZone, "", 24, UiFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            back.gameObject.AddComponent<FocusStyle>().Configure(back, UiFactory.Panel, UiFactory.Raised, null, Color.white, Color.white, 1f);
            return row;
        }

        static void MakeArrow(Transform parent, float side, float angle)
        {
            Image arrow = UiFactory.MakeIcon("Arrow", parent, UiFactory.ArrowSprite, UiFactory.Muted);
            UiFactory.Place(arrow.rectTransform, new Vector2(side, 0.5f), Vector2.zero, new Vector2(22, 22));
            arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.anchoredPosition = new Vector2(side > 0f ? -14f : 14f, 0f);
            arrow.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
        }

        /// <summary>Shows the current value. Cheap when nothing changed.</summary>
        public void Refresh()
        {
            float now = read();
            if (now == shown) return;
            shown = now;
            if (names != null) value.text = names[Mathf.Clamp(Mathf.RoundToInt(now), 0, names.Length - 1)];
            else
            {
                value.text = format(now);
                UiFactory.SetBar(fill, Mathf.InverseLerp(min, max, now));
            }
        }

        void Set(float wanted, bool audible)
        {
            wanted = Mathf.Clamp(min + Mathf.Round((wanted - min) / step) * step, min, max);
            if (Mathf.Abs(wanted - read()) < step * 0.01f) return;
            write(wanted);
            Refresh();
            if (audible) UiSignals.Raise(UiSound.Move);
        }

        void StepBy(int direction, bool wrap)
        {
            float next = read() + direction * step;
            if (wrap && next > max + step * 0.5f) next = min;
            else if (wrap && next < min - step * 0.5f) next = max;
            Set(next, true);
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (!IsActive() || !IsInteractable()) return;
            if (eventData.moveDir == MoveDirection.Left) StepBy(-1, false);
            else if (eventData.moveDir == MoveDirection.Right) StepBy(1, false);
            else base.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (names != null && IsActive() && IsInteractable()) StepBy(1, true);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (names == null || !IsActive() || !IsInteractable() || eventData.button != PointerEventData.InputButton.Left) return;
            bool back = names.Length > 2
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(valueZone, eventData.position, eventData.pressEventCamera, out Vector2 at)
                && at.x < valueZone.rect.center.x && valueZone.rect.Contains(at);
            StepBy(back ? -1 : 1, true);
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            dragging = names == null && IsActive() && IsInteractable() && eventData.button == PointerEventData.InputButton.Left
                && RectTransformUtility.RectangleContainsScreenPoint(valueZone, eventData.position, eventData.pressEventCamera);
            if (dragging) SetFromPointer(eventData);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            dragging = false;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnDrag(PointerEventData eventData)
        {
            if (dragging && IsInteractable()) SetFromPointer(eventData);
        }

        protected override void OnDisable()
        {
            dragging = false;
            base.OnDisable();
        }

        void SetFromPointer(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position, eventData.pressEventCamera, out Vector2 at)) return;
            Set(Mathf.Lerp(min, max, Mathf.InverseLerp(track.rect.xMin, track.rect.xMax, at.x)), false);
        }
    }
}
