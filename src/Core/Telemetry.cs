using Game;
using HarmonyLib;

namespace BagOfTricks.Core
{
    // The provider can send from a worker thread. Read only the switch here.
    // Keeping the manager initialized lets the game shut down its thread normally.
    [HarmonyPatch(typeof(OnlineServicesProvider_Paradox), nameof(OnlineServicesProvider_Paradox.SendTelemetry))]
    internal static class Telemetry
    {
        public static volatile bool Blocked;
        public static bool Available;

        [HarmonyPrefix]
        internal static bool Prefix() => !Blocked;
    }
}
