using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>Makes the selected button obvious. Hovering selects, so mouse and gamepad share one highlight.</summary>
    [DisallowMultipleComponent]
    public sealed class FocusStyle : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        Graphic background;
        Text label;
        Selectable selectable;
        Color normal, focused, labelNormal, labelFocused;
        float focusScale = 1f;
        bool hasFocus;

        /// <summary>label may be null.</summary>
        public void Configure(Graphic background, Color normal, Color focused, Text label, Color labelNormal,
            Color labelFocused, float focusScale)
        {
            this.background = background;
            this.normal = normal;
            this.focused = focused;
            this.label = label;
            this.labelNormal = labelNormal;
            this.labelFocused = labelFocused;
            this.focusScale = focusScale;
            selectable = GetComponent<Selectable>();
            Apply();
        }

        public void OnSelect(BaseEventData eventData)
        {
            hasFocus = true;
            Apply();
            if (!UiSignals.Quiet) UiSignals.Raise(UiSound.Move);
        }

        public void OnDeselect(BaseEventData eventData) { hasFocus = false; Apply(); }

        public void OnPointerEnter(PointerEventData eventData)
        {
            EventSystem system = EventSystem.current;
            if (system != null && !system.alreadySelecting && selectable != null && selectable.IsInteractable())
                system.SetSelectedGameObject(gameObject);
        }

        void OnDisable()
        {
            hasFocus = false;
            transform.localScale = Vector3.one;
            Apply();
        }

        void Update()
        {
            float target = hasFocus ? focusScale : 1f;
            float current = transform.localScale.x;
            if (Mathf.Approximately(current, target)) return;
            float next = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * 0.6f);
            transform.localScale = new Vector3(next, next, 1f);
        }

        void Apply()
        {
            if (background != null) background.color = hasFocus ? focused : normal;
            if (background is FacetPanel panel) panel.Rim = hasFocus ? UiFactory.Gold : Color.clear;
            if (label != null) label.color = hasFocus ? labelFocused : labelNormal;
        }
    }
}
