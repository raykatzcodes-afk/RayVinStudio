using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>The district's challenges under the score. A finished one is ticked and flashes.</summary>
    internal sealed class ChallengeList
    {
        const int Rows = 3;
        const float FlashSeconds = 1.6f;
        static readonly Color doneColor = new Color(0.24f, 0.42f, 0.22f, 0.97f);

        sealed class Row
        {
            public FacetPanel Back;
            public Text Title, Reward, Count;
            public Image Fill, Tick;
            public Challenge Shown;
            public int Progress, Goal;
            public float Flash;
        }

        readonly Row[] rows = new Row[Rows];

        public ChallengeList(Transform parent)
        {
            var topLeft = new Vector2(0, 1);
            var topRight = new Vector2(1, 1);
            for (int i = 0; i < Rows; i++)
            {
                var row = new Row { Back = UiFactory.MakePanel("Challenge" + i, parent, PanelStyle.Block, UiFactory.Panel) };
                Transform root = row.Back.transform;
                UiFactory.Place(row.Back.rectTransform, topLeft, new Vector2(40, -174 - i * 66), new Vector2(400, 60));
                row.Title = UiFactory.MakeText("Title", root, "", 20, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiFactory.Place(row.Title.rectTransform, topLeft, new Vector2(16, -6), new Vector2(292, 26));
                UiFactory.Fit(row.Title, 12);
                row.Reward = UiFactory.MakeText("Reward", root, "", 16, UiFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiFactory.Place(row.Reward.rectTransform, topLeft, new Vector2(16, -30), new Vector2(292, 18));
                UiFactory.Fit(row.Reward, 11);
                row.Count = UiFactory.MakeText("Count", root, "", 22, UiFactory.Paper, TextAnchor.MiddleRight, FontStyle.Bold);
                UiFactory.Place(row.Count.rectTransform, topRight, new Vector2(-16, -8), new Vector2(72, 34));
                UiFactory.Fit(row.Count, 12);
                row.Tick = UiFactory.MakeIcon("Tick", root, UiIcons.Get(UiIcon.Tick), UiFactory.Mint);
                UiFactory.Place(row.Tick.rectTransform, topRight, new Vector2(-18, -11), new Vector2(36, 36));
                row.Fill = UiFactory.MakeBar("Progress", root, UiFactory.Ember, out RectTransform track);
                UiFactory.Place(track, new Vector2(0, 0), new Vector2(16, 7), new Vector2(368, 5));
                rows[i] = row;
            }
            Clear();
        }

        public void Clear()
        {
            foreach (Row row in rows)
            {
                row.Shown = null;
                row.Flash = 0f;
                row.Back.gameObject.SetActive(false);
            }
        }

        /// <summary>True on the frame a challenge is finished.</summary>
        public bool Tick(IReadOnlyList<Challenge> challenges, float dt)
        {
            bool finished = false;
            int count = challenges != null ? challenges.Count : 0;
            for (int i = 0; i < Rows; i++)
            {
                Row row = rows[i];
                Challenge now = i < count ? challenges[i] : null;
                if (now != row.Shown || (now != null && (now.Progress != row.Progress || now.Goal != row.Goal)))
                    finished |= Write(row, now);
                if (row.Flash <= 0f) continue;
                row.Flash = Mathf.Max(0f, row.Flash - dt);
                float left = row.Flash / FlashSeconds;
                row.Back.color = Color.Lerp(doneColor, UiFactory.Gold, left * (0.5f + 0.5f * Mathf.Cos(row.Flash * 16f)));
                float scale = 1f + 0.5f * Mathf.Clamp01((left - 0.8f) * 5f);
                row.Tick.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
            return finished;
        }

        static bool Write(Row row, Challenge now)
        {
            bool same = now == row.Shown, wasDone = same && row.Progress >= row.Goal;
            row.Shown = now;
            if (row.Back.gameObject.activeSelf != (now != null)) row.Back.gameObject.SetActive(now != null);
            if (now == null) return false;
            row.Progress = now.Progress;
            row.Goal = now.Goal;
            if (!same)
            {
                row.Title.text = now.Title ?? "";
                row.Reward.text = now.Reward ?? "";
                row.Flash = 0f;
            }
            bool done = now.Done;
            row.Tick.enabled = done;
            row.Count.text = done ? "" : Hud.Format(Mathf.Max(0, now.Progress)) + "/" + Hud.Format(now.Goal);
            UiFactory.SetBar(row.Fill, done ? 1f : now.Goal > 0 ? (float)now.Progress / now.Goal : 0f);
            row.Fill.color = done ? UiFactory.Mint : UiFactory.Ember;
            row.Back.color = done ? doneColor : UiFactory.Panel;
            if (!done || !same || wasDone) return false;
            row.Flash = FlashSeconds;
            return true;
        }
    }

    /// <summary>Slides in at the left when a trick beats every one before it.</summary>
    internal sealed class BestTrickCard
    {
        const float Seconds = 4.5f, RestX = 40f, HiddenX = -520f;
        readonly RectTransform rect;
        readonly CanvasGroup group;
        readonly TrickLine line;
        float age = Seconds;
        int announced;

        public BestTrickCard(Transform parent)
        {
            FacetPanel panel = UiFactory.MakePanel("BestTrick", parent, PanelStyle.Parchment, UiFactory.Parchment);
            rect = panel.rectTransform;
            UiFactory.Place(rect, new Vector2(0, 0.5f), new Vector2(HiddenX, -70), new Vector2(470, 178));
            group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            FacetPanel tag = UiFactory.MakePanel("Tag", rect, PanelStyle.Block, UiFactory.Gold);
            UiFactory.Place(tag.rectTransform, new Vector2(0, 1), new Vector2(18, 20), new Vector2(300, 46));
            tag.rectTransform.localEulerAngles = new Vector3(0, 0, 2f);
            Text words = UiFactory.MakeText("Text", tag.transform, "YOUR BEST TRICK YET", 22, UiFactory.Night, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            UiFactory.Stretch(words.rectTransform, 5f);
            UiFactory.Fit(words, 14);
            line = new TrickLine(rect, new Vector2(22, -36), 426f);
        }

        /// <summary>Forgets what was announced, for a new run.</summary>
        public void BeginRun() { announced = 0; Hide(); }

        public void Hide() { age = Seconds; group.alpha = 0f; }

        /// <summary>Call after a landing has been paid. True if this is news.</summary>
        public bool Check(RunRecap recap)
        {
            TrickEntry best = recap != null && recap.NewBestTrick ? recap.BestTrick : null;
            if (best == null || best.FinalScore <= announced) return false;
            announced = best.FinalScore;
            line.Show(best);
            // One still showing is rewritten in place and not slid in again.
            age = age < Seconds ? Mathf.Min(age, 0.3f) : 0f;
            return true;
        }

        public void Tick(float dt)
        {
            if (age >= Seconds) return;
            age += dt;
            float t = Mathf.Clamp01(age / 0.3f) - 1f;
            float eased = 1f + 2.4f * t * t * t + 1.4f * t * t;
            rect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(HiddenX, RestX, eased), -70f);
            group.alpha = Mathf.Clamp01((Seconds - age) / 0.4f);
        }
    }

    /// <summary>A trick's name over its base score, multiplier, paid score and landing, each in its own place.</summary>
    internal sealed class TrickLine
    {
        /// <summary>Same limit as the Run module's clean landing.</summary>
        public const float CleanLanding = 0.85f;
        static readonly Color cleanInk = new Color(0.13f, 0.42f, 0.16f), roughInk = new Color(0.7f, 0.24f, 0.08f);

        readonly Text name, basis, times, paid, landing;

        public TrickLine(Transform parent, Vector2 position, float width)
        {
            var topLeft = new Vector2(0, 1);
            name = UiFactory.MakeText("Name", parent, "", 32, UiFactory.Night, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(name.rectTransform, topLeft, position, new Vector2(width, 42));
            UiFactory.Fit(name, 15);
            float each = width / 4f;
            basis = Cell(parent, "BASE", position, 0, each);
            times = Cell(parent, "COMBO", position, 1, each);
            paid = Cell(parent, "PAID", position, 2, each);
            landing = Cell(parent, "LANDING", position, 3, each);
        }

        static Text Cell(Transform parent, string label, Vector2 position, int index, float width)
        {
            var topLeft = new Vector2(0, 1);
            Text caption = UiFactory.MakeText("Label", parent, label, 16, UiFactory.ParchmentInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(caption.rectTransform, topLeft, position + new Vector2(index * width, -48), new Vector2(width - 8f, 22));
            Text value = UiFactory.MakeText("Value", parent, "", 28, UiFactory.Night, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(value.rectTransform, topLeft, position + new Vector2(index * width, -70), new Vector2(width - 8f, 38));
            UiFactory.Fit(value, 14);
            return value;
        }

        public void Show(TrickEntry entry)
        {
            bool any = Exists(entry);
            name.text = any ? entry.Name : "None yet";
            basis.text = any ? Hud.Format(entry.BaseScore) : "-";
            times.text = any ? Hud.Times(entry.Multiplier) : "-";
            paid.text = any ? Hud.Format(entry.FinalScore) : "-";
            landing.text = any ? Landing(entry) : "-";
            landing.color = any ? LandingInk(entry) : UiFactory.Night;
        }

        public static bool Exists(TrickEntry entry) => entry != null && !string.IsNullOrEmpty(entry.Name);
        public static string Landing(TrickEntry entry) => entry.Cleanliness >= CleanLanding ? "CLEAN" : "ROUGH";
        public static Color LandingInk(TrickEntry entry) => entry.Cleanliness >= CleanLanding ? cleanInk : roughInk;
    }
}
