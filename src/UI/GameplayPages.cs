using BagOfTricks.Core;
using BagOfTricks.Debug;
using BagOfTricks.Storage;
using BepInEx.Configuration;
using System;
using UnityEngine;
using static BagOfTricks.UI.Styles;

namespace BagOfTricks.UI
{
    internal sealed partial class WindowControls
    {
        private string copperText, runText, walkText, stealthText;

        private bool Toggle(float y, string name, string detail, bool value, bool available = true)
        {
            Box(new Rect(0, y, BodyWidth, 60), Card);
            GUI.Label(new Rect(16, y + 7, 475, 23), name, style.Bold);
            GUI.Label(new Rect(16, y + 28, 494, 24), detail, style.Detail);
            if (!available)
            {
                GUI.Label(new Rect(516, y, 130, 60), "Unavailable", style.Detail);
                return false;
            }
            return GUI.Button(new Rect(512, y + 12, 124, 36), value ? "On" : "Off",
                              value ? style.Active : style.Button);
        }

        private void DrawCheats()
        {
            if (Toggle(0, "God mode", "Prevent party damage.",
                       settings.GodMode.Value))
                cheats.ToggleGodMode();
            if (Toggle(66, "Invisibility",
                       "Enemies cannot target the party.",
                       settings.Invisible.Value))
                cheats.ToggleInvisibility();
            if (Toggle(132, "Block telemetry",
                       "Stop sending Paradox telemetry events.",
                       settings.BlockTelemetry.Value, Telemetry.Available))
            {
                settings.BlockTelemetry.Value = !settings.BlockTelemetry.Value;
                Log.Info(settings.BlockTelemetry.Value ? "Telemetry filter on" : "Telemetry filter off");
            }

            bool playing = Party.InGame;
            GUI.Label(new Rect(0, 202, BodyWidth, 34),
                playing ? "CURRENT MAP" : "LOAD A GAME TO USE THESE ACTIONS", style.Caption);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && playing;
            try
            {
                if (GUI.Button(new Rect(0, 240, 320, 44), "Kill all enemies", style.Button))
                    cheats.KillAllEnemies();
                if (GUI.Button(new Rect(332, 240, 320, 44), "Clear fog", style.Button))
                    cheats.ClearFog();

                Box(new Rect(0, 302, BodyWidth, 102), Card);
                GUI.Label(new Rect(16, 316, 260, 30), "Copper coins", style.Bold);
                GUI.SetNextControlName("Copper");
                copperText = GUI.TextField(new Rect(295, 315, 166, 38), copperText, 11, style.Field);
                bool valid = int.TryParse(copperText, out int amount) && amount != 0;
                GUI.enabled = GUI.enabled && valid;
                if (GUI.Button(new Rect(475, 315, 161, 38), amount < 0 ? "Subtract" : "Add", style.Accent))
                    cheats.ApplyCopper(amount);
                GUI.Label(new Rect(16, 358, 620, 35),
                    valid ? "Use a negative amount to remove copper. The shortcut repeats the last applied amount."
                          : "Enter a non-zero whole number.", style.Paragraph);
            }
            finally { GUI.enabled = enabled; }
        }

        private void DrawMovement()
        {
            GUI.Label(new Rect(0, 0, BodyWidth, 44),
                "Choose a speed from 0 to 25. Defaults leave each character's original speed in place.", style.Paragraph);
            DrawSpeed(54, "Run", settings.Run, Settings.DefaultRun, ref runText);
            DrawSpeed(174, "Walk", settings.Walk, Settings.DefaultWalk, ref walkText);
            DrawSpeed(294, "Stealth", settings.Stealth, Settings.DefaultStealth, ref stealthText);
        }

        private void DrawSpeed(float y, string name, ConfigEntry<float> entry, float initial, ref string text)
        {
            Box(new Rect(0, y, BodyWidth, 112), Card);
            GUI.Label(new Rect(18, y + 12, 245, 34), name, style.Bold);
            GUI.SetNextControlName(entry.Definition.Key);
            string edited = GUI.TextField(new Rect(390, y + 12, 100, 34), text, 8, style.Field);
            if (Settings.TrySpeed(edited, out float typed))
            {
                if (edited != text)
                    entry.Value = typed;
            }
            else
                GUI.Label(new Rect(235, y + 12, 149, 34), "Use 0 to 25", style.Caption);
            text = edited;
            if (GUI.Button(new Rect(506, y + 12, 128, 34), "Reset  " + Settings.FormatSpeed(initial), style.Button))
            {
                entry.Value = initial;
                text = Settings.FormatSpeed(initial);
                GUI.FocusControl(null);
            }
            GUI.Label(new Rect(18, y + 59, 32, 32), "0", style.Detail);
            float speed = GUI.HorizontalSlider(new Rect(45, y + 68, 550, 21), entry.Value, Settings.MinSpeed, Settings.MaxSpeed);
            if (speed != entry.Value)
            {
                entry.Value = (float)Math.Round(speed, 2);
                text = Settings.FormatSpeed(entry.Value);
                GUI.FocusControl(null);
            }
            GUI.Label(new Rect(613, y + 59, 30, 32), "25", style.Detail);
        }
    }
}
