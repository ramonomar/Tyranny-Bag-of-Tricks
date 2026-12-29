// Route IMGUI calls to a recorder. The actual six pages, handlers and layout
// calculations are compiled unchanged. Rendering and font metrics require Unity.
global using GUI = RecordedGui;
global using GUIUtility = RecordedGui;
global using TextEditor = SimulatedTextEditor;
global using Event = SimulatedEvent;
global using Screen = SimulatedScreen;
using BagOfTricks.Core;
using BagOfTricks.Keybinds;
using BagOfTricks.Storage;
using BagOfTricks.UI;
using BepInEx.Configuration;
using Game;
using System;
using System.Collections.Generic;
using UnityEngine;
using Skill = Game.CharacterStats.SkillType;

internal static class SimulatedScreen
{
    public static int width = 1920, height = 1080;
}

internal class SimulatedEvent
{
    public static SimulatedEvent current = new SimulatedEvent();
    public EventType type = EventType.Repaint;
    private EventType? original;
    public EventType rawType => original ?? type;
    public KeyCode keyCode;
    public char character { get; set; }
    public bool shift { get; set; }
    public bool alt { get; set; }
    public bool control { get; set; }
    public bool command { get; set; }
    public void Use()
    {
        original = rawType;
        type = EventType.Used;
    }
}

internal sealed class SimulatedTextEditor
{
    public int Selections { get; private set; }
    private int selectedId;
    public void SelectAll()
    {
        selectedId = GUIUtility.keyboardControl;
        Selections++;
    }
    public string TypeDigit(int id, string value, char digit)
    {
        string prefix = selectedId == id ? "" : value;
        selectedId = 0;
        return prefix + digit;
    }
}

namespace BagOfTricks.Core
{
    internal static class Telemetry { public static bool Available => true; }
}

namespace BagOfTricks.UI
{
    public sealed class Styles : IDisposable
    {
        public static Color Rail, Purple, Edge, Error, Warning, Mint, Card;
        public object Window, Brand, Caption, Label, Bold, Title, Tab, SelectedTab, Detail, Button, Paragraph,
            Description, Field, Center, Accent, Active, Search;
        public GUIStyle Number, LongNumber;
        public static void Box(Rect rect, Color color) => RecordedGui.Bounds(rect);
        public void Dispose() { }
    }
}

internal static class RecordedGui
{
    public static Matrix4x4 matrix;
    public static int depth;
    public static bool enabled = true;
    public static string Click, Edit, Value, TargetLabel;
    public static readonly List<string> Text = new List<string>();
    public static readonly Dictionary<string, string> Fields = new Dictionary<string, string>();
    public static readonly TextEditor Editor = new TextEditor();
    private static int keyboardId;
    public static int keyboardControl
    {
        get => keyboardId;
        set { keyboardId = value; if (value == 0) focus = null; }
    }
    public static object GetStateObject(Type type, int id) => type == typeof(TextEditor) && id == keyboardId ? Editor : null;
    public static int GetControlID(FocusType type, Rect rect)
    {
        if (type != FocusType.Keyboard)
            throw new InvalidOperationException("Score fields must accept keyboard input");
        return 100 + Fields.Count * 7;
    }
    private static readonly Stack<Rect> areas = new Stack<Rect>();
    private static string next, focus;

    public static void Bounds(Rect rect)
    {
        var area = areas.Peek();
        if (rect.x < 0 || rect.y < 0 || rect.xMax > area.width || rect.yMax > area.height)
            throw new InvalidOperationException("Control outside its containing area");
    }

    public static Rect Window(int id, Rect rect, Action<int> draw, string text, object style)
    {
        Text.Clear();
        Fields.Clear();
        if (rect.x < 0 || rect.y < 0 || rect.xMax * matrix.m00 > Screen.width || rect.yMax * matrix.m11 > Screen.height)
            throw new InvalidOperationException("Window outside the screen");
        areas.Push(rect);
        draw(id);
        areas.Pop();
        if (areas.Count != 0 || !enabled || Click != null || Edit != null)
            throw new InvalidOperationException("Unbalanced IMGUI state or missed control " + (Click ?? Edit));
        return rect;
    }

    public static void BeginGroup(Rect rect) { Bounds(rect); areas.Push(rect); }
    public static void EndGroup() => areas.Pop();
    public static Vector2 BeginScrollView(Rect rect, Vector2 position, Rect content)
    {
        Bounds(rect);
        areas.Push(content);
        return position;
    }
    public static void EndScrollView() => areas.Pop();
    public static void DragWindow(Rect rect) => Bounds(rect);
    public static void FocusControl(string control)
    {
        if (control != null && !Fields.ContainsKey(control))
            throw new InvalidOperationException("Focus requested before drawing " + control);
        // A named focus request need not succeed during an already consumed key event.
        if (control != null && Event.current.type == EventType.Used)
            return;
        keyboardControl = control == null ? 0 : 1;
        focus = control;
    }
    public static string GetNameOfFocusedControl() => Event.current.type == EventType.Layout ? null : focus;
    public static void SetNextControlName(string name) => next = name;
    public static void Label(Rect rect, string text, object style)
    {
        Bounds(rect);
        Text.Add(text);
        if (text == TargetLabel)
            TargetLabel = null;
    }
    public static float HorizontalSlider(Rect rect, float value, float min, float max) { Bounds(rect); return value; }

    public static bool Button(Rect rect, string text, object style)
    {
        Label(rect, text, style);
        if (!enabled || text != Click || TargetLabel != null)
            return false;
        Click = null;
        return true;
    }

    public static string TextField(Rect rect, string value, int limit, object style)
    {
        Bounds(rect);
        if (enabled && Edit == next)
        {
            keyboardControl = 1;
            focus = next;
            Edit = null;
            value = Value.Length > limit ? Value.Substring(0, limit) : Value;
        }
        Fields.Add(next, value);
        next = null;
        return value;
    }

    // Match the single-line overload in the installed Unity assembly. Only the
    // field owning the keyboard can take a digit with no simulated mouse click.
    private static void DoTextField(Rect rect, int id, GUIContent content, bool multiline, int limit, GUIStyle style)
    {
        Bounds(rect);
        if (multiline)
            throw new InvalidOperationException("Unexpected multiline score");
        if (enabled && Edit == next)
        {
            keyboardControl = id;
            Edit = null;
            content.text = Value;
        }
        if (keyboardControl == id)
        {
            focus = next;
            if (Event.current.type == EventType.KeyDown && char.IsDigit(Event.current.character))
            {
                content.text = Editor.TypeDigit(id, content.text, Event.current.character);
                Event.current.Use();
            }
        }
        if (content.text.Length > limit)
            content.text = content.text.Substring(0, limit);
        Fields.Add(next, content.text);
        next = null;
    }
}

public static partial class OfflineTests
{
    private static void ReleaseTab(WindowControls menu)
    {
        Event.current = new SimulatedEvent { type = EventType.KeyUp, keyCode = KeyCode.Tab };
        menu.Draw();
        Event.current = new SimulatedEvent();
    }

    private static void TabTo(WindowControls menu, string expected, bool backwards = false,
        bool editorOnly = false, bool hold = false)
    {
        int selections = GUI.Editor.Selections;
        TestInput.Pressed = editorOnly ? KeyCode.None : KeyCode.Tab;
        TestInput.Shift = backwards && !editorOnly ? KeyCode.LeftShift : KeyCode.None;
        bool captured = menu.CaptureScoreTab();
        TestInput.Pressed = TestInput.Shift = KeyCode.None;
        Event.current = new SimulatedEvent { type = EventType.KeyDown, keyCode = KeyCode.Tab, shift = backwards };
        menu.Draw();
        Check(captured == !editorOnly && Event.current.type == EventType.Used, "consume Tab before drawing " + expected);

        Event.current = new SimulatedEvent { type = EventType.Layout };
        menu.Draw();
        Event.current = new SimulatedEvent { type = EventType.KeyDown, character = '\t', shift = backwards };
        menu.Draw();
        if (!hold)
            ReleaseTab(menu);
        // A transient loss of Unity's keyboard control must not end the logical edit.
        GUI.keyboardControl = 0;
        Event.current = new SimulatedEvent();
        menu.Draw();
        Check(menu.Typing && GUI.GetNameOfFocusedControl() == expected && GUI.Editor.Selections == selections + 1 &&
            GUI.Text.Contains("Close"), (editorOnly ? "Editor-only " : "") + (backwards ? "Shift+Tab to " : "Tab to ") + expected);
    }

    private static void CheckTabOrder(WindowControls menu, Stats.SkillEntry[] skills, bool tidecasting = false)
    {
        var order = new List<string>();
        foreach (var type in Stats.Attributes)
            order.Add(type.ToString());
        foreach (var entry in skills)
            order.Add(entry.Label);
        if (tidecasting)
            order.Add("Tidecasting");

        Check(!menu.Typing && GUI.Fields.Count == order.Count, "start with only visible fields available");
        foreach (string field in order)
            TabTo(menu, field, editorOnly: menu.Typing);
        TabTo(menu, order[0], editorOnly: true);
        for (int i = order.Count - 1; i >= 0; i--)
            TabTo(menu, order[i], true, editorOnly: true);

        menu.Back();
        menu.Draw();
        TabTo(menu, order[order.Count - 1], true);
        TabTo(menu, order[order.Count - 2], true, editorOnly: true);
        menu.Back();
        menu.Draw();
        Check(menu.Visible && !menu.Typing, "escape leaves keyboard navigation without closing the menu");
    }

    private static void TypeDigits(WindowControls menu, string digits)
    {
        foreach (char digit in digits)
        {
            Event.current = new SimulatedEvent { type = EventType.KeyDown, character = digit };
            menu.Draw();
            Check(Event.current.type == EventType.Used && menu.Typing, "deliver a digit to the focused field");
            Event.current = new SimulatedEvent();
            menu.Draw();
        }
    }

    private static void CheckAlternateTabInput(WindowControls menu)
    {
        TestInput.TabHeld = true;
        Check(menu.CaptureScoreTab(), "a held key can supply a missing down edge");
        menu.Draw();
        Check(GUI.GetNameOfFocusedControl() == "Might", "held Tab starts navigation");
        TestInput.TabHeld = false;
        Check(!menu.CaptureScoreTab(), "idle input rearms Tab without a key-up event");

        // The text editor receives just the tab character while an edit is active.
        Event.current = new SimulatedEvent { type = EventType.KeyDown, character = '\t' };
        menu.Draw();
        Event.current = new SimulatedEvent();
        menu.Draw();
        Check(GUI.GetNameOfFocusedControl() == "Resolve", "plain text event advances from Might");
        Check(!menu.CaptureScoreTab(), "a second idle sample rearms the editor");

        // A previous handler has marked the event used. Its raw key is still available.
        Event.current = new SimulatedEvent { type = EventType.KeyDown, keyCode = KeyCode.Tab, shift = true };
        Event.current.Use();
        menu.Draw();
        Event.current = new SimulatedEvent();
        menu.Draw();
        Check(GUI.GetNameOfFocusedControl() == "Might", "raw Shift+Tab moves back from Resolve");
        ReleaseTab(menu);
        menu.Back();
        menu.Draw();
    }

    private static void CheckWindow(ConfigFile config, Settings settings, Cheats cheats)
    {
        var party = new Party();
        var actor = new PartyMemberAI();
        var stats = actor.Add(new CharacterStats());
        var eb = new PartyMemberAI { name = "Comp_RangedMagic" };
        var ebStats = eb.Add(new CharacterStats());
        PartyMemberAI.PartyMembers = new[] { actor, eb };
        party.Refresh(settings, true);
        var keys = new KeybindHandler(config);
        keys.Reset();
        using var menu = new WindowControls(settings, keys, cheats, party);
        void Click(string text, string row = null) { GUI.Click = text; GUI.TargetLabel = row; menu.Draw(); }
        void Edit(string control, string value) { GUI.Edit = control; GUI.Value = value; menu.Draw(); }
        void Confirm(KeyCode key = KeyCode.Return)
        {
            Event.current.type = EventType.KeyDown;
            Event.current.keyCode = key;
            menu.Draw();
            Check(Event.current.type == EventType.Used && !menu.Typing, "consume " + key + " and release focus");
            Event.current = new SimulatedEvent();
        }

        menu.Open();
        menu.Draw();
        Check(GUI.Text.Contains("God mode") && GUI.Text.Contains("Characters"), "English menu");
        Edit("Copper", "abc");
        Check(menu.Typing, "currency field captures keyboard");
        Edit("Copper", "5");
        Click("Add");
        Check(settings.Copper.Value == 5, "currency button");
        Click("Characters");
        Check(!menu.Typing && GUI.Text.Contains("Vitality") && GUI.Text.Contains("Subterfuge"), "character controls");
        using (var source = new BepInEx.Logging.ManualLogSource("Offline navigation test"))
        {
            int logCount = 0;
            source.LogEvent += (_, _) => logCount++;
            BagOfTricks.Debug.Log.Source = source;
            try
            {
                CheckTabOrder(menu, Stats.GeneralSkills);
                CheckAlternateTabInput(menu);
            }
            finally { BagOfTricks.Debug.Log.Source = null; }
            Check(logCount == 0, "Tab and Shift+Tab leave the BepInEx log unchanged");
        }
        Check(stats.AttributeWrites == 0, "tabbing without edits never calls the attribute setter");
        Edit("Might", "16");
        TabTo(menu, "Resolve", editorOnly: true, hold: true);
        TypeDigits(menu, "27");
        Check(GUI.Fields["Resolve"] == "27" && stats.GetBaseAttributeScore(Stats.Attributes[0]) == 16 &&
            stats.GetBaseAttributeScore(Stats.Attributes[1]) == 10, "type in the next field without clicking it");

        // Simulate auto-repeat events with no new physical key press.
        TestInput.TabHeld = true;
        for (int repeat = 0; repeat < 3; repeat++)
        {
            Check(!menu.CaptureScoreTab(), "holding Tab does not queue a new step");
            Event.current = new SimulatedEvent { type = EventType.KeyDown, keyCode = KeyCode.Tab };
            menu.Draw();
            Event.current = new SimulatedEvent();
            menu.Draw();
        }
        Check(GUI.GetNameOfFocusedControl() == "Resolve" && GUI.Fields["Resolve"] == "27" &&
            GUI.Text.Contains("Close"), "repeated IMGUI events keep the draft and the same Close button");
        TestInput.TabHeld = false;
        ReleaseTab(menu);

        TestInput.Pressed = KeyCode.Tab;
        TestInput.Shift = KeyCode.RightShift;
        Check(menu.CaptureScoreTab(), "right Shift is accepted");
        TestInput.Pressed = TestInput.Shift = KeyCode.None;
        // No IMGUI Tab event reached this window.
        menu.Draw();
        TypeDigits(menu, "10");
        Check(GUI.Fields["Might"] == "10" && stats.GetBaseAttributeScore(Stats.Attributes[1]) == 27,
            "reverse navigation works even when another handler consumes Tab");
        Click("Close");
        Check(!menu.Visible && !menu.Typing && stats.GetBaseAttributeScore(Stats.Attributes[0]) == 10,
            "Close applies a pending valid edit and closes in one click");
        menu.Open();
        menu.Draw();
        Check(!menu.Typing && GUI.Text.Contains("Close"), "reopening does not restore the old keyboard focus");
        Edit("Resolve", "32");
        menu.Back();
        menu.Draw();
        Check(menu.Visible && GUI.Fields["Resolve"] == "27" && GUI.Text.Contains("Close"), "first Esc cancels the edit");
        menu.Back();
        Check(!menu.Visible && !menu.Typing, "second Esc closes the window");
        menu.Open();
        menu.Draw();
        Click("+", "Might");
        Check(stats.GetBaseAttributeScore(Stats.Attributes[0]) == 11, "attribute button");
        Click("+", "Magic Staff");
        Check(stats.GetSkillRank(Skill.Magical_Weapons) == 1, "general skill button");
        Check(GUI.Fields.Count == 17, "fields for all attributes and general skills");

        int selections = GUI.Editor.Selections;
        Edit("Vitality", "10");
        menu.Draw();
        Check(GUI.Editor.Selections == selections + 1, "select the full value on first focus only");
        int writes = stats.AttributeWrites;
        Edit("Vitality", "");
        Edit("Vitality", "2");
        Edit("Vitality", "27");
        menu.Draw();
        TestInput.Pressed = KeyCode.Keypad0;
        Check(GUI.Editor.Selections == selections + 1, "keep the caret while typing");
        Check(menu.Typing && keys.Pressed(true, menu.Typing) == null, "numpad zero stays in the score field");
        Check(GUI.Fields["Vitality"] == "27" && stats.AttributeWrites == writes, "keep a draft across repaints");
        Confirm();
        Check(stats.GetBaseAttributeScore(CharacterStats.AttributeScoreType.Vitality) == 27 &&
            stats.AttributeWrites == writes + 1, "commit Vitality exactly once");
        Edit("Vitality", "35");
        menu.Back();
        menu.Draw();
        Check(menu.Visible && !menu.Typing && GUI.Fields["Vitality"] == "27" &&
            stats.AttributeWrites == writes + 1, "escape restores Vitality without changing health or closing");
        Edit("Vitality", "27");
        stats.SetBaseAttributeScore(CharacterStats.AttributeScoreType.Vitality, 30);
        Confirm();
        Check(GUI.Fields["Vitality"] == "30", "focus alone cannot overwrite a game update");

        foreach (var type in Stats.Attributes)
        {
            Edit(type.ToString(), "19");
            Confirm();
            Check(stats.GetBaseAttributeScore(type) == 19, "type attribute " + type);
        }
        foreach (var entry in Stats.GeneralSkills)
        {
            Edit(entry.Label, "62");
            Confirm(KeyCode.KeypadEnter);
            Check(stats.GetSkillRank(entry.Type) == 62, "type general skill " + entry.Label);
        }

        foreach (var invalid in new[] { "", "0", "-2", "1.5", "abc", "2147483648", "10000000000000" })
        {
            Edit("Might", invalid);
            Confirm();
            Check(GUI.Fields["Might"] == "19", "restore Might after invalid input '" + invalid + "'");
        }
        Edit("Might", "22");
        Click("+", "Might");
        Check(!menu.Typing && stats.GetBaseAttributeScore(Stats.Attributes[0]) == 23, "increment a draft");
        Edit("Lore", "-5");
        Click("-", "Lore");
        Check(stats.GetSkillRank(Skill.Lore) == 61, "step from the saved rank after invalid input");
        Edit("Lore", "0");
        Edit("Might", "18");
        Check(stats.GetSkillRank(Skill.Lore) == 0 && menu.Typing, "click an earlier field to apply zero");
        Edit("Dodge", "43");
        Check(stats.GetBaseAttributeScore(Stats.Attributes[0]) == 18, "click a later field to apply an attribute");
        Event.current.type = EventType.MouseDown;
        menu.Draw();
        Event.current = new SimulatedEvent();
        Check(!menu.Typing && stats.GetSkillRank(Skill.Dodge) == 43, "click the background to apply a skill");

        writes = stats.AttributeWrites;
        Edit("Vitality", "28");
        TabTo(menu, "One-Handed Weapons");
        Check(stats.GetBaseAttributeScore(CharacterStats.AttributeScoreType.Vitality) == 28 &&
            stats.AttributeWrites == writes + 1, "Tab commits the last attribute once before moving to skills");
        Edit("One-Handed Weapons", "0");
        TabTo(menu, "Vitality", true);
        Check(stats.GetSkillRank(Skill.One_Handed) == 0, "Shift+Tab applies a zero rank before moving to attributes");
        Edit("Vitality", "0");
        TabTo(menu, "Wits", true);
        Check(GUI.Fields["Vitality"] == "28" && stats.AttributeWrites == writes + 1,
            "invalid attribute reverts on Shift+Tab");
        Edit("Wits", "26");
        TestInput.Pressed = KeyCode.Tab;
        TestInput.Control = true;
        Check(!menu.CaptureScoreTab(), "do not capture physical Ctrl+Tab");
        TestInput.Pressed = KeyCode.None;
        TestInput.Control = false;
        Event.current = new SimulatedEvent { type = EventType.KeyDown, keyCode = KeyCode.Tab, control = true };
        menu.Draw();
        Check(Event.current.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == "Wits" &&
            stats.AttributeWrites == writes + 1, "leave Ctrl+Tab alone");
        Event.current = new SimulatedEvent();
        menu.Back();
        menu.Draw();
        Check(GUI.Fields["Wits"] == "19" && GUI.Fields["Vitality"] == "28", "Esc only cancels the current field");

        Screen.width = 800;
        Screen.height = 480;
        Edit("Magic Staff", "17");
        Click("Magic Skills");
        Check(!GUI.Text.Contains("Tidecasting") && !GUI.Text.Contains("Magic Staff") &&
            stats.GetSkillRank(Skill.Magical_Weapons) == 17 && !menu.Typing, "apply the general rank before switching lists");
        CheckTabOrder(menu, Stats.MagicSkills);
        var controls = new Dictionary<string, Skill>
        {
            { "Control Atrophy", Skill.Spell_Weaken }, { "Control Emotions", Skill.Spell_Frenzy },
            { "Control Fire", Skill.Spell_Fire }, { "Control Force", Skill.Spell_Gravity },
            { "Control Frost", Skill.Spell_Frost }, { "Control Gravelight", Skill.Spell_Drain },
            { "Control Illusions", Skill.Spell_Hallucination }, { "Control Life", Skill.Spell_Heal },
            { "Control Lightning", Skill.Spell_Lightning }, { "Control Stone", Skill.Spell_Stone },
            { "Control Vigor", Skill.Spell_Strengthen }
        };
        foreach (var skill in controls)
        {
            Check(GUI.Text.FindAll(t => t == skill.Key).Count == 1, "single button row for " + skill.Key);
            Click("+", skill.Key);
            Check(stats.GetSkillRank(skill.Value) == 1 && ebStats.GetSkillRank(skill.Value) == 0, "increase " + skill.Key);
            Click("-", skill.Key);
            Check(stats.GetSkillRank(skill.Value) == 0, "decrease " + skill.Key);
            Edit(skill.Key, "38");
            Confirm();
            Check(stats.GetSkillRank(skill.Value) == 38 && ebStats.GetSkillRank(skill.Value) == 0, "type " + skill.Key);
        }
        Check(stats.GetSkillRank(Skill.Spell_Fear) == 0 && stats.GetSkillRank(Skill.Magical_Weapons) == 17,
            "magic changes leave hidden and general skills alone");
        Edit("Control Emotions", "52");
        TabTo(menu, "Control Fire", editorOnly: true);
        Check(stats.GetSkillRank(Skill.Spell_Frenzy) == 52 && stats.GetSkillRank(Skill.Spell_Fire) == 38,
            "Tab applies the previous magic skill only");
        TypeDigits(menu, "57");
        Click(">");
        Check(!menu.Typing && GUI.Fields["Control Fire"] == "0" && stats.GetSkillRank(Skill.Spell_Fire) == 57,
            "apply pending magic edit only to the original party member");
        Check(GUI.Fields.Count == 18 && GUI.Text.Contains("Tidecasting") && GUI.Text.Contains("Control Vigor"), "Eb's full magic list");
        CheckTabOrder(menu, Stats.MagicSkills, true);
        Click("+", "Tidecasting");
        Check(ebStats.GetSkillRank(Skill.Spell_Tidecasting) == 1 && stats.GetSkillRank(Skill.Spell_Tidecasting) == 0,
            "Tidecasting belongs to the selected character");
        Edit("Tidecasting", "44");
        TabTo(menu, "Might");
        Check(ebStats.GetSkillRank(Skill.Spell_Tidecasting) == 44, "Tab commits the last visible skill before wrapping");
        Edit("Might", "17");
        TabTo(menu, "Tidecasting", true, editorOnly: true);
        Check(ebStats.GetBaseAttributeScore(Stats.Attributes[0]) == 17 && stats.GetBaseAttributeScore(Stats.Attributes[0]) == 18,
            "Shift+Tab wraps within the current party member");
        TypeDigits(menu, "45");
        Confirm(KeyCode.KeypadEnter);
        Check(ebStats.GetSkillRank(Skill.Spell_Tidecasting) == 45 && stats.GetSkillRank(Skill.Spell_Tidecasting) == 0,
            "type Eb's Tidecasting rank");
        Click("<");
        Edit("Control Fire", "99");
        TestInput.Pressed = KeyCode.Tab;
        Check(menu.CaptureScoreTab(), "queue a step before an external party change");
        TestInput.Pressed = KeyCode.None;
        PartyMemberAI.PartyMembers = new[] { eb, actor };
        party.Refresh(settings, true);
        menu.Draw();
        Check(!menu.Typing && GUI.Fields["Control Fire"] == "0" && stats.GetSkillRank(Skill.Spell_Fire) == 57,
            "discard drafts if the party changes outside the menu");
        PartyMemberAI.PartyMembers = new[] { actor, eb };
        party.Refresh(settings, true);
        Click("General Skills");
        Check(GUI.Text.Contains("Subterfuge") && !GUI.Text.Contains("Control Fire"), "back to general skills");
        Edit("Lore", "71");
        menu.Close();
        menu.Open();
        menu.Draw();
        Check(!menu.Typing && GUI.Fields["Lore"] == "0", "closing during a scene change clears a draft");
        Edit("Lore", "24");
        Click("Movement");
        Check(!menu.Typing && stats.GetSkillRank(Skill.Lore) == 24, "leaving Characters applies a valid draft");
        Edit("Run", "9,75");
        Check(settings.Run.Value == 9.75f, "speed field");
        TestInput.Pressed = KeyCode.Tab;
        Check(!menu.CaptureScoreTab(), "do not handle physical Tab outside Characters");
        TestInput.Pressed = KeyCode.None;
        Event.current = new SimulatedEvent { type = EventType.KeyDown, keyCode = KeyCode.Tab };
        menu.Draw();
        Check(Event.current.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == "Run",
            "Tab is available on other pages");
        Event.current = new SimulatedEvent();
        Edit("Run", "300");
        Check(settings.Run.Value == 9.75f, "discard out-of-range speed");
        Click("Reset  8");
        Check(settings.Run.Value == Settings.DefaultRun, "speed reset");

        AchievementTracker.Instance.Unlocked = null;
        Click("Achievements");
        Edit("Search", "not present here");
        Check(!GUI.Text.Contains("Unlock"), "achievement search");
        Click("Clear");
        Click("Unlock");
        menu.Draw();
        Check(GUI.Text.Contains("Confirm unlock") && AchievementTracker.Instance.Unlocked == null, "confirmation page");
        menu.Back();
        menu.Draw();
        Check(menu.Visible && !GUI.Text.Contains("Confirm unlock"), "escape cancels confirmation");

        Screen.width = 3840;
        Screen.height = 2160;
        Click("Keybinds");
        Click("Keypad3");
        Event.current.type = EventType.KeyDown;
        Event.current.keyCode = KeyCode.F2;
        menu.Draw();
        Check(keys[3] == KeyCode.F2 && Event.current.type == EventType.Used, "rebind through UI");
        Click("Logs");
        Check(GUI.Text.Contains("Last 100 events in this session"), "English logs");
        Click("Close");
        Check(!menu.Visible && GUI.depth == 0, "close and restore GUI depth");
    }
}
