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
        readonly CanvasGroup group;
        readonly float lockSeconds;
        float openedAt, unlockAt;

        public UiScreen(string name, Transform parent, Color backdrop, float lockSeconds)
        {
            Image image = UiFactory.MakePanel(name, parent, backdrop, false);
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
            if (system == null || system.alreadySelecting || First == null) return;
            GameObject selected = system.currentSelectedGameObject;
            if (selected == null || !selected.activeInHierarchy) system.SetSelectedGameObject(First.gameObject);
        }
    }
}
