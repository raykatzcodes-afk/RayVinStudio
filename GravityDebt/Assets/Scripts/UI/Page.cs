using System;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>A page opened over the menu or the pause screen, which it goes back to.</summary>
    internal abstract class Page
    {
        public UiScreen Screen { get; protected set; }

        public virtual void Open() => Screen.Open();
        public virtual void Tick() => Screen.Tick();
        public virtual void Close() => Screen.Close();
    }

    /// <summary>A row of tabs, also stepped with the bumpers or Q and E.</summary>
    internal sealed class TabBar
    {
        public readonly Button[] Buttons;
        public int Current { get; private set; }
        readonly Image[] marks;
        readonly Action<int> changed;

        public TabBar(Transform parent, Vector2 position, float width, float height, string[] names, Action<int> changed)
        {
            this.changed = changed;
            Buttons = new Button[names.Length];
            marks = new Image[names.Length];
            const float gap = 8f;
            float each = (width - gap * (names.Length - 1)) / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                Buttons[i] = UiFactory.MakeButton("Tab " + names[i], parent, names[i], () => Choose(index));
                UiFactory.Place((RectTransform)Buttons[i].transform, new Vector2(0, 1), position + new Vector2(i * (each + gap), 0),
                    new Vector2(each, height));
                Text caption = Buttons[i].GetComponentInChildren<Text>();
                caption.fontSize = caption.resizeTextMaxSize = UiFactory.Small + 2;
                marks[i] = UiFactory.MakeFlat("Mark", Buttons[i].transform, UiFactory.Gold);
                UiFactory.Place(marks[i].rectTransform, new Vector2(0.5f, 0), new Vector2(0, -9), new Vector2(each - 24f, 4));
            }
            Mark();
        }

        public Button Active => Buttons[Current];

        public void Show(int index)
        {
            Current = index;
            Mark();
            changed(index);
        }

        void Choose(int index)
        {
            if (index != Current) Show(index);
        }

        void Mark()
        {
            for (int i = 0; i < marks.Length; i++) marks[i].enabled = i == Current;
        }

        /// <summary>True when a shortcut changed the tab, so the page can move the highlight to its new contents.</summary>
        public bool Tick()
        {
            int step = UiInput.TabStep();
            if (step == 0) return false;
            UiSignals.Raise(UiSound.Move);
            Show((Current + step + Buttons.Length) % Buttons.Length);
            return true;
        }

        /// <summary>Tabs lead to their neighbours and down into the page.</summary>
        public void Link(Selectable below)
        {
            for (int i = 0; i < Buttons.Length; i++)
                UiFactory.Link(Buttons[i], null, below, Buttons[(i + Buttons.Length - 1) % Buttons.Length], Buttons[(i + 1) % Buttons.Length]);
        }
    }
}
