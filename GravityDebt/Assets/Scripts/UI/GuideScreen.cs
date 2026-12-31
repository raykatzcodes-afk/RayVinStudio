using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>The trick list, a page at a time, and the controls.</summary>
    internal sealed class GuideScreen : Page
    {
        const int RowsPerPage = 11;
        const float Width = 1240f;

        readonly TabBar tabs;
        readonly GameObject tricks, controls;
        readonly Text[,] cells = new Text[RowsPerPage, 3];
        readonly GameObject[] stripes = new GameObject[RowsPerPage];
        readonly Text pageText;
        readonly Button back, previous, next;
        IReadOnlyList<(string Trick, string Gamepad, string Keyboard)> rows;
        int page;

        public GuideScreen(Transform parent, Action goBack)
        {
            Screen = new UiScreen("Guide", parent, UiFactory.Backdrop, 0.1f);
            var topLeft = new Vector2(0, 1);
            FacetPanel panel = UiFactory.MakePanel("Panel", Screen.Root, PanelStyle.Plank, UiFactory.Panel);
            UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, 960));
            Text title = UiFactory.MakeText("Title", panel.transform, "TRICK GUIDE", 58, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            UiFactory.Place(title.rectTransform, topLeft, new Vector2(44, -26), new Vector2(620, 70));

            FacetPanel sheet = UiFactory.MakePanel("Sheet", panel.transform, PanelStyle.Parchment, UiFactory.Parchment);
            UiFactory.Place(sheet.rectTransform, topLeft, new Vector2(36, -116), new Vector2(Width - 72, 730));

            RectTransform list = UiFactory.NewRect("Tricks", sheet.transform);
            UiFactory.Stretch(list);
            tricks = list.gameObject;
            AddRow(list, -24, "TRICK", "GAMEPAD", "KEYBOARD", 24, null);
            for (int i = 0; i < RowsPerPage; i++) AddRow(list, -72 - i * 58, "", "", "", 26, i);
            controls = ControlsList.Build(sheet.transform, new Vector2(40, -24), 1080f, 27, UiFactory.ParchmentInk, UiFactory.Night);

            back = UiFactory.MakeButton("Back", panel.transform, "BACK", () => goBack());
            UiFactory.Place((RectTransform)back.transform, topLeft, new Vector2(40, -864), new Vector2(340, 70));
            previous = UiFactory.MakeButton("Previous", panel.transform, "PREVIOUS", () => Turn(-1));
            UiFactory.Place((RectTransform)previous.transform, topLeft, new Vector2(600, -864), new Vector2(230, 70));
            pageText = UiFactory.MakeText("Page", panel.transform, "", 26, UiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Place(pageText.rectTransform, topLeft, new Vector2(836, -864), new Vector2(120, 70));
            next = UiFactory.MakeButton("Next", panel.transform, "NEXT", () => Turn(1));
            UiFactory.Place((RectTransform)next.transform, topLeft, new Vector2(962, -864), new Vector2(230, 70));

            tabs = new TabBar(panel.transform, new Vector2(700, -34), Width - 740, 56, new[] { "TRICKS", "CONTROLS" }, _ => Fill());
            Screen.First = back;
            Fill();
        }

        void AddRow(Transform parent, float y, string trick, string gamepad, string keyboard, int size, int? index)
        {
            Transform host = parent;
            if (index.HasValue)
            {
                Image stripe = UiFactory.MakeFlat("Row", parent, new Color(0.45f, 0.3f, 0.15f, index.Value % 2 == 0 ? 0.12f : 0f));
                UiFactory.Place(stripe.rectTransform, new Vector2(0, 1), new Vector2(24, y), new Vector2(Width - 120, 54));
                stripes[index.Value] = stripe.gameObject;
                host = stripe.transform;
            }
            float[] x = { 20, 330, 740 }, width = { 300, 400, 370 };
            string[] words = { trick, gamepad, keyboard };
            for (int c = 0; c < 3; c++)
            {
                Text cell = UiFactory.MakeText("Cell", host, words[c], size, c == 0 && index.HasValue ? UiFactory.Night : UiFactory.ParchmentInk,
                    TextAnchor.MiddleLeft, c == 0 || !index.HasValue ? FontStyle.Bold : FontStyle.Normal);
                UiFactory.Place(cell.rectTransform, new Vector2(0, 1), index.HasValue ? new Vector2(x[c], -2) : new Vector2(x[c] + 24, y),
                    new Vector2(width[c], index.HasValue ? 50 : 40));
                UiFactory.Fit(cell, 14);
                if (index.HasValue) cells[index.Value, c] = cell;
            }
        }

        public void SetRows(IReadOnlyList<(string Trick, string Gamepad, string Keyboard)> newRows)
        {
            rows = newRows;
            page = 0;
            Fill();
        }

        int PageCount => rows == null || rows.Count == 0 ? 1 : (rows.Count + RowsPerPage - 1) / RowsPerPage;

        void Turn(int step)
        {
            page = (page + step + PageCount) % PageCount;
            Fill();
        }

        void Fill()
        {
            bool showTricks = tabs == null || tabs.Current == 0;
            tricks.SetActive(showTricks);
            controls.SetActive(!showTricks);
            int count = rows != null ? rows.Count : 0;
            for (int i = 0; i < RowsPerPage; i++)
            {
                int at = page * RowsPerPage + i;
                stripes[i].SetActive(at < count || (count == 0 && i == 0));
                cells[i, 0].text = at < count ? rows[at].Trick ?? "" : count == 0 && i == 0 ? "No tricks listed" : "";
                cells[i, 1].text = at < count ? rows[at].Gamepad ?? "" : "";
                cells[i, 2].text = at < count ? rows[at].Keyboard ?? "" : "";
            }

            bool turning = showTricks && PageCount > 1;
            previous.gameObject.SetActive(turning);
            next.gameObject.SetActive(turning);
            pageText.text = turning ? Hud.Format(page + 1) + " / " + Hud.Format(PageCount) : "";
            Selectable up = tabs?.Active;
            UiFactory.Link(back, up, null, turning ? next : null, turning ? previous : null);
            UiFactory.Link(previous, up, null, back, next);
            UiFactory.Link(next, up, null, previous, back);
            tabs?.Link(back);
        }

        public override void Open()
        {
            page = 0;
            tabs.Show(0);
            base.Open();
            Screen.Resume = PageCount > 1 ? next : back;
        }

        public override void Tick()
        {
            base.Tick();
            tabs.Tick();
        }
    }

    /// <summary>The controls from DESIGN.md, "Second pass".</summary>
    internal static class ControlsList
    {
        const string Actions = "\nSteer, spin in the air\nPush, right / left foot\nBrake, + steer to slide\nOllie\nNollie\nPick the flip\nGrab\nManual / nose manual\nBoost, air dash\nGlide\nReset\nSound on / off\nPause";
        const string Pad = "GAMEPAD\nLeft stick\nA / X\nB\nR stick down, flick up\nR stick up, flick down\nAngle of the flick\nLT / RT + stick\nR stick a little down / up\nRB\nLB\nY\n-\nStart";
        const string Keys = "KEYBOARD\nA / D\nW\nS\nHold, release Space\n-\nArrow keys\nC / V\n-\nShift\nF\nR\nM\nEsc";

        public static GameObject Build(Transform parent, Vector2 position, float width, int size, Color label, Color value)
        {
            RectTransform root = UiFactory.NewRect("Controls", parent);
            UiFactory.Place(root, new Vector2(0, 1), position, new Vector2(width, 680));
            Column(root, 0f, width * 0.37f, Actions, size, label);
            Column(root, width * 0.38f, width * 0.35f, Pad, size, value);
            Column(root, width * 0.74f, width * 0.26f, Keys, size, value);
            return root.gameObject;
        }

        static void Column(Transform parent, float x, float width, string lines, int size, Color color)
        {
            Text column = UiFactory.MakeText("Column", parent, lines, size, color, TextAnchor.UpperLeft, FontStyle.Bold);
            column.lineSpacing = 1.5f;
            UiFactory.Place(column.rectTransform, new Vector2(0, 1), new Vector2(x, 0), new Vector2(width, 680));
        }
    }
}
