using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>One slim headline under the clock: the place as a district begins, a bail, the gate opening.</summary>
    internal sealed class Headline
    {
        const float Seconds = 1.9f;
        readonly RectTransform root;
        readonly CanvasGroup group;
        readonly Text title, sub;
        float age = Seconds;

        public Headline(Transform parent)
        {
            root = UiFactory.NewRect("Headline", parent);
            UiFactory.Place(root, new Vector2(0.5f, 1), new Vector2(0, -132), new Vector2(1000, 92));
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            title = UiFactory.Outlined(UiFactory.MakeText("Title", root, "", UiFactory.Heading, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold));
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1), Vector2.zero, new Vector2(1000, 56));
            sub = UiFactory.Outlined(UiFactory.MakeText("Sub", root, "", UiFactory.Body, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold), 2f);
            UiFactory.Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(1000, 32));
        }

        public void Show(string name, string line, Color color)
        {
            title.text = name;
            title.color = color;
            sub.text = line;
            age = 0f;
        }

        public void Hide() { age = Seconds; group.alpha = 0f; }

        public void Tick(float dt)
        {
            if (age >= Seconds) return;
            age += dt;
            group.alpha = Mathf.Min(Mathf.Clamp01(age / 0.12f), Mathf.Clamp01((Seconds - age) / 0.35f));
            float t = 1f - Mathf.Clamp01(age / 0.25f);
            root.anchoredPosition = new Vector2(-90f * t * t, -132f);
        }
    }

    /// <summary>Short shouts at the right edge: near misses, boosters, wrecked enemies.</summary>
    internal sealed class ShoutFeed
    {
        const float Seconds = 1.3f;

        sealed class Line
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public FacetPanel Back;
            public Text Words;
            public float Age = Seconds;
            public float Tilt;
        }

        readonly Line[] lines = new Line[3];
        int last;

        public ShoutFeed(Transform parent)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                var line = new Line { Back = UiFactory.MakePanel("Shout" + i, parent, PanelStyle.Block, UiFactory.Ember) };
                line.Rect = line.Back.rectTransform;
                UiFactory.Place(line.Rect, new Vector2(1, 0.5f), new Vector2(-40, 20), new Vector2(250, 46));
                line.Group = line.Rect.gameObject.AddComponent<CanvasGroup>();
                line.Group.alpha = 0f;
                line.Words = UiFactory.MakeText("Words", line.Rect, "", 26, UiFactory.Night, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
                UiFactory.Stretch(line.Words.rectTransform, 4f);
                UiFactory.Fit(line.Words, 18);
                lines[i] = line;
            }
        }

        /// <summary>words should be a constant: this can be called often.</summary>
        public void Say(string words, Color color)
        {
            Line line = lines[last = (last + 1) % lines.Length];
            foreach (Line other in lines)
                if (other != line && other.Age < Seconds) other.Rect.anchoredPosition += new Vector2(0, 54);
            line.Rect.anchoredPosition = new Vector2(-40, 20);
            line.Tilt = last % 2 == 0 ? 2f : -2f;
            line.Back.color = color;
            line.Words.text = words;
            line.Age = 0f;
        }

        public void Clear()
        {
            foreach (Line line in lines) { line.Age = Seconds; line.Group.alpha = 0f; }
        }

        public void Tick(float dt)
        {
            foreach (Line line in lines)
            {
                if (line.Age >= Seconds) continue;
                line.Age += dt;
                line.Group.alpha = Mathf.Clamp01((Seconds - line.Age) / 0.35f);
                float punch = Mathf.Clamp01(1f - line.Age / 0.16f);
                float scale = 1f + 0.4f * punch;
                line.Rect.localScale = new Vector3(scale, scale, 1f);
                line.Rect.localEulerAngles = new Vector3(0, 0, line.Tilt * (1f + 2f * punch));
            }
        }
    }

    /// <summary>
    /// Tricks in a row, what they multiply by, what one more would make it, and how long is left to land it.
    /// </summary>
    internal sealed class ComboMeter
    {
        const float Width = 340f, LowFraction = 0.35f;

        readonly GameObject root;
        readonly RectTransform multiplierRect;
        readonly Text chainText, multiplierText, nextText, saveText;
        readonly Image timer;
        int shownChain;
        float shownMultiplier, shownNext, punch, lowFor;
        // Learned from the last landing, because Core gives the multiplier now but not the one to come. Negative: not known yet.
        float step = -1f;

        public ComboMeter(Transform parent)
        {
            var topLeft = new Vector2(0, 1);
            RectTransform rect = UiFactory.NewRect("Combo", parent);
            UiFactory.Place(rect, new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(Width, 82));
            root = rect.gameObject;
            chainText = UiFactory.Outlined(UiFactory.MakeText("Chain", rect, "", 32, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold));
            UiFactory.Place(chainText.rectTransform, topLeft, Vector2.zero, new Vector2(80, 42));
            Text word = UiFactory.Outlined(UiFactory.MakeText("Word", rect, "IN A ROW", UiFactory.Small, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold));
            UiFactory.Place(word.rectTransform, topLeft, new Vector2(46, -7), new Vector2(120, 32));
            multiplierText = UiFactory.Outlined(UiFactory.MakeText("Multiplier", rect, "", 40, UiFactory.Gold, TextAnchor.MiddleRight, FontStyle.BoldAndItalic), 3f);
            multiplierRect = multiplierText.rectTransform;
            UiFactory.Place(multiplierRect, new Vector2(1, 1), new Vector2(0, 5), new Vector2(170, 50));
            timer = UiFactory.MakeBar("Timer", rect, UiFactory.Gold, out RectTransform track);
            UiFactory.Place(track, topLeft, new Vector2(0, -46), new Vector2(Width, 8));
            nextText = UiFactory.Outlined(UiFactory.MakeText("Next", rect, "", UiFactory.Small, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold), 2f);
            UiFactory.Place(nextText.rectTransform, topLeft, new Vector2(0, -56), new Vector2(Width, 28));
            saveText = UiFactory.Outlined(UiFactory.MakeText("Save", rect, "LAND ONE NOW!", UiFactory.Body, UiFactory.Alarm, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 2f);
            UiFactory.Place(saveText.rectTransform, topLeft, new Vector2(0, -56), new Vector2(Width, 28));
            Clear();
        }

        public void Clear()
        {
            Forget();
            root.SetActive(false);
        }

        void Forget()
        {
            shownChain = 0;
            shownMultiplier = shownNext = -1f;
            punch = lowFor = 0f;
        }

        public void Tick(IRunDirector director, float dt)
        {
            int chain = director.ComboChain;
            float left = director.ComboTimeLeft, full = director.ComboTimeMax;
            bool visible = chain > 0 && left > 0f;
            if (root.activeSelf != visible)
            {
                root.SetActive(visible);
                if (!visible) Forget();
            }
            if (!visible) return;

            float multiplier = director.ComboMultiplier;
            if (chain != shownChain)
            {
                if (chain > shownChain)
                {
                    punch = 1f;
                    if (shownChain > 0) step = Mathf.Max(0f, multiplier - shownMultiplier) / (chain - shownChain);
                }
                shownChain = chain;
                chainText.text = Hud.Format(chain);
                shownNext = -1f;
            }
            if (multiplier != shownMultiplier)
            {
                shownMultiplier = multiplier;
                multiplierText.text = Hud.Times(multiplier);
                shownNext = -1f;
            }
            if (shownNext < 0f)
            {
                shownNext = multiplier + Mathf.Max(0f, step);
                nextText.text = step < 0f ? "ONE MORE RAISES IT" : step < 0.005f ? "AS HIGH AS IT GOES" : Hud.NextTimes(shownNext);
            }

            float fraction = full > 0f ? Mathf.Clamp01(left / full) : 1f;
            UiFactory.SetBar(timer, fraction);
            bool low = fraction < LowFraction;
            lowFor = low ? lowFor + dt : 0f;
            timer.color = low ? UiFactory.Alarm : UiFactory.Gold;
            nextText.enabled = !low;
            saveText.enabled = low && Mathf.Repeat(lowFor, 0.3f) < 0.2f;

            if (punch <= 0f) return;
            punch = Mathf.Max(0f, punch - dt * 5f);
            float scale = 1f + 0.35f * punch;
            multiplierRect.localScale = new Vector3(scale, scale, 1f);
        }
    }

    /// <summary>What the board can do beyond the basics: small icons, named for a moment when one is new.</summary>
    internal sealed class AbilityChips
    {
        const float NamedSeconds = 6f, Size = 38f;
        readonly GameObject[] chips = new GameObject[UiIcons.Abilities.Length];
        readonly CanvasGroup[] names = new CanvasGroup[UiIcons.Abilities.Length];
        Ability shown;
        bool written;
        float age;

        public AbilityChips(Transform parent)
        {
            for (int i = 0; i < chips.Length; i++)
            {
                Ability ability = UiIcons.Abilities[i];
                FacetPanel chip = UiFactory.MakePanel("Ability" + i, parent, PanelStyle.Block, UiFactory.HudSlab);
                Image icon = UiFactory.MakeIcon("Icon", chip.transform, UiIcons.Get(UiIcons.For(ability)), UiFactory.Gold);
                UiFactory.Stretch(icon.rectTransform, 7f);
                Text label = UiFactory.Outlined(UiFactory.MakeText("Label", chip.transform, UiIcons.Label(ability), UiFactory.Small, UiFactory.Paper,
                    TextAnchor.MiddleRight, FontStyle.Bold), 2f);
                UiFactory.Place(label.rectTransform, new Vector2(1, 0.5f), new Vector2(-Size - 8f, 0), new Vector2(170, 28));
                names[i] = label.gameObject.AddComponent<CanvasGroup>();
                chips[i] = chip.gameObject;
                chips[i].SetActive(false);
            }
        }

        public void Tick(Ability now, float dt)
        {
            if (age < NamedSeconds)
            {
                age += dt;
                float alpha = Mathf.Clamp01((NamedSeconds - age) / 0.6f);
                foreach (CanvasGroup name in names) name.alpha = alpha;
            }
            if (written && now == shown) return;
            written = true;
            shown = now;
            age = 0f;
            int place = 0;
            for (int i = 0; i < chips.Length; i++)
            {
                bool has = (now & UiIcons.Abilities[i]) != 0;
                chips[i].SetActive(has);
                if (!has) continue;
                UiFactory.Place((RectTransform)chips[i].transform, new Vector2(1, 1), new Vector2(-40, -122 - place * (Size + 6f)), new Vector2(Size, Size));
                place++;
            }
        }
    }

    /// <summary>A few tricks at a time in the corner, for the device being used.</summary>
    internal sealed class TrickStrip
    {
        const int Lines = 3;
        const float PageSeconds = 8f;
        readonly GameObject root;
        readonly Text[] names = new Text[Lines], inputs = new Text[Lines];
        IReadOnlyList<(string Trick, string Gamepad, string Keyboard)> rows;
        int first;
        float age;
        bool shownGamepad;

        public TrickStrip(Transform parent)
        {
            RectTransform rect = UiFactory.NewRect("TrickStrip", parent);
            UiFactory.Place(rect, Vector2.zero, new Vector2(40, 32), new Vector2(480, 84));
            root = rect.gameObject;
            for (int i = 0; i < Lines; i++)
            {
                names[i] = UiFactory.Outlined(UiFactory.MakeText("Name", rect, "", UiFactory.Small, UiFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold), 1.5f);
                UiFactory.Place(names[i].rectTransform, new Vector2(0, 1), new Vector2(0, -i * 28), new Vector2(160, 28));
                inputs[i] = UiFactory.Outlined(UiFactory.MakeText("Input", rect, "", UiFactory.Small, UiFactory.Paper, TextAnchor.MiddleLeft), 1.5f);
                UiFactory.Place(inputs[i].rectTransform, new Vector2(0, 1), new Vector2(168, -i * 28), new Vector2(312, 28));
            }
            root.SetActive(false);
        }

        public void SetRows(IReadOnlyList<(string Trick, string Gamepad, string Keyboard)> newRows)
        {
            rows = newRows;
            first = 0;
            Write();
        }

        public void Tick(float dt)
        {
            bool visible = GameSettings.ShowTrickGuide && rows != null && rows.Count > 0;
            if (root.activeSelf != visible) root.SetActive(visible);
            if (!visible) return;
            age += dt;
            bool turn = age >= PageSeconds && rows.Count > Lines;
            if (!turn && shownGamepad == UiInput.UsingGamepad) return;
            if (turn) first = first + Lines < rows.Count ? first + Lines : 0;
            Write();
        }

        void Write()
        {
            age = 0f;
            shownGamepad = UiInput.UsingGamepad;
            for (int i = 0; i < Lines; i++)
            {
                bool used = rows != null && first + i < rows.Count;
                names[i].text = used ? rows[first + i].Trick ?? "" : "";
                inputs[i].text = used ? (shownGamepad ? rows[first + i].Gamepad : rows[first + i].Keyboard) ?? "" : "";
            }
        }
    }
}
