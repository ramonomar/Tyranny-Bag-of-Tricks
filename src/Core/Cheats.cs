using BagOfTricks.Debug;
using BagOfTricks.Storage;
using Game;
using System.Collections.Generic;
using UnityEngine;

namespace BagOfTricks.Core
{
    internal sealed class Cheats
    {
        private readonly Settings settings;

        public Cheats(Settings settings) => this.settings = settings;

        public void ToggleGodMode()
        {
            settings.GodMode.Value = !settings.GodMode.Value;
            Log.Info(settings.GodMode.Value ? "God mode enabled" : "God mode disabled");
        }

        public void ToggleInvisibility()
        {
            settings.Invisible.Value = !settings.Invisible.Value;
            Log.Info(settings.Invisible.Value ? "Invisibility enabled" : "Invisibility disabled");
        }

        public void KillAllEnemies()
        {
            if (!Party.InGame)
                return;
            var player = GameState.s_playerCharacter.GetComponent<Faction>();
            if (player == null)
                return;

            // Death events can change hostility and destroy other actors.
            var targets = new List<Health>();
            foreach (var faction in Object.FindObjectsOfType<Faction>())
            {
                if (faction == null || faction == player || !faction.IsHostile(player))
                    continue;
                var member = faction.GetComponent<PartyMemberAI>();
                if (member != null && member.IsActiveInParty)
                    continue;
                var health = faction.GetComponent<Health>();
                if (health != null && !health.Dead)
                    targets.Add(health);
            }

            int count = 0;
            foreach (var target in targets)
            {
                if (target == null || target.Dead)
                    continue;
                target.KillCheat();
                count++;
            }
            Log.Info($"Enemies targeted on this map: {count}");
        }

        public void ClearFog()
        {
            if (!Party.InGame || FogOfWar.Instance == null)
            {
                Log.Warn("No active map");
                return;
            }
            FogOfWar.Instance.QueueDisable();
            Log.Info("Fog cleared on this map");
        }

        // The game uses floats for both the adjustment and the resulting balance.
        public static bool ValidAmount(float balance, int delta)
        {
            float adjustment = delta;
            double result = (double)balance + delta;
            return delta != 0 && delta != int.MinValue && (double)adjustment == delta &&
                result >= 0 && result <= int.MaxValue && (float)result == result;
        }

        public void ApplyCopper(int amount)
        {
            var inventory = Party.InGame ? GameState.s_playerCharacter.GetComponent<PlayerInventory>() : null;
            if (inventory == null || inventory.currencyTotalValue == null)
            {
                Log.Warn("Inventory unavailable");
                return;
            }

            if (!ValidAmount(inventory.currencyTotalValue.amount, amount))
            {
                Log.Warn("Invalid amount or insufficient balance");
                return;
            }

            if (amount > 0)
                inventory.AddCurrency(amount);
            else
                inventory.RemoveCurrency(-amount, 1);

            settings.Copper.Value = amount;
            Log.Info($"Copper balance: {inventory.currencyTotalValue.amount:0}");
        }
    }
}
