using Game;
using System.Globalization;
using Attribute = Game.CharacterStats.AttributeScoreType;
using Skill = Game.CharacterStats.SkillType;

namespace BagOfTricks.Core
{
    internal static class Stats
    {
        public static readonly Attribute[] Attributes =
        {
            Attribute.Might, Attribute.Resolve, Attribute.Finesse,
            Attribute.Quickness, Attribute.Wits, Attribute.Vitality
        };

        internal sealed class SkillEntry
        {
            public readonly Skill Type;
            public readonly string Label;

            public SkillEntry(Skill type, string label)
            {
                Type = type;
                Label = label;
            }
        }

        public static readonly SkillEntry[] GeneralSkills =
        {
            new(Skill.One_Handed, "One-Handed Weapons"),
            new(Skill.Unarmed, "Unarmed Combat"),
            new(Skill.Bows, "Bows"),
            new(Skill.Dual_Wield, "Dual Wield"),
            new(Skill.Magical_Weapons, "Magic Staff"),
            new(Skill.Two_Handed, "Two-Handed Weapons"),
            new(Skill.Athletics, "Athletics"),
            new(Skill.Dodge, "Dodge"),
            new(Skill.Lore, "Lore"),
            new(Skill.Parry, "Parry"),
            new(Skill.Stealth, "Subterfuge")
        };

        // Tyranny gives Spell_Fear the same English label as Spell_Frenzy.
        // Its character sheet excludes the former when listing editable skills.
        public static readonly SkillEntry[] MagicSkills =
        {
            new(Skill.Spell_Weaken, "Control Atrophy"),
            new(Skill.Spell_Frenzy, "Control Emotions"),
            new(Skill.Spell_Fire, "Control Fire"),
            new(Skill.Spell_Gravity, "Control Force"),
            new(Skill.Spell_Frost, "Control Frost"),
            new(Skill.Spell_Drain, "Control Gravelight"),
            new(Skill.Spell_Hallucination, "Control Illusions"),
            new(Skill.Spell_Heal, "Control Life"),
            new(Skill.Spell_Lightning, "Control Lightning"),
            new(Skill.Spell_Stone, "Control Stone"),
            new(Skill.Spell_Strengthen, "Control Vigor")
        };

        public static readonly SkillEntry Tidecasting = new(Skill.Spell_Tidecasting, "Tidecasting");

        // Keep an edit bound to the original character and stat, even if the party changes.
        internal readonly struct Score
        {
            public const int MaxDigits = 10;
            public readonly CharacterStats Owner;
            public readonly string Label;
            private readonly Attribute? attribute;
            private readonly Skill skill;

            public Score(CharacterStats owner, Attribute type)
            {
                Owner = owner;
                Label = type.ToString();
                attribute = type;
                skill = default;
            }

            public Score(CharacterStats owner, SkillEntry entry)
            {
                Owner = owner;
                Label = entry.Label;
                attribute = null;
                skill = entry.Type;
            }

            private int Minimum => attribute.HasValue ? 1 : 0;
            public int Value => attribute.HasValue ? Owner.GetBaseAttributeScore(attribute.Value) : Owner.GetSkillRank(skill);

            public bool TryParse(string text, out int value) =>
                int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) &&
                text.Length <= MaxDigits && value >= Minimum;

            public void Apply(string text, int step = 0)
            {
                int current = Value;
                if (!TryParse(text, out int value))
                    value = current;
                if (step == 1 && value < int.MaxValue)
                    value++;
                if (step == -1 && value > Minimum)
                    value--;
                if (value == current || value < Minimum)
                    return;

                // The native Vitality setter preserves the current health percentage.
                if (attribute.HasValue)
                    Owner.SetBaseAttributeScore(attribute.Value, value);
                else
                    Owner.SetSkillRank(skill, value);
            }
        }
    }
}
