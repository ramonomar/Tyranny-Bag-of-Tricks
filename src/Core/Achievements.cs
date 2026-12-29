using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace BagOfTricks.Core
{
    internal sealed class Achievements
    {
        internal sealed class Entry
        {
            public readonly string Title, Description, Id;

            public Entry(string title, string description, string id = null)
            {
                Title = title;
                Description = description;
                Id = id;
            }

            public bool Matches(string query) => Title.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                Description.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Some Bastard's Wound entries have no string table definition.
        private static readonly Dictionary<string, Entry> Fallback = new(StringComparer.OrdinalIgnoreCase)
        {
            { "Choose Reef-Talon for position", new("The Bastard Tribe", "Install Reef-Talon in a position of authority over the Bastard's Wound") },
            { "Choose Wagstaff for position", new("Prince of Tidecasters", "Place Wagstaff in a position of authority over the Bastard's wound") },
            { "Choose Jaspos for position", new("Set in Stone", "Appoint Jaspos to a position of authority over the Bastard's Wound") },
            { "Kill Oldwalls trespassers", new("Bastard Wounder", "Slay all who would willfully trespass the Oldwalls in the Bastard's Wound") },
            { "Complete Barik's Companion Quest", new("Change of Carapace", "Complete Barik's Companion Quest") },
            { "Complete Lantry's companion quest", new("Truth and Reconciliation", "Complete Lantry's Companion Quest") },
            { "Complete Verse's Companion Quest", new("Unfinished Business", "Complete Verse's Companion Quest") },
            { "Trick Reef-Talon", new("They Sort of Deserve It...", "Trick Reef-Talon into inadvertently wiping out her loved ones in Bastard's Wound") },
            { "Kill all Sleepless in BWound", new("Requiem for the Somnambulists", "Slay all of the Sleepless in Bastard's Wound") },
            { "Defeat 3 encounters with sleepless", new("Sleepless in Three Battles", "Defeat three groups of Sleepless below Bastard's Wound") },
            { "Resolve BWound without killing resident havoc", new("Let Sleeping Abominations Lie", "Resolve the troubles of the Bastard's Wound without slaying the resident havoc") },
            { "Distract guards by murdering bystander", new("Well Done", "Wantonly murder a bystander to distract some easily-defeated guards") },
            { "Complete all BWound Quests and Sidequests", new("Troubleshooter", "Complete all available quests and sidequests in the Bastard's Wound") },
            { "End with Barik trapped", new("Sloppy Seconds", "Complete the game with Barik freed out of his armor but trapped in a cage of abuse") },
            { "Feed Verse to Nerat", new("Let the Next Verse Begin", "Complete Verse's Side-quest and have her usurp the Voices of Nerat") },
            { "Vision quest with Lantry", new("High as the Mountain Spire", "Share an uncomfortable moment with a party of four or more (Sirin doesn't count)")},
            { "Kill a foe with slab of meat", new("Nice to Meat You", "Slay a foe with a slab of meat") },
            { "End the game peacefully", new("Apocalypse Later", "End the conquest of the Tiers with a peaceful surrender") },
            { "Complete BWound quests but walk away", new("Complicit Justice", "Learn of the infighting in Bastard's Wound, and do nothing to resolve it") },
            { "Huge Miss Steak", new("I've Made a Huge Miss Steak", "Perform a Critical Miss with a slab of meat") }
        };

        private AchievementTracker tracker;
        private StringTable englishText;
        public readonly List<Entry> Entries = new List<Entry>();
        public Entry Pending { get; private set; }

        private static string Clean(string text) => Regex.Replace(text ?? "", @"\[.*?\]", "").Trim();
        private static bool Missing(string value) => value.Length == 0 ||
            value.StartsWith("string_", StringComparison.OrdinalIgnoreCase);

        public static Entry Describe(string id, string raw, string name, string description)
        {
            raw = Clean(raw);
            name = Clean(name);
            description = Clean(description);
            Fallback.TryGetValue(raw, out var fallback);
            if (Missing(name))
                name = fallback?.Title ?? id;
            if (Missing(description))
                description = fallback?.Description ?? raw;
            return new Entry(name, description, id);
        }

        public void Clear()
        {
            tracker = null;
            Entries.Clear();
            Pending = null;
        }

        public void Refresh()
        {
            var current = Party.InGame ? AchievementTracker.Instance : null;
            if (current != null && tracker == current && Entries.Count != 0)
                return;

            Clear();
            if (current == null || current.Achievements == null)
                return;
            // Load the English table privately, without changing Tyranny's current language.
            englishText ??= StringTable.Load(BepInEx.Paths.GameRootPath +
                "/Data/data/exported/localized/en/text/game/achievements.stringtable");
            tracker = current;
            foreach (var achievement in tracker.Achievements)
            {
                if (achievement == null || string.IsNullOrEmpty(achievement.AchievementAPIName))
                    continue;
                string id = achievement.AchievementAPIName;
                int titleId = AchievementTracker.GetAchievementNameDefine(id);
                int descriptionId = AchievementTracker.GetAchievementDescDefine(id);
                Entries.Add(Describe(id, achievement.AchievementName,
                    englishText?.GetEntryForID(titleId)?.DefaultText,
                    englishText?.GetEntryForID(descriptionId)?.DefaultText));
            }
        }

        public void Select(Entry entry) => Pending = entry;

        public bool Confirm()
        {
            var selected = Pending;
            Pending = null;
            if (selected == null || !Party.InGame || tracker == null || tracker != AchievementTracker.Instance ||
                !Entries.Contains(selected))
                return false;
            tracker.SetAchievement(selected.Id);
            return true;
        }

        public static string Highlight(string input, string query)
        {
            if (string.IsNullOrEmpty(query))
                return input;
            int position = 0;
            int match = input.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            if (match < 0)
                return input;

            var result = new StringBuilder();
            while (match >= 0)
            {
                result.Append(input, position, match - position);
                result.Append("<color=#8CE6D0>").Append(input, match, query.Length).Append("</color>");
                position = match + query.Length;
                match = input.IndexOf(query, position, StringComparison.OrdinalIgnoreCase);
            }
            return result.Append(input, position, input.Length - position).ToString();
        }
    }
}
