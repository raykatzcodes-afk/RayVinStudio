using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>The place's name on a tilted plank as a district begins.</summary>
    internal sealed class PlaceIntro
    {
        const float Seconds = 3.8f;
        readonly RectTransform root;
        readonly CanvasGroup group;
        readonly Text kicker, title, sub;
        float age = Seconds;

        public PlaceIntro(Transform parent)
        {
            root = UiFactory.NewRect("Place", parent);
            UiFactory.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0, 210), new Vector2(1100, 230));
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            FacetPanel plank = UiFactory.MakePanel("Plank", root, PanelStyle.Plank, UiFactory.Panel);
            UiFactory.Place(plank.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 132));
            plank.rectTransform.localEulerAngles = new Vector3(0, 0, 2.5f);
            title = UiFactory.MakeText("Title", plank.transform, "", 92, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            UiFactory.Stretch(title.rectTransform, 10f);
            title.rectTransform.offsetMin = new Vector2(40, 8);
            title.rectTransform.offsetMax = new Vector2(-40, -8);
            UiFactory.Fit(title, 30);
            FacetPanel tag = UiFactory.MakePanel("Tag", root, PanelStyle.Block, UiFactory.Ember);
            UiFactory.Place(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-330, 74), new Vector2(300, 50));
            tag.rectTransform.localEulerAngles = new Vector3(0, 0, -2f);
            kicker = UiFactory.MakeText("Text", tag.transform, "", 25, UiFactory.Night, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Stretch(kicker.rectTransform, 4f);
            sub = UiFactory.Outlined(UiFactory.MakeText("Sub", root, "", 32, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold));
            UiFactory.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -98), new Vector2(1100, 44));
        }

        public void Show(string kickerText, string name, string line)
        {
            kicker.text = kickerText;
            title.text = name;
            sub.text = line;
            age = 0f;
        }

        public void Hide() { age = Seconds; group.alpha = 0f; }

        public void Tick(float dt)
        {
            if (age >= Seconds) return;
            age += dt;
            group.alpha = Mathf.Min(Mathf.Clamp01(age / 0.12f), Mathf.Clamp01((Seconds - age) / 0.5f));
            // Slams in from the left and overshoots a touch.
            float t = Mathf.Clamp01(age / 0.35f) - 1f;
            float eased = 1f + 2.7f * t * t * t + 1.7f * t * t;
            root.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-700f, 0f, eased), 210f);
        }
    }

    /// <summary>Short shouts beside the rider: near misses, boosters, wrecked enemies.</summary>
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
                UiFactory.Place(line.Rect, new Vector2(0.5f, 0.5f), new Vector2(480, 20), new Vector2(330, 58));
                line.Group = line.Rect.gameObject.AddComponent<CanvasGroup>();
                line.Group.alpha = 0f;
                line.Words = UiFactory.MakeText("Words", line.Rect, "", 32, UiFactory.Night, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
                UiFactory.Stretch(line.Words.rectTransform, 8f);
                UiFactory.Fit(line.Words, 18);
                lines[i] = line;
            }
        }

        /// <summary>words should be a constant: this can be called often.</summary>
        public void Say(string words, Color color)
        {
            Line line = lines[last = (last + 1) % lines.Length];
            foreach (Line other in lines)
                if (other != line && other.Age < Seconds) other.Rect.anchoredPosition += new Vector2(0, 66);
            line.Rect.anchoredPosition = new Vector2(480, 20);
            line.Tilt = last % 2 == 0 ? 4f : -3f;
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
        const float Width = 460f, LowFraction = 0.35f;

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
            UiFactory.Place(rect, new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(Width, 92));
            root = rect.gameObject;
            chainText = UiFactory.Outlined(UiFactory.MakeText("Chain", rect, "", 38, UiFactory.Paper, TextAnchor.MiddleRight, FontStyle.Bold));
            UiFactory.Place(chainText.rectTransform, topLeft, Vector2.zero, new Vector2(80, 44));
            Text word = UiFactory.Outlined(UiFactory.MakeText("Word", rect, "IN A ROW", 24, UiFactory.Muted, TextAnchor.MiddleLeft, FontStyle.Bold));
            UiFactory.Place(word.rectTransform, topLeft, new Vector2(92, -5), new Vector2(150, 36));
            multiplierText = UiFactory.Outlined(UiFactory.MakeText("Multiplier", rect, "", 46, UiFactory.Gold, TextAnchor.MiddleRight, FontStyle.BoldAndItalic), 3f);
            multiplierRect = multiplierText.rectTransform;
            UiFactory.Place(multiplierRect, new Vector2(1, 1), new Vector2(0, 4), new Vector2(200, 50));
            timer = UiFactory.MakeBar("Timer", rect, UiFactory.Gold, out RectTransform track);
            UiFactory.Place(track, topLeft, new Vector2(0, -50), new Vector2(Width, 13));
            nextText = UiFactory.Outlined(UiFactory.MakeText("Next", rect, "", 20, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold), 2f);
            UiFactory.Place(nextText.rectTransform, topLeft, new Vector2(0, -65), new Vector2(Width, 27));
            saveText = UiFactory.Outlined(UiFactory.MakeText("Save", rect, "LAND ONE NOW!", 24, UiFactory.Alarm, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 2f);
            UiFactory.Place(saveText.rectTransform, topLeft, new Vector2(0, -65), new Vector2(Width, 27));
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

    /// <summary>What the board can do beyond the basics, as small icons with names.</summary>
    internal sealed class AbilityChips
    {
        readonly GameObject[] chips = new GameObject[UiIcons.Abilities.Length];
        Ability shown;
        bool written;

        public AbilityChips(Transform parent)
        {
            for (int i = 0; i < chips.Length; i++)
            {
                Ability ability = UiIcons.Abilities[i];
                FacetPanel chip = UiFactory.MakePanel("Ability" + i, parent, PanelStyle.Block, UiFactory.Panel);
                Image icon = UiFactory.MakeIcon("Icon", chip.transform, UiIcons.Get(UiIcons.For(ability)), UiFactory.Gold);
                UiFactory.Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(9, 0), new Vector2(26, 26));
                Text label = UiFactory.MakeText("Label", chip.transform, UiIcons.Label(ability), 18, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiFactory.Place(label.rectTransform, new Vector2(0, 0.5f), new Vector2(41, 0), new Vector2(120, 26));
                UiFactory.Fit(label, 12);
                chips[i] = chip.gameObject;
                chips[i].SetActive(false);
            }
        }

        public void Tick(Ability now)
        {
            if (written && now == shown) return;
            written = true;
            shown = now;
            int place = 0;
            for (int i = 0; i < chips.Length; i++)
            {
                bool has = (now & UiIcons.Abilities[i]) != 0;
                chips[i].SetActive(has);
                if (!has) continue;
                UiFactory.Place((RectTransform)chips[i].transform, new Vector2(1, 1),
                    new Vector2(-40 - place % 2 * 174, -160 - place / 2 * 46), new Vector2(166, 40));
                place++;
            }
        }
    }

    /// <summary>A few tricks at a time in the corner, for the device being used.</summary>
    internal sealed class TrickStrip
    {
        const int Lines = 4;
        const float PageSeconds = 8f;
        readonly GameObject root;
        readonly Text[] names = new Text[Lines], inputs = new Text[Lines];
        IReadOnlyList<(string Trick, string Gamepad, string Keyboard)> rows;
        int first;
        float age;
        bool shownGamepad;

        public TrickStrip(Transform parent)
        {
            FacetPanel panel = UiFactory.MakePanel("TrickStrip", parent, PanelStyle.Parchment, new Color(0.96f, 0.88f, 0.7f, 0.9f));
            UiFactory.Place(panel.rectTransform, Vector2.zero, new Vector2(40, 36), new Vector2(430, 148));
            root = panel.gameObject;
            for (int i = 0; i < Lines; i++)
            {
                names[i] = UiFactory.MakeText("Name", root.transform, "", 21, UiFactory.Night, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiFactory.Place(names[i].rectTransform, new Vector2(0, 1), new Vector2(16, -12 - i * 31), new Vector2(170, 29));
                UiFactory.Fit(names[i], 13);
                inputs[i] = UiFactory.MakeText("Input", root.transform, "", 21, UiFactory.ParchmentInk, TextAnchor.MiddleLeft);
                UiFactory.Place(inputs[i].rectTransform, new Vector2(0, 1), new Vector2(194, -12 - i * 31), new Vector2(222, 29));
                UiFactory.Fit(inputs[i], 13);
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
