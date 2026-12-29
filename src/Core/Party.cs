using BagOfTricks.Storage;
using Game;
using System.Collections.Generic;

namespace BagOfTricks.Core
{
    internal sealed class Party
    {
        public sealed class Member
        {
            public readonly PartyMemberAI Actor;
            public readonly bool IsTidecaster;
            public CharacterStats Stats { get; private set; }
            private Health health;
            private Mover mover;
            private Movement movement;
            private TemporaryValue<bool> damage, targetable;

            public Member(PartyMemberAI actor)
            {
                Actor = actor;
                // Use the same internal actor name check as UICharacterSheetSkillCategory.
                IsTidecaster = actor.name.IndexOf("rangedmagic", System.StringComparison.OrdinalIgnoreCase) >= 0;
            }

            // During a level change the party slot may appear before all its components.
            private void RefreshComponents()
            {
                if (Stats == null)
                    Stats = Actor.GetComponent<CharacterStats>();
                if (health == null)
                {
                    health = Actor.GetComponent<Health>();
                    damage = targetable = default;
                }
                if (mover == null)
                {
                    mover = Actor.GetComponent<Mover>();
                    movement = default;
                }
            }

            public void Apply(Settings settings)
            {
                if (settings != null)
                    RefreshComponents();
                if (health != null)
                {
                    if (damage.Change(health.TakesDamage, settings?.GodMode.Value == true, false, out bool enabled))
                        health.TakesDamage = enabled;

                    // Targetable also reflects temporary states (busy, unconscious).
                    // Only override its independent CanBeTargeted flag.
                    if (targetable.Change(health.CanBeTargeted, settings?.Invisible.Value == true, false, out enabled))
                        health.CanBeTargeted = enabled;
                }
                movement.Apply(mover, settings);
            }
        }

        public readonly List<Member> Members = new List<Member>();
        public static bool InGame => !GameState.IsTransitionInProgress && GameState.s_playerCharacter != null;

        public void Refresh(Settings settings, bool menuOpen)
        {
            bool needed = menuOpen || settings.GodMode.Value || settings.Invisible.Value ||
                settings.Run.Value != Settings.DefaultRun || settings.Walk.Value != Settings.DefaultWalk ||
                settings.Stealth.Value != Settings.DefaultStealth;
            if (!needed || !InGame || PartyMemberAI.PartyMembers == null)
            {
                Clear();
                return;
            }

            // The game keeps summons and empty slots in this array. Never assume a party size.
            int index = 0;
            foreach (var slot in PartyMemberAI.PartyMembers)
            {
                var actor = slot as PartyMemberAI;
                if (actor == null || actor.Secondary || actor.Summoner != null || !actor.IsActiveInParty)
                    continue;

                if (index < Members.Count && Members[index].Actor != actor)
                    RemoveFrom(index);
                if (index == Members.Count)
                    Members.Add(new Member(actor));
                Members[index++].Apply(settings);
            }
            RemoveFrom(index);
        }

        private void RemoveFrom(int index)
        {
            for (int i = Members.Count - 1; i >= index; --i)
            {
                Members[i].Apply(null);
                Members.RemoveAt(i);
            }
        }

        public void Clear() => RemoveFrom(0);
    }
}
