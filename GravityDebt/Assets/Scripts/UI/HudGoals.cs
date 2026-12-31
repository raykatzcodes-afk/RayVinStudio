using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>
    /// The district's challenges under the score, a line each. They leave when nothing has changed for a while, and come
    /// back when something does. A finished one is ticked and flashes.
    /// </summary>
    internal sealed class ChallengeList
    {
        const int Rows = 3;
        const float FlashSeconds = 1.6f, FirstSeconds = 8f, ChangeSeconds = 4f, FadeSeconds = 0.5f;
        static readonly Color doneColor = new Color(0.13f, 0.36f, 0.22f, 0.75f);

        sealed class Row
        {
            public FacetPanel Back;
            public Text Title, Count;
            public Image Fill, Tick;
            public Challenge Shown;
            public int Progress, Goal;
            public float Flash;
        }

        readonly Row[] rows = new Row[Rows];
        readonly CanvasGroup group;
        float visibleFor;

        public ChallengeList(Transform parent)
        {
            var topLeft = new Vector2(0, 1);
            var right = new Vector2(1, 0.5f);
            RectTransform holder = UiFactory.NewRect("Challenges", parent);
            UiFactory.Place(holder, topLeft, new Vector2(40, -120), new Vector2(400, 130));
            group = holder.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < Rows; i++)
            {
                var row = new Row { Back = UiFactory.MakePanel("Challenge" + i, holder, PanelStyle.Block, UiFactory.HudSlab) };
                Transform root = row.Back.transform;
                UiFactory.Place(row.Back.rectTransform, topLeft, new Vector2(0, -i * 42), new Vector2(400, 37));
                row.Title = UiFactory.MakeText("Title", root, "", UiFactory.Small, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiFactory.Place(row.Title.rectTransform, new Vector2(0, 0.5f), new Vector2(12, 1), new Vector2(284, 30));
                row.Count = UiFactory.MakeText("Count", root, "", UiFactory.Small, UiFactory.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
                UiFactory.Place(row.Count.rectTransform, right, new Vector2(-12, 1), new Vector2(110, 30));
                row.Tick = UiFactory.MakeIcon("Tick", root, UiIcons.Get(UiIcon.Tick), UiFactory.Mint);
                UiFactory.Place(row.Tick.rectTransform, right, new Vector2(30, 0), new Vector2(26, 26));
                row.Fill = UiFactory.MakeBar("Progress", root, UiFactory.Ember, out RectTransform track);
                UiFactory.Place(track, Vector2.zero, new Vector2(12, 0), new Vector2(376, 3));
                rows[i] = row;
            }
            Clear();
        }

        public void Clear()
        {
            visibleFor = 0f;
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
                {
                    visibleFor = Mathf.Max(visibleFor, now != row.Shown ? FirstSeconds : ChangeSeconds);
                    finished |= Write(row, now);
                }
                if (row.Flash <= 0f) continue;
                row.Flash = Mathf.Max(0f, row.Flash - dt);
                float left = row.Flash / FlashSeconds;
                row.Back.color = Color.Lerp(doneColor, UiFactory.Mint, left * (0.4f + 0.4f * Mathf.Cos(row.Flash * 16f)));
                float scale = 1f + 0.5f * Mathf.Clamp01((left - 0.8f) * 5f);
                row.Tick.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
            visibleFor = Mathf.Max(0f, visibleFor - dt);
            float alpha = Mathf.Clamp01(visibleFor / FadeSeconds);
            if (group.alpha != alpha) group.alpha = alpha;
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
                row.Flash = 0f;
            }
            // The reward shows before it is started and once it is won; in between, how far along it is.
            bool done = now.Done, started = now.Progress > 0 && !done;
            row.Tick.enabled = done;
            row.Count.text = started ? Hud.Format(now.Progress) + " / " + Hud.Format(now.Goal) : now.Reward ?? "";
            row.Count.color = done ? UiFactory.Mint : started ? UiFactory.Paper : UiFactory.Gold;
            UiFactory.SetBar(row.Fill, now.Goal > 0 ? (float)now.Progress / now.Goal : 0f);
            row.Fill.transform.parent.gameObject.SetActive(started);
            row.Back.color = done ? doneColor : UiFactory.HudSlab;
            if (!done || !same || wasDone) return false;
            row.Flash = FlashSeconds;
            return true;
        }
    }

    /// <summary>Slides in at the left when a trick beats every one before it.</summary>
    internal sealed class BestTrickCard
    {
        const float Seconds = 3.6f, RestX = 40f, HiddenX = -480f, RestY = -90f;
        readonly RectTransform rect;
        readonly CanvasGroup group;
        readonly TrickLine line;
        float age = Seconds;
        int announced;

        public BestTrickCard(Transform parent)
        {
            FacetPanel panel = UiFactory.MakePanel("BestTrick", parent, PanelStyle.Slab, new Color(0.1f, 0.08f, 0.11f, 0.72f));
            rect = panel.rectTransform;
            UiFactory.Place(rect, new Vector2(0, 0.5f), new Vector2(HiddenX, RestY), new Vector2(420, 152));
            group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Text words = UiFactory.MakeText("Tag", rect, "YOUR BEST TRICK YET", UiFactory.Small, UiFactory.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(words.rectTransform, new Vector2(0, 1), new Vector2(20, -10), new Vector2(380, 26));
            line = new TrickLine(rect, new Vector2(20, -36), 380f);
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
            rect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(HiddenX, RestX, eased), RestY);
            group.alpha = Mathf.Clamp01((Seconds - age) / 0.4f);
        }
    }

    /// <summary>A trick's name over its base score, multiplier, paid score and landing, each in its own place.</summary>
    internal sealed class TrickLine
    {
        /// <summary>Same limit as the Run module's clean landing.</summary>
        public const float CleanLanding = 0.85f;
        readonly Text name, basis, times, paid, landing;

        public TrickLine(Transform parent, Vector2 position, float width)
        {
            var topLeft = new Vector2(0, 1);
            name = UiFactory.MakeText("Name", parent, "", UiFactory.Strong, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(name.rectTransform, topLeft, position, new Vector2(width, 40));
            UiFactory.Fit(name, UiFactory.Small);
            float each = width / 4f;
            basis = Cell(parent, "BASE", position, 0, each);
            times = Cell(parent, "COMBO", position, 1, each);
            paid = Cell(parent, "PAID", position, 2, each);
            landing = Cell(parent, "LANDING", position, 3, each);
        }

        static Text Cell(Transform parent, string label, Vector2 position, int index, float width)
        {
            var topLeft = new Vector2(0, 1);
            Text caption = UiFactory.MakeText("Label", parent, label, UiFactory.Small, UiFactory.Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(caption.rectTransform, topLeft, position + new Vector2(index * width, -42), new Vector2(width - 6f, 26));
            Text value = UiFactory.MakeText("Value", parent, "", 24, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(value.rectTransform, topLeft, position + new Vector2(index * width, -66), new Vector2(width - 6f, 34));
            UiFactory.Fit(value, UiFactory.Small);
            return value;
        }

        public void Show(TrickEntry entry)
        {
            bool any = Exists(entry);
            name.text = any ? entry.Title : "None yet";
            basis.text = any ? Hud.Format(entry.BaseScore) : "-";
            times.text = any ? Hud.Times(entry.Multiplier) : "-";
            paid.text = any ? Hud.Format(entry.FinalScore) : "-";
            landing.text = any ? Landing(entry) : "-";
            landing.color = any ? LandingInk(entry) : UiFactory.Paper;
        }

        public static bool Exists(TrickEntry entry) => entry != null && !string.IsNullOrEmpty(entry.Name);
        public static string Landing(TrickEntry entry) => entry.Cleanliness >= CleanLanding ? "CLEAN" : "ROUGH";
        public static Color LandingInk(TrickEntry entry) => entry.Cleanliness >= CleanLanding ? UiFactory.Mint : UiFactory.Ember;
    }
}
