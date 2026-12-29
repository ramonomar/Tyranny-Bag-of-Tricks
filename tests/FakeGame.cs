// Offline stand-ins for game state and Unity calls. No game process or save files.
global using Object = TestScene;
global using Input = TestInput;
using System.Collections.Generic;
using UnityEngine;

internal static class TestScene
{
    public static Game.Faction[] Factions;
    public static T[] FindObjectsOfType<T>() => Factions as T[];
}

internal static class TestInput
{
    public static KeyCode Pressed, Shift;
    public static bool TabHeld;
    public static bool Control;
    public static bool GetKeyDown(KeyCode key) => Pressed == key;
    public static bool GetKey(KeyCode key) => (Shift != KeyCode.None && key == Shift) ||
        (key == KeyCode.LeftControl && Control) || (key == KeyCode.Tab && TabHeld);
}

namespace Game
{
    internal static class GameState
    {
        public static Actor s_playerCharacter;
        public static bool IsTransitionInProgress;
    }

    internal class Actor
    {
        private readonly Dictionary<System.Type, object> parts = new Dictionary<System.Type, object>();
        public T Add<T>(T value) where T : class { parts[typeof(T)] = value; return value; }
        public T GetComponent<T>() where T : class => parts.TryGetValue(typeof(T), out var part) ? (T)part : null;
    }

    internal sealed class PartyMemberAI : Actor
    {
        public static PartyMemberAI[] PartyMembers;
        public string name = "Player";
        public bool Secondary;
        public Actor Summoner;
        public bool IsActiveInParty = true;
    }

    internal sealed class Health
    {
        public bool TakesDamage = true, CanBeTargeted = true, Dead;
        public void KillCheat() => Dead = true;
    }

    internal sealed class Faction : Actor
    {
        public bool Hostile;
        public bool IsHostile(Faction player) => Hostile;
    }

    internal sealed class PlayerInventory
    {
        internal class Balance { public float amount; }
        public readonly Balance currencyTotalValue = new Balance();
        public void AddCurrency(float amount) => currencyTotalValue.amount += amount;
        public void RemoveCurrency(float amount, int count) => currencyTotalValue.amount -= amount * count;
    }

    internal sealed class CharacterStats
    {
        public string Name() => "Test character";
        public enum AttributeScoreType { Might, Resolve, Finesse, Quickness, Wits, Vitality }
        public enum SkillType
        {
            Stealth = 1, Athletics = 2, Lore = 3, One_Handed = 5, Dual_Wield = 6,
            Two_Handed = 7, Unarmed = 9, Bows = 10, Magical_Weapons = 11, Parry = 14, Dodge = 15,
            Spell_Fire = 18, Spell_Frost = 19, Spell_Lightning = 20, Spell_Strengthen = 22,
            Spell_Weaken = 23, Spell_Frenzy = 24, Spell_Heal = 25, Spell_Fear = 26, Spell_Drain = 27,
            Spell_Hallucination = 28, Spell_Tidecasting = 30, Spell_Gravity = 32, Spell_Stone = 33
        }
        private readonly int[] attributes = { 10, 10, 10, 10, 10, 10 };
        private readonly int[] skills = new int[38];
        public int AttributeWrites { get; private set; }
        public int GetBaseAttributeScore(AttributeScoreType type) => attributes[(int)type];
        public void SetBaseAttributeScore(AttributeScoreType type, int value)
        {
            AttributeWrites++;
            attributes[(int)type] = value;
        }
        public int GetSkillRank(SkillType type) => skills[(int)type];
        public void SetSkillRank(SkillType type, int value) => skills[(int)type] = value;
    }
}

internal sealed class Mover
{
    public float RunSpeed = 7, WalkSpeed = 3, StealthSpeed = 2;
    public void SetRunSpeed(float speed) => RunSpeed = speed;
    public void SetWalkSpeed(float speed) => WalkSpeed = speed;
}

internal sealed class FogOfWar
{
    public static FogOfWar Instance;
    public bool Cleared;
    public void QueueDisable() => Cleared = true;
}

internal sealed class AchievementTracker
{
    public class Achievement { public string AchievementAPIName, AchievementName; }
    public static AchievementTracker Instance;
    public Achievement[] Achievements;
    public string Unlocked;
    public void SetAchievement(string id) => Unlocked = id;
    public static int GetAchievementNameDefine(string id) => id == "base" ? 1 : -1;
    public static int GetAchievementDescDefine(string id) => id == "base" ? 51 : -1;
}

internal sealed class StringTable
{
    public sealed class Entry { public string DefaultText; }

    public static StringTable Load(string path)
    {
        if (!path.EndsWith("/Data/data/exported/localized/en/text/game/achievements.stringtable"))
            throw new System.InvalidOperationException("Expected the English achievement table");
        return new StringTable();
    }

    public Entry GetEntryForID(int id) => id == 1 ? new Entry { DefaultText = "English title" } :
        id == 51 ? new Entry { DefaultText = "English description" } : null;
}

internal sealed class GameInput
{
    public static GameInput Instance = new GameInput();
    public static bool DisableInput;
    public bool enabled;
}

internal sealed class UICamera
{
    public static UICamera eventHandler = new UICamera();
    public bool useMouse, useKeyboard, useController;
}

internal sealed class TimeController
{
    public static TimeController Instance = new TimeController();
    public bool CanPause = true;
    public bool UiPaused;
    public bool Paused => UiPaused;
}
