using BagOfTricks.Core;
using BagOfTricks.Debug;
using System.Collections.Generic;
using UnityEngine;
using static BagOfTricks.UI.Styles;

namespace BagOfTricks.UI
{
    internal sealed partial class WindowControls
    {
        private static readonly string[] ShortcutNames =
        {
            "Toggle menu", "Kill all enemies", "Toggle god mode",
            "Clear fog", "Toggle invisibility", "Apply copper amount"
        };

        private void DrawKeys()
        {
            GUI.Label(new Rect(0, 0, BodyWidth, 42),
                "Click a key to rebind it. Esc cancels and Delete unbinds. Ctrl+F8 always opens the menu.", style.Paragraph);

            for (int i = 0; i < keys.Count; i++)
            {
                float y = 55 + i * 51;
                Box(new Rect(0, y, BodyWidth, 47), Card);
                GUI.Label(new Rect(17, y, 391, 47), ShortcutNames[i], style.Label);
                bool waiting = keys.Editing == i;
                string key = keys[i] == KeyCode.None ? "Unbound" : keys[i].ToString();
                if (GUI.Button(new Rect(419, y + 6, 222, 35), waiting ? "Press any key" : key,
                               waiting ? style.Accent : style.Button))
                {
                    GUI.FocusControl(null);
                    keys.Edit(i);
                }
            }

            if (GUI.Button(new Rect(420, 372, 232, 40), "Reset shortcuts", style.Button))
                keys.Reset();
        }

        private string query = "";
        private string lastQuery;
        private Vector2 achievementScroll;
        private readonly List<string> results = new List<string>();
        private readonly List<Achievements.Entry> matches = new List<Achievements.Entry>();
        private Achievements.Entry firstEntry;

        private void FilterAchievements()
        {
            var entries = achievements.Entries;
            if (query == lastQuery && firstEntry == entries[0])
                return;

            firstEntry = entries[0];
            lastQuery = query;
            results.Clear();
            matches.Clear();
            achievementScroll = Vector2.zero;
            string search = query.Trim();
            foreach (var entry in entries)
            {
                if (!entry.Matches(search))
                    continue;
                matches.Add(entry);
                results.Add("<b>" + Achievements.Highlight(entry.Title, search) + "</b>\n" +
                            Achievements.Highlight(entry.Description, search));
            }
        }

        private void DrawAchievements()
        {
            achievements.Refresh();
            if (achievements.Entries.Count == 0)
            {
                GUI.Label(new Rect(0, 0, BodyWidth, 90),
                    "Load a game to view achievements.", style.Center);
                return;
            }
            if (achievements.Pending != null)
            {
                DrawConfirmation(achievements.Pending);
                return;
            }

            GUI.Label(new Rect(0, 0, 87, 36), "Search", style.Bold);
            GUI.SetNextControlName("Search");
            query = GUI.TextField(new Rect(86, 0, 448, 36), query, 80, style.Search);
            if (GUI.Button(new Rect(546, 0, 106, 36), "Clear", style.Button))
            {
                GUI.FocusControl(null);
                query = "";
            }

            FilterAchievements();
            if (matches.Count == 0)
            {
                GUI.Label(new Rect(0, 56, BodyWidth, 60), "No results", style.Center);
                return;
            }

            const int rowHeight = 86;
            achievementScroll = GUI.BeginScrollView(new Rect(0, 48, BodyWidth, 372), achievementScroll,
                new Rect(0, 0, BodyWidth - 22, matches.Count * rowHeight));
            try
            {
                for (int i = 0; i < matches.Count; i++)
                {
                    float y = i * rowHeight;
                    if (y + rowHeight < achievementScroll.y || y > achievementScroll.y + 372)
                        continue;
                    Box(new Rect(0, y, 630, 82), Card);
                    GUI.Label(new Rect(12, y, 460, 82), results[i], style.Description);
                    if (GUI.Button(new Rect(484, y + 23, 132, 36), "Unlock", style.Button))
                    {
                        achievements.Select(matches[i]);
                        GUI.FocusControl(null);
                    }
                }
            }
            finally { GUI.EndScrollView(); }
        }

        private void DrawConfirmation(Achievements.Entry entry)
        {
            GUI.Label(new Rect(0, 5, BodyWidth, 38), "Unlock this achievement?", style.Title);
            Box(new Rect(0, 64, BodyWidth, 136), Card);
            GUI.Label(new Rect(20, 76, 610, 36), entry.Title, style.Bold);
            GUI.Label(new Rect(20, 112, 610, 72), entry.Description, style.Paragraph);
            GUI.Label(new Rect(0, 211, BodyWidth, 65),
                "Your platform may permanently record this achievement on your account. Reloading the save will not undo it.", style.Paragraph);
            if (GUI.Button(new Rect(0, 298, 230, 44), "Confirm unlock", style.Accent))
            {
                if (achievements.Confirm())
                    Log.Info("Request sent to the game - " + entry.Title);
                else
                    Log.Warn("Achievement unavailable");
            }
            if (GUI.Button(new Rect(246, 298, 160, 44), "Cancel", style.Button))
                achievements.Select(null);
        }
    }
}
