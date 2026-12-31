using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>
    /// A full-screen page with buttons. Fades in on unscaled time, ignores input for a moment so a button mashed during
    /// play picks nothing, then selects its default button so a gamepad works straight away.
    /// </summary>
    internal sealed class UiScreen
    {
        const float FadeSeconds = 0.2f;

        public readonly RectTransform Root;
        public Selectable First;
        /// <summary>Takes the selection once, the next time input is unlocked. For coming back from a sub-page.</summary>
        public Selectable Resume;
        readonly CanvasGroup group;
        readonly float lockSeconds;
        float openedAt, unlockAt;

        public UiScreen(string name, Transform parent, Color backdrop, float lockSeconds)
        {
            Image image = UiFactory.MakeFlat(name, parent, backdrop);
            image.raycastTarget = true;
            Root = image.rectTransform;
            UiFactory.Stretch(Root);
            group = Root.gameObject.AddComponent<CanvasGroup>();
            this.lockSeconds = lockSeconds;
            Root.gameObject.SetActive(false);
        }

        public void Open()
        {
            Root.gameObject.SetActive(true);
            openedAt = Time.unscaledTime;
            group.alpha = 0f;
            Lock(lockSeconds);
        }

        public void Close()
        {
            group.interactable = false;
            Root.gameObject.SetActive(false);
        }

        public void Lock(float seconds)
        {
            group.interactable = false;
            unlockAt = Time.unscaledTime + seconds;
        }

        public void Tick()
        {
            float now = Time.unscaledTime;
            float alpha = Mathf.Clamp01((now - openedAt) / FadeSeconds);
            if (group.alpha != alpha) group.alpha = alpha;
            if (now < unlockAt) return;
            if (!group.interactable) group.interactable = true;

            // Also restores a lost selection, for example when the selected button was hidden.
            EventSystem system = EventSystem.current;
            if (system == null || system.alreadySelecting) return;
            GameObject selected = system.currentSelectedGameObject;
            Selectable wanted = Resume != null ? Resume : First;
            if (wanted != null && (Resume != null || selected == null || !selected.activeInHierarchy)) Select(wanted);
            Resume = null;
        }

        /// <summary>Moves the highlight without the menu sound a player's own move makes.</summary>
        public static void Select(Selectable target)
        {
            EventSystem system = EventSystem.current;
            if (system == null || system.alreadySelecting) return;
            UiSignals.Quiet = true;
            try { system.SetSelectedGameObject(target != null ? target.gameObject : null); }
            finally { UiSignals.Quiet = false; }
        }
    }
}
