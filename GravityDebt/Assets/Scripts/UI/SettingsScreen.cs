using System;
using System.Collections.Generic;
using System.Globalization;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>Everything in GameSettings, in four tabs. Sits on the left so the change can be seen beside it.</summary>
    internal sealed class SettingsScreen : Page
    {
        const float Width = 900f, RowHeight = 78f, SaveEvery = 0.1f;

        readonly TabBar tabs;
        readonly List<OptionRow>[] groups;
        readonly GameObject[] holders;
        readonly Button reset, back;
        readonly Text hint;
        GameObject hintFor;
        bool dirty;
        float nextApply;

        public SettingsScreen(Transform parent, Action goBack)
        {
            Screen = new UiScreen("Settings", parent, new Color(0.1f, 0.08f, 0.09f, 0.35f), 0.1f);
            var topLeft = new Vector2(0, 1);
            FacetPanel panel = UiFactory.MakePanel("Panel", Screen.Root, PanelStyle.Stone, UiFactory.Slab);
            UiFactory.Place(panel.rectTransform, new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(Width, 900));
            Text title = UiFactory.MakeText("Title", panel.transform, "SETTINGS", 60, UiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            UiFactory.Place(title.rectTransform, topLeft, new Vector2(44, -34), new Vector2(600, 70));

            string[] names = { "SOUND", "CAMERA", "RIDING", "DISPLAY" };
            groups = new List<OptionRow>[names.Length];
            holders = new GameObject[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                RectTransform holder = UiFactory.NewRect("Group " + names[i], panel.transform);
                UiFactory.Place(holder, topLeft, new Vector2(40, -206), new Vector2(Width - 80, 470));
                holders[i] = holder.gameObject;
                groups[i] = new List<OptionRow>();
            }

            Func<float, string> percent = v => Mathf.RoundToInt(v * 100f).ToString(CultureInfo.InvariantCulture) + "%";
            Add(0, OptionRow.Toggle(holders[0].transform, "Sound", "Everything on or off. M does the same while you ride.",
                () => !GameSettings.Muted, v => { GameSettings.Muted = !v; Touch(); }));
            Add(0, OptionRow.Slider(holders[0].transform, "Overall volume", "How loud the whole game is.", 0f, 1f, 0.05f,
                () => GameSettings.MasterVolume, v => { GameSettings.MasterVolume = v; Touch(); }, percent));
            Add(0, OptionRow.Slider(holders[0].transform, "Music", "The slow notes behind each place.", 0f, 1f, 0.05f,
                () => GameSettings.MusicVolume, v => { GameSettings.MusicVolume = v; Touch(); }, percent));
            Add(0, OptionRow.Slider(holders[0].transform, "Effects", "Wheels, wind, landings, coins and menus.", 0f, 1f, 0.05f,
                () => GameSettings.EffectsVolume, v => { GameSettings.EffectsVolume = v; Touch(); }, percent));

            Add(1, OptionRow.Slider(holders[1].transform, "Field of view", "Wider shows more and feels faster.", 50f, 95f, 1f,
                () => GameSettings.FieldOfView, v => { GameSettings.FieldOfView = v; Touch(); },
                v => Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture) + "°"));
            Add(1, OptionRow.Slider(holders[1].transform, "Camera distance", "How far behind the board the camera follows.", 3f, 8f, 0.1f,
                () => GameSettings.CameraDistance, v => { GameSettings.CameraDistance = v; Touch(); },
                v => v.ToString("0.0", CultureInfo.InvariantCulture) + " m"));
            Add(1, OptionRow.Toggle(holders[1].transform, "Camera shake", "Jolts on hard landings and hits.",
                () => GameSettings.CameraShake, v => { GameSettings.CameraShake = v; Touch(); }));

            Add(2, OptionRow.Slider(holders[2].transform, "Flick sensitivity", "Higher needs a smaller flick of the right stick.", 0.5f, 1.5f, 0.05f,
                () => GameSettings.FlickSensitivity, v => { GameSettings.FlickSensitivity = v; Touch(); }, percent));
            Add(2, OptionRow.Slider(holders[2].transform, "Steering", "How sharply the board answers the left stick.", 0.5f, 1.5f, 0.05f,
                () => GameSettings.SteerSensitivity, v => { GameSettings.SteerSensitivity = v; Touch(); }, percent));
            Add(2, OptionRow.Choice(holders[2].transform, "Landing help", "Relaxed straightens you out before you touch down. Strict leaves it to you.",
                new[] { "Relaxed", "Standard", "Strict" }, () => (int)GameSettings.LandingHelp,
                v => { GameSettings.LandingHelp = (LandingHelp)v; Touch(); }));
            Add(2, OptionRow.Choice(holders[2].transform, "Stance", "Goofy leads with the right foot and mirrors the flip flicks.",
                new[] { "Regular", "Goofy" }, () => GameSettings.Goofy ? 1 : 0, v => { GameSettings.Goofy = v == 1; Touch(); }));
            Add(2, OptionRow.Toggle(holders[2].transform, "Trick reminders", "A few tricks in the corner while you ride.",
                () => GameSettings.ShowTrickGuide, v => { GameSettings.ShowTrickGuide = v; Touch(); }));

            Add(3, OptionRow.Toggle(holders[3].transform, "Fullscreen", "Off plays in a window.",
                () => GameSettings.Fullscreen, v => { GameSettings.Fullscreen = v; Touch(); }));
            Add(3, OptionRow.Toggle(holders[3].transform, "Vertical sync", "Stops tearing. Off can feel quicker.",
                () => GameSettings.VSync, v => { GameSettings.VSync = v; Touch(); }));
            Add(3, OptionRow.Choice(holders[3].transform, "Quality", "Lower it if the game runs slowly.",
                new[] { "Low", "Medium", "High" }, () => GameSettings.Quality, v => { GameSettings.Quality = v; Touch(); }));

            FacetPanel note = UiFactory.MakePanel("Hint", panel.transform, PanelStyle.Parchment, UiFactory.Parchment);
            UiFactory.Place(note.rectTransform, topLeft, new Vector2(40, -690), new Vector2(Width - 80, 76));
            hint = UiFactory.MakeText("Text", note.transform, "", 26, UiFactory.ParchmentInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Stretch(hint.rectTransform, 14f);
            UiFactory.Fit(hint, 16);

            back = UiFactory.MakeButton("Back", panel.transform, "BACK", () => goBack());
            UiFactory.Place((RectTransform)back.transform, topLeft, new Vector2(40, -788), new Vector2(400, 74));
            reset = UiFactory.MakeButton("Reset", panel.transform, "RESET TO DEFAULTS", Reset);
            UiFactory.Place((RectTransform)reset.transform, topLeft, new Vector2(460, -788), new Vector2(400, 74));

            tabs = new TabBar(panel.transform, new Vector2(40, -124), Width - 80, 58, names, ShowGroup);
            ShowGroup(0);
        }

        void Add(int group, OptionRow row)
        {
            UiFactory.Place((RectTransform)row.transform, new Vector2(0, 1), new Vector2(0, -groups[group].Count * (RowHeight + 12f)),
                new Vector2(Width - 80, RowHeight));
            groups[group].Add(row);
        }

        void ShowGroup(int index)
        {
            for (int i = 0; i < holders.Length; i++) holders[i].SetActive(i == index);
            List<OptionRow> rows = groups[index];
            for (int i = 0; i < rows.Count; i++)
                UiFactory.Link(rows[i], i > 0 ? rows[i - 1] : (Selectable)tabs?.Active, i + 1 < rows.Count ? rows[i + 1] : (Selectable)back, null, null);
            Selectable last = rows[rows.Count - 1];
            UiFactory.Link(back, last, null, reset, reset);
            UiFactory.Link(reset, last, null, back, back);
            tabs?.Link(rows[0]);
            Screen.First = rows[0];
        }

        public override void Open()
        {
            tabs.Show(0);
            base.Open();
        }

        public override void Tick()
        {
            base.Tick();
            if (tabs.Tick()) UiScreen.Select(Screen.First);
            // Also follows changes made elsewhere, such as the mute key.
            foreach (OptionRow row in groups[tabs.Current]) row.Refresh();
            // Dragging a slider changes values every frame; saving that often would be wasteful.
            if (dirty && Time.unscaledTime >= nextApply) ApplyNow();

            EventSystem system = EventSystem.current;
            GameObject selected = system != null ? system.currentSelectedGameObject : null;
            if (selected == hintFor) return;
            hintFor = selected;
            OptionRow focused = selected != null ? selected.GetComponent<OptionRow>() : null;
            hint.text = focused != null ? focused.Hint : "Left and right change a setting. Q / E or the bumpers switch tabs.";
        }

        public override void Close()
        {
            if (dirty) ApplyNow();
            base.Close();
        }

        void Touch() => dirty = true;

        void ApplyNow()
        {
            dirty = false;
            nextApply = Time.unscaledTime + SaveEvery;
            GameSettings.Apply();
        }

        void Reset()
        {
            dirty = false;
            GameSettings.ResetToDefaults();
        }
    }
}
