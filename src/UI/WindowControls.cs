using BagOfTricks.Core;
using BagOfTricks.Debug;
using BagOfTricks.Keybinds;
using BagOfTricks.Meta;
using BagOfTricks.Storage;
using BepInEx.Logging;
using System;
using UnityEngine;
using static BagOfTricks.UI.Styles;

namespace BagOfTricks.UI
{
    internal sealed partial class WindowControls : IDisposable
    {
        private const int WindowId = 0x426F54;
        private const float Width = 900, Height = 556, BodyWidth = 652, BodyHeight = 422;
        private enum Page { Cheats, Stats, Movement, Achievements, Keys, Logs }
        private static readonly string[] PageNames = { "Cheats", "Characters", "Movement", "Achievements", "Keybinds", "Logs" };

        private readonly Settings settings;
        private readonly KeybindHandler keys;
        private readonly Cheats cheats;
        private readonly Party party;
        private readonly MenuInput input = new MenuInput();
        private readonly Achievements achievements = new Achievements();
        private Styles style;
        private Page page;
        private Rect rect;
        private int screenWidth, screenHeight;
        private bool clearFocus;
        private Vector2 logScroll;

        public bool Visible { get; private set; }
        public bool Typing { get; private set; }

        public WindowControls(Settings settings, KeybindHandler keys, Cheats cheats, Party party)
        {
            this.settings = settings;
            this.keys = keys;
            this.cheats = cheats;
            this.party = party;
        }

        public void Open()
        {
            if (Visible)
                return;
            Visible = true;
            clearFocus = true;
            copperText = settings.Copper.Value.ToString();
            runText = Settings.FormatSpeed(settings.Run.Value);
            walkText = Settings.FormatSpeed(settings.Walk.Value);
            stealthText = Settings.FormatSpeed(settings.Stealth.Value);
            input.Capture();
        }

        public void Close()
        {
            if (!Visible)
                return;
            Visible = Typing = false;
            input.Release();
            keys.Cancel();
            achievements.Clear();
            CancelScoreEdit();
            scoreTabHeld = false;
            selectedMember = 0;
        }

        public void Back()
        {
            if (keys.Editing >= 0)
                keys.Cancel();
            else if (EditingScore)
            {
                CancelScoreEdit();
                clearFocus = true;
            }
            else if (achievements.Pending != null)
                achievements.Select(null);
            else
                Close();
        }

        public void Dispose()
        {
            Close();
            style?.Dispose();
        }

        public void Draw()
        {
            // Read Tab before Unity's window or its text editor can redirect focus.
            if (page == Page.Stats && HandleScoreTabEvent())
                return;
            if (keys.Editing >= 0 && Event.current.type == EventType.KeyDown)
            {
                keys.Capture(Event.current.keyCode);
                Event.current.Use();
            }

            style ??= new Styles();
            float scale = Mathf.Min(Mathf.Max(1, Screen.height / 1000f),
                Mathf.Min(Screen.width / (Width + 16), Screen.height / (Height + 16)));
            if (scale <= 0)
                return;

            float width = Screen.width / scale, height = Screen.height / scale;
            if (screenWidth != Screen.width || screenHeight != Screen.height)
            {
                screenWidth = Screen.width;
                screenHeight = Screen.height;
                rect = new Rect((width - Width) / 2, (height - Height) / 2, Width, Height);
            }

            var oldMatrix = GUI.matrix;
            int depth = GUI.depth;
            try
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                GUI.depth = -100;
                rect = GUI.Window(WindowId, rect, DrawWindow, "", style.Window);
                rect.x = Mathf.Clamp(rect.x, 0, width - Width);
                rect.y = Mathf.Clamp(rect.y, 0, height - Height);
            }
            finally
            {
                GUI.depth = depth;
                GUI.matrix = oldMatrix;
            }
        }

        private void DrawWindow(int id)
        {
            if (clearFocus)
            {
                GUIUtility.keyboardControl = 0;
                clearFocus = false;
            }

            Box(new Rect(0, 0, 200, Height), Rail);
            Box(new Rect(0, 0, Width, 3), Purple);
            GUI.Label(new Rect(23, 14, 172, 30), ProjectInfo.PLUGIN_NAME, style.Brand);
            GUI.Label(new Rect(24, 43, 165, 20), "TYRANNY    /    " + ProjectInfo.PLUGIN_VERSION, style.Caption);

            for (int i = 0; i < PageNames.Length; i++)
            {
                float y = 83 + i * 51;
                bool selected = page == (Page)i;
                if (GUI.Button(new Rect(12, y, 176, 44), PageNames[i], selected ? style.SelectedTab : style.Tab))
                {
                    LeaveScoreField();
                    scoreTabHeld = false;
                    page = (Page)i;
                    keys.Cancel();
                    achievements.Select(null);
                    logScroll = Vector2.zero;
                }
                if (selected)
                    Box(new Rect(12, y, 3, 44), Purple);
            }

            GUI.Label(new Rect(25, 479, 168, 26), "ESC        Back or close", style.Caption);
            GUI.Label(new Rect(25, 505, 168, 26), "MENU     Ctrl + F8", style.Caption);

            GUI.Label(new Rect(224, 18, 490, 40), PageNames[(int)page], style.Title);
            if (GUI.Button(new Rect(752, 20, 124, 36), "Close", style.Button))
            {
                LeaveScoreField();
                Close();
                return;
            }
            Box(new Rect(224, 70, BodyWidth, 1), Edge);

            GUI.BeginGroup(new Rect(224, 83, BodyWidth, BodyHeight));
            try
            {
                switch (page)
                {
                    case Page.Cheats: DrawCheats(); break;
                    case Page.Stats: DrawStats(); break;
                    case Page.Movement: DrawMovement(); break;
                    case Page.Achievements: DrawAchievements(); break;
                    case Page.Keys: DrawKeys(); break;
                    case Page.Logs: DrawLogs(); break;
                }
            }
            finally { GUI.EndGroup(); }

            Box(new Rect(224, 511, BodyWidth, 1), Edge);
            if (Log.History.Count != 0)
            {
                var last = Log.History[Log.History.Count - 1];
                Box(new Rect(225, 530, 7, 7), StatusColor(last.Level));
                GUI.Label(new Rect(244, 515, 630, 36), last.Text, style.Detail);
            }
            if (Event.current.type == EventType.MouseDown)
                LeaveScoreField();
            Typing = EditingScore || !string.IsNullOrEmpty(GUI.GetNameOfFocusedControl());
            GUI.DragWindow(new Rect(0, 0, 738, 70));
        }

        private static Color StatusColor(LogLevel level) =>
            level == LogLevel.Error ? Error : level == LogLevel.Warning ? Warning : Mint;

        private void DrawLogs()
        {
            GUI.Label(new Rect(0, 0, BodyWidth, 30),
                "Last 100 events in this session", style.Detail);
            logScroll = GUI.BeginScrollView(new Rect(0, 40, BodyWidth, 380), logScroll,
                new Rect(0, 0, BodyWidth - 22, Log.History.Count * 51));
            try
            {
                for (int i = 0; i < Log.History.Count; i++)
                {
                    float y = i * 51;
                    var entry = Log.History[Log.History.Count - 1 - i];
                    Box(new Rect(0, y, 630, 47), Card);
                    Box(new Rect(0, y, 3, 47), StatusColor(entry.Level));
                    GUI.Label(new Rect(14, y, 73, 47), entry.Time, style.Caption);
                    GUI.Label(new Rect(95, y, 520, 47), entry.Text, style.Paragraph);
                }
            }
            finally { GUI.EndScrollView(); }
        }
    }
}
