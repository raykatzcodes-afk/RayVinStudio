using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>How the run went: this run beside the all-time bests, and the best line trick by trick.</summary>
    internal sealed class EndScreen
    {
        const int Rows = 4;

        public readonly UiScreen Screen;
        readonly Text title, sub, facts;
        readonly Text[] now = new Text[Rows], ever = new Text[Rows];
        readonly GameObject[] marks = new GameObject[Rows + 1];
        readonly TrickLine runTrick, everTrick;
        readonly LineList line;

        public EndScreen(Transform parent, Action newRun, Action toMenu)
        {
            Screen = new UiScreen("End", parent, new Color(0.1f, 0.08f, 0.09f, 0.72f), 0.6f);
            Transform root = Screen.Root;
            var top = new Vector2(0.5f, 1f);
            var topLeft = new Vector2(0, 1);
            var topRight = new Vector2(1, 1);
            title = UiFactory.Outlined(UiFactory.MakeText("Title", root, "", 96, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic), 4f);
            UiFactory.Place(title.rectTransform, top, new Vector2(0, -44), new Vector2(1500, 112));
            sub = UiFactory.Outlined(UiFactory.MakeText("Sub", root, "", 30, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold), 2f);
            UiFactory.Place(sub.rectTransform, top, new Vector2(0, -158), new Vector2(1500, 40));

            FacetPanel stats = UiFactory.MakePanel("Stats", root, PanelStyle.Parchment, UiFactory.Parchment);
            UiFactory.Place(stats.rectTransform, top, new Vector2(-452, -218), new Vector2(860, 690));
            Heading(stats.transform, "THIS RUN", 340f);
            Heading(stats.transform, "ALL TIME", 520f);
            string[] labels = { "Score", "Best line", "Longest combo", "District reached" };
            for (int i = 0; i < Rows; i++)
            {
                float y = -58f - i * 52f;
                Text label = UiFactory.MakeText("Label", stats.transform, labels[i], 28, UiFactory.ParchmentInk, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiFactory.Place(label.rectTransform, topLeft, new Vector2(34, y), new Vector2(300, 44));
                now[i] = Value(stats.transform, new Vector2(340, y));
                ever[i] = Value(stats.transform, new Vector2(520, y));
                marks[i] = Mark(stats.transform, new Vector2(-30, y - 4f));
            }
            Text runLabel = UiFactory.MakeText("Label", stats.transform, "BEST TRICK THIS RUN", 20, UiFactory.ParchmentInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(runLabel.rectTransform, topLeft, new Vector2(34, -284), new Vector2(500, 28));
            marks[Rows] = Mark(stats.transform, new Vector2(-30, -282));
            runTrick = new TrickLine(stats.transform, new Vector2(34, -312), 790f);
            Text everLabel = UiFactory.MakeText("Label", stats.transform, "BEST TRICK OF ALL TIME", 20, UiFactory.ParchmentInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(everLabel.rectTransform, topLeft, new Vector2(34, -450), new Vector2(500, 28));
            everTrick = new TrickLine(stats.transform, new Vector2(34, -478), 790f);
            facts = UiFactory.MakeText("Facts", stats.transform, "", 26, UiFactory.ParchmentInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(facts.rectTransform, topLeft, new Vector2(34, -626), new Vector2(790, 40));
            UiFactory.Fit(facts, 16);

            line = LineList.Make(root);
            UiFactory.Place((RectTransform)line.transform, top, new Vector2(452, -218), new Vector2(860, 690));

            Button retry = UiFactory.MakeButton("Retry", root, "NEW RUN", () => newRun());
            UiFactory.Place((RectTransform)retry.transform, top, new Vector2(-240, -938), new Vector2(440, 88));
            Button leave = UiFactory.MakeButton("Menu", root, "MAIN MENU", () => toMenu());
            UiFactory.Place((RectTransform)leave.transform, top, new Vector2(240, -938), new Vector2(440, 88));
            UiFactory.Link(retry, line, null, leave, leave);
            UiFactory.Link(leave, line, null, retry, retry);
            UiFactory.Link(line, null, retry, null, null);
            Screen.First = retry;
        }

        static void Heading(Transform parent, string words, float x)
        {
            Text text = UiFactory.MakeText("Heading", parent, words, 20, UiFactory.ParchmentInk, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Place(text.rectTransform, new Vector2(0, 1), new Vector2(x, -22), new Vector2(160, 30));
        }

        static Text Value(Transform parent, Vector2 position)
        {
            Text text = UiFactory.MakeText("Value", parent, "", 30, UiFactory.Night, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Place(text.rectTransform, new Vector2(0, 1), position, new Vector2(160, 44));
            return UiFactory.Fit(text, 16);
        }

        internal static GameObject Mark(Transform parent, Vector2 position)
        {
            FacetPanel tag = UiFactory.MakePanel("NewBest", parent, PanelStyle.Block, UiFactory.Gold);
            UiFactory.Place(tag.rectTransform, new Vector2(1, 1), position, new Vector2(124, 36));
            Text words = UiFactory.MakeText("Text", tag.transform, "NEW BEST", 19, UiFactory.Night, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            UiFactory.Stretch(words.rectTransform);
            return tag.gameObject;
        }

        public void Fill(bool won, IRunDirector director, int runScore, int tricks, int bails)
        {
            title.text = won ? "PAID IN FULL" : "GRAVITY COLLECTS";
            title.color = won ? UiFactory.Gold : UiFactory.Alarm;
            sub.text = won ? "Every district crossed. The sky is yours." : "The run is over, but your credit is still good.";

            RunRecap recap = director.Recap;
            PlayerRecords records = director.Records;
            now[0].text = Hud.Format(runScore);
            now[1].text = recap != null ? Hud.Format(recap.BestLineScore) : "-";
            now[2].text = recap != null ? Hud.Format(recap.LongestCombo) : "-";
            now[3].text = Hud.Format(director.Depth);
            ever[0].text = records != null ? Hud.Format(records.BestRunScore) : "-";
            ever[1].text = records != null ? Hud.Format(records.BestLineScore) : "-";
            ever[2].text = records != null ? Hud.Format(records.LongestCombo) : "-";
            ever[3].text = records != null ? Hud.Format(records.DeepestDistrict) : "-";
            marks[0].SetActive(recap != null && recap.NewBestRun);
            marks[1].SetActive(recap != null && recap.NewBestLine);
            marks[2].SetActive(recap != null && recap.NewLongestCombo);
            marks[3].SetActive(false);   // the recap does not say
            marks[Rows].SetActive(recap != null && recap.NewBestTrick);
            runTrick.Show(recap?.BestTrick);
            everTrick.Show(records?.BestTrick);
            facts.text = Hud.Format(tricks) + (tricks == 1 ? " trick" : " tricks") + " landed     " + Hud.Format(bails)
                + (bails == 1 ? " bail     " : " bails     ") + Hud.Format(director.Coins) + (director.Coins == 1 ? " coin" : " coins");
            line.Show(recap);
        }
    }

    /// <summary>
    /// The best line in order. When it is longer than the panel, up and down (or the wheel) scroll it while it is
    /// highlighted; down on the last row moves on to the buttons.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class LineList : Selectable, IScrollHandler
    {
        const int Rows = 10;
        static readonly float[] left = { 26, 78, 420, 530, 630, 720 }, width = { 46, 334, 104, 92, 84, 110 };

        readonly Text[,] cells = new Text[Rows, 6];
        readonly GameObject[] stripes = new GameObject[Rows];
        IReadOnlyList<TrickEntry> entries;
        Text total, range;
        GameObject mark, empty;
        Image more, less;
        int first;

        int Last => entries == null ? 0 : Mathf.Max(0, entries.Count - Rows);

        public static LineList Make(Transform parent)
        {
            FacetPanel panel = UiFactory.MakePanel("BestLine", parent, PanelStyle.Stone, UiFactory.Slab);
            panel.raycastTarget = true;
            var list = panel.gameObject.AddComponent<LineList>();
            list.targetGraphic = panel;
            list.transition = Transition.None;
            panel.gameObject.AddComponent<FocusStyle>().Configure(panel, UiFactory.Slab, new Color(0.31f, 0.27f, 0.25f, 0.97f), null, Color.white, Color.white, 1f);
            list.Build(panel.transform);
            return list;
        }

        void Build(Transform root)
        {
            var topLeft = new Vector2(0, 1);
            Text heading = UiFactory.MakeText("Heading", root, "BEST LINE", 38, UiFactory.Gold, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            UiFactory.Place(heading.rectTransform, topLeft, new Vector2(34, -24), new Vector2(230, 50));
            total = UiFactory.MakeText("Total", root, "", 26, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(total.rectTransform, topLeft, new Vector2(270, -28), new Vector2(410, 44));
            UiFactory.Fit(total, 15);
            mark = EndScreen.Mark(root, new Vector2(-28, -30));

            string[] names = { "", "TRICK", "LANDING", "BASE", "COMBO", "PAID" };
            for (int c = 0; c < 6; c++) Cell(root, c, -80f, 28f, names[c], 17, UiFactory.Muted);
            for (int i = 0; i < Rows; i++)
            {
                Image stripe = UiFactory.MakeFlat("Row", root, new Color(1f, 1f, 1f, i % 2 == 0 ? 0.07f : 0.02f));
                UiFactory.Place(stripe.rectTransform, topLeft, new Vector2(20, -112 - i * 52), new Vector2(820, 49));
                stripes[i] = stripe.gameObject;
                for (int c = 0; c < 6; c++)
                    cells[i, c] = Cell(stripe.transform, c, 0f, 49f, "", c == 1 ? 24 : 22, c == 5 ? UiFactory.Gold : c == 0 ? UiFactory.Muted : UiFactory.Paper);
            }
            Text none = UiFactory.MakeText("Empty", root, "No line this time.\nLand tricks close together to build one.", 28, UiFactory.Muted);
            UiFactory.Place(none.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 100));
            empty = none.gameObject;
            range = UiFactory.MakeText("Range", root, "", 20, UiFactory.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(range.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(560, 30));
            less = Arrow(root, -320f, 0f);
            more = Arrow(root, 320f, 180f);
        }

        static Text Cell(Transform parent, int column, float y, float height, string words, int size, Color color)
        {
            Text text = UiFactory.MakeText("Cell", parent, words, size, color, column <= 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, FontStyle.Bold);
            // Rows start 20 in from the panel, and hold their own cells.
            float x = left[column] - (y < 0f ? 0f : 20f);
            UiFactory.Place(text.rectTransform, new Vector2(0, 1), new Vector2(x, y), new Vector2(width[column], height));
            return UiFactory.Fit(text, 12);
        }

        static Image Arrow(Transform parent, float x, float angle)
        {
            Image arrow = UiFactory.MakeIcon("Arrow", parent, UiFactory.ArrowSprite, UiFactory.Gold);
            UiFactory.Place(arrow.rectTransform, new Vector2(0.5f, 0f), new Vector2(x, 35), new Vector2(24, 24));
            arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
            return arrow;
        }

        public void Show(RunRecap recap)
        {
            entries = recap?.BestLine;
            first = 0;
            int count = entries != null ? entries.Count : 0;
            total.text = count == 0 ? "" : Hud.Format(count) + (count == 1 ? " trick, " : " tricks, ") + Hud.Format(recap.BestLineScore) + " paid";
            mark.SetActive(count > 0 && recap.NewBestLine);
            empty.SetActive(count == 0);
            // Nothing to scroll: the highlight skips it.
            interactable = Last > 0;
            Fill();
        }

        void Fill()
        {
            int count = entries != null ? entries.Count : 0;
            for (int i = 0; i < Rows; i++)
            {
                TrickEntry entry = first + i < count ? entries[first + i] : null;
                stripes[i].SetActive(entry != null);
                if (entry == null) continue;
                cells[i, 0].text = Hud.Format(first + i + 1);
                cells[i, 1].text = entry.Name ?? "";
                cells[i, 2].text = TrickLine.Landing(entry);
                cells[i, 2].color = entry.Cleanliness >= TrickLine.CleanLanding ? UiFactory.Mint : UiFactory.Ember;
                cells[i, 3].text = Hud.Format(entry.BaseScore);
                cells[i, 4].text = Hud.Times(entry.Multiplier);
                cells[i, 5].text = Hud.Format(entry.FinalScore);
            }
            bool scrolls = Last > 0;
            range.text = scrolls ? "Tricks " + Hud.Format(first + 1) + " to " + Hud.Format(Mathf.Min(count, first + Rows)) + " of " + Hud.Format(count) : "";
            less.enabled = scrolls && first > 0;
            more.enabled = scrolls && first < Last;
        }

        bool ScrollBy(int step)
        {
            int next = Mathf.Clamp(first + step, 0, Last);
            if (next == first) return false;
            first = next;
            Fill();
            UiSignals.Raise(UiSound.Move);
            return true;
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (IsActive() && IsInteractable())
            {
                if (eventData.moveDir == MoveDirection.Up && ScrollBy(-1)) return;
                if (eventData.moveDir == MoveDirection.Down && ScrollBy(1)) return;
            }
            base.OnMove(eventData);
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (!IsActive() || !IsInteractable() || Mathf.Approximately(eventData.scrollDelta.y, 0f)) return;
            ScrollBy(eventData.scrollDelta.y > 0f ? -1 : 1);
        }
    }

    /// <summary>All-time bests on the main menu.</summary>
    internal sealed class RecordsPanel
    {
        readonly Text[] values = new Text[4];
        readonly Text trick, trickScore;
        int run = -1, line = -1, combo = -1, depth = -1, trickPaid = -1;

        public RecordsPanel(Transform parent, Vector2 position, Vector2 size)
        {
            var topLeft = new Vector2(0, 1);
            FacetPanel panel = UiFactory.MakePanel("Records", parent, PanelStyle.Parchment, UiFactory.Parchment);
            UiFactory.Place(panel.rectTransform, new Vector2(1, 1), position, size);
            string[] labels = { "BEST RUN", "BEST LINE", "LONGEST COMBO", "DEEPEST DISTRICT" };
            float each = (size.x - 56f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                Text label = UiFactory.MakeText("Label", panel.transform, labels[i], 18, UiFactory.ParchmentInk, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiFactory.Place(label.rectTransform, topLeft, new Vector2(28 + i * each, -18), new Vector2(each - 10f, 26));
                values[i] = UiFactory.MakeText("Value", panel.transform, "", 38, UiFactory.Night, TextAnchor.MiddleLeft, FontStyle.Bold);
                UiFactory.Place(values[i].rectTransform, topLeft, new Vector2(28 + i * each, -44), new Vector2(each - 10f, 48));
                UiFactory.Fit(values[i], 18);
            }
            Text caption = UiFactory.MakeText("Label", panel.transform, "BEST TRICK", 18, UiFactory.ParchmentInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(caption.rectTransform, topLeft, new Vector2(28, -102), new Vector2(130, 40));
            trick = UiFactory.MakeText("Trick", panel.transform, "", 26, UiFactory.Night, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Place(trick.rectTransform, topLeft, new Vector2(160, -102), new Vector2(size.x - 550f, 40));
            UiFactory.Fit(trick, 14);
            trickScore = UiFactory.MakeText("Score", panel.transform, "", 24, UiFactory.ParchmentInk, TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.Place(trickScore.rectTransform, new Vector2(1, 1), new Vector2(-28, -102), new Vector2(350, 40));
            UiFactory.Fit(trickScore, 13);
        }

        /// <summary>Cheap when nothing changed.</summary>
        public void Refresh(PlayerRecords records)
        {
            if (records == null) return;
            Put(0, records.BestRunScore, ref run);
            Put(1, records.BestLineScore, ref line);
            Put(2, records.LongestCombo, ref combo);
            Put(3, records.DeepestDistrict, ref depth);
            TrickEntry best = records.BestTrick;
            int paid = TrickLine.Exists(best) ? best.FinalScore : 0;
            if (paid == trickPaid) return;
            trickPaid = paid;
            trick.text = paid > 0 ? best.Name : "Nothing here yet. Your first run sets them all.";
            trickScore.text = paid > 0 ? "base " + Hud.Format(best.BaseScore) + "    " + Hud.Times(best.Multiplier) + "    paid " + Hud.Format(paid) : "";
        }

        void Put(int index, int value, ref int shown)
        {
            if (value == shown) return;
            shown = value;
            values[index].text = value > 0 ? Hud.Format(value) : "-";
        }
    }
}
