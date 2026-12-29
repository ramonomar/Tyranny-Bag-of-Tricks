using BepInEx.Configuration;
using System.Globalization;

namespace BagOfTricks.Storage
{
    internal sealed class Settings
    {
        public const float MinSpeed = 0f;
        public const float MaxSpeed = 25f;
        public const float DefaultRun = 8f;
        public const float DefaultWalk = 4f;
        public const float DefaultStealth = 2.5f;

        public readonly ConfigEntry<bool> GodMode;
        public readonly ConfigEntry<bool> Invisible;
        public readonly ConfigEntry<bool> BlockTelemetry;
        public readonly ConfigEntry<int> Copper;
        public readonly ConfigEntry<float> Run;
        public readonly ConfigEntry<float> Walk;
        public readonly ConfigEntry<float> Stealth;

        public Settings(ConfigFile config)
        {
            // BepInEx saves unbound keys. Keep language selection out of the configuration.
            var languageKey = new ConfigDefinition("Interface", "Portuguese");
            config.Bind(languageKey, false, null);
            config.Remove(languageKey);

            GodMode = config.Bind("Cheats", "GodMode", false, "Prevent damage to active party members.");
            Invisible = config.Bind("Cheats", "Invisibility", false, "Make active party members untargetable by enemies.");
            BlockTelemetry = config.Bind("Cheats", "BlockTelemetry", false, "Block sending Paradox telemetry events.");
            Copper = config.Bind("Cheats", "Copper", 500, "Last amount applied, in copper. Negative values subtract.");
            Run = Speed(config, "Run", DefaultRun);
            Walk = Speed(config, "Walk", DefaultWalk);
            Stealth = Speed(config, "Stealth", DefaultStealth);
        }

        private static ConfigEntry<float> Speed(ConfigFile config, string key, float initial)
        {
            // AcceptableValueRange clamps NaN to the minimum, which would immobilize the party.
            var entry = config.Bind("Movement", key, initial,
                "Party speed (0-25). The default leaves each character's own speed unchanged.");
            if (!ValidSpeed(entry.Value))
                entry.Value = initial;
            return entry;
        }

        private static bool ValidSpeed(float value) => value >= MinSpeed && value <= MaxSpeed;

        public static bool TrySpeed(string text, out float speed)
        {
            return float.TryParse((text ?? "").Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out speed) && ValidSpeed(speed);
        }

        public static string FormatSpeed(float speed) => speed.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
