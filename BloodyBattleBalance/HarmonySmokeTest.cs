using HarmonyLib;
using System.Runtime.CompilerServices;

namespace BloodyBattleBalance
{
    internal static class HarmonySmokeTest
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string Probe()
        {
            return "original";
        }

        private static void ReplaceProbeResult(ref string __result)
        {
            __result = "patched";
        }

        internal static bool Run()
        {
            var harmony = new Harmony(Plugin.PluginGuid + ".preflight");

            try
            {
                var target = AccessTools.Method(typeof(HarmonySmokeTest), nameof(Probe));
                var postfix = new HarmonyMethod(
                    AccessTools.Method(typeof(HarmonySmokeTest), nameof(ReplaceProbeResult)));

                harmony.Patch(target, postfix: postfix);
                var patchApplied = Probe() == "patched";
                harmony.UnpatchSelf();
                var patchRemoved = Probe() == "original";

                return patchApplied && patchRemoved;
            }
            finally
            {
                harmony.UnpatchSelf();
            }
        }
    }
}
